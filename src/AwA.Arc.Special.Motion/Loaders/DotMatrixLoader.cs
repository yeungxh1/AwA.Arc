using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A dot-grid loader (7 by 7 by default) that plays one of six animated patterns while work is indeterminate, fills
/// strictly along the active pattern's order as determinate <see cref="Progress"/> arrives, and resolves into a check
/// (<see cref="DotMatrixLoaderStatus.Success"/>) or cross (<see cref="DotMatrixLoaderStatus.Error"/>) drawn in dots
/// (1:1 port of official Arc <c>DotMatrixLoader</c>, rendered natively on <see cref="DrawingSurface"/> with zero
/// per-frame DOM rebuilds).
/// </summary>
public sealed partial class DotMatrixLoader : Component
{
    private static readonly TimeSpan s_fullFrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_pulseFrameInterval = TimeSpan.FromMilliseconds(33);

    private readonly DotMatrixLoaderEngine _engine = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly Action<DrawingSurfacePaintContext> _drawMatrix;
    private readonly Action _onFullTick;
    private readonly Action _onPulseTick;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan? _lastTickTime;
    private bool _timerIsPulse;
    private bool _initialized;

    private ArcMotionLevel _lastMotion = ArcMotionLevel.Off;
    private DotMatrixLoaderVariant _lastVariant = DotMatrixLoaderVariant.Wave;
    private DotMatrixLoaderStatus _lastStatus = DotMatrixLoaderStatus.Loading;
    private double? _lastProgress;

    private Color _inkColor;
    private Color _toneFrom;
    private bool _toneTweening;
    private bool _settledPending;
    private double _pulse;
    private float? _explicitSize;

    /// <summary>Creates a 7 by 7 dot-matrix loader playing the <see cref="DotMatrixLoaderVariant.Wave"/> pattern.</summary>
    public DotMatrixLoader()
    {
        _drawMatrix = PaintMatrix;
        _onFullTick = OnFullTick;
        _onPulseTick = OnPulseTick;
    }

    // ------------------------------------------------------------------ Public API

    /// <summary>
    /// Pattern played while indeterminate and the fill order used once <see cref="Progress"/> arrives
    /// (<see cref="DotMatrixLoaderVariant.Wave"/> by default). Changing it while loading blends smoothly from the current dots.
    /// </summary>
    public DotMatrixLoaderVariant Variant { get; set; } = DotMatrixLoaderVariant.Wave;

    /// <summary>
    /// Current state of the loader: <see cref="DotMatrixLoaderStatus.Loading"/> (default) plays the pattern or
    /// progress fill, <see cref="DotMatrixLoaderStatus.Success"/> draws a dot check, <see cref="DotMatrixLoaderStatus.Error"/>
    /// draws a dot cross with a damped shake, and <see cref="DotMatrixLoaderStatus.Idle"/> rests quietly.
    /// </summary>
    public DotMatrixLoaderStatus Status { get; set; } = DotMatrixLoaderStatus.Loading;

    /// <summary>
    /// Determinate progress from 0 to 1. Leave <c>null</c> (the default) while the total amount of work is unknown;
    /// once provided, dots hand off smoothly into the active <see cref="Variant"/>'s fill order.
    /// </summary>
    public double? Progress { get; set; }

    /// <summary>
    /// Rendered width and height of the square dot grid in logical pixels (48 by default via <see cref="SizePreset"/>).
    /// Setting this explicitly overrides <see cref="SizePreset"/>.
    /// </summary>
    public float Size
    {
        get => _explicitSize ?? DotMatrixLoaderTokens.SizeForPreset(SizePreset);
        set => _explicitSize = float.IsFinite(value) && value >= 0f ? value : null;
    }

    /// <summary>
    /// Named size preset (<see cref="DotMatrixLoaderSize.Medium"/> = 48 px by default). Overridden whenever
    /// <see cref="Size"/> is set explicitly.
    /// </summary>
    public DotMatrixLoaderSize SizePreset { get; set; } = DotMatrixLoaderSize.Medium;

    /// <summary>
    /// Number of dots per row and column (7 by default for a 7 by 7 = 49 dot grid; clamped to 5..15).
    /// </summary>
    public int GridSize { get; set; } = DotMatrixPatterns.DefaultGridSize;

    /// <summary>Color of the dots while loading and idle. Defaults to the theme's <c>Accent</c> design token.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Color of the check glyph when <see cref="Status"/> is <see cref="DotMatrixLoaderStatus.Success"/>. Defaults to <c>Success</c> token.</summary>
    public Color? SuccessColor { get; set; }

