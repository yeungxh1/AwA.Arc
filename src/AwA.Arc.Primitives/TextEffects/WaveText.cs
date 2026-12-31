using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Kinetic typography whose letters ride a springy travelling wave on hover, viewport entry, or programmatic
/// playback (1:1 port of official <c>TKCode.Arc/TextEffects/WaveText</c>). Supports three physics variants:
/// <see cref="WaveTextVariant.Wave"/> (smooth travelling spring with directional tilt),
/// <see cref="WaveTextVariant.Bounce"/> (gravity hop with flight stretch and landing squash), and
/// <see cref="WaveTextVariant.Scatter"/> (deterministic upward scatter and spring return).
/// <para>
/// Rendered on a retained <see cref="DrawingSurface"/> with cached per-grapheme
/// <see cref="AwAUI.Text.TextLayout"/> instances, OKLab color lift toward <see cref="WaveColor"/> /
/// <see cref="ArcDesignTokens.Accent"/>, and zero per-frame DOM rebuilds or heap allocations.
/// Stops <see cref="UIClock"/> immediately when all springs settle or on <see cref="OnUnmount"/>.
/// </para>
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Clock handle is disposed in Component.OnUnmount.")]
public sealed partial class WaveText : Component
{
    private WaveTextEngine _engine => field ??= new();
    private WaveTextRenderer _renderer => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _surfaceRef => field ??= new();

    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private Action? _frameTick;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Func<Size, float>? _baselineDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    private int _paintVersion;
    private int _layoutVersion;

    // Plain snapshot fields (never State<T> writes during Build!)
    private bool _initialized;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private string? _lastPropText;
    private WaveTextVariant _lastPropVariant = WaveTextVariant.Wave;
    private WaveTextLevel _lastPropLevel = WaveTextLevel.H2;
    private WaveTextTrigger _lastPropTrigger = WaveTextTrigger.Both;
    private double _lastPropMaxWidthInChars;
    private double _lastPropTracking;
    private double _lastPropLeading = 1.1;
    private double _lastPropAmplitude = 0.4;
    private bool _lastPropAnimated = true;
    private bool _lastPropContinuous;
    private bool _lastPropInView = true;
    private Color? _lastPropWaveColor;
    private bool _hasSweptInView;
    private int _hovered = -1;

