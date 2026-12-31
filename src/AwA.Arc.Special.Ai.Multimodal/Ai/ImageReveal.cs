using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Layout;
using AwAUI.Platform;
using AwAUI.Threading;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Progressive AI image generation reveal canvas (1:1 port of official <c>TKCode.Arc.ImageReveal</c>):
/// a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps
/// monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes
/// into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width
/// tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an
/// alert, error message, and keyboard-focusable Retry button.
/// <para>
/// Drive it with <see cref="Status"/>, <see cref="Progress"/>, and <see cref="Source"/> (coarse updates are smoothed
/// with a 200 ms exponential follow; without progress it estimates from <see cref="Duration"/>), hand it an async
/// <see cref="Generator"/>, pass a <see cref="Source"/> alone to rest finished, or attach an <see cref="ImageRevealSimulation"/>
/// for looping demos. Powered by a single retained <see cref="DrawingSurface"/> driven by <see cref="UIClock"/> →
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with strictly zero per-frame DOM rebuilds and zero idle timers.
/// </para>
/// </summary>
public sealed partial class ImageReveal : Component
{
    /// <summary>A photo swap crossfades from the old image over this long (seconds).</summary>
    internal const double SwapFade = 0.45;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly ImageRevealEngine _engine = new();
    private readonly ImageRevealCanvas _canvas = new();
    private readonly ImageRevealPill _pill = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _pillA11yRef = new();
    private readonly Ref<Element> _errorOverlayRef = new();
    private readonly Ref<Element> _retryBtnRef = new();
    private readonly Ref<Element> _liveRef = new();

    // Only incremented when DOM text inside Error overlay or ShowsControls changes (never per-frame!).
    private readonly State<int> _chromeVersion = new(0);

    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Action _tickDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private static readonly ArcDesignTokens s_defaultTokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private ConcurrentQueue<(CancellationTokenSource Job, ImageRevealProgress Report)>? _pendingReports;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _begun;
    private Mode _mode;
    private int _buildCount;
    private int _paintVersion;
    private int _layoutVersion;
    private int _shownStep = -1;

    private ImageRevealChain? _chain;
    private Bitmap? _image;
    private Bitmap? _jobImage;
    private double? _jobProgress;
    private CancellationTokenSource? _job;
    private Bitmap? _previousImage;
    private Rect _previousCrop;
    private double _snapshotOpacity;

    private float _lastCanvasWidth;
    private float _lastCanvasHeight;
    private float _lastCanvasScale = 1f;

    private ArcDesignTokens _tokens = s_defaultTokens;
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    // Backing fields for declarative + imperative property synchronization
    private Bitmap? _source;
    private string? _altText;
    private ImageRevealStatus? _status;
    private float? _progress;
    private TimeSpan _duration = TimeSpan.FromMilliseconds(5200);
    private int _steps = 30;
    private float _aspectRatio = 1f;
    private float _maxWidth = ImageRevealToken.CanvasMaxWidth;
    private ControlSize _size = ControlSize.Medium;
    private Color? _ringColor;
    private bool _showsProgress = true;
    private bool _showsSheen = true;
    private bool _showDuration;
    private bool _decoding;
    private bool _showsControls;
    private string? _queueLabel;
    private string? _errorMessage;
    private bool _allowsRetry = true;
    private bool _autoPlay = true;
    private bool _isLooping = true;
    private bool _isPaused;
    private bool _internalPaused;
    private bool EffectivePaused => _isPaused || _internalPaused;
    private TimeSpan _startDelay = TimeSpan.Zero;
    private TimeSpan _queueDuration = TimeSpan.FromMilliseconds(900);
    private TimeSpan _holdDuration = TimeSpan.FromMilliseconds(2600);
    private object? _runKey;
    private int _seed = 1;
    private ImageRevealGenerator? _generator;
    private ImageRevealSimulation? _simulation;
    private ImageRevealLabels? _labels;
    private ArcMotionLevel? _motionLevelOverride;

    private enum Mode
    {
        Empty,
        Shown,
        Auto,
        Job,
        Controlled,
    }

    public ImageReveal()
    {
        _measureDelegate = MeasureSurface;
        _paintDelegate = PaintSurface;
        _tickDelegate = StepFrame;
        _themeChangedDelegate = HandleThemeChanged;

        _engine.StatusChanged += OnEngineStatusChanged;
        _engine.Completed += OnEngineCompleted;
        _engine.RunStarting += OnRunStarting;
    }

    protected override bool PropsEqual(Component other) => other is ImageReveal o
        && ReferenceEquals(_source, o._source)
        && string.Equals(_altText, o._altText, StringComparison.Ordinal)
        && _status == o._status
        && EqualityComparer<float?>.Default.Equals(_progress, o._progress)
        && _duration == o._duration
        && _steps == o._steps
        && EqualityComparer<float>.Default.Equals(_aspectRatio, o._aspectRatio)
        && EqualityComparer<float>.Default.Equals(_maxWidth, o._maxWidth)
        && _size == o._size
        && _ringColor == o._ringColor
        && _showsProgress == o._showsProgress
        && _showsSheen == o._showsSheen
        && _showDuration == o._showDuration
        && _showsControls == o._showsControls
        && string.Equals(_queueLabel, o._queueLabel, StringComparison.Ordinal)
        && string.Equals(_errorMessage, o._errorMessage, StringComparison.Ordinal)
        && _allowsRetry == o._allowsRetry
        && _autoPlay == o._autoPlay
        && _isLooping == o._isLooping
        && _isPaused == o._isPaused
        && _startDelay == o._startDelay
        && _queueDuration == o._queueDuration
        && _holdDuration == o._holdDuration
        && Equals(_runKey, o._runKey)
        && _seed == o._seed
        && _generator == o._generator
        && ReferenceEquals(_simulation, o._simulation)
        && ReferenceEquals(_labels, o._labels)
        && _motionLevelOverride == o._motionLevelOverride
        && OnStatusChanged == o.OnStatusChanged
        && OnCompleted == o.OnCompleted
        && OnRetry == o.OnRetry
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (ImageReveal)other;
        Source = o._source;
        AltText = o._altText;
        Status = o._status;
        Progress = o._progress;
        Duration = o._duration;
        Steps = o._steps;
        AspectRatio = o._aspectRatio;
        MaxWidth = o._maxWidth;
        Size = o._size;
        RingColor = o._ringColor;
        ShowsProgress = o._showsProgress;
        ShowsSheen = o._showsSheen;
        ShowDuration = o._showDuration;
        ShowsControls = o._showsControls;
        QueueLabel = o._queueLabel;
        ErrorMessage = o._errorMessage;
        AllowsRetry = o._allowsRetry;
        AutoPlay = o._autoPlay;
        IsLooping = o._isLooping;
        IsPaused = o._isPaused;
        StartDelay = o._startDelay;
        QueueDuration = o._queueDuration;
        HoldDuration = o._holdDuration;
        RunKey = o._runKey;
        Seed = o._seed;
        Generator = o._generator;
        Simulation = o._simulation;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        MotionLevelOverride = o._motionLevelOverride;
        OnStatusChanged = o.OnStatusChanged;
        OnCompleted = o.OnCompleted;
        OnRetry = o.OnRetry;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API