    /// <summary>Color of the cross glyph when <see cref="Status"/> is <see cref="DotMatrixLoaderStatus.Error"/>. Defaults to <c>Danger</c> token.</summary>
    public Color? ErrorColor { get; set; }

    /// <summary>
    /// Optional color for inactive track dots behind the active pattern. When <c>null</c> (the default), inactive
    /// dots use the active ink at subtle track opacity so the matrix stays cohesive.
    /// </summary>
    public Color? InactiveColor { get; set; }

    /// <summary>Accessible name while loading ("Loading" by default), and visible text when <see cref="ShowLabel"/> is true.</summary>
    public string Label { get; set; } = "Loading";

    /// <summary>Accessible name and visible text when <see cref="Status"/> is <see cref="DotMatrixLoaderStatus.Success"/> ("Done" by default).</summary>
    public string SuccessLabel { get; set; } = "Done";

    /// <summary>Accessible name and visible text when <see cref="Status"/> is <see cref="DotMatrixLoaderStatus.Error"/> ("Failed" by default).</summary>
    public string ErrorLabel { get; set; } = "Failed";

    /// <summary>Accessible name and visible text when <see cref="Status"/> is <see cref="DotMatrixLoaderStatus.Idle"/> ("Idle" by default).</summary>
    public string IdleLabel { get; set; } = "Idle";

    /// <summary>
    /// When true, renders the current status label according to <see cref="LabelPlacement"/>.
    /// False by default so the loader stays a pure fixed-size square.
    /// </summary>
    public bool ShowLabel { get; set; }

    /// <summary>Where the optional visible status label sits when <see cref="ShowLabel"/> is true.</summary>
    public DotMatrixLabelPlacement LabelPlacement { get; set; } = DotMatrixLabelPlacement.Bottom;

    /// <summary>Hides the loader from assistive technology for decorative loaders inside a button or labeled panel.</summary>
    public bool IsDecorative { get; set; }

    /// <summary>Dot shape rendered in each matrix cell (defaults to <see cref="DotMatrixDotShape.Circle"/>).</summary>
    public DotMatrixDotShape DotShape { get; set; } = DotMatrixDotShape.Circle;

