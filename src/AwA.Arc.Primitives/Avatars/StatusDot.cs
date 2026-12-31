using System;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Geometric mark shape for <see cref="StatusDot"/> so status never relies on color alone.</summary>
public enum StatusDotShape
{
    /// <summary>Solid filled dot (default for <c>online</c>).</summary>
    Dot,

    /// <summary>Hollow circular ring (default for <c>offline</c>).</summary>
    Ring,

    /// <summary>Filled dot with centered horizontal minus cutout (default for <c>busy</c>).</summary>
    Bar,

    /// <summary>Crescent moon with top-left cutout (default for <c>away</c>).</summary>
    Moon,

    /// <summary>45°-rotated rounded square diamond (default for <c>degraded</c>).</summary>
    Diamond,
}

/// <summary>Semantic color role for <see cref="StatusDot"/>.</summary>
public enum StatusDotTone
{
    Success,
    Info,
    Warning,
    Danger,
    Neutral,
}

/// <summary>Size scale for <see cref="StatusDot"/> (8 / 10 / 12 px mark; 12 px label at <see cref="Sm"/>, 14 px otherwise).</summary>
public enum StatusDotSize
{
    Sm,
    Md,
    Lg,
}

/// <summary>
/// A compact status mark for <c>online</c>, <c>busy</c>, <c>away</c>, <c>degraded</c>, <c>offline</c>, or custom states.
/// Every preset pairs a distinct geometric shape with its semantic color and accessible label; changing status
/// continuously morphs the mark in place on a single <see cref="DrawingSurface"/> (zero per-frame DOM rebuilds),
/// breathes a synchronized 2.8 s halo while live, and crossfades the label inside a width-springing slot so
/// neighboring text never jumps.
/// </summary>
public sealed partial class StatusDot : Component
{
    /// <summary>Synchronized live-pulse halo cycle in seconds (matching uiarc.dev 2.8 s cadence).</summary>
    public const double PulseCycleSeconds = 2.8;
    private const double PulseActiveFraction = 0.56;
    private const double ColorTransitionSeconds = 0.24;
    private const double ReducedTransitionSeconds = 0.12;
    private const double MaxFrameDt = 0.05;


    private Ref<Element> _surfaceRef => field ??= new();

    private bool _initialized;
    private int _paintVersion;
    private int _buildCount;

    // Static snapshot for PaintVersion diffing
    private ArcDesignTokens? _lastTokens;
    private float _lastDotSize;
    private string? _lastCutoutOverride;
    private bool _lastPulsing;
    private ArcMotionLevel _motionLevel = ArcMotionLevel.Full;

    // Morph targets & animated states (zero State<T> writes during Build or frame ticks)
    private StatusDotShape _targetShape = StatusDotShape.Dot;
    private Color _targetColor;
    private Color _currentColor;
    private Color _colorStart;
    private double _colorElapsed = ColorTransitionSeconds;
    private double _colorDuration = ColorTransitionSeconds;
    private bool _colorAnimating;

    private SpringScalar _cornerRatio;
    private SpringScalar _rotationDeg;
    private SpringScalar _ringHoleRatio;
    private SpringScalar _barWidthRatio;
    private SpringScalar _moonCutRatio;

    private bool _isPulsing;
    private double _pulsePhase;
    private bool _lastHaloDrawn;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private IDisposable? _morphTimer;
    private IDisposable? _pulseLoop;
    private DemoViewport? _viewport;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action? _tickDelegate;

    /// <summary>Preset (<c>online</c>, <c>busy</c>, <c>away</c>, <c>degraded</c>, <c>offline</c>) or custom status key.</summary>
    public string Status { get; set; } = "online";

    /// <summary>Optional display label (defaults to the preset label or capitalized <see cref="Status"/>).</summary>
    public string? Label { get; set; }

    /// <summary>Shows the label beside the dot. When false, the label remains available to assistive technology via <c>sr-only</c>.</summary>
    public bool ShowLabel { get; set; } = true;