    /// <summary>The final image (<see cref="Bitmap"/>), cover-cropped to the canvas. Alone (no Status/Generator) it rests finished.</summary>
    public Bitmap? Source
    {
        get => _source;
        set
        {
            if (ReferenceEquals(_source, value)) return;
            Mode prevMode = CurrentMode;
            _source = value;
            if (_begun)
            {
                if (CurrentMode != prevMode)
                {
                    OnModeInputChanged(ModeInput.Source, prevMode);
                }
                else
                {
                    Wake();
                }
            }
        }
    }

    /// <summary>The image's accessible name once finished ("Generated image" by default).</summary>
    public string? AltText
    {
        get => _altText;
        set
        {
            if (string.Equals(_altText, value, StringComparison.Ordinal)) return;
            _altText = value;
            if (_begun) RefreshStatusParts();
        }
    }

    /// <summary>Explicit status. Leave <see langword="null"/> to run Generator, show Source, play Simulation, or rest empty.</summary>
    public ImageRevealStatus? Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            Mode prevMode = CurrentMode;
            ImageRevealStatus? oldStatus = _status;
            _status = value;
            if (_begun)
            {
                OnModeInputChanged(ModeInput.Status, prevMode, hadOldStatusOrGenerator: oldStatus is not null);
            }
        }
    }

    /// <summary>Explicit reveal progress from 0 to 1 when driving externally; null estimates from <see cref="Duration"/>.</summary>
    public float? Progress
    {
        get => _progress;
        set
        {
            if (_progress == value) return;
            _progress = value;
            if (_begun) Wake();
        }
    }

    /// <summary>How long one generation takes when progress is not given (default 5.2 s).</summary>
    public TimeSpan Duration
    {
        get => _duration;
        set
        {
            if (_duration == value) return;
            _duration = value;
            if (_begun)
            {
                if (_showDuration) RefreshStatusParts();
                Wake();
            }
        }
    }

    /// <summary>Total diffusion denoising steps shown in the pill (default 30).</summary>
    public int Steps
    {
        get => _steps;
        set
        {
            if (_steps == value) return;
            _steps = value;
            if (_begun)
            {
                _shownStep = -1;
                RefreshStatusParts();
                Push();
            }
        }
    }

    /// <summary>Canvas width / height ratio (default 1.0).</summary>
    public float AspectRatio
    {
        get => _aspectRatio;
        set
        {
            if (_aspectRatio.Equals(value)) return;
            _aspectRatio = value;
            if (IsMounted)
            {
                InvalidateSurfaceLayout();
            }
        }
    }

    /// <summary>Maximum canvas width in logical pixels (default 560).</summary>
    public float MaxWidth
    {
        get => _maxWidth;
        set
        {
            if (_maxWidth.Equals(value)) return;
            _maxWidth = value;
            if (IsMounted)
            {
                float mw = ResolveMaxWidth();
                _rootRef.Current?.SetStyleOverride("max-width", FormattableString.Invariant($"{mw:0.##}px"));
                InvalidateSurfaceLayout();
            }
        }
    }

    /// <summary>Overlay scale and corner radius: Small (12px, ring+count), Medium (18px, default), Large (24px).</summary>
    public ControlSize Size
    {
        get => _size;
        set
        {
            if (_size == value) return;
            _size = value;
            if (_begun)
            {
                RefreshStatusParts();
                InvalidateSurfacePaint();
            }
        }
    }

    /// <summary>Progress ring accent color override (defaults to theme Accent).</summary>
    public Color? RingColor
    {
        get => _ringColor;
        set
        {
            if (_ringColor == value) return;
            _ringColor = value;
            if (_begun) InvalidateSurfacePaint();
        }
    }

    /// <summary>Shows the translucent floating progress pill (fades out after resolution).</summary>
    public bool ShowsProgress
    {
        get => _showsProgress;
        set
        {
            if (_showsProgress == value) return;
            _showsProgress = value;
            if (_begun)
            {
                RefreshStatusParts();
                InvalidateSurfacePaint();
            }
        }
    }

    /// <summary>Sweeps a soft light sheen across the canvas upon completion (Full motion only).</summary>
    public bool ShowsSheen
    {
        get => _showsSheen;
        set
        {
            if (_showsSheen == value) return;
            _showsSheen = value;
            if (_begun) Wake();
        }
    }

    /// <summary>Use a bottom progress chip and show the configured run duration when complete.</summary>
    public bool ShowDuration
    {
        get => _showDuration;
        set
        {
            if (_showDuration == value) return;
            _showDuration = value;
            if (!_begun) return;
            RefreshStatusParts();
            Wake();
        }
    }

    /// <summary>Optional transport strip (Pause/Resume and Replay buttons) below the canvas (default false to match official Arc).</summary>
    public bool ShowsControls
    {
        get => _showsControls;
        set
        {
            if (_showsControls == value) return;
            _showsControls = value;
            if (IsMounted) _chromeVersion.Value = _chromeVersion.Peek() + 1;
        }
    }

    /// <summary>Custom chip label while queued (e.g. "Queued, 2 ahead"); null uses <see cref="ImageRevealLabels.Queued"/>.</summary>
    public string? QueueLabel
    {
        get => _queueLabel;
        set
        {
            if (string.Equals(_queueLabel, value, StringComparison.Ordinal)) return;
            _queueLabel = value;
            if (_begun)
            {
                RefreshStatusParts();
                InvalidateSurfacePaint();
            }
        }
    }

    /// <summary>Message shown when <see cref="ActualStatus"/> is <see cref="ImageRevealStatus.Error"/>.</summary>
    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (string.Equals(_errorMessage, value, StringComparison.Ordinal)) return;
            _errorMessage = value;
            if (_begun)
            {
                RefreshStatusParts();
                if (IsMounted) _chromeVersion.Value = _chromeVersion.Peek() + 1;
            }
        }
    }

    /// <summary>Shows a keyboard-focusable Retry button in the error state (default true).</summary>
    public bool AllowsRetry
    {
        get => _allowsRetry;
        set
        {
            if (_allowsRetry == value) return;
            _allowsRetry = value;
            if (_begun) RefreshStatusParts();
        }
    }

    /// <summary>Simulation and generator: starts a run automatically on mount (default true).</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set => _autoPlay = value;
    }

    /// <summary>Simulation only: loops continuously after <see cref="HoldDuration"/> (default true).</summary>
    public bool IsLooping
    {
        get => _isLooping;
        set
        {
            if (_isLooping == value) return;
            _isLooping = value;
            if (_begun) Wake();
        }
    }

    /// <summary>Freezes simulation &amp; canvas frame updates in place; resuming continues seamlessly.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value) return;
            _isPaused = value;
            if (IsMounted)
            {
                UpdateLoop();
                if (_showsControls) _chromeVersion.Value = _chromeVersion.Peek() + 1;
            }
        }
    }

    /// <summary>Simulation only: extra queue delay before each run (for staggered grids).</summary>
    public TimeSpan StartDelay
    {
        get => _startDelay;
        set
        {
            if (_startDelay == value) return;
            _startDelay = value;
            if (_begun) Wake();
        }
    }

    /// <summary>Simulation only: how long each run waits in the queue (default 900 ms).</summary>
    public TimeSpan QueueDuration
    {
        get => _queueDuration;
        set
        {
            if (_queueDuration == value) return;
            _queueDuration = value;
            if (_begun) Wake();
        }
    }

    /// <summary>Simulation only: how long the finished image holds before looping (default 2600 ms).</summary>
    public TimeSpan HoldDuration
    {
        get => _holdDuration;
        set
        {
            if (_holdDuration == value) return;
            _holdDuration = value;
            if (_begun) Wake();
        }
    }

    /// <summary>Simulation and generator: changing this value blurs the current image back out and starts a fresh run.</summary>
    public object? RunKey
    {
        get => _runKey;
        set
        {
            if (Equals(_runKey, value)) return;
            _runKey = value;
            if (_begun) Restart();
        }
    }

    /// <summary>Seeds the film grain offsets, soft preview drift, and starting simulation picture (default 1).</summary>
    public int Seed
    {
        get => _seed;
        set
        {
            if (_seed == value) return;
            _seed = value;
            _canvas.Seed = value;
            if (_begun) InvalidateSurfacePaint();
        }
    }

    /// <summary>Async image generation job used when <see cref="Status"/> is null.</summary>
    public ImageRevealGenerator? Generator
    {
        get => _generator;
        set
        {
            if (ReferenceEquals(_generator, value)) return;
            Mode prevMode = CurrentMode;
            bool hadOld = _generator is not null;
            _generator = value;
            if (_begun)
            {
                OnModeInputChanged(ModeInput.Generator, prevMode, hadOldStatusOrGenerator: hadOld);
            }
        }
    }

    /// <summary>Simulated picture playlist played when <see cref="Status"/>, <see cref="Generator"/>, and <see cref="Source"/> are null.</summary>
    public ImageRevealSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (ReferenceEquals(_simulation, value)) return;
            Mode prevMode = CurrentMode;
            _simulation = value;
            if (_begun && (CurrentMode == Mode.Auto || _mode == Mode.Auto))
            {
                OnModeInputChanged(ModeInput.Simulation, prevMode);
            }
        }
    }

    /// <summary>Customizable localized labels and format functions.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ImageRevealLabels Labels
    {
        get => _labels ?? ImageRevealLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (_begun)
            {
                _shownStep = -1;
                RefreshStatusParts();
                Push();
                if (IsMounted) _chromeVersion.Value = _chromeVersion.Peek() + 1;
            }
        }
    }

    private ImageRevealLabels EffectiveLabels =>
        _labels ?? ImageRevealLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (_begun)
            {
                _effectiveMotionLevel = ResolveMotionLevel();
                Wake();
            }
        }
    }

    /// <summary>Invoked when the status on screen changes.</summary>
    public Action<ImageRevealStatus>? OnStatusChanged { get; set; }

    /// <summary>Official-style event raised when <see cref="ActualStatus"/> transitions (old → new).</summary>
    public event EventHandler<ImageRevealStatusChangedEventArgs>? StatusChanged;

    /// <summary>Invoked once per run when the image is fully resolved and crisp.</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Official-style event raised once per run when the image is fully resolved and crisp.</summary>
    public event EventHandler? Completed;

    /// <summary>Invoked when the user clicks Retry (or Replay).</summary>
    public Action? OnRetry { get; set; }

    /// <summary>Official-style event raised when Retry is activated.</summary>
    public event EventHandler? RetryRequested;

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<ImageReveal>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Read-only state & telemetry

    /// <summary>The status currently displayed on screen (in every mode).</summary>
    public ImageRevealStatus ActualStatus => _engine.Status;

    /// <summary>True when the internal <see cref="UIClock"/> animation loop is currently scheduled.</summary>
    public bool IsLoopActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (strictly constant across animation frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>True while the canvas has nothing to show (no Status, Generator, Source, or Simulation).</summary>
    internal bool IsEmpty => CurrentMode == Mode.Empty;

    /// <summary>The underlying pure-math pose engine (exposed for fidelity tests).</summary>
    internal ImageRevealEngine Engine => _engine;

    /// <summary>The underlying zero-allocation canvas renderer (exposed for fidelity tests).</summary>
    internal ImageRevealCanvas CanvasRenderer => _canvas;

    /// <summary>The underlying floating pill renderer &amp; accessibility model (exposed for fidelity tests).</summary>
    internal ImageRevealPill Pill => _pill;

    /// <summary>The image currently being revealed.</summary>
    internal Bitmap? DisplayedImage => _image;

    /// <summary>The pre-baked mip/blur chain for <see cref="DisplayedImage"/>.</summary>
    internal ImageRevealChain? Chain => _chain;

    /// <summary>The label words shown in the floating pill (null when hidden, e.g. Small generating/done).</summary>
    internal string? PillText { get; private set; }

    /// <summary>The step count shown in the floating pill ("18 / 30"), or null when not counting.</summary>
    internal string? CountText { get; private set; }

    /// <summary>The reserved width template text ("30 / 30"), or null when not counting.</summary>
    internal string? CountReserveText { get; private set; }

    /// <summary>The latest polite live-region announcement.</summary>
    internal string? Announcement { get; private set; }

    /// <summary>The canvas's accessible name: state while working, alt text once done, "No image" while empty.</summary>
    internal string CanvasName => CurrentMode == Mode.Empty
        ? EffectiveLabels.NoImage
        : _engine.Status switch
        {
            ImageRevealStatus.Idle => EffectiveLabels.Idle,
            ImageRevealStatus.Queued => _queueLabel ?? EffectiveLabels.Queued,
            ImageRevealStatus.Generating when _engine.Decoding => EffectiveLabels.Decoding,
            ImageRevealStatus.Generating => EffectiveLabels.GeneratingImage,
            ImageRevealStatus.Error => _errorMessage ?? EffectiveLabels.Failed,
            _ => _altText ?? (CurrentMode == Mode.Auto ? _simulation?.Current?.AltText : null) ?? EffectiveLabels.GeneratedImage,
        };

    /// <summary>
    /// Simulation and generator: blurs whatever is shown back out and starts a new run.
    /// Does nothing without either, or while the app controls <see cref="Status"/> or shows its own <see cref="Source"/>.
    /// </summary>
    public void Restart()
    {
        switch (CurrentMode)
        {
            case Mode.Auto:
                _engine.Restart();
                break;
            case Mode.Job:
                StartJob();
                break;
            default:
                return;
        }
        _begun = true;
        Wake();
    }

    /// <summary>
    /// Advances the reveal pose, pill crossfade/spring, and photo swap snapshot deterministically by
    /// <paramref name="seconds"/> without rebuilding the DOM.
    /// </summary>
    public bool Advance(double seconds)
    {
        DrainPendingJobReports();
        _effectiveMotionLevel = ResolveMotionLevel();
        _engine.Level = _effectiveMotionLevel;
        _engine.Tick(seconds);
        _pill.Advance(seconds);

        if (_previousImage is not null)
        {
            _snapshotOpacity = _effectiveMotionLevel == ArcMotionLevel.Off
                ? 0.0
                : Math.Max(0.0, _snapshotOpacity - seconds / SwapFade);
            if (_snapshotOpacity <= 0.0)
            {
                DropSnapshot();
            }
        }

        Push();
        bool wants = NeedsFrames();
        if (IsMounted)
        {
            if (wants && !EffectivePaused)
            {
                EnsureLoop();
            }
            else
            {
                StopLoop();
            }
        }
        return wants;
    }

    private Mode CurrentMode => _status is not null ? Mode.Controlled
        : _generator is not null ? Mode.Job
        : _source is not null ? Mode.Shown
        : _simulation is not null ? Mode.Auto
        : Mode.Empty;

    private enum ModeInput
    {
        Status,
        Generator,
        Simulation,
        Source,
    }

    // ------------------------------------------------------------------ Component lifecycle

    protected override void OnMount()
    {
        _tokens = ArcThemeManager.PeekTokens();
        _effectiveMotionLevel = ResolveMotionLevel();
        _canvas.Seed = _seed;

        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _themeChangedDelegate;
            _themeSubscribed = true;
        }

        if (!_begun)
        {
            Begin();
        }
        RefreshStatusParts();
        Wake();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _themeChangedDelegate;
            _themeSubscribed = false;
        }
        CancelJob();
        DropSnapshot();
        ReplaceChain(null);
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? ImageRevealLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        _ = _chromeVersion.Value;

        ArcDesignTokens tokens = ArcThemeManager.Tokens;
        ArcMotionLevel motion = _motionLevelOverride ?? ArcThemeManager.MotionLevel;
        _tokens = tokens;
        _effectiveMotionLevel = motion;
        _canvas.Seed = _seed;

        if (_begun)
        {
            SyncEngine();
            if (IsMounted)
            {
                RefreshStatusParts();
                UpdateLoop();
            }
        }

        _paintVersion++;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            LayoutVersion = _layoutVersion,
            Class = "block w-full pointer-events-none",
        };
        surface.Attributes["data-slot"] = "arc-image-reveal-canvas";

        // Semantic accessibility proxy for the floating pill (painted on DrawingSurface -> 0 DOM rebuilds)
        bool pillVisible = _showsProgress && ActualStatus is not (ImageRevealStatus.Error or ImageRevealStatus.Idle) && !IsEmpty;
        bool counting = ActualStatus == ImageRevealStatus.Generating && !_engine.Decoding && _steps > 0;
        var pillA11y = new Div
        {
            Ref = _pillA11yRef,
            Class = "sr-only pointer-events-none",
            Style = pillVisible ? "" : "display: none;",
        };
        pillA11y.Attributes["data-slot"] = "arc-image-reveal-pill";
        if (counting)
        {
            int step = _engine.StepOf(_steps);
            pillA11y.Role = Role.ProgressBar;
            pillA11y.Attributes["aria-valuemin"] = "0";
            pillA11y.Attributes["aria-valuemax"] = _steps.ToString(CultureInfo.InvariantCulture);
            pillA11y.Attributes["aria-valuenow"] = step.ToString(CultureInfo.InvariantCulture);
            pillA11y.AriaLabel = labels.StepOf(step, _steps);
            pillA11y.Attributes["aria-valuetext"] = pillA11y.AriaLabel;
        }
        else
        {
            pillA11y.Role = Role.Status;
            pillA11y.AriaLabel = PillText ?? "";
        }
        if (!pillVisible)
        {
            pillA11y.Attributes["aria-hidden"] = "true";
        }

        // Centered Error overlay (visibility toggled imperatively via SetStyleOverride -> 0 DOM rebuilds!)
        bool isError = ActualStatus == ImageRevealStatus.Error;
        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            TabIndex = 0,
            Class = "inline-flex h-8 items-center justify-center gap-2 rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground shadow-resting hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            Style = _allowsRetry ? "" : "display: none;",
            OnClick = _ => HandleRetry(),
            OnKeyDown = e =>
            {
                if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                {
                    e.PreventDefault();
                    HandleRetry();
                }
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText(labels.Retry)],
        };
        retryBtn.Attributes["data-slot"] = "arc-image-reveal-retry";

        var errorText = new Div
        {
            Class = "flex max-w-[260px] items-center gap-1.5 text-center text-xs leading-snug text-secondary",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(_errorMessage ?? labels.Failed),
            ],
        };
        errorText.Attributes["data-slot"] = "arc-image-reveal-error-text";

        var errorOverlay = new Div
        {
            Ref = _errorOverlayRef,
            Class = "absolute inset-0 flex flex-col items-center justify-center gap-2 p-4",
            Style = isError ? "display: flex;" : "display: none;",
            Children =
            [
                errorText,
                retryBtn,
            ],
        };
        errorOverlay.Attributes["data-slot"] = "arc-image-reveal-error";
        if (!isError)
        {
            errorOverlay.Attributes["aria-hidden"] = "true";
        }

        // Polite live region announcer
        var liveRegion = new Div
        {
            Ref = _liveRef,
            Class = "sr-only pointer-events-none",
        };
        liveRegion.Attributes["data-slot"] = "arc-image-reveal-live";
        liveRegion.Attributes["aria-live"] = "polite";
        if (!string.IsNullOrEmpty(Announcement))
        {
            liveRegion.AriaLabel = Announcement;
        }

        var canvasHost = new Div
        {
            Class = "relative w-full",
            Children = [surface, pillA11y, errorOverlay, liveRegion],
        };

        var rootChildren = new NodeList { canvasHost };
        if (_showsControls)
        {
            var controls = new NodeList();
            if (_status is null)
            {
                var pauseBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                    OnClick = _ => ToggleInternalPause(),
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(EffectivePaused ? ArcIcons.Play : ArcIcons.Pause, "size-3 shrink-0 pointer-events-none"),
                        new UIText(EffectivePaused ? labels.Resume : labels.Pause),
                    ],
                };
                pauseBtn.Attributes["data-slot"] = "arc-image-reveal-pause";
                controls.Add(pauseBtn);
            }

            var replayBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => HandleRetry(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0 pointer-events-none"),
                    new UIText(ActualStatus == ImageRevealStatus.Error ? labels.Retry : labels.Replay),
                ],
            };
            replayBtn.Attributes["data-slot"] = ActualStatus == ImageRevealStatus.Error ? "arc-image-reveal-retry" : "arc-image-reveal-replay";
            controls.Add(replayBtn);

            rootChildren.Add(new Div
            {
                Class = "flex items-center justify-end gap-1.5 pt-2",
                Children = controls,
            });
        }

        float mw = ResolveMaxWidth();
        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Image,
            AriaLabel = CanvasName,
            Style = FormattableString.Invariant($"max-width: {mw:0.##}px;"),
            Children = rootChildren,
        };
        root.Attributes["data-status"] = StatusKey(ActualStatus);
        root.Attributes["data-size"] = SizeKey(_size);
        root.Attributes["data-empty"] = IsEmpty ? "true" : "false";

        return ArcSpecialAiParts.Style(root, "arc-image-reveal", "flex w-full flex-col select-none", Class, Rest);
    }

    // ------------------------------------------------------------------ Mode & engine orchestration

    private void Begin()
    {
        _begun = true;
        _mode = CurrentMode;
        switch (_mode)
        {
            case Mode.Auto:
                SyncEngine();
                if (_autoPlay)
                {
                    _engine.Restart();
                }
                else
                {
                    _engine.Idle();
                    UsePicture(first: true);
                }
                break;
            case Mode.Job:
                SyncEngine();
                if (_autoPlay)
                {
                    StartJob();
                }
                break;
            case Mode.Shown:
                SyncEngine();
                _engine.Settle(ImageRevealStatus.Done);
                break;
            case Mode.Empty:
                SyncEngine();
                _engine.Settle(ImageRevealStatus.Queued);
                break;
            default:
                SyncEngine();
                _engine.Settle(_status!.Value);
                break;
        }
    }

    private void OnModeInputChanged(ModeInput input, Mode previousMode, bool hadOldStatusOrGenerator = false)
    {
        if (!_begun) return;
        Mode mode = CurrentMode;
        _mode = mode;
        if (mode != Mode.Job)
        {
            CancelJob();
        }
        switch (mode)
        {
            case Mode.Controlled:
                SyncEngine();
                _engine.Request(_status!.Value);
                break;
            case Mode.Shown:
                SyncEngine();
                _engine.Request(ImageRevealStatus.Done);
                break;
            case Mode.Empty:
                SyncEngine();
                _engine.Idle();
                break;
            case Mode.Job:
                if (input == ModeInput.Generator || hadOldStatusOrGenerator || previousMode != Mode.Job)
                {
                    if (_autoPlay)
                    {
                        StartJob();
                    }
                }
                break;
            default:
                SyncEngine();
                if (_autoPlay)
                {
                    _engine.Restart();
                }
                else
                {
                    _engine.Idle();
                    UsePicture(first: true);
                }
                break;
        }
        _shownStep = -1;
        RefreshStatusParts();
        Wake();
    }

    private void SyncEngine()
    {
        Mode mode = CurrentMode;
        _engine.IsAuto = mode == Mode.Auto;
        _engine.IsBlank = mode == Mode.Empty || (_status == ImageRevealStatus.Idle);
        _engine.RequestedProgress = mode == Mode.Controlled
            ? (_progress.HasValue ? (double)_progress.Value : null)
            : _jobProgress;
        _engine.Duration = Math.Max(0.0, _duration.TotalSeconds);
        _engine.DecodeSeconds = _engine.IsAuto ? Math.Max(0, _simulation?.DecodingDuration.TotalSeconds ?? 0) : 0;
        _engine.QueueSeconds = Math.Max(0.0, _queueDuration.TotalSeconds);
        _engine.HoldSeconds = Math.Max(0.0, _holdDuration.TotalSeconds);
        _engine.StartDelay = Math.Max(0.0, _startDelay.TotalSeconds);
        _engine.Loops = _isLooping;
        _engine.SheenEnabled = _showsSheen;
        _engine.Level = ResolveMotionLevel();

        Bitmap? image = _source ?? mode switch
        {
            Mode.Job => _jobImage,
            Mode.Auto => _simulation?.Current?.Image,
            _ => null,
        };
        SetImage(image);
    }

    private void OnRunStarting()
    {
        if (CurrentMode == Mode.Auto)
        {
            UsePicture(first: false);
        }
    }

    private void UsePicture(bool first)
    {
        if (_simulation is not { } simulation) return;
        if (first)
        {
            simulation.Prepare(_seed);
        }
        else
        {
            simulation.MoveNext(_seed);
        }
        SetImage(simulation.Current?.Image);
        RefreshStatusParts();
    }

    private void SetImage(Bitmap? image)
    {
        if (ReferenceEquals(image, _image)) return;

        bool visible = _image is not null && !_image.IsDisposed && _engine.Preview * _engine.Dim > 0.02;
        if (visible && ResolveMotionLevel() != ArcMotionLevel.Off)
        {
            double aspect = ResolveAspectRatio();
            _previousImage = _image;
            _previousCrop = _chain is not null && ReferenceEquals(_chain.Source, _image)
                ? _chain.Crop
                : ImageRevealChain.CoverCrop(new Size(_image!.Width, _image.Height), aspect);
            _snapshotOpacity = 1.0;
        }

        _image = image;
        _engine.HasImage = image is not null && !image.IsDisposed;
        RebuildChainIfReady();
    }

    private void DropSnapshot()
    {
        _previousImage = null;
        _snapshotOpacity = 0.0;
    }

    private void RebuildChainIfReady()
    {
        if (_image is null || _image.IsDisposed)
        {
            ReplaceChain(null);
            return;
        }

        if (_lastCanvasWidth < 1f || _lastCanvasHeight < 1f)
        {
            return;
        }
        EnsureChainForBox(_lastCanvasWidth, _lastCanvasHeight, _lastCanvasScale);
    }

    private void EnsureChainForBox(float width, float height, float scale)
    {
        _lastCanvasWidth = width;
        _lastCanvasHeight = height;
        _lastCanvasScale = Math.Clamp(scale > 0f && float.IsFinite(scale) ? scale : 1f, 1f, 2f);

        Bitmap? image = _image;
        if (image is null || image.IsDisposed || width < 1f || height < 1f)
        {
            if (image is null || image.IsDisposed)
            {
                ReplaceChain(null);
            }
            return;
        }

        double aspect = width / (double)height;
        int nearWidth = ImageRevealChain.NearWidthFor(width * _lastCanvasScale);
        if (_chain is { } existing
            && ReferenceEquals(existing.Source, image)
            && Math.Abs(existing.Aspect - aspect) < 0.005
            && existing.NearWidth == nearWidth)
        {
            return;
        }

        ReplaceChain(ImageRevealChain.Build(image, aspect, nearWidth));
    }

    private void ReplaceChain(ImageRevealChain? next)
    {
        ImageRevealChain? old = _chain;
        _chain = next;
        old?.Dispose();
    }

    // ------------------------------------------------------------------ Async Generator job support

    private void StartJob()
    {
        CancelJob();
        if (_generator is not { } generator) return;

        var cts = new CancellationTokenSource();
        _job = cts;
        _jobProgress = null;
        _jobImage = null;
        SyncEngine();
        _engine.Request(ImageRevealStatus.Queued);

        IDispatcher? dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        int uiThreadId = Environment.CurrentManagedThreadId;
        var sink = new ImageRevealProgressSink(this, cts, dispatcher, uiThreadId);
        _ = RunJobAsync(generator, sink, cts, dispatcher, uiThreadId);
    }

    private async Task RunJobAsync(
        ImageRevealGenerator generator,
        ImageRevealProgressSink progress,
        CancellationTokenSource cts,
        IDispatcher? dispatcher,
        int uiThreadId)
    {
        try
        {
            Bitmap? image = await generator(progress, cts.Token);
            void CompleteOnUi()
            {
                if (!ReferenceEquals(_job, cts)) return;
                if (image is not null) _jobImage = image;
                _jobProgress = 1.0;
                SyncEngine();
                _engine.Request(ImageRevealStatus.Done);
                Wake();
            }

            RunOnUi(CompleteOnUi, dispatcher, uiThreadId);
        }
        catch (Exception)
        {
            void FailOnUi()
            {
                if (!ReferenceEquals(_job, cts) || cts.IsCancellationRequested) return;
                SyncEngine();
                _engine.Request(ImageRevealStatus.Error);
                Wake();
            }

            RunOnUi(FailOnUi, dispatcher, uiThreadId);
        }
    }

    private void RunOnUi(Action action, IDispatcher? dispatcher, int uiThreadId)
    {
        if (dispatcher is not null)
        {
            if (dispatcher.CheckAccess()) action();
            else dispatcher.Post(action);
            return;
        }
        if (Environment.CurrentManagedThreadId == uiThreadId)
        {
            action();
            return;
        }
        action();
    }

    internal void Report(CancellationTokenSource job, ImageRevealProgress report)
    {
        if (!ReferenceEquals(_job, job) || job.IsCancellationRequested) return;

        _jobProgress = double.IsFinite(report.Progress) ? Math.Clamp(report.Progress, 0.0, 1.0) : _jobProgress;
        if (report.Image is not null)
        {
            _jobImage = report.Image;
        }
        SyncEngine();
        if (_engine.Status == ImageRevealStatus.Queued)
        {
            _engine.Request(ImageRevealStatus.Generating);
        }
        Wake();
    }

    private void EnqueueReport(CancellationTokenSource job, ImageRevealProgress report)
    {
        (_pendingReports ??= new()).Enqueue((job, report));
    }

    private void DrainPendingJobReports()
    {
        if (_pendingReports is null) return;
        while (_pendingReports.TryDequeue(out var item))
        {
            Report(item.Job, item.Report);
        }
    }

    private void CancelJob()
    {
        if (_job is null) return;
        CancellationTokenSource job = _job;
        _job = null;
        try { job.Cancel(); } catch (ObjectDisposedException) { }
        job.Dispose();
    }

    // ------------------------------------------------------------------ Engine callbacks & Retry

    private void OnEngineStatusChanged(ImageRevealStatus oldStatus, ImageRevealStatus newStatus)
    {
        _shownStep = -1;
        RefreshStatusParts();
        Announce(newStatus switch
        {
            ImageRevealStatus.Queued => _queueLabel ?? EffectiveLabels.Queued,
            ImageRevealStatus.Generating when _engine.Decoding => EffectiveLabels.Decoding,
            ImageRevealStatus.Generating => EffectiveLabels.GeneratingImage,
            ImageRevealStatus.Error => _errorMessage ?? EffectiveLabels.Failed,
            _ => null,
        });
        OnStatusChanged?.Invoke(newStatus);
        StatusChanged?.Invoke(this, new ImageRevealStatusChangedEventArgs(oldStatus, newStatus));
    }

    private void OnEngineCompleted()
    {
        RefreshStatusParts();
        Announce(EffectiveLabels.ImageReady);
        OnCompleted?.Invoke();
        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void Announce(string? text)
    {
        if (text is null || CurrentMode == Mode.Empty) return;
        string said = CurrentMode == Mode.Auto ? text + " (" + EffectiveLabels.Simulated + ")" : text;
        if (!string.Equals(said, Announcement, StringComparison.Ordinal))
        {
            Announcement = said;
            _liveRef.Current?.SetAttributeOverride("aria-label", said);
        }
    }

    private void HandleRetry()
    {
        OnRetry?.Invoke();
        RetryRequested?.Invoke(this, EventArgs.Empty);
        if (CurrentMode == Mode.Job)
        {
            StartJob();
            Wake();
        }
        else if (CurrentMode == Mode.Auto)
        {
            Restart();
        }
    }

    // ------------------------------------------------------------------ Imperative DOM sync & zero-rebuild frame loop

    private void RefreshStatusParts()
    {
        ImageRevealStatus status = _engine.Status;
        bool small = _size == ControlSize.Small;
        bool empty = CurrentMode == Mode.Empty;

        _decoding = _engine.Decoding;
        string? text = status switch
        {
            ImageRevealStatus.Queued => _queueLabel ?? EffectiveLabels.Queued,
            ImageRevealStatus.Generating when _decoding => EffectiveLabels.Decoding,
            ImageRevealStatus.Done when _showDuration => FormattableString.Invariant($"{Math.Max(0, _duration.TotalSeconds):0.0}s"),
            ImageRevealStatus.Generating => small ? null : EffectiveLabels.Generating,
            ImageRevealStatus.Done => small ? null : EffectiveLabels.Done,
            _ => null,
        };
        PillText = text;
        _pill.ConfigureLabel(text, _effectiveMotionLevel);

        bool counting = status == ImageRevealStatus.Generating && !_decoding && _steps > 0;
        if (counting)
        {
            int max = Math.Max(0, _steps);
            int step = _engine.StepOf(max);
            _shownStep = step;
            CountReserveText = EffectiveLabels.Count(max, max);
            CountText = EffectiveLabels.Count(step, max);
            _pill.IsProgress = true;
            _pill.Maximum = max;
            _pill.Value = step;
        }
        else
        {
            CountReserveText = null;
            CountText = null;
            _pill.IsProgress = false;
            _pill.Maximum = Math.Max(0, _steps);
            _pill.Value = 0;
        }

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("aria-label", CanvasName);
            rootEl.SetAttributeOverride("data-status", StatusKey(status));
            rootEl.SetAttributeOverride("data-size", SizeKey(_size));
            rootEl.SetAttributeOverride("data-empty", empty ? "true" : "false");
        }

        bool pillVisible = _showsProgress && status is not (ImageRevealStatus.Error or ImageRevealStatus.Idle) && !empty;
        if (_pillA11yRef.Current is { } pillEl)
        {
            pillEl.SetStyleOverride("display", pillVisible ? null : "none");
            pillEl.SetAttributeOverride("aria-hidden", pillVisible ? null : "true");
            if (counting)
            {
                int max = Math.Max(0, _steps);
                int step = _engine.StepOf(max);
                pillEl.SetAttributeOverride("role", "progressbar");
                pillEl.SetAttributeOverride("aria-valuemin", "0");
                pillEl.SetAttributeOverride("aria-valuemax", max.ToString(CultureInfo.InvariantCulture));
                pillEl.SetAttributeOverride("aria-valuenow", step.ToString(CultureInfo.InvariantCulture));
                string stepLabel = EffectiveLabels.StepOf(step, max);
                pillEl.SetAttributeOverride("aria-valuetext", stepLabel);
                pillEl.SetAttributeOverride("aria-label", stepLabel);
            }
            else
            {
                pillEl.SetAttributeOverride("role", "status");
                pillEl.SetAttributeOverride("aria-valuemin", null);
                pillEl.SetAttributeOverride("aria-valuemax", null);
                pillEl.SetAttributeOverride("aria-valuenow", null);
                pillEl.SetAttributeOverride("aria-valuetext", null);
                pillEl.SetAttributeOverride("aria-label", text ?? string.Empty);
            }
        }

        bool isError = status == ImageRevealStatus.Error;
        if (_errorOverlayRef.Current is { } errEl)
        {
            errEl.SetStyleOverride("display", isError ? "flex" : "none");
            errEl.SetAttributeOverride("aria-hidden", isError ? null : "true");
        }

        if (_retryBtnRef.Current is { } retryEl)
        {
            retryEl.SetStyleOverride("display", _allowsRetry ? "inline-flex" : "none");
        }
    }

    private void Push()
    {
        if (_decoding != _engine.Decoding)
        {
            RefreshStatusParts();
            if (_decoding) Announce(EffectiveLabels.Decoding);
        }
        if (_engine.Status == ImageRevealStatus.Generating && !_decoding && _steps > 0)
        {
            int step = _engine.StepOf(_steps);
            if (step != _shownStep)
            {
                _shownStep = step;
                CountText = EffectiveLabels.Count(step, _steps);
                _pill.Value = step;
                if (_pillA11yRef.Current is { } pillEl)
                {
                    pillEl.SetAttributeOverride("aria-valuenow", step.ToString(CultureInfo.InvariantCulture));
                    string stepLabel = EffectiveLabels.StepOf(step, _steps);
                    pillEl.SetAttributeOverride("aria-valuetext", stepLabel);
                    pillEl.SetAttributeOverride("aria-label", stepLabel);
                }
            }
        }
        InvalidateSurfacePaint();
    }

    private void Wake()
    {
        SyncEngine();
        UpdateLoop();
        Push();
    }

    private bool NeedsFrames() =>
        _engine.WantsFrames || _pill.WantsFrames || _snapshotOpacity > 0.001;

    private void ToggleInternalPause()
    {
        _internalPaused = !_internalPaused;
        if (IsMounted)
        {
            UpdateLoop();
            if (_showsControls) _chromeVersion.Value = _chromeVersion.Peek() + 1;
        }
    }

    private void UpdateLoop()
    {
        if (!IsMounted || EffectivePaused || !NeedsFrames())
        {
            StopLoop();
            return;
        }
        EnsureLoop();
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || EffectivePaused || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!_hasClock)
        {
            _lastClock = clock.Now;
            _hasClock = true;
        }
        _timer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted) return;
        if (!DemoViewport.Enabled && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate, out _timer))
        {
            _hasClock = false;
            return;
        }

        DrainPendingJobReports();

        if (DemoViewport.Enabled && CurrentMode != Mode.Job &&
            (_viewport ??= new(_rootRef, UpdateLoop)).WaitIfHidden(Root))
        {
            _hasClock = false;
            return;
        }

        double dt = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasClock)
            {
                double elapsed = (now - _lastClock).TotalSeconds;
                if (elapsed > 0.0)
                {
                    dt = Math.Clamp(elapsed, 0.0, 0.25);
                }
            }
            _lastClock = now;
            _hasClock = true;
        }

        if (!EffectivePaused)
        {
            Advance(dt);
        }
        else
        {
            StopLoop();
        }
    }

    private void HandleThemeChanged(ArcThemeState state)
    {
        _tokens = ArcThemeManager.PeekTokens();
        _effectiveMotionLevel = ResolveMotionLevel();
        _engine.Level = _effectiveMotionLevel;
        UpdateLoop();
        InvalidateSurfacePaint();
    }

    private ArcMotionLevel ResolveMotionLevel() =>
        _motionLevelOverride ?? ArcThemeManager.MotionLevel;

    private float ResolveMaxWidth() =>
        float.IsFinite(_maxWidth) && _maxWidth > 0f ? _maxWidth : ImageRevealToken.CanvasMaxWidth;

    private float ResolveAspectRatio() =>
        float.IsFinite(_aspectRatio) && _aspectRatio > 0f ? _aspectRatio : 1f;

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

    // ------------------------------------------------------------------ DrawingSurface measure & paint

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        float maxW = ResolveMaxWidth();
        float aspect = ResolveAspectRatio();
        float width = ctx.Constraints.Width.Kind switch
        {
            AvailableSpaceKind.Definite => MathF.Min(MathF.Max(0f, ctx.AvailableWidth), maxW),
            AvailableSpaceKind.MinContent => MathF.Min(64f, maxW),
            _ => maxW,
        };
        if (!float.IsFinite(width) || width <= 0f)
        {
            width = maxW;
        }
        return new Size(width, width / aspect);
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        Rect box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }

        EnsureChainForBox(box.Width, box.Height, ctx.Scale);
        ImageRevealToken tok = ImageRevealToken.Resolve(_tokens, _size, _ringColor);

        if (_showDuration && _size == ControlSize.Small)
        {
            tok = tok with { CornerRadius = 14, PillMargin = 9, PillHeight = 22, PillFontSize = 12, CheckColor = tok.LabelColor };
        }

        _canvas.Paint(
            ctx.DrawingContext,
            box,
            ctx.Scale,
            in tok,
            _engine,
            _chain,
            _previousImage,
            _previousCrop,
            _snapshotOpacity,
            _effectiveMotionLevel,
            _steps);

        bool showPill = _showsProgress
            && _engine.Status is not (ImageRevealStatus.Error or ImageRevealStatus.Idle)
            && !IsEmpty;
        if (showPill)
        {
            _pill.Paint(
                ctx.DrawingContext,
                ctx.TextEngine,
                box,
                _engine,
                in tok,
                PillText,
                CountText,
                CountReserveText,
                _effectiveMotionLevel,
                bottom: _showDuration,
                persistent: _showDuration && ActualStatus == ImageRevealStatus.Done && CurrentMode != Mode.Auto);
        }
    }

    private static string StatusKey(ImageRevealStatus status) => status switch
    {
        ImageRevealStatus.Idle => "idle",
        ImageRevealStatus.Queued => "queued",
        ImageRevealStatus.Generating => "generating",
        ImageRevealStatus.Done => "done",
        ImageRevealStatus.Error => "error",
        _ => "queued",
    };

    private static string SizeKey(ControlSize size) => size switch
    {
        ControlSize.Small => "sm",
        ControlSize.Large => "lg",
        _ => "md",
    };

    private sealed class ImageRevealProgressSink(
        ImageReveal owner,
        CancellationTokenSource job,
        IDispatcher? dispatcher,
        int uiThreadId) : IProgress<ImageRevealProgress>
    {
        public void Report(ImageRevealProgress value)
        {
            if (dispatcher is not null)
            {
                if (dispatcher.CheckAccess())
                {
                    owner.Report(job, value);
                }
                else
                {
                    dispatcher.Post(() => owner.Report(job, value));
                }
                return;
            }
            if (Environment.CurrentManagedThreadId == uiThreadId)
            {
                owner.Report(job, value);
            }
            else
            {
                owner.EnqueueReport(job, value);
            }
        }
    }
}