    /// <summary>Optional custom per-dot pattern evaluator overriding the built-in indeterminate pattern math.</summary>
    public DotMatrixPatternEvaluator? CustomPattern { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Minimum (inactive track) dot radius as a fraction of one cell pitch (0.15 by default).</summary>
    public double MinDotRadiusRatio { get; set; } = DotMatrixLoaderTokens.MinDotRadiusRatio;

    /// <summary>Maximum (full active loading) dot radius as a fraction of one cell pitch (0.34 by default).</summary>
    public double MaxDotRadiusRatio { get; set; } = DotMatrixLoaderTokens.MaxDotRadiusRatio;

    /// <summary>Resting dot radius of a resolved check or cross glyph dot as a fraction of one cell pitch (0.36 by default).</summary>
    public double GlyphDotRadiusRatio { get; set; } = DotMatrixLoaderTokens.GlyphDotRadiusRatio;

    /// <summary>Optional override for subtle base opacity of inactive loading dots (defaults to 0.13 light / 0.16 dark).</summary>
    public double? TrackOpacity { get; set; }

    /// <summary>Gap in logical pixels between the dot grid and the optional visible label (8 px by default).</summary>
    public float LabelGap { get; set; } = DotMatrixLoaderTokens.LabelGap;

    /// <summary>Callback invoked whenever <see cref="Status"/> changes (backwards-compatible shorthand).</summary>
    public Action<DotMatrixLoaderStatus>? OnStatusChanged { get; set; }

    /// <summary>Callback invoked once a resolved state finishes drawing its glyph, shaking and taking its tone.</summary>
    public Action<DotMatrixLoaderSettledEventArgs>? OnSettled { get; set; }

    /// <summary>Callback invoked when the component mounts.</summary>
    public Action<DotMatrixLoader>? OnReady { get; set; }

    /// <summary>
    /// Raised once a resolved state (<see cref="DotMatrixLoaderStatus.Success"/> or
    /// <see cref="DotMatrixLoaderStatus.Error"/>) has finished drawing its glyph, shaking (on error) and taking its tone.
    /// </summary>
    public event EventHandler<DotMatrixLoaderSettledEventArgs>? Settled;

    /// <summary>Raised whenever <see cref="Status"/> changes.</summary>
    public event EventHandler<DotMatrixLoaderStatusChangedEventArgs>? StatusChanged;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection & test hooks

    internal DotMatrixLoaderEngine Engine => _engine;
    internal bool IsLooping => _timer is not null && !_timerIsPulse;
    internal bool IsPulsing => _timer is not null && _timerIsPulse;
    internal double PulseOpacity => EffectiveMotionLevel == ArcMotionLevel.Reduced && Status == DotMatrixLoaderStatus.Loading
        ? DotMatrixBusyPulse.Opacity(_pulse)
        : 1.0;
    internal Color InkColor => _inkColor;

    internal int? ProgressPercent => Progress is double p && double.IsFinite(p)
        ? (int)Math.Round(Math.Clamp(p, 0.0, 1.0) * 100.0, MidpointRounding.AwayFromZero)
        : null;

    internal string CurrentStatusText => Status switch
    {
        DotMatrixLoaderStatus.Success => SuccessLabel ?? "Done",
        DotMatrixLoaderStatus.Error => ErrorLabel ?? "Failed",
        DotMatrixLoaderStatus.Idle => IdleLabel ?? "Idle",
        _ => Label ?? "Loading",
    };

    /// <summary>Advances the animation engine (or reduced-motion pulse) deterministically by <paramref name="seconds"/>.</summary>
    internal bool Advance(double seconds)
    {
        if (seconds <= 0.0 || !double.IsFinite(seconds))
        {
            return _engine.NeedsFrames || _toneTweening;
        }
        ArcMotionLevel motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Full)
        {
            return StepFullFrame(seconds);
        }
        if (motion == ArcMotionLevel.Reduced && Status == DotMatrixLoaderStatus.Loading)
        {
            _pulse = DotMatrixBusyPulse.Advance(_pulse, seconds);
            (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ Lifecycle

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
        UpdateLoop();
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _toneTweening = false;
        _engine.Jump(Variant, Status, Progress, animated: false);
        FlushSettled();
    }

    protected override Node Build()
    {
        ArcDesignTokens tokens = ArcThemeManager.Tokens;
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        ArcMotionLevel motion = MotionLevel ?? ArcThemeManager.MotionLevel;

        DotMatrixLoaderVariant variant = Variant;
        DotMatrixLoaderStatus status = Status;
        double? normalizedProgress = Progress is double p && double.IsFinite(p) ? Math.Clamp(p, 0.0, 1.0) : null;
        double trackOpacity = TrackOpacity ?? DotMatrixLoaderTokens.TrackOpacityFor(isDark);

        _engine.SetCustomPattern(CustomPattern);
        _engine.SetGeometry(GridSize, MinDotRadiusRatio, MaxDotRadiusRatio, GlyphDotRadiusRatio, trackOpacity);

        bool animates = motion == ArcMotionLevel.Full;
        bool needPaintInvalidate = false;

        if (!_initialized)
        {
            _initialized = true;
            _lastMotion = motion;
            _lastVariant = variant;
            _lastStatus = status;
            _lastProgress = normalizedProgress;
            _engine.Jump(variant, status, normalizedProgress, animates);
            _inkColor = ResolveTargetColor(tokens, status);
            _toneFrom = _inkColor;
            _toneTweening = false;
            _settledPending = false;
            _pulse = 0.0;
        }
        else
        {
            bool motionChanged = motion != _lastMotion;
            if (motionChanged)
            {
                bool wasFull = _lastMotion == ArcMotionLevel.Full;
                _lastMotion = motion;
                if (animates)
                {
                    if (!wasFull)
                    {
                        _engine.Jump(variant, status, normalizedProgress, animated: true);
                    }
                }
                else
                {
                    _toneTweening = false;
                    _pulse = 0.0;
                    _engine.Jump(variant, status, normalizedProgress, animated: false);
                    FlushSettled();
                }
                needPaintInvalidate = true;
            }

            bool statusChanged = status != _lastStatus;
            bool variantChanged = variant != _lastVariant;
            bool progressChanged = normalizedProgress != _lastProgress;

            if (statusChanged || variantChanged || progressChanged)
            {
                DotMatrixLoaderStatus oldStatus = _lastStatus;
                if (statusChanged)
                {
                    _toneFrom = _inkColor;
                    _toneTweening = animates;
                    _lastStatus = status;
                }
                _lastVariant = variant;
                _lastProgress = normalizedProgress;

                if (animates)
                {
                    _engine.TransitionTo(variant, status, normalizedProgress);
                }
                else
                {
                    _engine.Jump(variant, status, normalizedProgress, animated: false);
                }

                bool isResolved = status is DotMatrixLoaderStatus.Success or DotMatrixLoaderStatus.Error;
                _settledPending = isResolved && (statusChanged || _settledPending);

                UpdateInk(tokens);
                if (!animates)
                {
                    FlushSettled();
                }

                if (statusChanged)
                {
                    OnStatusChanged?.Invoke(status);
                    StatusChanged?.Invoke(this, new DotMatrixLoaderStatusChangedEventArgs(oldStatus, status));
                }

                needPaintInvalidate = true;
            }
            else
            {
                Color prevInk = _inkColor;
                UpdateInk(tokens);
                if (_inkColor != prevInk)
                {
                    needPaintInvalidate = true;
                }
            }
        }

        if (IsMounted)
        {
            UpdateLoop();
            if (needPaintInvalidate)
            {
                (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }

        float side = Math.Max(0f, Size);
        var surface = new DrawingSurface(_drawMatrix)
        {
            Ref = _canvasRef,
            Width = side,
            Height = side,
            ClipToBounds = false,
            Style = FormattableString.Invariant($"width: {side:0.##}px; height: {side:0.##}px;"),
            Class = "block shrink-0 pointer-events-none",
        };
        surface.Attributes["data-slot"] = "arc-dot-matrix-loader-canvas";

        string statusText = CurrentStatusText;
        bool isResolvedState = status is DotMatrixLoaderStatus.Success or DotMatrixLoaderStatus.Error;

        NodeList children;
        string layoutClass;
        string? layoutStyle = null;

        if (ShowLabel && !string.IsNullOrEmpty(statusText))
        {
            float gap = Math.Max(0f, float.IsFinite(LabelGap) ? LabelGap : DotMatrixLoaderTokens.LabelGap);
            Color? explicitLabelColor = status switch
            {
                DotMatrixLoaderStatus.Success => SuccessColor,
                DotMatrixLoaderStatus.Error => ErrorColor,
                _ => null,
            };

            string labelColorClass = explicitLabelColor.HasValue
                ? ""
                : status switch
                {
                    DotMatrixLoaderStatus.Success => "text-success",
                    DotMatrixLoaderStatus.Error => "text-danger",
                    _ => "text-secondary",
                };

            string labelStyle = explicitLabelColor.HasValue
                ? FormattableString.Invariant($"font-size: {DotMatrixLoaderTokens.LabelFontSize:0.#}px; letter-spacing: -0.01em; color: {ArcSpecialParts.CssColor(explicitLabelColor.Value)};")
                : FormattableString.Invariant($"font-size: {DotMatrixLoaderTokens.LabelFontSize:0.#}px; letter-spacing: -0.01em;");

            var labelNode = new UIText(statusText)
            {
                Class = ArcSpecialParts.Cn("font-medium whitespace-nowrap select-none leading-none", labelColorClass),
                Style = labelStyle,
            };
            labelNode.Attributes["data-slot"] = "arc-dot-matrix-loader-label";

            children = new NodeList(2) { surface, labelNode };
            layoutClass = LabelPlacement == DotMatrixLabelPlacement.Right
                ? "inline-flex flex-row items-center justify-center shrink-0 pointer-events-none select-none"
                : "inline-flex flex-col items-center justify-center shrink-0 pointer-events-none select-none";
            layoutStyle = FormattableString.Invariant($"gap: {gap:0.##}px;");
        }
        else
        {
            children = new NodeList(1) { surface };
            layoutClass = "inline-flex items-center justify-center shrink-0 pointer-events-none select-none";
            layoutStyle = FormattableString.Invariant($"width: {side:0.##}px; height: {side:0.##}px;");
        }

        var root = new Div
        {
            Role = IsDecorative ? Role.None : (isResolvedState ? Role.Image : Role.ProgressBar),
            Style = layoutStyle,
            Children = children,
        };

        if (IsDecorative)
        {
            root.Attributes["aria-hidden"] = "true";
        }
        else
        {
            root.Attributes["aria-label"] = statusText;
            root.Attributes["aria-live"] = isResolvedState ? "polite" : "off";
            if (!isResolvedState)
            {
                root.Attributes["aria-valuemin"] = "0";
                root.Attributes["aria-valuemax"] = "100";
                if (ProgressPercent is int pct)
                {
                    string pctStr = pct.ToString(CultureInfo.InvariantCulture);
                    root.Attributes["aria-valuenow"] = pctStr;
                    root.Attributes["aria-valuetext"] = pctStr + "%";
                }
            }
        }

        root.Attributes["data-variant"] = variant.ToString().ToLowerInvariant();
        root.Attributes["data-status"] = status.ToString().ToLowerInvariant();
        root.Attributes["data-size"] = SizePreset.ToString().ToLowerInvariant();

        return ArcSpecialParts.Style(root, "arc-dot-matrix-loader", layoutClass, Class, Rest);
    }

    // ------------------------------------------------------------------ Frame loop & painting

    private void PaintMatrix(DrawingSurfacePaintContext ctx)
    {
        DotMatrixLoaderRenderer.Draw(
            ctx.DrawingContext,
            ctx.ContentBox,
            _engine,
            _inkColor,
            InactiveColor,
            MinDotRadiusRatio,
            PulseOpacity,
            DotShape);
    }

    private void UpdateLoop()
    {
        if (!IsMounted || Root?.Clock is null)
        {
            StopTimer();
            return;
        }

        ArcMotionLevel motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Full && (_engine.NeedsFrames || _toneTweening))
        {
            if (_timer is not null && !_timerIsPulse)
            {
                return;
            }
            StopTimer();
            _timerIsPulse = false;
            _lastTickTime = Root.Clock.Now;
            _timer = Root.Clock.Schedule(s_fullFrameInterval, _onFullTick);
        }
        else if (motion == ArcMotionLevel.Reduced && Status == DotMatrixLoaderStatus.Loading)
        {
            if (_timer is not null && _timerIsPulse)
            {
                return;
            }
            StopTimer();
            _timerIsPulse = true;
            _lastTickTime = Root.Clock.Now;
            _timer = Root.Clock.Schedule(s_pulseFrameInterval, _onPulseTick);
        }
        else
        {
            StopTimer();
        }
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _lastTickTime = null;
        _timerIsPulse = false;
    }

    private void OnFullTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }

        if (DemoViewport.Enabled && Status == DotMatrixLoaderStatus.Loading &&
            (_viewport ??= new(_canvasRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        double dt = ReadClockDelta(1.0 / 60.0);
        bool keepRunning = StepFullFrame(dt);
        if (keepRunning && EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
        {
            _timerIsPulse = false;
            _timer = clock.Schedule(s_fullFrameInterval, _onFullTick);
        }
        else
        {
            _lastTickTime = null;
        }
    }

    private void OnPulseTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }
        if (EffectiveMotionLevel != ArcMotionLevel.Reduced || Status != DotMatrixLoaderStatus.Loading)
        {
            _lastTickTime = null;
            return;
        }

        double dt = ReadClockDelta(1.0 / 30.0);
        _pulse = DotMatrixBusyPulse.Advance(_pulse, dt);
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (Root?.Clock is { } clock)
        {
            _timerIsPulse = true;
            _timer = clock.Schedule(s_pulseFrameInterval, _onPulseTick);
        }
    }

    private double ReadClockDelta(double fallbackSeconds)
    {
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            double dt = _lastTickTime is TimeSpan prev ? (now - prev).TotalSeconds : fallbackSeconds;
            _lastTickTime = now;
            return dt > 0.0 && double.IsFinite(dt) ? dt : fallbackSeconds;
        }
        return fallbackSeconds;
    }

    private bool StepFullFrame(double seconds)
    {
        bool running = _engine.Step(seconds);
        UpdateInk(ArcThemeManager.PeekTokens());
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (!_engine.IsSettling && !_toneTweening)
        {
            FlushSettled();
        }
        return running || _toneTweening;
    }

    private Color ResolveTargetColor(ArcDesignTokens tokens, DotMatrixLoaderStatus status) => status switch
    {
        DotMatrixLoaderStatus.Success => SuccessColor ?? tokens.Success,
        DotMatrixLoaderStatus.Error => ErrorColor ?? tokens.Danger,
        _ => AccentColor ?? tokens.Accent,
    };

    private void UpdateInk(ArcDesignTokens tokens)
    {
        Color target = ResolveTargetColor(tokens, Status);
        if (_toneTweening)
        {
            double age = _engine.StatusAge;
            if (double.IsPositiveInfinity(age) || age >= DotMatrixPatterns.ToneDuration)
            {
                _toneTweening = false;
                _inkColor = target;
            }
            else
            {
                double eased = DotMatrixStandardEasing.Ease(age / DotMatrixPatterns.ToneDuration);
                _inkColor = ArcColor.LerpOklab(_toneFrom, target, eased);
            }
        }
        else
        {
            _inkColor = target;
        }
    }

    private void FlushSettled()
    {
        if (!_settledPending || Status is not (DotMatrixLoaderStatus.Success or DotMatrixLoaderStatus.Error))
        {
            _settledPending = false;
            return;
        }
        _settledPending = false;
        var args = new DotMatrixLoaderSettledEventArgs(Status);
        OnSettled?.Invoke(args);
        Settled?.Invoke(this, args);
    }
}