    /// <summary>Optional semantic color role override.</summary>
    public StatusDotTone? Tone { get; set; }

    /// <summary>Optional geometric mark shape override.</summary>
    public StatusDotShape? Shape { get; set; }

    /// <summary>Enables the slow live halo pulse. Defaults to true for <c>online</c> only.</summary>
    public bool? Pulse { get; set; }

    /// <summary>Mark and label size scale (default <see cref="StatusDotSize.Md"/>).</summary>
    public StatusDotSize Size { get; set; } = StatusDotSize.Md;

    /// <summary>Optional custom hex/CSS color override replacing the semantic <see cref="Tone"/> color.</summary>
    public string? Color { get; set; }

    /// <summary>Optional cutout background color (hex) when the dot sits over a non-surface background.</summary>
    public string? CutoutColor { get; set; }

    /// <summary>When true, adds <c>role="status"</c> and <c>aria-live="polite"</c> for status announcements.</summary>
    public bool Announce { get; set; }

    /// <summary>Optional motion level override for demos and deterministic testing.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for unit/motion tests
    internal int BuildCount => _buildCount;
    internal StatusDotShape ResolvedShape => _targetShape;
    internal double CurrentCornerRatio => _cornerRatio.Value;
    internal double CurrentRotationDeg => _rotationDeg.Value;
    internal double CurrentRingHoleRatio => _ringHoleRatio.Value;
    internal double CurrentBarWidthRatio => _barWidthRatio.Value;
    internal double CurrentMoonCutRatio => _moonCutRatio.Value;
    internal bool IsMorphRunning => _morphTimer is not null;
    internal bool IsPulseLoopRunning => _pulseLoop is not null;

    protected override void OnUnmount()
    {
        StopTimers();
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        _motionLevel = motion;

        var resolved = ResolvePreset(Status, Label, Tone, Shape, Pulse, ArcLocalization.ResolveManager(this));
        float dotPx = Size switch
        {
            StatusDotSize.Sm => 8f,
            StatusDotSize.Lg => 12f,
            _ => 10f,
        };
        string labelTextClass = Size == StatusDotSize.Sm
            ? "text-[12px] leading-[16px] font-medium text-foreground whitespace-nowrap"
            : "text-[14px] leading-[20px] font-medium text-foreground whitespace-nowrap";

        Color targetColor = ResolveMarkColor(tokens, resolved.Tone, Color);
        bool pulsing = resolved.Pulse && motion == ArcMotionLevel.Full;
        bool animate = _initialized && IsMounted;

        SyncMorphTargets(resolved.Shape, targetColor, pulsing, motion, animate);

        UseEffect(() =>
        {
            UpdateLoops();
            return null;
        }, resolved.Shape, resolved.Tone, Color, pulsing, motion);

        if (!ReferenceEquals(_lastTokens, tokens)
            || !_lastDotSize.Equals(dotPx)
            || !string.Equals(_lastCutoutOverride, CutoutColor, StringComparison.Ordinal)
            || _lastPulsing != pulsing)
        {
            _lastTokens = tokens;
            _lastDotSize = dotPx;
            _lastCutoutOverride = CutoutColor;
            _lastPulsing = pulsing;
            _paintVersion++;
        }

        _drawDelegate ??= PaintMark;
        string boxStyle = Size switch
        {
            StatusDotSize.Sm => "width: 8px; height: 8px;",
            StatusDotSize.Lg => "width: 12px; height: 12px;",
            _ => "width: 10px; height: 10px;",
        };

        var markSurface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Width = dotPx,
            Height = dotPx,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Style = boxStyle,
            Class = "block shrink-0 select-none pointer-events-none",
        };
        markSurface.Attributes["aria-hidden"] = "true";
        markSurface.Attributes["data-slot"] = "arc-status-dot-mark";

        var children = new NodeList(2) { markSurface };

