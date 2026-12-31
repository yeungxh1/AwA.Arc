using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// P21 calm angled light band sweeping continuously across a short status line, ported 1:1 from official
/// <c>TKCode.Arc/TextEffects/TextShimmer</c>.
/// <para>
/// A 7-stop bell-shaped linear-gradient highlight band (<see cref="BandSpreadEm"/> = 2.2em,
/// <see cref="BandAngleDeg"/> = 15°) glides across an OKLab-mixed muted base (<see cref="BaseMix"/> = 12%),
/// pauses briefly between passes (32% of sweep duration), glides off smoothly when <see cref="IsActive"/> turns
/// false, pauses/resumes in place via <see cref="IsPaused"/> / <see cref="Pause"/> / <see cref="Play"/>, and
/// transitions text updates with a blur-rise swap and <see cref="Motion.ArcSpring.Morph"/> width spring.
/// </para>
/// <para>
/// Rendered on a retained <see cref="DrawingSurface"/> with cached <see cref="AwAUI.Text.TextLayout"/>s so
/// animation frames trigger <b>zero</b> DOM rebuilds (<see cref="BuildCount"/> strictly constant across frames)
/// and stop the <see cref="UIClock"/> immediately when paused, settled, under Reduced/Off motion, or unmounted.
/// The endless sweep ticks on the shared <see cref="Motion.ArcCoalescedClock"/> together with spinners and streamed text, so a
/// status line does not hold the window at the display's refresh rate; swaps, glide-off and settle run on every frame. A shimmer
/// hidden under <c>display:none</c> (a kept-alive tab) does not tick at all and resumes when it is painted again.
/// </para>
/// </summary>
public sealed partial class TextShimmer : Component
{
    private TextShimmerEngine _engine => field ??= new();
    private TextShimmerRenderer _renderer => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _srSpanRef => field ??= new();
    private Ref<Element> _surfaceRef => field ??= new();

    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private bool _loopOnSharedClock;
    private bool _suspendedWhileHidden;
    private Action? _frameTick;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Func<Size, float>? _baselineDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    private int _paintVersion;
    private int _layoutVersion;
    private int _lastSrSampleRgb = -1;
    private bool _hasImperativePauseOverride;
    private bool _imperativePaused;
    private bool _hasImperativeActiveOverride;
    private bool _imperativeActive;
    private bool _hasImperativeTextOverride;
    private string? _imperativeText;

    // Plain snapshot fields (never State<T> writes during Build!)
    private bool _initialized;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private string? _lastPropText;
    private bool _lastPropIsActive = true;
    private bool _lastPropIsPaused;
    private int _lastPropSweepDurationMs = 1800;
    private TimeSpan? _lastPropSweepDuration;
    private Color? _lastPropBaseColor;
    private Color? _lastPropHighlightColor;
    private double _lastPropBaseMix = TextShimmerEngine.DefaultBaseMix;
    private double _lastPropBandSpreadEm = TextShimmerEngine.DefaultBandEm;
    private double _lastPropBandAngleDeg = 15.0;
    private double _lastPropHighlightIntensity = 1.0;

    // ---- Public API (100% backward compatible + full 1:1 TKCode.Arc surface) ------------------

    /// <summary>Half-width of the highlight band in em (1:1 TKCode.Arc <c>BandEm = 2.2</c>).</summary>
    public const double BandEm = TextShimmerEngine.DefaultBandEm;

    /// <summary>Status text to display; changing while mounted plays a blur-rise swap with Morph width spring.</summary>
    public string Text { get; set; } = "";

    /// <summary>Whether the sweeping highlight band animation is active (default true).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Duration of one left-to-right highlight sweep in milliseconds (default 1800ms = 1.8s).</summary>
    public int SweepDurationMs { get; set; } = 1800;

    /// <summary>Optional <see cref="TimeSpan"/> sweep duration (1:1 TKCode.Arc); overrides <see cref="SweepDurationMs"/> when set.</summary>
    public TimeSpan? SweepDuration { get; set; }

    /// <summary>When true, pauses the sweep in place without resetting <see cref="Sweep"/> and stops the clock.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional resting base color; when unset, derived as <see cref="BaseMix"/> of highlight mixed into <c>TextMuted</c> in OKLab.</summary>
    public Color? BaseColor { get; set; }

    /// <summary>Optional peak highlight color; when unset, inherits computed foreground color.</summary>
    public Color? HighlightColor { get; set; }

    /// <summary>How much of highlight color is mixed into muted text for the resting base (1:1 TKCode.Arc: 0.12).</summary>
    public double BaseMix { get; set; } = TextShimmerEngine.DefaultBaseMix;