    private double EffectiveLeading => (Level == WaveTextLevel.Paragraph && Math.Abs(Leading - 1.1) < 1e-6) ? 1.4 : Leading;

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc API) ---------------------------

    /// <summary>The text to display and animate; words wrap as whole words and <c>\n</c> forces a line break.</summary>
    public string Text { get; set; } = "";

    /// <summary>Typography scale and accessible heading level (default <see cref="WaveTextLevel.H2"/>).</summary>
    public WaveTextLevel Level { get; set; } = WaveTextLevel.H2;

    /// <summary>Physics style of the letter wave: <see cref="WaveTextVariant.Wave"/>, <see cref="WaveTextVariant.Bounce"/>, or <see cref="WaveTextVariant.Scatter"/>.</summary>
    public WaveTextVariant Variant { get; set; } = WaveTextVariant.Wave;

    /// <summary>What starts the wave motion (default <see cref="WaveTextTrigger.Both"/>: in-view sweep plus hover ripple).</summary>
    public WaveTextTrigger Trigger { get; set; } = WaveTextTrigger.Both;

    /// <summary>
    /// Peak lift of a letter: values <c>&lt;= 2.0</c> are interpreted in <c>em</c> (1:1 TKCode.Arc default <c>0.4</c>);
    /// legacy values <c>&gt; 2.0</c> are converted from logical pixels to <c>em</c>.
    /// </summary>
    public double Amplitude { get; set; } = 0.4;

    /// <summary>Delay between neighbouring letters as the wave travels (TKCode.Arc default <c>32 ms</c>).</summary>
    public TimeSpan Stagger { get; set; } = TimeSpan.FromMilliseconds(32);

    /// <summary>Wait before the in-view entrance sweep starts (default <see cref="TimeSpan.Zero"/>).</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.Zero;

    /// <summary>Line length limit in <c>"0"</c> glyph widths; <c>0</c> disables the limit.</summary>
    public double MaxWidthInChars { get; set; }

    /// <summary>Letter spacing in <c>em</c> (0 uses computed CSS tracking).</summary>
    public double Tracking { get; set; }

    /// <summary>Line height as a multiple of font size (default <c>1.1</c> for headings, <c>1.4</c> for <see cref="WaveTextLevel.Paragraph"/>).</summary>
    public double Leading { get; set; } = 1.1;

    /// <summary>
    /// Optional color a letter tints toward in OKLab at the peak of its travel, fading back to foreground as it settles.
    /// Null defaults to <see cref="ArcDesignTokens.Accent"/> (1:1 with TKCode.Arc <c>WaveForeground</c>).
    /// </summary>
    public Color? WaveColor { get; set; }

    /// <summary>Whether the headline is currently in the viewport for <see cref="WaveTextTrigger.InView"/> / <see cref="WaveTextTrigger.Both"/> sweeps (default <c>true</c>).</summary>
    public bool InView { get; set; } = true;

    /// <summary>Phase step per character in radians when <see cref="Continuous"/> ambient wave is enabled (default <c>0.55</c>).</summary>
    public double Frequency { get; set; } = 0.55;

    /// <summary>Enables entrance/wave animation when true (default <c>true</c>). Set false to keep text calm until hovered.</summary>
    public bool Animated { get; set; } = true;

    /// <summary>Enables pointer hover ripple and localized pointer-following swell when true (default <c>true</c>).</summary>
    public bool Interactive { get; set; } = true;

    /// <summary>When true (with <see cref="Animated"/> and Full motion), layers a continuous ambient sine wave alongside interactive ripples.</summary>
    public bool Continuous { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Programmatic Inspection Surface -----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays constant across all animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> measured its intrinsic size.</summary>
    public int MeasureCount { get; private set; }

    /// <summary>True while any letter is in motion, waiting on a scheduled wave kick, or running continuous ambient motion.</summary>
    public bool IsPlaying => _loopTimer is not null || _engine.IsPhysicsBusy;

    /// <summary>Number of animated grapheme letters currently in the text.</summary>
    public int LetterCount => _renderer.LetterCount;

    /// <summary>Number of wrapped lines measured in the latest layout pass.</summary>
    public int LineCount => _renderer.LineCount;

    /// <summary>Current letter index under the pointer, or <c>-1</c> when none.</summary>
    public int HoveredLetterIndex => _hovered;

    /// <summary>Accessible name announced for screen readers (line breaks normalized to spaces).</summary>
    public string AccessibleName => FormatAccessibleName(Text);

    /// <summary>Snapshot of a letter's live physics state.</summary>
    public WaveLetterBody LetterState(int index) => _engine.LetterState(index);

    /// <summary>Resting hit rectangle of a laid-out letter in surface-local coordinates.</summary>
    public Rect LetterBounds(int index) => _renderer.LetterBounds(index);

    /// <summary>Grapheme text of a laid-out letter.</summary>
    public string LetterText(int index) => _renderer.LetterText(index);

    /// <summary>Splits <paramref name="text"/> into Unicode grapheme clusters (combining marks and emoji stay intact).</summary>
    internal static List<string> SegmentGraphemes(string text) => WaveTextRenderer.SegmentGraphemes(text);

    /// <summary>Deterministic per-letter pseudo-random hash in [0, 1) matching Arc WaveText's scatter impulse.</summary>
    internal static double Hash(double n) => WaveTextEngine.Hash(n);

    /// <summary>OKLab color-lift factor in [0, 1] based on displacement from home (in em).</summary>
    internal static double ComputeLift(double xEm, double yEm, double amplitudeEm)
        => WaveTextEngine.ComputeLift(xEm, yEm, amplitudeEm);

    /// <summary>Flight stretch and landing squash scale for <see cref="WaveTextVariant.Bounce"/>.</summary>
    internal static (double ScaleX, double ScaleY) ComputeBounceScale(double vy, double squash)
        => WaveTextEngine.ComputeBounceScale(vy, squash);

    /// <summary>Sends a travelling wave through the text starting from the first letter (zero DOM rebuilds).</summary>
    public void Play() => Play(0);

    /// <summary>
    /// Sends a travelling wave outward through the text starting at letter index <paramref name="from"/>.
    /// Does nothing when motion is reduced or off, when unmounted, or when the text has no letters.
    /// </summary>
    public void Play(int from)
    {
        if (!IsMounted || _engine.LetterCount == 0 || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }

        int origin = Math.Clamp(from, 0, _engine.LetterCount - 1);
        double staggerSeconds = Stagger > TimeSpan.Zero ? Stagger.TotalSeconds : 0.0;
        if (_engine.Ripple(origin, int.MaxValue, falloff: 0.0, initialDelaySeconds: 0.0, staggerSeconds))
        {
            SyncRuntimeAttributes();
            InvalidateSurfacePaint();
            EnsureLoop();
        }
    }

    // ---- Lifecycle ----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
        _hasSweptInView = false;
        _hovered = -1;
        _engine.ResetMotion();
    }

    protected override Node Build()
    {
        BuildCount++;

        string text = Text ?? string.Empty;
        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;
        bool motionChanged = _initialized && motion != _lastMotionLevel;
        _lastMotionLevel = motion;

        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        double effectiveLeading = EffectiveLeading;

        bool textChanged = !_initialized || !string.Equals(_lastPropText, text, StringComparison.Ordinal);
        bool variantChanged = _initialized && _lastPropVariant != Variant;
        bool levelChanged = _initialized && _lastPropLevel != Level;
        bool triggerChanged = _initialized && _lastPropTrigger != Trigger;
        bool layoutPropChanged = !_initialized
            || textChanged
            || levelChanged
            || Math.Abs(_lastPropMaxWidthInChars - MaxWidthInChars) > 1e-6
            || Math.Abs(_lastPropTracking - Tracking) > 1e-6
            || Math.Abs(_lastPropLeading - effectiveLeading) > 1e-6;

        bool paintPropChanged = !_initialized
            || themeChanged
            || variantChanged
            || Math.Abs(_lastPropAmplitude - Amplitude) > 1e-6
            || _lastPropWaveColor != WaveColor
            || _lastPropAnimated != Animated
            || _lastPropContinuous != Continuous;

        bool inViewBecameTrue = InView && (!_initialized || !_lastPropInView || triggerChanged || textChanged);

        _lastPropText = text;
        _lastPropVariant = Variant;
        _lastPropLevel = Level;
        _lastPropTrigger = Trigger;
        _lastPropMaxWidthInChars = MaxWidthInChars;
        _lastPropTracking = Tracking;
        _lastPropLeading = effectiveLeading;
        _lastPropAmplitude = Amplitude;
        _lastPropAnimated = Animated;
        _lastPropContinuous = Continuous;
        _lastPropInView = InView;
        _lastPropWaveColor = WaveColor;

        if (textChanged)
        {
            int count = _renderer.SyncParsedText(text);
            _engine.ResizeAndReset(count);
            _hovered = -1;
            _hasSweptInView = false;
            StopLoop();
        }
        else if (variantChanged)
        {
            _engine.ResetMotion();
            StopLoop();
        }

        if (!IsHoverEnabled)
        {
            _hovered = -1;
        }

        if (motionChanged && motion != ArcMotionLevel.Full)
        {
            _engine.ResetMotion();
            StopLoop();
            _paintVersion++;
        }

        _initialized = true;

        if (layoutPropChanged)
        {
            _renderer.InvalidateLayoutCache();
            _layoutVersion++;
            _paintVersion++;
        }
        else if (paintPropChanged)
        {
            _paintVersion++;
        }

        // Trigger initial InView sweep once when eligible under Full motion
        if (motion == ArcMotionLevel.Full && IsInViewEnabled && InView && !_hasSweptInView && _engine.LetterCount > 0 && inViewBecameTrue)
        {
            _hasSweptInView = true;
            double delaySec = Delay > TimeSpan.Zero ? Delay.TotalSeconds : 0.0;
            double staggerSec = Stagger > TimeSpan.Zero ? Stagger.TotalSeconds : 0.0;
            _engine.Ripple(0, int.MaxValue, falloff: 0.0, initialDelaySeconds: delaySec, staggerSec);
            _paintVersion++;
        }

        bool shouldRun = motion == ArcMotionLevel.Full && (_engine.IsPhysicsBusy || IsAmbientRunning(motion));
        if (IsMounted && shouldRun)
        {
            EnsureLoop();
        }
        else if (!shouldRun)
        {
            StopLoop();
        }

        SyncRuntimeAttributes();

        UseEffect(() =>
        {
            var m = EffectiveMotionLevel;
            if (m == ArcMotionLevel.Full && (_engine.IsPhysicsBusy || IsAmbientRunning(m)))
            {
                EnsureLoop();
            }
            return null;
        });

        _measureDelegate ??= MeasureSurface;
        _baselineDelegate ??= ComputeBaseline;
        _paintDelegate ??= PaintSurface;

        bool runAnimAttr = Animated && motion == ArcMotionLevel.Full;
        string accessible = FormatAccessibleName(text);

        var srText = new UIText(text)
        {
            Class = "sr-only",
        };
        srText.Attributes["data-part"] = "value";

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Baseline = _baselineDelegate,
            LayoutVersion = _layoutVersion,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = "inline-block align-baseline select-none",
            OnPointerEnter = OnSurfacePointerMove,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerLeave = OnSurfacePointerLeave,
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-part"] = "wave-canvas";

        var root = new Div
        {
            Ref = _rootRef,
            AriaLabel = accessible,
            Role = Level == WaveTextLevel.Paragraph ? Role.None : Role.Heading,
            Children = [srText, surface],
        };
        if (Level != WaveTextLevel.Paragraph)
        {
            int headingLevel = Level switch
            {
                WaveTextLevel.H1 => 1,
                WaveTextLevel.H3 => 3,
                _ => 2,
            };
            root.Attributes["aria-level"] = headingLevel.ToString(CultureInfo.InvariantCulture);
        }
        root.Attributes["data-animated"] = runAnimAttr ? "true" : "false";
        root.Attributes["data-hovered-index"] = _hovered.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-variant"] = Variant switch
        {
            WaveTextVariant.Bounce => "bounce",
            WaveTextVariant.Scatter => "scatter",
            _ => "wave",
        };
        root.Attributes["data-playing"] = IsPlaying ? "true" : "false";

        string levelClass = Level switch
        {
            WaveTextLevel.H1 => "text-4xl font-medium tracking-tight",
            WaveTextLevel.H3 => "text-2xl font-medium tracking-tight",
            WaveTextLevel.Paragraph => "text-lg font-normal tracking-normal",
            _ => "text-3xl font-medium tracking-tight",
        };

        return ArcParts.Style(
            root,
            "arc-wave-text",
            ArcParts.Cn("relative inline-flex items-baseline py-2 text-foreground select-none", levelClass),
            Class,
            Rest);
    }

    private bool IsHoverEnabled => Interactive && Trigger is WaveTextTrigger.Hover or WaveTextTrigger.Both;

    private bool IsInViewEnabled => Animated && Trigger is WaveTextTrigger.InView or WaveTextTrigger.Both;

    private bool IsAmbientRunning(ArcMotionLevel motion) => Continuous && Animated && motion == ArcMotionLevel.Full && _engine.LetterCount > 0;

    private double ResolveAmplitudeEm()
    {
        double raw = Amplitude;
        if (!double.IsFinite(raw) || raw <= 0.0)
        {
            return 0.0;
        }
        if (raw <= 2.0)
        {
            return raw;
        }
        // Legacy logical pixel amplitude (e.g. 6.0px on 20px text -> 0.30em)
        double em = _renderer.LastFontSize > 1.0f ? _renderer.LastFontSize : 20.0;
        return Math.Clamp(raw / Math.Max(em, 12.0), 0.05, 1.5);
    }

    private static string FormatAccessibleName(string? text)
        => (text ?? string.Empty).Replace("\r\n", " ", StringComparison.Ordinal).Replace('\r', ' ').Replace('\n', ' ');

    // ---- Pointer Interaction (ZERO DOM rebuilds!) ---------------------------------------------

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!TryGetLocalPoint(e, out var pt))
        {
            return;
        }
        HandlePointerAt(pt);
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            ClearHover();
        }
    }

    private void OnSurfacePointerLeave(PointerEvent _) => ClearHover();

    private void ClearHover()
    {
        if (_hovered == -1)
        {
            return;
        }
        _hovered = -1;
        SyncRuntimeAttributes();
    }

    private void HandlePointerAt(Point localPoint)
    {
        if (!IsHoverEnabled || _engine.LetterCount == 0 || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }

        int index = _renderer.HitTestLetter(localPoint);
        if (index < 0 || index == _hovered)
        {
            return;
        }

        bool entering = _hovered == -1;
        _hovered = index;
        SyncRuntimeAttributes();

        double staggerSeconds = Stagger > TimeSpan.Zero ? Stagger.TotalSeconds : 0.0;
        // Entering sends a ripple through the whole line; moving along it pushes a short swell that follows the pointer.
        bool queued = entering
            ? _engine.Ripple(index, int.MaxValue, falloff: 0.06, initialDelaySeconds: 0.0, staggerSeconds)
            : _engine.Ripple(index, reach: 2, falloff: 0.38, initialDelaySeconds: 0.0, staggerSeconds);

        if (queued)
        {
            InvalidateSurfacePaint();
            EnsureLoop();
        }
    }

    private bool TryGetLocalPoint(PointerEvent e, out Point local)
    {
        local = default;
        if (_surfaceRef.Current is not { IsAttached: true } el)
        {
            return false;
        }
        var box = el.GetBoundingClientRect();
        if (!box.IsFinite || box.Width <= 0.5f) box = el.BoundingRect;
        if (!box.IsFinite || box.Width <= 0.5f)
        {
            return false;
        }
        local = new Point(e.Position.X - box.X, e.Position.Y - box.Y);
        return true;
    }

    private void SyncRuntimeAttributes()
    {
        if (_rootRef.Current is not { } root)
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        root.SetAttributeOverride("data-hovered-index", _hovered.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeOverride("data-playing", IsPlaying ? "true" : "false");
        root.SetAttributeOverride("data-animated", (Animated && motion == ArcMotionLevel.Full) ? "true" : "false");
    }

    // ---- Retained DrawingSurface Callbacks (ZERO DOM rebuilds!) -------------------------------

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        MeasureCount++;
        var tokens = ArcThemeManager.PeekTokens();
        return _renderer.Measure(
            ctx.TextEngine,
            ctx.Style,
            tokens,
            Text ?? string.Empty,
            MaxWidthInChars,
            Tracking,
            EffectiveLeading,
            ctx.AvailableWidth);
    }

    private float ComputeBaseline(Size _) => _renderer.Baseline;

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var tokens = ArcThemeManager.PeekTokens();
        var motion = EffectiveMotionLevel;
        bool ambient = IsAmbientRunning(motion);

        _renderer.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.TextEngine,
            ctx.Style,
            tokens,
            Text ?? string.Empty,
            MaxWidthInChars,
            Tracking,
            EffectiveLeading,
            _engine,
            Variant,
            ResolveAmplitudeEm(),
            Frequency,
            IsPlaying,
            ambient,
            WaveColor);
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- UIClock Animation Loop (Stops Immediately on Settle & Unmount!) ----------------------

    private static ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.ScheduleFrame(_frameTick ??= OnTick);
        SyncRuntimeAttributes();
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            _engine.ResetMotion();
            SyncRuntimeAttributes();
            InvalidateSurfacePaint();
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > WaveTextEngine.MaxFrameDt) dt = WaveTextEngine.MaxFrameDt;

        if (DemoViewport.Enabled && Continuous && _hovered < 0 &&
            (_viewport ??= new(_rootRef, EnsureLoop)).WaitIfHidden(Root))
            return;

        bool ambient = IsAmbientRunning(motion);
        bool busy = _engine.Step(dt, Variant, ResolveAmplitudeEm(), ambient);

        InvalidateSurfacePaint();

        if (busy && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.ScheduleFrame(_frameTick ??= OnTick);
        }
        else
        {
            SyncRuntimeAttributes();
        }
    }
}