        if (ShowLabel)
        {
            var labelText = new Span
            {
                Class = labelTextClass,
                Children = [new UIText(resolved.Label)],
            };
            labelText.Attributes["data-slot"] = "arc-status-dot-label-text";

            Node labelNode;
            if (motion == ArcMotionLevel.Off)
            {
                labelNode = labelText;
            }
            else
            {
                labelNode = new ArcSpringWidth
                {
                    ContentKey = resolved.Label,
                    Spring = ArcSpring.Morph,
                    Class = "inline-flex items-center",
                    SwapContent = labelText,
                };
            }

            var labelSlot = new Span
            {
                Class = "inline-flex items-center whitespace-nowrap",
                Children = [labelNode],
            };
            labelSlot.Attributes["data-slot"] = "arc-status-dot-label";
            children.Add(labelSlot);
        }
        else
        {
            var srOnly = new Span
            {
                Class = "sr-only",
                Children = [new UIText(resolved.Label)],
            };
            srOnly.Attributes["data-slot"] = "arc-status-dot-sr-label";
            children.Add(srOnly);
        }

        var root = new Span
        {
            Children = children,
        };
        root.Attributes["data-status"] = NormalizeStatusKey(Status);
        root.Attributes["data-shape"] = ShapeName(resolved.Shape);
        root.Attributes["data-tone"] = ToneName(resolved.Tone);
        root.Attributes["data-size"] = SizeName(Size);
        root.Attributes["data-pulse"] = resolved.Pulse ? "true" : "false";
        if (Announce)
        {
            root.Attributes["role"] = "status";
            root.Attributes["aria-live"] = "polite";
        }