    /// <summary>Half-width of the bell light band in em (default 2.2em, matching TKCode.Arc).</summary>
    public double BandSpreadEm { get; set; } = TextShimmerEngine.DefaultBandEm;

    /// <summary>Angle of the linear-gradient light band in degrees (default 15°; 0° is strictly vertical).</summary>
    public double BandAngleDeg { get; set; } = 15.0;

    /// <summary>Peak highlight intensity multiplier in [0, 1] (default 1.0).</summary>
    public double HighlightIntensity { get; set; } = 1.0;

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostics & Programmatic Inspection Surface ----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays strictly constant across animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> measured its intrinsic size.</summary>
    public int MeasureCount { get; private set; }

    /// <summary>Current normalized sweep position: 0 left of the text, 1 right of it.</summary>
    public double Sweep => _engine.Sweep;

    /// <summary>Current settle factor: 0 = shimmering base, 1 = solid foreground text.</summary>
    public double Settle => _engine.Settle;

    /// <summary>True when the continuous highlight sweep is actively running.</summary>
    public bool IsSweeping => _engine.IsSweeping && _loopTimer is not null;

    /// <summary>True while the <see cref="UIClock"/> loop is scheduled for any shimmer, glide, settle, or swap motion.</summary>
    public bool IsAnimating => _loopTimer is not null;

    /// <summary>Effective sweep duration in seconds.</summary>
    public double EffectiveSweepDurationSeconds =>
        Math.Max(0.05, SweepDuration?.TotalSeconds ?? Math.Max(50, SweepDurationMs) / 1000.0);

    /// <summary>Computes band center for sweep <paramref name="t"/> over a text <paramref name="width"/> wide (1:1 TKCode.Arc).</summary>
    public static double BandCenter(double t, double width, double em, double bandEm = BandEm)
        => TextShimmerEngine.BandCenter(t, width, em, bandEm);

    /// <summary>Evaluates the 7-stop TKCode.Arc bell falloff at normalized offset <paramref name="normalizedOffset"/> ∈ [-1, 1].</summary>
    public static double BellStrength(double normalizedOffset)
        => TextShimmerEngine.BellStrength(normalizedOffset);

    // ---- Imperative Zero-Rebuild Control API --------------------------------------------------

    /// <summary>Pauses the sweep in place and stops the <see cref="UIClock"/> immediately with zero DOM rebuilds.</summary>
    public void Pause()
    {
        _hasImperativePauseOverride = true;
        _imperativePaused = true;
        ApplyImperativeState();
    }

    /// <summary>Resumes the sweep from its frozen position with zero DOM rebuilds.</summary>
    public void Play()
    {
        _hasImperativePauseOverride = true;
        _imperativePaused = false;
        ApplyImperativeState();
    }

    /// <summary>Updates <see cref="IsActive"/> smoothly (glide-off + settle) with zero DOM rebuilds.</summary>
    public void SetActive(bool active)
    {
        _hasImperativeActiveOverride = true;
        _imperativeActive = active;
        ApplyImperativeState();
    }

    /// <summary>Swaps the displayed label with blur-rise + Morph width spring with zero DOM rebuilds.</summary>
    public void SetText(string text)
    {
        _hasImperativeTextOverride = true;
        _imperativeText = text ?? string.Empty;
        ApplyImperativeState();
    }

    // ---- Lifecycle ----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        // Prop changes clear any prior imperative overrides for the corresponding property
        string propText = Text ?? string.Empty;
        if (_initialized && !string.Equals(_lastPropText, propText, StringComparison.Ordinal))
        {
            _hasImperativeTextOverride = false;
        }
        if (_initialized && _lastPropIsActive != IsActive)
        {
            _hasImperativeActiveOverride = false;
        }
        if (_initialized && _lastPropIsPaused != IsPaused)
        {
            _hasImperativePauseOverride = false;
        }

        string effectiveText = _hasImperativeTextOverride ? (_imperativeText ?? string.Empty) : propText;
        bool effectiveActive = _hasImperativeActiveOverride ? _imperativeActive : IsActive;
        bool effectivePaused = _hasImperativePauseOverride ? _imperativePaused : IsPaused;
        double durationSec = EffectiveSweepDurationSeconds;

        bool paintPropsChanged = !_initialized
            || _lastPropBaseColor != BaseColor
            || _lastPropHighlightColor != HighlightColor
            || Math.Abs(_lastPropBaseMix - BaseMix) > 1e-6
            || Math.Abs(_lastPropBandSpreadEm - BandSpreadEm) > 1e-6
            || Math.Abs(_lastPropBandAngleDeg - BandAngleDeg) > 1e-6
            || Math.Abs(_lastPropHighlightIntensity - HighlightIntensity) > 1e-6;

