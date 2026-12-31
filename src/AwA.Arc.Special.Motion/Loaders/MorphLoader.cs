using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A tiny loader drawn from four continuous strokes that morph between hopping <see cref="MorphLoaderVariant.Dots"/>,
/// breathing <see cref="MorphLoaderVariant.Bars"/>, a turning <see cref="MorphLoaderVariant.Ring"/>, and a tumbling
/// <see cref="MorphLoaderVariant.Square"/> while loading, then fold into a check (<see cref="MorphLoaderStatus.Success"/>)
/// or cross (<see cref="MorphLoaderStatus.Error"/>) with a 1.14× pop and 35 ms per-stroke stagger — matching official
/// <c>TKCode.Arc</c> 1:1.
/// <para>
/// Every frame executes directly on <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/>
/// with zero per-frame DOM rebuilds. Under <see cref="ArcMotionLevel.Reduced"/>, the loading shape holds still and breathes
/// in opacity (<c>1 → 0.45 → 1</c> over 1.8 s) while results switch immediately; under <see cref="ArcMotionLevel.Off"/>,
/// every state is completely still at full opacity.
/// </para>
/// </summary>
public sealed partial class MorphLoader : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _canvasRef = new();
    private readonly MorphLoaderEngine _engine = new();
    private readonly MorphLoaderPoint[] _points = new MorphLoaderPoint[24];

    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private IDisposable? _pulseTimer;
    private TimeSpan _lastLoopClock;
    private TimeSpan _lastPulseClock;
    private bool _hasLoopClock;
    private bool _hasPulseClock;

    private double _pulse;
    private ArcMotionLevel _level = ArcMotionLevel.Off;
    private Color _inkColor = AwAUI.Color.Black;
    private Color _toneFrom = AwAUI.Color.Black;
    private bool _toneTweening;
    private bool _settledPending;

    private bool _initialized;
    private MorphLoaderVariant _lastVariant;
    private MorphLoaderStatus _lastStatus;
    private double _lastStrokeWidth = 2.5;
    private double _lastDotWidth = 4.0;
    private double _lastBarWidth = 3.0;
    private bool _lastTone = true;
    private Color? _lastForeground;
    private Color? _lastSuccessColor;
    private Color? _lastDangerColor;
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action? _loopTickDelegate;
    private Action? _pulseTickDelegate;

    /// <summary>The loading shape. Changing it while loading morphs the strokes smoothly into the new shape.</summary>
    public MorphLoaderVariant Variant { get; set; } = MorphLoaderVariant.Dots;

    /// <summary>Loading loops the variant; Success folds the strokes into a check; Error folds them into a cross.</summary>
    public MorphLoaderStatus Status { get; set; } = MorphLoaderStatus.Loading;

    /// <summary>The rendered square side in logical px (24 by default). The drawing uses a 24-unit grid scaled to this size.</summary>
    public float Size { get; set; } = 24f;

    /// <summary>The stroke thickness of the ring, square, check, and cross in 24-unit grid units (2.5 by default).</summary>
    public float StrokeWidth { get; set; } = 2.5f;

    /// <summary>Colors the check with the success tone and the cross with the danger tone. Off keeps the foreground.</summary>
    public bool Tone { get; set; } = true;

    /// <summary>
    /// Drops the status announcement and hides the loader from assistive technology, for loaders inside a control that
    /// announces its own state (such as a button).
    /// </summary>
    public bool IsDecorative { get; set; }

    /// <summary>Optional accessible label override; when null, defaults resolve from the active localization catalogs.</summary>
    public MorphLoaderLabels? Labels { get; set; }

    /// <summary>Stroke color while loading (defaults to <see cref="Color"/> if set, else theme <c>Foreground</c>).</summary>
    public Color? Foreground { get; set; }

    /// <summary>Backwards-compatible alias for <see cref="Foreground"/>.</summary>
    public Color? Color { get; set; }

    /// <summary>Optional override for the success check color (defaults to theme <c>Success</c>).</summary>
    public Color? SuccessColor { get; set; }

    /// <summary>Optional override for the error cross color (defaults to theme <c>Danger</c>).</summary>
    public Color? DangerColor { get; set; }

    /// <summary>Optional single-string accessible (and optional visible) label override.</summary>
    public string? Label { get; set; }

    /// <summary>When true, displays the status label text below the loader square (defaults to false for a pure square footprint).</summary>
    public bool ShowLabel { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when <see cref="Status"/> transitions to a new value.</summary>
    public Action<MorphLoaderStatus>? OnStatusChanged { get; set; }

    /// <summary>Raised once a result (Success or Error) has finished folding, popping, and taking its tone.</summary>
    public event EventHandler<MorphLoaderSettledEventArgs>? Settled;

    /// <summary>Callback invoked alongside <see cref="Settled"/> once a result has settled.</summary>
    public Action<MorphLoaderSettledEventArgs>? OnSettled { get; set; }

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<MorphLoader>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    internal double DotWidth { get; set; } = 4.0;
    internal double BarWidth { get; set; } = 3.0;

    // Test & inspection hooks matching official TKCode.Arc.MorphLoader.
    internal MorphLoaderEngine Engine => _engine;
    internal bool IsLooping => _loopTimer is not null;
    internal bool IsPulsing => _pulseTimer is not null;
    internal double PulseOpacity => _pulseTimer is not null ? MorphLoaderShapes.BusyPulseOpacity(_pulse) : 1.0;
    internal Color InkColor => _inkColor;
    private MorphLoaderLabels EffectiveLabels => Labels ?? MorphLoaderLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    internal string SpokenName => Label ?? EffectiveLabels.For(Status);

    /// <summary>Advances the motion by <paramref name="seconds"/> as one frame would (for deterministic unit tests).</summary>
    internal bool Advance(double seconds) => OnFrame(seconds);

    private bool Animates => _level == ArcMotionLevel.Full && IsMounted;
    private bool Toned => Tone && Status != MorphLoaderStatus.Loading;

    protected override void OnMount()
    {
        var tokens = ArcThemeManager.PeekTokens();
        ArcMotionLevel effectiveLevel = ResolveMotionLevel();
        if (_level != effectiveLevel)
        {
            _level = effectiveLevel;
            _toneTweening = false;
            _engine.Jump(Variant, Status, effectiveLevel == ArcMotionLevel.Full);
            UpdateInk(tokens);
        }
        UpdateLoops();
        if (!Animates)
        {
            FlushSettled();
        }
        InvalidateCanvas();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoopTimer();
        StopPulseTimer();
        // Off screen nothing is shown: next mount starts from the resting shape (loop clock keeps its phase).
        _level = ArcMotionLevel.Off;
        _toneTweening = false;
        _engine.Jump(Variant, Status, false);
        FlushSettled();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        ArcMotionLevel effectiveLevel = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        float size = float.IsFinite(Size) && Size >= 0f ? Size : 24f;
        double strokeW = double.IsFinite(StrokeWidth) && StrokeWidth >= 0.0 ? StrokeWidth : 2.5;
        double dotW = double.IsFinite(DotWidth) && DotWidth >= 0.0 ? DotWidth : 4.0;
        double barW = double.IsFinite(BarWidth) && BarWidth >= 0.0 ? BarWidth : 3.0;
        MorphLoaderVariant variant = Variant;
        MorphLoaderStatus status = Status;
        Color? explicitFg = Foreground ?? Color;

        bool visualDirty = false;

        if (!_initialized)
        {
            _initialized = true;
            _level = effectiveLevel;
            _lastVariant = variant;
            _lastStatus = status;
            _lastStrokeWidth = strokeW;
            _lastDotWidth = dotW;
            _lastBarWidth = barW;
            _lastTone = Tone;
            _lastForeground = explicitFg;
            _lastSuccessColor = SuccessColor;
            _lastDangerColor = DangerColor;
            _lastTokens = tokens;

            _engine.SetWidths(strokeW, dotW, barW);
            _engine.Jump(variant, status, effectiveLevel == ArcMotionLevel.Full);
            _toneTweening = false;
            _inkColor = ResolveTargetColor(tokens);
            _settledPending = false;
            visualDirty = true;
        }
        else
        {
            bool levelChanged = effectiveLevel != _level;
            bool variantChanged = variant != _lastVariant;
            bool statusChanged = status != _lastStatus;
            bool widthsChanged = strokeW != _lastStrokeWidth || dotW != _lastDotWidth || barW != _lastBarWidth;
            bool inkPropsChanged =
                Tone != _lastTone ||
                explicitFg != _lastForeground ||
                SuccessColor != _lastSuccessColor ||
                DangerColor != _lastDangerColor ||
                !ReferenceEquals(tokens, _lastTokens);

            if (levelChanged)
            {
                bool wasFull = _level == ArcMotionLevel.Full;
                _level = effectiveLevel;
                if (effectiveLevel == ArcMotionLevel.Full)
                {
                    if (!wasFull)
                    {
                        _engine.Jump(variant, status, true);
                    }
                }
                else
                {
                    _toneTweening = false;
                    _engine.Jump(variant, status, false);
                }
                visualDirty = true;
            }

            if (widthsChanged)
            {
                _lastStrokeWidth = strokeW;
                _lastDotWidth = dotW;
                _lastBarWidth = barW;
                _engine.SetWidths(strokeW, dotW, barW);
                visualDirty = true;
            }

            if (variantChanged || statusChanged)
            {
                _lastVariant = variant;
                _lastStatus = status;

                if (statusChanged)
                {
                    BeginTone();
                    OnStatusChanged?.Invoke(status);
                }

                if (_level == ArcMotionLevel.Full)
                {
                    _engine.MorphTo(variant, status);
                }
                else
                {
                    _engine.Jump(variant, status, false);
                }

                _settledPending = status != MorphLoaderStatus.Loading && (statusChanged || _settledPending);
                visualDirty = true;
            }

            if (inkPropsChanged)
            {
                _lastTone = Tone;
                _lastForeground = explicitFg;
                _lastSuccessColor = SuccessColor;
                _lastDangerColor = DangerColor;
                _lastTokens = tokens;
                visualDirty = true;
            }

            if (visualDirty)
            {
                UpdateInk(tokens);
                if (IsMounted)
                {
                    UpdateLoops();
                    if (!Animates)
                    {
                        FlushSettled();
                    }
                    InvalidateCanvas();
                }
            }
        }

        if (visualDirty)
        {
            _paintVersion++;
        }

        _paintDelegate ??= PaintSurface;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _canvasRef,
            Width = size,
            Height = size,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            Style = FormattableString.Invariant($"width: {size:0.##}px; height: {size:0.##}px;"),
            Class = "block shrink-0 pointer-events-none",
        };
        surface.Attributes["data-slot"] = "arc-morph-loader-canvas";

        string spoken = SpokenName;
        NodeList children;
        if (ShowLabel && !string.IsNullOrEmpty(spoken))
        {
            children = new NodeList(2)
            {
                surface,
                new UIText(spoken)
                {
                    Class = ArcSpecialParts.Cn(
                        "text-xs font-medium",
                        status == MorphLoaderStatus.Success && Tone ? "text-success"
                            : status == MorphLoaderStatus.Error && Tone ? "text-danger"
                            : "text-secondary"),
                },
            };
        }
        else
        {
            children = new NodeList(1) { surface };
        }

        var root = new Div { Children = children };
        if (IsDecorative)
        {
            root.Attributes["aria-hidden"] = "true";
        }
        else
        {
            root.Role = Role.Status;
            root.Attributes["aria-live"] = "polite";
            root.Attributes["aria-label"] = spoken;
        }

        root.Attributes["data-status"] = status switch
        {
            MorphLoaderStatus.Success => "success",
            MorphLoaderStatus.Error => "error",
            _ => "loading",
        };
        root.Attributes["data-variant"] = variant switch
        {
            MorphLoaderVariant.Bars => "bars",
            MorphLoaderVariant.Ring => "ring",
            MorphLoaderVariant.Square => "square",
            _ => "dots",
        };

        string defaultClasses = ShowLabel
            ? "inline-flex flex-col items-center justify-center gap-1.5 pointer-events-none select-none shrink-0"
            : "inline-flex items-center justify-center pointer-events-none select-none shrink-0";

        return ArcSpecialParts.Style(
            root,
            "arc-morph-loader",
            defaultClasses,
            Class,
            Rest);
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        Rect bounds = ctx.ContentBox;
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0f)
        {
            return;
        }

        DrawingContext dc = ctx.DrawingContext;
        double pulseOpacity = PulseOpacity;
        bool pushedLayer = pulseOpacity < 0.999;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)Math.Clamp(pulseOpacity, 0.0, 1.0)));
        }

        double unit = side / MorphLoaderShapes.Grid;
        double scale = _engine.Scale;
        double totalScale = unit * scale;
        double rad = _engine.Rotation * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        double originX = bounds.X + bounds.Width * 0.5;
        double originY = bounds.Y + bounds.Height * 0.5;

        Color ink = _inkColor;
        ReadOnlySpan<MorphLoaderStroke> strokes = _engine.Strokes;
        for (int s = 0; s < strokes.Length; s++)
        {
            DrawStroke(dc, in strokes[s], ink, totalScale, cos, sin, originX, originY);
        }

        if (pushedLayer)
        {
            dc.PopLayer();
        }
    }

    private void DrawStroke(
        DrawingContext dc,
        in MorphLoaderStroke stroke,
        Color ink,
        double totalScale,
        double cos,
        double sin,
        double originX,
        double originY)
    {
        if (stroke.Opacity <= 0.001 || stroke.Width <= 0.001)
        {
            return;
        }

        Color strokeColor = stroke.Opacity < 0.999
            ? new Color(ink.R, ink.G, ink.B, Math.Clamp(ink.A * (float)stroke.Opacity, 0f, 1f))
            : ink;

        double length = Math.Max(MorphLoaderShapes.MinLength, stroke.Length);
        if (length <= MorphLoaderShapes.MinLength + 1e-6)
        {
            // A zero-length stroke with round caps is a dot as wide as the stroke.
            Point center = TransformPoint(stroke.Cx, stroke.Cy, totalScale, cos, sin, originX, originY);
            float radius = (float)(stroke.Width * 0.5 * totalScale);
            if (radius > 0.01f)
            {
                dc.FillCircle(center, radius, strokeColor);
            }
            return;
        }

        float penWidth = (float)(stroke.Width * totalScale);
        if (penWidth <= 0.01f)
        {
            return;
        }

        var pen = new Stroke(penWidth, StrokeCap.Round, StrokeJoin.Round);
        int count = MorphLoaderShapes.Sample(in stroke, length, _points);
        if (count == 2)
        {
            Point p0 = TransformPoint(_points[0].X, _points[0].Y, totalScale, cos, sin, originX, originY);
            Point p1 = TransformPoint(_points[1].X, _points[1].Y, totalScale, cos, sin, originX, originY);
            dc.DrawLine(p0, p1, strokeColor, pen);
            return;
        }

        // Draw curved arcs as one continuous rounded-cap/rounded-join path so joints never double-blend.
        var pb = new PathBuilder();
        for (int i = 0; i < count; i++)
        {
            Point pt = TransformPoint(_points[i].X, _points[i].Y, totalScale, cos, sin, originX, originY);
            if (i == 0)
            {
                pb.MoveTo(pt.X, pt.Y);
            }
            else
            {
                pb.LineTo(pt.X, pt.Y);
            }
        }
        dc.StrokePath(pb.ToPath(), strokeColor, pen);
    }

    private static Point TransformPoint(
        double gx,
        double gy,
        double totalScale,
        double cos,
        double sin,
        double originX,
        double originY)
    {
        double dx = gx - MorphLoaderShapes.Center;
        double dy = gy - MorphLoaderShapes.Center;
        double rx = dx * cos - dy * sin;
        double ry = dx * sin + dy * cos;
        return new Point((float)(originX + rx * totalScale), (float)(originY + ry * totalScale));
    }

    private ArcMotionLevel ResolveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private Color ResolveTargetColor(ArcDesignTokens tokens)
    {
        Color baseColor = Foreground ?? Color ?? tokens.Foreground;
        if (!Toned)
        {
            return baseColor;
        }
        return Status == MorphLoaderStatus.Success
            ? (SuccessColor ?? tokens.Success)
            : (DangerColor ?? tokens.Danger);
    }

    private void BeginTone()
    {
        // The color eases 240ms in OKLab toward the new tone from wherever it is (reduced motion and off: at once).
        _toneFrom = _inkColor;
        _toneTweening = _level == ArcMotionLevel.Full && Tone;
    }

    private void UpdateInk(ArcDesignTokens tokens)
    {
        Color target = ResolveTargetColor(tokens);
        if (_toneTweening)
        {
            double age = _engine.StatusAge;
            if (double.IsPositiveInfinity(age) || age >= MorphLoaderEngine.ToneDuration)
            {
                _toneTweening = false;
            }
            else
            {
                double eased = MorphLoaderShapes.EaseStandard(age / MorphLoaderEngine.ToneDuration);
                _inkColor = Oklch.MixOklab(_toneFrom, target, eased);
                return;
            }
        }
        _inkColor = target;
    }

    private void UpdateLoops()
    {
        if (Animates && (_engine.NeedsFrames || _toneTweening))
        {
            StartLoopTimer();
        }
        else
        {
            StopLoopTimer();
        }

        if (IsMounted && _level == ArcMotionLevel.Reduced && Status == MorphLoaderStatus.Loading)
        {
            StartPulseTimer();
        }
        else
        {
            StopPulseTimer();
        }
    }

    private void StartLoopTimer()
    {
        if (_loopTimer is not null || Root?.Clock is null)
        {
            return;
        }
        _lastLoopClock = Root.Clock.Now;
        _hasLoopClock = true;
        _loopTickDelegate ??= OnLoopTick;
        _loopTimer = Root.Clock.Schedule(s_frameInterval, _loopTickDelegate);
    }

    private void StopLoopTimer()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLoopClock = false;
    }

    private void StartPulseTimer()
    {
        if (_pulseTimer is not null || Root?.Clock is null)
        {
            return;
        }
        _lastPulseClock = Root.Clock.Now;
        _hasPulseClock = true;
        _pulseTickDelegate ??= OnPulseTick;
        _pulseTimer = Root.Clock.Schedule(s_frameInterval, _pulseTickDelegate);
    }

    private void StopPulseTimer()
    {
        if (_pulseTimer is null)
        {
            return;
        }
        _pulseTimer.Dispose();
        _pulseTimer = null;
        _hasPulseClock = false;
        InvalidateCanvas();
    }

    private void OnLoopTick()
    {
        _loopTimer = null;
        if (!IsMounted || !Animates)
        {
            return;
        }

        if (DemoViewport.Enabled && Status == MorphLoaderStatus.Loading &&
            (_viewport ??= new(_canvasRef, UpdateLoops)).WaitIfHidden(Root))
            return;

        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasLoopClock)
            {
                double elapsed = (now - _lastLoopClock).TotalSeconds;
                if (elapsed > 0.0)
                {
                    dt = elapsed;
                }
            }
            _lastLoopClock = now;
            _hasLoopClock = true;
        }

        if (OnFrame(dt) && IsMounted && Animates)
        {
            _loopTickDelegate ??= OnLoopTick;
            _loopTimer = Root?.Clock?.Schedule(s_frameInterval, _loopTickDelegate);
        }
    }

    private void OnPulseTick()
    {
        _pulseTimer = null;
        if (!IsMounted || _level != ArcMotionLevel.Reduced || Status != MorphLoaderStatus.Loading)
        {
            return;
        }

        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasPulseClock)
            {
                double elapsed = (now - _lastPulseClock).TotalSeconds;
                if (elapsed > 0.0)
                {
                    dt = elapsed;
                }
            }
            _lastPulseClock = now;
            _hasPulseClock = true;
        }

        _pulse = MorphLoaderShapes.AdvanceBusyPulse(_pulse, dt);
        InvalidateCanvas();

        if (IsMounted && _level == ArcMotionLevel.Reduced && Status == MorphLoaderStatus.Loading)
        {
            _pulseTickDelegate ??= OnPulseTick;
            _pulseTimer = Root?.Clock?.Schedule(s_frameInterval, _pulseTickDelegate);
        }
    }

    private bool OnFrame(double seconds)
    {
        bool running = _engine.Step(seconds);
        UpdateInk(ArcThemeManager.PeekTokens());
        InvalidateCanvas();
        if (!_engine.IsSettling)
        {
            FlushSettled();
        }
        return running || _toneTweening;
    }

    private void FlushSettled()
    {
        if (!_settledPending || Status == MorphLoaderStatus.Loading)
        {
            _settledPending = false;
            return;
        }
        _settledPending = false;
        var args = new MorphLoaderSettledEventArgs(Status);
        Settled?.Invoke(this, args);
        OnSettled?.Invoke(args);
    }

    private void InvalidateCanvas()
    {
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }
}