        string gapClass = Size == StatusDotSize.Sm ? "gap-1.5" : "gap-2";
        return ArcParts.Style(
            root,
            "arc-status-dot",
            $"inline-flex items-center {gapClass} whitespace-nowrap align-middle",
            Class,
            Rest);
    }

    internal static ResolvedStatus ResolvePreset(
        string? status,
        string? labelOverride,
        StatusDotTone? toneOverride,
        StatusDotShape? shapeOverride,
        bool? pulseOverride,
        LocalizationManager? localization = null)
    {
        ReadOnlySpan<char> raw = string.IsNullOrWhiteSpace(status) ? "online".AsSpan() : status.AsSpan().Trim();

        string defaultLabel;
        string? locKey = null;
        StatusDotTone defaultTone;
        StatusDotShape defaultShape;
        bool defaultPulse;

        if (raw.Equals("online", StringComparison.OrdinalIgnoreCase))
        {
            (locKey, defaultLabel, defaultTone, defaultShape, defaultPulse) = ("arc.StatusDot.Online", "Online", StatusDotTone.Success, StatusDotShape.Dot, true);
        }
        else if (raw.Equals("busy", StringComparison.OrdinalIgnoreCase))
        {
            (locKey, defaultLabel, defaultTone, defaultShape, defaultPulse) = ("arc.StatusDot.Busy", "Busy", StatusDotTone.Danger, StatusDotShape.Bar, false);
        }
        else if (raw.Equals("away", StringComparison.OrdinalIgnoreCase))
        {
            (locKey, defaultLabel, defaultTone, defaultShape, defaultPulse) = ("arc.StatusDot.Away", "Away", StatusDotTone.Warning, StatusDotShape.Moon, false);
        }
        else if (raw.Equals("degraded", StringComparison.OrdinalIgnoreCase))
        {
            (locKey, defaultLabel, defaultTone, defaultShape, defaultPulse) = ("arc.StatusDot.Degraded", "Degraded", StatusDotTone.Warning, StatusDotShape.Diamond, false);
        }
        else if (raw.Equals("offline", StringComparison.OrdinalIgnoreCase))
        {
            (locKey, defaultLabel, defaultTone, defaultShape, defaultPulse) = ("arc.StatusDot.Offline", "Offline", StatusDotTone.Neutral, StatusDotShape.Ring, false);
        }
        else
        {
            (defaultLabel, defaultTone, defaultShape, defaultPulse) = (CapitalizeFirst(raw), StatusDotTone.Neutral, StatusDotShape.Dot, false);
        }

        string label = !string.IsNullOrEmpty(labelOverride)
            ? labelOverride
            : (locKey is not null && localization is not null
                ? ArcLocalization.Text(localization, locKey, defaultLabel)
                : defaultLabel);
        return new ResolvedStatus(
            label,
            toneOverride ?? defaultTone,
            shapeOverride ?? defaultShape,
            pulseOverride ?? defaultPulse);
    }

    private static string NormalizeStatusKey(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return "online";
        ReadOnlySpan<char> span = status.AsSpan().Trim();
        if (span.Equals("online", StringComparison.OrdinalIgnoreCase)) return "online";
        if (span.Equals("busy", StringComparison.OrdinalIgnoreCase)) return "busy";
        if (span.Equals("away", StringComparison.OrdinalIgnoreCase)) return "away";
        if (span.Equals("degraded", StringComparison.OrdinalIgnoreCase)) return "degraded";
        if (span.Equals("offline", StringComparison.OrdinalIgnoreCase)) return "offline";
        return span.ToString().ToLowerInvariant();
    }

    private static string ShapeName(StatusDotShape shape) => shape switch
    {
        StatusDotShape.Ring => "ring",
        StatusDotShape.Bar => "bar",
        StatusDotShape.Moon => "moon",
        StatusDotShape.Diamond => "diamond",
        _ => "dot",
    };

    private static string ToneName(StatusDotTone tone) => tone switch
    {
        StatusDotTone.Success => "success",
        StatusDotTone.Info => "info",
        StatusDotTone.Warning => "warning",
        StatusDotTone.Danger => "danger",
        _ => "neutral",
    };

    private static string SizeName(StatusDotSize size) => size switch
    {
        StatusDotSize.Sm => "sm",
        StatusDotSize.Lg => "lg",
        _ => "md",
    };

    private static string CapitalizeFirst(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty)
        {
            return "Online";
        }
        char upper = char.ToUpperInvariant(value[0]);
        if (value.Length == 1)
        {
            return upper.ToString();
        }
        return string.Create(value.Length, (upper, value.ToString()), static (dst, state) =>
        {
            dst[0] = state.upper;
            state.Item2.AsSpan(1).CopyTo(dst[1..]);
        });
    }

    private static ShapeParams GetShapeParams(StatusDotShape shape) => shape switch
    {
        StatusDotShape.Ring => new ShapeParams(0.50, 0.0, 0.56, 0.0, 0.0),
        StatusDotShape.Bar => new ShapeParams(0.50, 0.0, 0.0, 1.0, 0.0),
        StatusDotShape.Moon => new ShapeParams(0.50, 0.0, 0.0, 0.0, 1.0),
        StatusDotShape.Diamond => new ShapeParams(0.22, 45.0, 0.0, 0.0, 0.0),
        _ => new ShapeParams(0.50, 0.0, 0.0, 0.0, 0.0),
    };

    private void SyncMorphTargets(
        StatusDotShape shape,
        Color color,
        bool pulsing,
        ArcMotionLevel motion,
        bool animate)
    {
        var p = GetShapeParams(shape);
        _targetShape = shape;
        _isPulsing = pulsing;

        if (!_initialized || !animate || motion == ArcMotionLevel.Off)
        {
            _initialized = true;
            _cornerRatio.Jump(p.CornerRatio);
            _rotationDeg.Jump(p.RotationDeg);
            _ringHoleRatio.Jump(p.RingHoleRatio);
            _barWidthRatio.Jump(p.BarWidthRatio);
            _moonCutRatio.Jump(p.MoonCutRatio);
            _targetColor = color;
            _currentColor = color;
            _colorStart = color;
            _colorAnimating = false;
            return;
        }

        bool shapeChanged =
            Math.Abs(_cornerRatio.Target - p.CornerRatio) > 1e-4
            || Math.Abs(_rotationDeg.Target - p.RotationDeg) > 1e-3
            || Math.Abs(_ringHoleRatio.Target - p.RingHoleRatio) > 1e-4
            || Math.Abs(_barWidthRatio.Target - p.BarWidthRatio) > 1e-4
            || Math.Abs(_moonCutRatio.Target - p.MoonCutRatio) > 1e-4;

        if (shapeChanged)
        {
            if (motion == ArcMotionLevel.Reduced)
            {
                _cornerRatio.Jump(p.CornerRatio);
                _rotationDeg.Jump(p.RotationDeg);
                _ringHoleRatio.Jump(p.RingHoleRatio);
                _barWidthRatio.Jump(p.BarWidthRatio);
                _moonCutRatio.Jump(p.MoonCutRatio);
            }
            else
            {
                // Spring curve settling cleanly over ~380–460 ms
                const double stiffness = 310.0;
                const double damping = 26.0;
                _cornerRatio.SetTarget(p.CornerRatio, stiffness, damping);
                _rotationDeg.SetTarget(p.RotationDeg, stiffness, damping);
                _ringHoleRatio.SetTarget(p.RingHoleRatio, stiffness, damping);
                _barWidthRatio.SetTarget(p.BarWidthRatio, stiffness, damping);
                _moonCutRatio.SetTarget(p.MoonCutRatio, stiffness, damping);
            }
        }

        if (!ColorsNearEqual(_targetColor, color))
        {
            _colorStart = _currentColor;
            _targetColor = color;
            _colorElapsed = 0.0;
            _colorDuration = motion == ArcMotionLevel.Reduced ? ReducedTransitionSeconds : ColorTransitionSeconds;
            _colorAnimating = true;
        }
    }

    private bool HasActiveMorph()
        => _cornerRatio.IsRunning
            || _rotationDeg.IsRunning
            || _ringHoleRatio.IsRunning
            || _barWidthRatio.IsRunning
            || _moonCutRatio.IsRunning
            || _colorAnimating;

    private void UpdateLoops()
    {
        if (Root is not { Clock: { } clock } root)
        {
            StopTimers();
            return;
        }

        if (HasActiveMorph())
        {
            _pulseLoop?.Dispose();
            _pulseLoop = null;
            if (_morphTimer is null)
            {
                _lastTickTime = clock.Now;
                _hasLastTickTime = true;
                _tickDelegate ??= OnAnimationTick;
                _morphTimer = clock.ScheduleFrame(_tickDelegate);
            }
            return;
        }

        _morphTimer?.Dispose();
        _morphTimer = null;

        if (_isPulsing)
        {
            _pulsePhase = (clock.Now.TotalSeconds % PulseCycleSeconds) / PulseCycleSeconds;
            if (_pulseLoop is null)
            {
                _tickDelegate ??= OnAnimationTick;
                _pulseLoop = ArcCoalescedClock.Subscribe(root, _tickDelegate);
            }
            InvalidateMark();
            return;
        }

        _pulseLoop?.Dispose();
        _pulseLoop = null;
        _hasLastTickTime = false;
        InvalidateMark();
    }

    private void StopTimers()
    {
        _viewport?.Cancel();
        _morphTimer?.Dispose();
        _morphTimer = null;
        _pulseLoop?.Dispose();
        _pulseLoop = null;
        _hasLastTickTime = false;
    }

    private void OnAnimationTick()
    {
        if (!IsMounted || Root is not { Clock: { } clock })
        {
            StopTimers();
            return;
        }

        if (DemoViewport.Enabled && _pulseLoop is not null &&
            (_viewport ??= new(_surfaceRef, UpdateLoops)).WaitIfHidden(Root))
        {
            _pulseLoop.Dispose();
            _pulseLoop = null;
            _hasLastTickTime = false;
            return;
        }

        TimeSpan now = clock.Now;
        double dt = _hasLastTickTime
            ? Math.Clamp((now - _lastTickTime).TotalSeconds, 0.0, MaxFrameDt)
            : 0.016;
        _lastTickTime = now;
        _hasLastTickTime = true;

        bool wasMorphing = HasActiveMorph();
        if (wasMorphing && dt > 0.0)
        {
            _cornerRatio.Step(dt);
            _rotationDeg.Step(dt);
            _ringHoleRatio.Step(dt);
            _barWidthRatio.Step(dt);
            _moonCutRatio.Step(dt);

            if (_colorAnimating)
            {
                _colorElapsed += dt;
                double t = Math.Clamp(_colorElapsed / Math.Max(0.001, _colorDuration), 0.0, 1.0);
                double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
                _currentColor = LerpColor(_colorStart, _targetColor, (float)eased);
                if (t >= 1.0)
                {
                    _currentColor = _targetColor;
                    _colorAnimating = false;
                }
            }
        }

        bool needsInvalidate = wasMorphing;
        if (_isPulsing)
        {
            // Synchronize every mounted live StatusDot to the same shared clock phase
            _pulsePhase = (now.TotalSeconds % PulseCycleSeconds) / PulseCycleSeconds;
            bool haloActive = _motionLevel == ArcMotionLevel.Full
                && _pulsePhase >= 0.0
                && _pulsePhase < PulseActiveFraction;
            if (haloActive || _lastHaloDrawn)
            {
                needsInvalidate = true;
                _lastHaloDrawn = haloActive;
            }
        }
        else if (_lastHaloDrawn)
        {
            needsInvalidate = true;
            _lastHaloDrawn = false;
        }

        if (needsInvalidate)
        {
            InvalidateMark();
        }

        if (HasActiveMorph())
        {
            _morphTimer?.Dispose();
            _tickDelegate ??= OnAnimationTick;
            _morphTimer = clock.ScheduleFrame(_tickDelegate);
        }
        else if (wasMorphing)
        {
            _morphTimer?.Dispose();
            _morphTimer = null;
            UpdateLoops();
        }
    }

    private void PaintMark(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        float side = MathF.Min(box.Width, box.Height);
        if (side <= 0.5f)
        {
            return;
        }

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        Color markColor = _initialized ? _currentColor : ResolveMarkColor(tokens, ResolvePreset(Status, Label, Tone, Shape, Pulse).Tone, Color);
        Color cutoutColor = ResolveCutoutColor(tokens, CutoutColor);

        var center = box.Center;
        float radius = side * 0.5f;

        // 1. Synchronized calm live halo (grows to 2.6x dot diameter and fades, then rests)
        bool drewHalo = false;
        if (_isPulsing && _motionLevel == ArcMotionLevel.Full)
        {
            double phase = Root?.Clock is { } clock
                ? (clock.Now.TotalSeconds % PulseCycleSeconds) / PulseCycleSeconds
                : _pulsePhase;

            if (phase >= 0.0 && phase < PulseActiveFraction)
            {
                double u = phase / PulseActiveFraction;
                // Smooth ease-out expansion
                double easeOut = 1.0 - Math.Pow(1.0 - u, 2.4);
                float haloScale = (float)(1.0 + 1.6 * easeOut); // 1.0x -> 2.6x
                float haloAlpha = (float)((1.0 - u) * (1.0 - u) * 0.42);
                if (haloAlpha > 0.005f)
                {
                    drewHalo = true;
                    float haloRadius = radius * haloScale;
                    var haloRect = new Rect(center.X - haloRadius, center.Y - haloRadius, haloRadius * 2f, haloRadius * 2f);
                    var haloColor = new Color(markColor.R, markColor.G, markColor.B, markColor.A * haloAlpha);
                    dc.FillRoundRect(new RoundRect(haloRect, haloRadius), haloColor);
                }
            }
        }
        _lastHaloDrawn = drewHalo;

        // 2. Primary morphing base shape (circle <-> diamond via cornerRatio & rotationDeg)
        float cornerRatio = (float)Math.Clamp(_cornerRatio.Value, 0.05, 0.50);
        float rotDeg = (float)_rotationDeg.Value;
        // Scale diamond slightly (~0.84x) so its 45°-rotated bounding box matches the optical dot size
        float diamondFactor = Math.Clamp(MathF.Abs(rotDeg) / 45f, 0f, 1f);
        float shapeSide = side * (1f - 0.16f * diamondFactor);
        float halfShape = shapeSide * 0.5f;
        float cornerRadius = shapeSide * cornerRatio;

        var shapeRect = new Rect(center.X - halfShape, center.Y - halfShape, shapeSide, shapeSide);
        var shapeRoundRect = new RoundRect(shapeRect, cornerRadius);

        if (MathF.Abs(rotDeg) > 0.05f)
        {
            float rad = rotDeg * (MathF.PI / 180f);
            var rot = Matrix3x2.CreateRotation(rad, new Vector2(center.X, center.Y));
            dc.Save();
            try
            {
                dc.Transform(rot);
                dc.FillRoundRect(shapeRoundRect, markColor);
            }
            finally
            {
                dc.Restore();
            }
        }
        else
        {
            dc.FillRoundRect(shapeRoundRect, markColor);
        }

        // 3. Offline hollow ring cutout (drains fill from center)
        float ringRatio = (float)Math.Clamp(_ringHoleRatio.Value, 0.0, 0.85);
        if (ringRatio > 0.02f)
        {
            float holeRadius = radius * ringRatio;
            var holeRect = new Rect(center.X - holeRadius, center.Y - holeRadius, holeRadius * 2f, holeRadius * 2f);
            dc.FillRoundRect(new RoundRect(holeRect, holeRadius), cutoutColor);
        }

        // 4. Busy horizontal minus bar cutout (stretches from center)
        float barRatio = (float)Math.Clamp(_barWidthRatio.Value, 0.0, 1.0);
        if (barRatio > 0.02f)
        {
            float barW = side * 0.56f * barRatio;
            float barH = MathF.Max(1.5f, side * 0.21f);
            var barRect = new Rect(center.X - barW * 0.5f, center.Y - barH * 0.5f, barW, barH);
            dc.FillRoundRect(new RoundRect(barRect, barH * 0.5f), cutoutColor);
        }

        // 5. Away crescent moon cutout (slides in from top-left)
        float moonRatio = (float)Math.Clamp(_moonCutRatio.Value, 0.0, 1.0);
        if (moonRatio > 0.02f)
        {
            float moonR = radius * 0.72f * moonRatio;
            // Start just outside top-left and settle cleanly into top-left crescent notch
            float offset = radius * (1.25f - 0.85f * moonRatio);
            float mx = center.X - offset;
            float my = center.Y - offset;
            var moonRect = new Rect(mx - moonR, my - moonR, moonR * 2f, moonR * 2f);
            dc.FillRoundRect(new RoundRect(moonRect, moonR), cutoutColor);
        }
    }

    private void InvalidateMark()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static Color ResolveMarkColor(ArcDesignTokens t, StatusDotTone tone, string? customColor)
    {
        if (!string.IsNullOrWhiteSpace(customColor) && TryParseHexColor(customColor, out var parsed))
        {
            return parsed;
        }
        return tone switch
        {
            StatusDotTone.Success => t.Success,
            StatusDotTone.Info => t.Accent,
            StatusDotTone.Warning => t.Warning,
            StatusDotTone.Danger => t.Danger,
            _ => t.TextMuted,
        };
    }

    private static Color ResolveCutoutColor(ArcDesignTokens t, string? cutoutOverride)
    {
        if (!string.IsNullOrWhiteSpace(cutoutOverride) && TryParseHexColor(cutoutOverride, out var parsed))
        {
            return parsed;
        }
        return t.Surface;
    }

    private static bool TryParseHexColor(string text, out Color color)
    {
        color = default;
        ReadOnlySpan<char> span = text.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#')
        {
            span = span[1..];
        }
        if (span.Length == 3)
        {
            if (TryParseHexNibble(span[0], out int r)
                && TryParseHexNibble(span[1], out int g)
                && TryParseHexNibble(span[2], out int b))
            {
                color = new Color((r * 17) / 255f, (g * 17) / 255f, (b * 17) / 255f, 1f);
                return true;
            }
            return false;
        }
        if (span.Length is 6 or 8)
        {
            if (uint.TryParse(span, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint hex))
            {
                if (span.Length == 6)
                {
                    float r = ((hex >> 16) & 0xFF) / 255f;
                    float g = ((hex >> 8) & 0xFF) / 255f;
                    float b = (hex & 0xFF) / 255f;
                    color = new Color(r, g, b, 1f);
                }
                else
                {
                    float r = ((hex >> 24) & 0xFF) / 255f;
                    float g = ((hex >> 16) & 0xFF) / 255f;
                    float b = ((hex >> 8) & 0xFF) / 255f;
                    float a = (hex & 0xFF) / 255f;
                    color = new Color(r, g, b, a);
                }
                return true;
            }
        }
        return false;
    }

    private static bool TryParseHexNibble(char c, out int value)
    {
        if (c is >= '0' and <= '9') { value = c - '0'; return true; }
        if (c is >= 'a' and <= 'f') { value = c - 'a' + 10; return true; }
        if (c is >= 'A' and <= 'F') { value = c - 'A' + 10; return true; }
        value = 0;
        return false;
    }

    private static bool ColorsNearEqual(Color a, Color b)
        => MathF.Abs(a.R - b.R) < 0.002f
            && MathF.Abs(a.G - b.G) < 0.002f
            && MathF.Abs(a.B - b.B) < 0.002f
            && MathF.Abs(a.A - b.A) < 0.002f;

    private static Color LerpColor(Color a, Color b, float t)
        => new(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);

    internal readonly record struct ResolvedStatus(
        string Label,
        StatusDotTone Tone,
        StatusDotShape Shape,
        bool Pulse);

    private readonly record struct ShapeParams(
        double CornerRatio,
        double RotationDeg,
        double RingHoleRatio,
        double BarWidthRatio,
        double MoonCutRatio);

    private struct SpringScalar
    {
        public double Value;
        public double Velocity;
        public double Target;
        public double Stiffness;
        public double Damping;
        public bool IsRunning;

        public void Jump(double v)
        {
            Value = v;
            Target = v;
            Velocity = 0.0;
            IsRunning = false;
        }

        public void SetTarget(double target, double stiffness, double damping)
        {
            Target = target;
            Stiffness = stiffness;
            Damping = damping;
            IsRunning = Math.Abs(Target - Value) > 1e-4 || Math.Abs(Velocity) > 1e-4;
            if (!IsRunning)
            {
                Value = target;
                Velocity = 0.0;
            }
        }

        public void Step(double dt)
        {
            if (!IsRunning)
            {
                return;
            }
            // Semi-implicit Euler in small substeps for unconditional spring stability
            const int substeps = 2;
            double h = dt / substeps;
            for (int i = 0; i < substeps; i++)
            {
                double force = -Stiffness * (Value - Target) - Damping * Velocity;
                Velocity += force * h;
                Value += Velocity * h;
            }
            if (Math.Abs(Target - Value) < 0.001 && Math.Abs(Velocity) < 0.01)
            {
                Value = Target;
                Velocity = 0.0;
                IsRunning = false;
            }
        }
    }
}
