using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Semantic color tone for <see cref="ProgressRing"/>.</summary>
public enum ProgressRingTone
{
    Accent,
    Success,
    Warning,
    Danger,
    Neutral,
}

/// <summary>
/// A circular progress and loading indicator matching official <c>TKCode.Arc</c> 1:1.
/// In determinate mode (<see cref="Indeterminate"/> / <see cref="IsIndeterminate"/> is false), one smooth
/// <see cref="ArcSpring.Smooth"/> spring drives both the clockwise rounded arc and the cached tabular center
/// percentage readout, crossfading to <c>Success</c> with a snappy completion checkmark after a 200 ms delay at 100%.
/// In indeterminate mode, a smooth variable-sweep comet arc orbits continuously under full motion, breathes in opacity
/// (<c>ArcBusyPulse</c>) under reduced motion, and rests cleanly when motion is off.
/// All animation frames execute directly on <see cref="DrawingSurface"/> via
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class ProgressRing : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private Ref<Element> _surfaceRef => field ??= new();
    private ProgressRingRenderer _renderer => field ??= new();

    // Backing fields for aliased / optional properties
    private double _min;
    private double _max = 100.0;
    private bool _indeterminate;
    private ControlSize _sizePreset = ControlSize.Medium;
    private float? _explicitSize;
    private float? _explicitStrokeWidth;
    private bool? _showValue;
    private Node? _centerContent;

    // Logical state (no State<T> mutations during animation frames)
    private bool _initialized;
    private int _percentage;
    private bool _isComplete;
    private bool _effectiveComplete;
    private double _clampedValue;
    private ArcMotionLevel _motionLevel = ArcMotionLevel.Full;
    private ProgressRingMath.RingMetrics _metrics;
    private bool _showsReadout;
    private int _paintVersion;
    private int _buildCount;

    // Cached visual snapshot to bump PaintVersion only when static visual props/tokens change
    private ArcDesignTokens? _lastTokens;
    private ProgressRingTone _lastTone;
    private float _lastDiameter;
    private float _lastStroke;
    private bool _lastIndeterminate;
    private bool _lastShowsReadout;
    private string? _lastCustomReadout;

    // Zero-allocation animation tracks
    private ProgressRingMath.SpringTrack _shownPercent;
    private ProgressRingMath.TweenTrack _doneness;
    private ProgressRingMath.SpringTrack _checkScaleSpring;
    private ProgressRingMath.TweenTrack _checkScaleTween;
    private bool _checkScaleUsesSpring;
    private ProgressRingMath.TweenTrack _checkFade;
    private bool _checkBlurEnabled = true;
    private double _indeterminatePhase;
    private double _pulsePhase;

    // UIClock animation loop
    private IDisposable? _loopTimer;
    private IDisposable? _coalescedLoop;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action? _tickDelegate;

    /// <summary>Current progress value clamped to [<see cref="Min"/>, <see cref="Max"/>].</summary>
    public double Value { get; set; }

    /// <summary>Minimum bound (default 0).</summary>
    public double Min { get => _min; set => _min = value; }

    /// <summary>Alias for <see cref="Min"/> matching official Arc's <c>Minimum</c> property.</summary>
    public double Minimum { get => _min; set => _min = value; }

    /// <summary>Maximum bound (default 100).</summary>
    public double Max { get => _max; set => _max = value; }

    /// <summary>Alias for <see cref="Max"/> matching official Arc's <c>Maximum</c> property.</summary>
    public double Maximum { get => _max; set => _max = value; }

    /// <summary>When true, displays a continuous spinning comet loading ring instead of determinate progress.</summary>
    public bool Indeterminate { get => _indeterminate; set => _indeterminate = value; }

    /// <summary>Alias for <see cref="Indeterminate"/> matching official Arc's <c>IsIndeterminate</c> property.</summary>
    public bool IsIndeterminate { get => _indeterminate; set => _indeterminate = value; }

    /// <summary>
    /// Preset ring size: <see cref="ControlSize.Small"/> (20 px), <see cref="ControlSize.Medium"/> (40 px, default),
    /// or <see cref="ControlSize.Large"/> (64 px), scaling automatically for <see cref="ArcDensity.Compact"/>.
    /// Ignored when an explicit pixel <see cref="Size"/> is set.
    /// </summary>
    public ControlSize SizePreset { get => _sizePreset; set => _sizePreset = value; }

    /// <summary>
    /// Outer ring diameter in logical pixels. When unset, resolves from <see cref="SizePreset"/> and active density
    /// (20 / 40 / 64 px comfortable; 16 / 32 / 52 px compact).
    /// </summary>
    public float Size
    {
        get => _explicitSize ?? ProgressRingMath.ResolveMetrics(_sizePreset, ArcThemeManager.Peek().Density, null, null).Diameter;
        set => _explicitSize = value;
    }

    /// <summary>
    /// Stroke thickness of the ring track and indicator arc in logical pixels.
    /// When unset, resolves from <see cref="SizePreset"/> and active density (2 / 3 / 4 px comfortable).
    /// </summary>
    public float StrokeWidth
    {
        get => _explicitStrokeWidth ?? ProgressRingMath.ResolveMetrics(_sizePreset, ArcThemeManager.Peek().Density, _explicitSize, null).StrokeWidth;
        set => _explicitStrokeWidth = value;
    }

    /// <summary>Alias for <see cref="StrokeWidth"/> matching official Arc's <c>Thickness</c> property.</summary>
    public double Thickness
    {
        get => StrokeWidth;
        set => _explicitStrokeWidth = (float)value;
    }

    /// <summary>Semantic accent tone of the progress arc (default <see cref="ProgressRingTone.Accent"/>).</summary>
    public ProgressRingTone Tone { get; set; } = ProgressRingTone.Accent;

    /// <summary>
    /// Displays the counted percentage (and completion check at 100%) centered inside the ring in determinate mode.
    /// Defaults to true when the resolved diameter is at least 40 px and not indeterminate.
    /// </summary>
    public bool? ShowValue { get => _showValue; set => _showValue = value; }

    /// <summary>Alias for <see cref="ShowValue"/> matching official Arc's <c>IsValueVisible</c> property.</summary>
    public bool IsValueVisible
    {
        get => _showValue ?? false;
        set => _showValue = value;
    }

    /// <summary>
    /// Controls whether reaching 100% crossfades the ring to <c>Success</c> and reveals the completion checkmark.
    /// Defaults to true when <see cref="ValueFormatter"/> is null and <see cref="Tone"/> is Accent, Success, or Neutral.
    /// </summary>
    public bool? ShowCompleteCheck { get; set; }

    /// <summary>Optional visible label shown below the ring; also serves as the accessible name.</summary>
    public string? Label { get; set; }

    /// <summary>Optional custom formatter for the center readout text.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Optional custom node rendered centered inside the ring; takes precedence over the built-in readout.</summary>
    public Node? CenterContent { get => _centerContent; set => _centerContent = value; }

    /// <summary>Alias for <see cref="CenterContent"/> matching official Arc's <c>Content</c> property.</summary>
    public Node? Content { get => _centerContent; set => _centerContent = value; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Whole percentage of the range clamped to 0–100.</summary>
    public int Percentage => _percentage;

    /// <summary>True when determinate <see cref="Percentage"/> reaches 100.</summary>
    public bool IsComplete => _isComplete;

    /// <summary>Computes the whole percentage (0–100) for a value in [<paramref name="minimum"/>, <paramref name="maximum"/>].</summary>
    public static int ComputePercentage(double value, double minimum, double maximum)
        => ProgressRingMath.ComputePercentage(value, minimum, maximum);

    // Internal inspection hooks for 1:1 fidelity tests
    internal double ShownPercentage => _shownPercent.Value;
    internal double Doneness => _doneness.Value;
    internal double CheckOpacity => _checkFade.Value;
    internal double CheckScale => _checkScaleUsesSpring ? _checkScaleSpring.Value : _checkScaleTween.Value;
    internal double IndeterminateAngle => ProgressRingMath.EvaluateIndeterminateAngle(_indeterminatePhase);
    internal double IndeterminateSweep => ProgressRingMath.EvaluateIndeterminateSweep(_indeterminatePhase, IsSpinning);
    internal double PulseOpacity => IsPulsing ? ProgressRingMath.EvaluatePulseOpacity(_pulsePhase) : 1.0;
    internal bool IsSpinning => _indeterminate && _motionLevel == ArcMotionLevel.Full && (_loopTimer is not null || _coalescedLoop is not null || IsMounted);
    internal bool IsPulsing => _indeterminate && _motionLevel == ArcMotionLevel.Reduced && (_loopTimer is not null || _coalescedLoop is not null || IsMounted);
    internal bool IsAnimationLoopRunning => _loopTimer is not null || _coalescedLoop is not null;
    internal int BuildCount => _buildCount;

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        var motionLevel = ArcThemeManager.MotionLevel;
        _motionLevel = motionLevel;

        var metrics = ProgressRingMath.ResolveMetrics(_sizePreset, tokens.Density, _explicitSize, _explicitStrokeWidth);
        _metrics = metrics;

        double min = double.IsNaN(_min) ? 0.0 : _min;
        double max = double.IsNaN(_max) || _max <= min ? min + 100.0 : _max;
        double clamped = Math.Clamp(double.IsNaN(Value) ? min : Value, min, max);
        _clampedValue = clamped;

        int percentage = ProgressRingMath.ComputePercentage(clamped, min, max);
        double exactPercent = ProgressRingMath.ComputeExactPercentage(clamped, min, max);
        bool indeterminate = _indeterminate;
        bool isComplete = !indeterminate && percentage >= 100;
        bool enableCompleteVisual = ShowCompleteCheck
            ?? (ValueFormatter is null && Tone is ProgressRingTone.Accent or ProgressRingTone.Success or ProgressRingTone.Neutral);
        bool effectiveComplete = isComplete && enableCompleteVisual;

        bool hasCustomContent = _centerContent is not null;
        bool showValue = _showValue ?? (metrics.Diameter >= 40f && !indeterminate);
        bool showsReadout = !indeterminate && showValue && !hasCustomContent;
        _showsReadout = showsReadout;

        string? customReadout = showsReadout && ValueFormatter is not null
            ? ValueFormatter(clamped)
            : null;

        bool animateTransitions = _initialized && IsMounted;
        SyncAnimationState(
            percentage,
            exactPercent,
            indeterminate,
            isComplete,
            effectiveComplete,
            motionLevel,
            animateTransitions);

        UseEffect(() =>
        {
            if (NeedsTick())
            {
                EnsureLoop();
            }
            else
            {
                StopLoop();
            }
            return null;
        }, indeterminate, motionLevel, percentage, effectiveComplete);

        // Bump PaintVersion only when tokens or static visual props changed in Build()
        if (!ReferenceEquals(_lastTokens, tokens)
            || _lastTone != Tone
            || !_lastDiameter.Equals(metrics.Diameter)
            || !_lastStroke.Equals(metrics.StrokeWidth)
            || _lastIndeterminate != indeterminate
            || _lastShowsReadout != showsReadout
            || !string.Equals(_lastCustomReadout, customReadout, StringComparison.Ordinal))
        {
            _lastTokens = tokens;
            _lastTone = Tone;
            _lastDiameter = metrics.Diameter;
            _lastStroke = metrics.StrokeWidth;
            _lastIndeterminate = indeterminate;
            _lastShowsReadout = showsReadout;
            _lastCustomReadout = customReadout;
            _paintVersion++;
        }

        _drawDelegate ??= PaintSurface;
        string boxStyle = string.Format(
            CultureInfo.InvariantCulture,
            "width: {0:0.##}px; height: {0:0.##}px;",
            metrics.Diameter);

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Width = metrics.Diameter,
            Height = metrics.Diameter,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Style = boxStyle,
            Class = "block select-none pointer-events-none",
        };
        surface.Attributes["data-slot"] = "arc-progress-ring-surface";

        var ringChildren = new NodeList(2) { surface };
        if (hasCustomContent && _centerContent is not null)
        {
            var customHost = new Div
            {
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center",
                Children = [_centerContent],
            };
            customHost.Attributes["data-slot"] = "arc-progress-ring-content";
            ringChildren.Add(customHost);
        }

        var ringBox = new Div
        {
            Class = "relative inline-flex shrink-0 items-center justify-center",
            Style = boxStyle,
            Children = ringChildren,
        };
        ringBox.Attributes["data-slot"] = "arc-progress-ring-host";

        var containerChildren = new NodeList(2) { ringBox };
        if (!string.IsNullOrEmpty(Label))
        {
            string labelStyle = string.Format(
                CultureInfo.InvariantCulture,
                "margin-top: {0:0.##}px; font-size: {1:0.##}px; line-height: {2:0.##}px;",
                metrics.LabelMarginTop,
                metrics.LabelFontSize,
                metrics.LabelLineHeight);
            var labelNode = new UIText(Label)
            {
                Class = "text-center font-normal text-secondary",
                Style = labelStyle,
            };
            labelNode.Attributes["data-slot"] = "arc-progress-ring-label";
            containerChildren.Add(labelNode);
        }

        string accessibleName = string.IsNullOrEmpty(Label)
            ? (indeterminate ? "Loading" : "Progress")
            : Label;

        var root = new Div
        {
            Role = Role.ProgressBar,
            AriaLabel = accessibleName,
            Children = containerChildren,
        };
        if (!indeterminate)
        {
            root.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
            root.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
            root.Attributes["aria-valuenow"] = clamped.ToString("R", CultureInfo.InvariantCulture);
        }
        root.Attributes["aria-valuetext"] = indeterminate
            ? "Loading"
            : string.Create(CultureInfo.InvariantCulture, $"{percentage}%");
        root.Attributes["data-indeterminate"] = indeterminate ? "true" : "false";
        root.Attributes["data-complete"] = isComplete ? "true" : "false";
        root.Attributes["data-size"] = ResolveSizeTokenName(metrics.Diameter);
        root.Attributes["data-tone"] = Tone.ToString().ToLowerInvariant();

        return ArcParts.Style(
            root,
            "arc-progress-ring",
            "inline-flex flex-col items-center",
            Class,
            Rest);
    }

    private void SyncAnimationState(
        int percentage,
        double exactPercent,
        bool indeterminate,
        bool isComplete,
        bool effectiveComplete,
        ArcMotionLevel motionLevel,
        bool animate)
    {
        if (!_initialized)
        {
            _initialized = true;
            _percentage = percentage;
            _isComplete = isComplete;
            _effectiveComplete = effectiveComplete;

            _shownPercent.Jump(exactPercent);
            _doneness.Jump(effectiveComplete ? 1.0 : 0.0);
            _checkScaleUsesSpring = false;
            _checkScaleSpring.Jump(1.0);
            _checkScaleTween.Jump(1.0);
            _checkFade.Jump(effectiveComplete ? 1.0 : 0.0);
            _checkBlurEnabled = motionLevel == ArcMotionLevel.Full;
            return;
        }

        bool modeChanged = _lastIndeterminate != indeterminate;
        bool percentChanged = _percentage != percentage || Math.Abs(_shownPercent.Target - exactPercent) > 1e-4;
        bool completeChanged = _effectiveComplete != effectiveComplete;

        _percentage = percentage;
        _isComplete = isComplete;
        _effectiveComplete = effectiveComplete;

        if (indeterminate)
        {
            _shownPercent.Jump(exactPercent);
            _doneness.Jump(0.0);
            _checkScaleUsesSpring = false;
            _checkScaleTween.Jump(1.0);
            _checkFade.Jump(0.0);
        }
        else
        {
            if (percentChanged || modeChanged)
            {
                if (animate && !modeChanged && motionLevel == ArcMotionLevel.Full)
                {
                    _shownPercent.AnimateTo(exactPercent, ArcMotionPresets.Smooth, delaySeconds: 0.0, restDelta: 0.02, restSpeed: 0.08);
                }
                else
                {
                    _shownPercent.Jump(exactPercent);
                }
            }

            if (completeChanged || modeChanged)
            {
                double target = effectiveComplete ? 1.0 : 0.0;
                if (!animate || motionLevel == ArcMotionLevel.Off)
                {
                    _doneness.Jump(target);
                    _checkScaleUsesSpring = false;
                    _checkScaleTween.Jump(1.0);
                    _checkFade.Jump(target);
                    _checkBlurEnabled = false;
                }
                else if (motionLevel == ArcMotionLevel.Reduced)
                {
                    _doneness.Jump(target);
                    _checkScaleUsesSpring = false;
                    _checkScaleTween.Jump(1.0);
                    _checkFade.AnimateTo(target, ProgressRingMath.InstantDurationSeconds, ProgressRingMath.EasingKind.Linear);
                    _checkBlurEnabled = false;
                }
                else if (effectiveComplete)
                {
                    _checkBlurEnabled = true;
                    _doneness.AnimateTo(
                        1.0,
                        ProgressRingMath.StandardDurationSeconds,
                        ProgressRingMath.EasingKind.Standard,
                        ProgressRingMath.CompleteDelaySeconds);
                    _checkScaleUsesSpring = true;
                    _checkScaleSpring.Jump(0.6);
                    _checkScaleSpring.AnimateTo(
                        1.0,
                        ArcMotionPresets.Snappy,
                        ProgressRingMath.CompleteDelaySeconds,
                        restDelta: 0.002,
                        restSpeed: 0.005);
                    _checkFade.AnimateTo(
                        1.0,
                        ProgressRingMath.StandardDurationSeconds,
                        ProgressRingMath.EasingKind.Enter,
                        ProgressRingMath.CompleteDelaySeconds);
                }
                else
                {
                    _checkBlurEnabled = true;
                    _doneness.AnimateTo(
                        0.0,
                        ProgressRingMath.StandardDurationSeconds,
                        ProgressRingMath.EasingKind.Standard);
                    double currentScale = CheckScale;
                    _checkScaleUsesSpring = false;
                    _checkScaleTween.Jump(currentScale);
                    _checkScaleTween.AnimateTo(
                        0.6,
                        ProgressRingMath.FastDurationSeconds,
                        ProgressRingMath.EasingKind.Standard);
                    _checkFade.AnimateTo(
                        0.0,
                        ProgressRingMath.FastDurationSeconds,
                        ProgressRingMath.EasingKind.Standard);
                }
            }
        }

        if (NeedsTick())
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
            InvalidateSurfacePaint();
        }
    }

    private bool NeedsTick()
    {
        if (_indeterminate)
        {
            return _motionLevel != ArcMotionLevel.Off;
        }
        return _shownPercent.IsRunning
            || _doneness.IsRunning
            || (_checkScaleUsesSpring ? _checkScaleSpring.IsRunning : _checkScaleTween.IsRunning)
            || _checkFade.IsRunning;
    }

    private void EnsureLoop()
    {
        if (Root is not { Clock: { } clock } root)
        {
            return;
        }

        if (_indeterminate)
        {
            // Indeterminate spinners share one synchronized coalesced ticker per UIRoot (30/25/20 Hz)
            // instead of N staggered 16 ms timers that force 60 fps full-window repaints.
            _loopTimer?.Dispose();
            _loopTimer = null;
            if (_coalescedLoop is not null)
            {
                return;
            }
            _lastTickTime = clock.Now;
            _hasLastTickTime = true;
            _tickDelegate ??= OnMotionTick;
            _coalescedLoop = ArcCoalescedClock.Subscribe(root, _tickDelegate);
            return;
        }

        _coalescedLoop?.Dispose();
        _coalescedLoop = null;
        if (_loopTimer is not null)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _tickDelegate ??= OnMotionTick;
        _loopTimer = clock.ScheduleFrame(_tickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _coalescedLoop?.Dispose();
        _coalescedLoop = null;
        _hasLastTickTime = false;
    }

    private void OnMotionTick()
    {
        bool fromCoalesced = _coalescedLoop is not null;
        if (!fromCoalesced)
        {
            _loopTimer = null;
        }
        if (!IsMounted)
        {
            StopLoop();
            return;
        }

        if (DemoViewport.Enabled && _coalescedLoop is not null &&
            (_viewport ??= new(_surfaceRef, EnsureLoop)).WaitIfHidden(Root))
        {
            _coalescedLoop.Dispose();
            _coalescedLoop = null;
            _hasLastTickTime = false;
            return;
        }

        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 1e-6)
                {
                    dt = elapsed;
                }
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        double clampedDt = Math.Clamp(dt, 0.0, ProgressRingMath.MaxFrameDt);
        bool stillRunning = false;

        if (_indeterminate)
        {
            if (_motionLevel == ArcMotionLevel.Full)
            {
                _indeterminatePhase += clampedDt;
                stillRunning = true;
            }
            else if (_motionLevel == ArcMotionLevel.Reduced)
            {
                _pulsePhase = ProgressRingMath.AdvancePulse(_pulsePhase, clampedDt);
                stillRunning = true;
            }
        }
        else
        {
            if (_shownPercent.Step(clampedDt)) stillRunning = true;
            if (_doneness.Step(clampedDt)) stillRunning = true;
            if (_checkScaleUsesSpring)
            {
                if (_checkScaleSpring.Step(clampedDt)) stillRunning = true;
            }
            else
            {
                if (_checkScaleTween.Step(clampedDt)) stillRunning = true;
            }
            if (_checkFade.Step(clampedDt)) stillRunning = true;
        }

        InvalidateSurfacePaint();

        if (!stillRunning)
        {
            StopLoop();
            return;
        }

        if (!fromCoalesced && Root?.Clock is { } nextClock)
        {
            _tickDelegate ??= OnMotionTick;
            _loopTimer = nextClock.ScheduleFrame(_tickDelegate);
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        Color indicatorColor = ResolveToneColor(tokens, Tone);
        bool enableCompleteVisual = ShowCompleteCheck
            ?? (ValueFormatter is null && Tone is ProgressRingTone.Accent or ProgressRingTone.Success or ProgressRingTone.Neutral);
        Color completeColor = enableCompleteVisual ? tokens.Success : indicatorColor;

        bool spinning = _indeterminate && _motionLevel == ArcMotionLevel.Full;
        bool pulsing = _indeterminate && _motionLevel == ArcMotionLevel.Reduced;

        string? customText = _showsReadout && ValueFormatter is not null
            ? ValueFormatter(_clampedValue)
            : null;

        var paintState = new ProgressRingRenderer.PaintState
        {
            StrokeWidth = _metrics.StrokeWidth,
            ValueFontSize = _metrics.ValueFontSize,
            CheckSize = _metrics.CheckSize,
            TrackColor = tokens.ControlTrack,
            IndicatorColor = indicatorColor,
            CompleteColor = completeColor,
            ForegroundColor = tokens.Foreground,
            IsIndeterminate = _indeterminate,
            ShownPercent = _shownPercent.Value,
            Doneness = _doneness.Value,
            IndeterminateAngleDeg = ProgressRingMath.EvaluateIndeterminateAngle(_indeterminatePhase),
            IndeterminateSweep = ProgressRingMath.EvaluateIndeterminateSweep(_indeterminatePhase, spinning),
            PulseOpacity = pulsing ? ProgressRingMath.EvaluatePulseOpacity(_pulsePhase) : 1.0,
            ShowsReadout = _showsReadout,
            CustomReadoutText = customText,
            CheckOpacity = _checkFade.Value,
            CheckScale = CheckScale,
            CheckBlurEnabled = _checkBlurEnabled,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in paintState);
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static Color ResolveToneColor(ArcDesignTokens t, ProgressRingTone tone) => tone switch
    {
        ProgressRingTone.Success => t.Success,
        ProgressRingTone.Warning => t.Warning,
        ProgressRingTone.Danger => t.Danger,
        ProgressRingTone.Neutral => t.Foreground,
        _ => t.Accent,
    };

    private string ResolveSizeTokenName(float diameter)
    {
        if (!_explicitSize.HasValue)
        {
            return _sizePreset switch
            {
                ControlSize.Small => "small",
                ControlSize.Large => "large",
                _ => "medium",
            };
        }
        return diameter <= 26f ? "small" : diameter >= 56f ? "large" : "medium";
    }
}