        bool statePropsChanged = !_initialized
            || _lastMotionLevel != motion
            || !string.Equals(_lastPropText, propText, StringComparison.Ordinal)
            || _lastPropIsActive != IsActive
            || _lastPropIsPaused != IsPaused
            || _lastPropSweepDurationMs != SweepDurationMs
            || _lastPropSweepDuration != SweepDuration;

        _lastMotionLevel = motion;
        _lastPropText = propText;
        _lastPropIsActive = IsActive;
        _lastPropIsPaused = IsPaused;
        _lastPropSweepDurationMs = SweepDurationMs;
        _lastPropSweepDuration = SweepDuration;
        _lastPropBaseColor = BaseColor;
        _lastPropHighlightColor = HighlightColor;
        _lastPropBaseMix = BaseMix;
        _lastPropBandSpreadEm = BandSpreadEm;
        _lastPropBandAngleDeg = BandAngleDeg;
        _lastPropHighlightIntensity = HighlightIntensity;

        if (statePropsChanged)
        {
            _engine.SyncState(
                effectiveText,
                effectiveActive,
                effectivePaused,
                durationSec,
                motion,
                isMounted: _initialized && IsMounted,
                currentFontSize: _renderer.FontSize,
                out bool layoutChanged,
                out bool visualChanged);

            _initialized = true;

            if (layoutChanged)
            {
                _layoutVersion++;
                _paintVersion++;
            }
            else if (visualChanged || themeChanged || paintPropsChanged)
            {
                _paintVersion++;
            }
        }
        else if (themeChanged || paintPropsChanged)
        {
            _paintVersion++;
        }

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }
        else if (!_engine.IsMoving)
        {
            StopLoop();
        }

        UseEffect(() =>
        {
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
            else
            {
                StopLoop();
            }
            SyncLeadingSampleAttribute(tokens);
            return null;
        });

        _measureDelegate ??= MeasureSurface;
        _baselineDelegate ??= ComputeBaseline;
        _paintDelegate ??= PaintSurface;

        Color initialSampleColor = _renderer.ComputeLeadingSampleColor(
            tokens, _engine, BaseColor, HighlightColor, BaseMix, BandSpreadEm, HighlightIntensity);
        _lastSrSampleRgb = TextEffectMotionMath.PackRgb24(initialSampleColor);

        // Visually hidden accessible span preserves DOM TextContent & leading shimmer color parity
        var srText = new Span(effectiveText)
        {
            Ref = _srSpanRef,
            Class = "sr-only",
            Style = "color: " + TextEffectMotionMath.FormatHex(initialSampleColor) + ";",
        };
        srText.Attributes["data-part"] = "text";

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Baseline = _baselineDelegate,
            LayoutVersion = _layoutVersion,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = "inline-block align-baseline shrink-0 select-none pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-part"] = "shimmer-surface";

        bool hasSweepClass = effectiveActive && !effectivePaused && motion == ArcMotionLevel.Full && effectiveText.Length > 0;
        var root = new Span
        {
            Ref = _rootRef,
            AriaLabel = effectiveText,
            Style = "animation: none;",
            Children = [srText, surface],
        };
        root.Attributes["data-active"] = effectiveActive ? "true" : "false";
        root.Attributes["data-paused"] = effectivePaused ? "true" : "false";
        root.Attributes["data-status"] = effectiveActive ? "busy" : string.Empty;

        string defaultClasses = hasSweepClass
            ? "relative inline-flex items-baseline font-medium text-foreground animate-arc-shimmer"
            : "relative inline-flex items-baseline font-medium text-foreground";

        return ArcParts.Style(
            root,
            "arc-text-shimmer",
            defaultClasses,
            Class,
            Rest);
    }

    // ---- Imperative Update Helper -------------------------------------------------------------

    private void ApplyImperativeState()
    {
        var motion = EffectiveMotionLevel;
        string effectiveText = _hasImperativeTextOverride ? (_imperativeText ?? string.Empty) : (Text ?? string.Empty);
        bool effectiveActive = _hasImperativeActiveOverride ? _imperativeActive : IsActive;
        bool effectivePaused = _hasImperativePauseOverride ? _imperativePaused : IsPaused;

        _engine.SyncState(
            effectiveText,
            effectiveActive,
            effectivePaused,
            EffectiveSweepDurationSeconds,
            motion,
            isMounted: IsMounted,
            currentFontSize: _renderer.FontSize,
            out bool layoutChanged,
            out bool visualChanged);

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("aria-label", effectiveText);
            rootEl.SetAttributeOverride("data-active", effectiveActive ? "true" : "false");
            rootEl.SetAttributeOverride("data-paused", effectivePaused ? "true" : "false");
            rootEl.SetAttributeOverride("data-status", effectiveActive ? "busy" : string.Empty);
        }

        if (layoutChanged)
        {
            InvalidateSurfaceLayout();
        }
        else if (visualChanged)
        {
            InvalidateSurfacePaint();
        }

        SyncLeadingSampleAttribute(ArcThemeManager.PeekTokens());

        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    // ---- Retained DrawingSurface Callbacks (ZERO DOM rebuilds!) -------------------------------

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        MeasureCount++;
        var tokens = ArcThemeManager.PeekTokens();
        return _renderer.Measure(ctx.TextEngine, ctx.Style, tokens, _engine, IsMounted, ctx.AvailableWidth);
    }

    private float ComputeBaseline(Size _) => _renderer.Baseline;

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        if (_suspendedWhileHidden && _engine.IsMoving)
        {
            EnsureLoop();
        }

        var tokens = ArcThemeManager.PeekTokens();
        _renderer.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.TextEngine,
            ctx.Style,
            tokens,
            _engine,
            BaseColor,
            HighlightColor,
            BaseMix,
            BandSpreadEm,
            BandAngleDeg,
            HighlightIntensity);
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void InvalidateSurfaceLayout()
    {
        _layoutVersion++;
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
        }
    }

    private void SyncLeadingSampleAttribute(ArcDesignTokens tokens)
    {
        if (_srSpanRef.Current is not { } srEl)
        {
            return;
        }

        Color sample = _renderer.ComputeLeadingSampleColor(
            tokens, _engine, BaseColor, HighlightColor, BaseMix, BandSpreadEm, HighlightIntensity);
        int packed = TextEffectMotionMath.PackRgb24(sample);
        if (packed == _lastSrSampleRgb)
        {
            return;
        }

        _lastSrSampleRgb = packed;
        srEl.SetAttributeOverride("style", "color: " + TextEffectMotionMath.FormatHex(sample) + ";");
    }

    // ---- UIClock Animation Loop (Stops Immediately on Pause / Settle / Off / Unmount!) --------

    private static ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private void EnsureLoop()
    {
        if (!IsMounted || Root is not { Clock: { } clock } root)
        {
            return;
        }

        _suspendedWhileHidden = false;
        if (_loopTimer is not null)
        {
            // A swap or settle that starts mid-sweep must not wait for the next shared tick.
            if (!_loopOnSharedClock || !_engine.IsTransitioning)
            {
                return;
            }
            _loopTimer.Dispose();
        }
        else
        {
            _lastTickTime = clock.Now;
            _hasLastTickTime = true;
        }
        ScheduleTick(root, clock);
    }

    private void ScheduleTick(UIRoot root, UIClock clock)
    {
        _frameTick ??= OnTick;
        _loopOnSharedClock = !_engine.IsTransitioning;
        _loopTimer = _loopOnSharedClock
            ? ArcCoalescedClock.ScheduleOnce(root, _frameTick)
            : clock.ScheduleFrame(_frameTick);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
        _suspendedWhileHidden = false;
    }

    private void OnTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root is not { Clock: { } clock } root)
        {
            return;
        }

        if (_surfaceRef.Current is { IsRendered: false })
        {
            // Nothing is on screen. Drop the recorded surface instead of scheduling another tick: showing it again then has to
            // call PaintSurface, which starts the loop where it stopped.
            _hasLastTickTime = false;
            _suspendedWhileHidden = true;
            InvalidateSurfacePaint();
            return;
        }

        var motion = EffectiveMotionLevel;
        if (motion != _lastMotionLevel)
        {
            _lastMotionLevel = motion;
            ApplyImperativeState();
            return;
        }

        if (DemoViewport.Enabled && !_engine.IsTransitioning &&
            (_viewport ??= new(_rootRef, EnsureLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > TextShimmerEngine.MaxFrameDt) dt = TextShimmerEngine.MaxFrameDt;

        bool transitioning = _engine.IsTransitioning;
        double sweep = _engine.Sweep;
        bool moving = _engine.Step(dt, out bool layoutChanged);

        if (layoutChanged)
        {
            InvalidateSurfaceLayout();
        }
        else if (transitioning || _engine.Sweep != sweep)
        {
            // Between two passes the band rests off the text and nothing changes.
            InvalidateSurfacePaint();
        }

        SyncLeadingSampleAttribute(ArcThemeManager.PeekTokens());

        if (moving)
        {
            ScheduleTick(root, clock);
        }
    }
}
