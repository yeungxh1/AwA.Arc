using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// An image generation visual that paints the way an artist does (1:1 port of official <c>TKCode.Arc.SketchToImage</c>):
/// pencil lines sketch the scene stroke by stroke with a pen tip that lifts and travels between strokes, a round brush
/// sweeps flat color blocks in region by region from back to front, two soft blurred detail passes, a luminous diffusion
/// scan sweep, static film grain, and warm light refine it, and it resolves into the finished picture. Under the canvas,
/// a hairline progress bar, crossfading &amp; shimmering stage label with icon, one-line prompt, fixed-width tabular
/// percent, and Replay button keep layout rock-steady.
/// <para>
/// Powered by retained <see cref="DrawingSurface"/>s and a single <see cref="UIClock"/> loop with zero per-frame DOM
/// rebuilds (<see cref="BuildCount"/> strictly constant across frames), zero idle timers once settled/paused/unmounted,
/// and 0 B steady-state per-frame allocations.
/// </para>
/// </summary>
public sealed partial class SketchToImage : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly SketchToImageScene s_blank = new();

    private readonly SketchToImagePlayer _player = new();
    private readonly SketchToImageCanvasEngine _canvas = new();
    private readonly SketchToImageProgressRenderer _progressRenderer = new();
    private readonly SketchToImageStageRenderer _stageRenderer = new();
    private readonly SketchToImagePercentRenderer _percentRenderer = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly Ref<Element> _progressRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _percentRef = new();
    private readonly Ref<Element> _replayRef = new();
    private readonly Ref<Element> _replayTextRef = new();
    private readonly Ref<Element> _announcerRef = new();
    private readonly List<string> _announcements = [];

    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureCanvas;
    private readonly Action<DrawingSurfacePaintContext> _paintCanvas;
    private readonly Action<Rect, float> _onCanvasBoxChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintProgress;
    private readonly Action<DrawingSurfacePaintContext> _paintStage;
    private readonly Action<DrawingSurfacePaintContext> _paintPercent;
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;

    private SketchToImagePrepared? _prepared;
    private SketchToImageScene? _scene;
    private bool _sceneExplicit;
    private string? _prompt;
    private bool _promptExplicit;
    private double? _progress;
    private bool _isLooping = true;
    private float? _canvasWidthOverride;
    private float? _canvasHeightOverride;

    private SketchToImageStatus _stage = SketchToImageStatus.Idle;
    private int _shownPercent = -1;
    private bool _begun;
    private bool _themeSubscribed;
    private bool _userPaused;
    private bool _isCompactWidth;
    private double? _scrubOverride;
    private double? _compareSplitInternal;
    private double? _lastPropCompareSplit;
    private bool _isScrubDragging;
    private bool _isCompareDragging;
    private bool _isFreehandDrawing;
    private List<Point>? _activeFreehandStroke;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;

    private int _canvasPaintVersion;
    private int _progressPaintVersion;
    private int _stagePaintVersion;
    private int _percentPaintVersion;
    private int _canvasLayoutVersion;
    private (ControlSize Size, float? W, float? H) _lastLayoutSpec;

    private ArcDesignTokens _tokens = ArcDesignTokens.Compute(ArcThemeState.Default);

    /// <summary>Creates the sketch-to-image card.</summary>
    public SketchToImage()
    {
        _player.Completed += OnPlayerCompleted;
        _player.Duration = Duration.TotalSeconds;

        _measureCanvas = MeasureCanvas;
        _paintCanvas = PaintCanvasSurface;
        _onCanvasBoxChanged = HandleCanvasBoxChanged;
        _paintProgress = PaintProgressSurface;
        _paintStage = PaintStageSurface;
        _paintPercent = PaintPercentSurface;
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>
    /// The generation stage. Null (default) plays the whole pass on its own and loops (an explicitly empty card with no
    /// scene and no image waits on blank paper instead). A stage plays to its end and holds there with a shimmering label
    /// until the next one arrives; moving back fades the canvas to blank paper first.
    /// </summary>
    public SketchToImageStatus? Status { get; set; }

    /// <summary>
    /// Where the pass should be, from 0 (blank paper) to 1 (the picture), in place of <see cref="Status"/>'s stage ends
    /// (sketching ends at 0.38, blocking at 0.62, refining at 0.88). Clamped to [0, 1].
    /// </summary>
    public double? Progress
    {
        get => _progress;
        set => _progress = value is { } v ? Math.Clamp(v, 0.0, 1.0) : null;
    }

    /// <summary>One full pass from blank paper to the picture (default 9 seconds).</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(9);

    /// <summary>When it plays on its own, holds the picture for two seconds, fades back to blank paper and paints again.</summary>
    public bool IsLooping
    {
        get => _isLooping;
        set => _isLooping = value;
    }

    /// <summary>Backward-compatible alias for <see cref="IsLooping"/>.</summary>
    public bool Loop
    {
        get => _isLooping;
        set => _isLooping = value;
    }

    /// <summary>Backward-compatible autoplay flag; setting <see langword="false"/> pauses automatic playback.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Freezes playback on the current frame and resumes cleanly without jumping.</summary>
    public bool IsPaused { get; set; }

    /// <summary>The card's maximum width (340, 520 or 720 px) and pencil weight. Small shows only Replay's icon.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>The color of the pencil lines, pen tip, stage icon and progress line.</summary>
    public SketchToImageTone Tone { get; set; } = SketchToImageTone.Accent;

    /// <summary>
    /// The prompt under the stage label, on one line with the full text in a tooltip. Empty or null hides it.
    /// Defaults to the Alpine preset prompt when neither <see cref="Scene"/> nor <see cref="Prompt"/> is explicitly set.
    /// </summary>
    public string? Prompt
    {
        get => _promptExplicit ? _prompt : (_sceneExplicit ? null : SketchToImageSamples.AlpinePrompt);
        set
        {
            _prompt = value;
            _promptExplicit = true;
        }
    }

    /// <summary>
    /// What gets drawn and the picture it resolves into. Defaults to <see cref="SketchToImageSamples.Alpine"/> when unset;
    /// explicitly setting <see langword="null"/> (with no <see cref="Image"/>) leaves blank paper waiting in Idle.
    /// </summary>
    public SketchToImageScene? Scene
    {
        get => _sceneExplicit ? _scene : SketchToImageSamples.Alpine;
        set
        {
            _scene = value;
            _sceneExplicit = true;
        }
    }

    /// <summary>The finished picture (your real result), uniform-to-fill covering the canvas; overrides the scene's own.</summary>
    public Bitmap? Image { get; set; }

    /// <summary>Draw an additional scan line while refining. Turn off to use only the two photo passes, grain and light.</summary>
    public bool ShowScanSweep { get; set; } = true;

    /// <summary>Optional explicit canvas width override in px (defaults to responsive 3:2 within <see cref="Size"/> max width).</summary>
    public float CanvasWidth
    {
        get => _canvasWidthOverride ?? DefaultCanvasWidthFor(Size);
        set => _canvasWidthOverride = float.IsFinite(value) && value > 0f ? MathF.Max(180f, value) : null;
    }

    /// <summary>Optional explicit canvas height override in px (defaults to exact 3:2 ratio of <see cref="CanvasWidth"/>).</summary>
    public float CanvasHeight
    {
        get => _canvasHeightOverride ?? MathF.Round(CanvasWidth * (float)(SketchToImageScene.CanvasHeight / SketchToImageScene.CanvasWidth));
        set => _canvasHeightOverride = float.IsFinite(value) && value > 0f ? MathF.Max(120f, value) : null;
    }

    /// <summary>Shows the Replay button, which fades to blank paper and paints again up to the current stage.</summary>
    public bool ShowsReplay { get; set; } = true;

    /// <summary>Shows an optional Play/Pause toggle button beside Replay (default false for clean 1:1 Arc chrome).</summary>
    public bool ShowsPlayToggle { get; set; }

    /// <summary>Allows clicking or dragging the progress bar to scrub the timeline directly (default true).</summary>
    public bool InteractiveScrub { get; set; } = true;

    /// <summary>Allows drawing freehand pencil strokes directly onto the canvas (default false).</summary>
    public bool AllowFreehandSketch { get; set; }

    /// <summary>
    /// Optional before/after split curtain position in [0, 1] (left = wireframe sketch, right = finished render).
    /// Set <see langword="null"/> (default) for normal live painting mode.
    /// </summary>
    public double? CompareSplit { get; set; }

    /// <summary>Every word the card shows or says. Uses <see cref="SketchToImageLabels.Default"/> when null.</summary>
    private SketchToImageLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public SketchToImageLabels Labels
    {
        get => _labelsOverride ?? SketchToImageLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override (Full, Reduced, or Off).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked once each time the stage on screen changes, never per frame.</summary>
    public Action<SketchToImageStatus>? OnStageChanged { get; set; }

    /// <summary>Invoked when Replay is pressed or <see cref="Replay"/> is called.</summary>
    public Action? OnReplay { get; set; }

    /// <summary>Invoked each time the finished picture is fully revealed.</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Invoked when the user drags the before/after compare divider.</summary>
    public Action<double>? OnCompareSplitChanged { get; set; }

    /// <summary>Invoked when the component mounts so callers can inspect or drive it programmatically.</summary>
    public Action<SketchToImage>? OnReady { get; set; }

    /// <summary>Raised once each time the stage on screen changes, never per frame.</summary>
    public event EventHandler<SketchToImageStageChangedEventArgs>? StageChanged;

    /// <summary>Raised each time the finished picture is fully revealed.</summary>
    public event EventHandler? Completed;

    /// <summary>Raised when Replay is pressed or <see cref="Replay"/> is called.</summary>
    public event EventHandler? ReplayRequested;

    /// <summary>Additional Tailwind classes merged onto the root card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Read-only state & inspection

    /// <summary>The stage currently shown on screen (may trail <see cref="Status"/> while painting travels there).</summary>
    public SketchToImageStatus Stage => _stage;

    /// <summary>The position on the timeline drawn now (0 blank paper, 1 the finished picture).</summary>
    public double Position => _player.T;

    /// <summary>How much of the canvas shows (dips to 0 while fading to paper).</summary>
    public double CanvasFade => _player.Fade;

    /// <summary>Whether there is nothing to draw: no scene and no finished image.</summary>
    public bool IsEmpty => Scene is null && Image is null;

    /// <summary>Whether the current stage is actively painting (<c>Sketching</c>, <c>Blocking</c>, or <c>Refining</c>).</summary>
    public bool IsBusy => _stage is SketchToImageStatus.Sketching or SketchToImageStatus.Blocking or SketchToImageStatus.Refining;

    /// <summary>Whether Replay is currently compact (icon-only in <see cref="ControlSize.Small"/> or below 400 px card width).</summary>
    public bool IsCompact => Size == ControlSize.Small || _isCompactWidth;

    /// <summary>Whether the internal <see cref="UIClock"/> animation timer is currently active.</summary>
    public bool IsLoopActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (strictly constant across animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>The current formatted percent text shown beside the Replay button.</summary>
    public string PercentText => _percentRenderer.Text;

    /// <summary>The current stage label text shown under the progress bar.</summary>
    public string StageText => _stageRenderer.Text;

    /// <summary>Whether the stage label is currently shimmering.</summary>
    public bool IsStageShimmering => _stageRenderer.IsShimmering;

    /// <summary>Polite live-region announcements emitted so far.</summary>
    public IReadOnlyList<string> AnnouncementHistory => _announcements;

    /// <summary>Most recent polite live-region announcement, or null if none.</summary>
    public string? LastAnnouncement => _announcements.Count > 0 ? _announcements[^1] : null;

    /// <summary>Number of user-drawn freehand strokes currently on the canvas.</summary>
    public int FreehandStrokeCount => _canvas.FreehandStrokes.Count;

    internal SketchToImagePlayer Player => _player;
    internal SketchToImageCanvasEngine CanvasEngine => _canvas;
    internal SketchToImageStageRenderer StageRenderer => _stageRenderer;

    // ------------------------------------------------------------------ Public programmatic commands

    /// <summary>Fades the canvas to blank paper and paints again up to the current stage, and raises <see cref="ReplayRequested"/>.</summary>
    public void Replay()
    {
        _scrubOverride = null;
        _userPaused = false;
        ReplayRequested?.Invoke(this, EventArgs.Empty);
        OnReplay?.Invoke();
        if (!_begun)
        {
            return;
        }
        _player.Retarget(Target, EffectiveMotionLevel);
        _player.Replay(EffectiveMotionLevel);
        Drive();
    }

    /// <summary>Toggles internal play/pause without rebuilding the DOM.</summary>
    public void TogglePlayPause()
    {
        _userPaused = !_userPaused;
        if (!_userPaused)
        {
            _scrubOverride = null;
            if (_begun)
            {
                _player.Retarget(Target, EffectiveMotionLevel);
            }
        }
        Drive();
    }

    /// <summary>Scrubs directly to <paramref name="progress"/> in [0, 1] and holds cleanly with zero DOM rebuilds.</summary>
    public void ScrubTo(double progress)
    {
        double clamped = Math.Clamp(progress, 0.0, 1.0);
        _scrubOverride = clamped;
        _player.ScrubTo(clamped);
        Sync(force: false);
        Drive();
    }

    /// <summary>Clears any interactively drawn freehand sketch strokes and repaints the canvas.</summary>
    public void ClearFreehandStrokes()
    {
        if (_canvas.FreehandStrokes.Count == 0) return;
        _canvas.FreehandStrokes.Clear();
        _activeFreehandStroke = null;
        InvalidateCanvas();
    }

    /// <summary>Deterministically advances the animation by <paramref name="dt"/> seconds (frame loop &amp; tests).</summary>
    internal bool Step(double dt)
    {
        dt = Math.Clamp(dt, 0.0, 0.1);
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            if (_player.IsMoving)
            {
                _player.Land();
                Sync(force: false);
            }
            return false;
        }

        bool playerMoving = _player.IsMoving && _player.Step(dt, motion);
        bool stageNeeds = _stageRenderer.Advance(dt);
        Sync(force: false);
        if (stageNeeds || _stageRenderer.IsCrossfading)
        {
            InvalidateStage();
        }
        return playerMoving || stageNeeds;
    }

    // ------------------------------------------------------------------ Lifecycle

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private SketchToImageLabels EffectiveLabels =>
        _labelsOverride ?? SketchToImageLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private bool EffectivelyPaused => IsPaused || !AutoPlay || _userPaused;

    private double? EffectiveCompareSplit => _compareSplitInternal ?? CompareSplit;

    /// <summary>Where the app sends the painting; null loops on its own. An empty card rests on blank paper.</summary>
    private double? Target
        => _scrubOverride
        ?? _progress
        ?? (Status is { } status ? SketchToImageTimeline.EndOf(status) : IsEmpty ? 0.0 : null);

    // Preserve the distinction between an unset option and its resolved value.
    // In particular, copying CanvasHeight would pin the intrinsic desktop height
    // on the first stage change, stretching the paper in narrower layouts.
    protected override void AdoptProps(Component other)
    {
        var next = (SketchToImage)other;
        Status = next.Status;
        _progress = next._progress;
        Duration = next.Duration;
        _isLooping = next._isLooping;
        AutoPlay = next.AutoPlay;
        IsPaused = next.IsPaused;
        Size = next.Size;
        Tone = next.Tone;
        _promptExplicit = next._promptExplicit;
        _prompt = next._prompt;
        _sceneExplicit = next._sceneExplicit;
        _scene = next._scene;
        Image = next.Image;
        ShowScanSweep = next.ShowScanSweep;
        _canvasWidthOverride = next._canvasWidthOverride;
        _canvasHeightOverride = next._canvasHeightOverride;
        ShowsReplay = next.ShowsReplay;
        ShowsPlayToggle = next.ShowsPlayToggle;
        InteractiveScrub = next.InteractiveScrub;
        AllowFreehandSketch = next.AllowFreehandSketch;
        CompareSplit = next.CompareSplit;
        _labelsOverride = next._labelsOverride;
        MotionLevelOverride = next.MotionLevelOverride;
        OnStageChanged = next.OnStageChanged;
        OnReplay = next.OnReplay;
        OnCompleted = next.OnCompleted;
        OnCompareSplitChanged = next.OnCompareSplitChanged;
        OnReady = next.OnReady;
        Class = next.Class;
        Rest = next.Rest;
    }

    protected override void OnMount()
    {
        _tokens = ArcThemeManager.PeekTokens();
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        ApplyScene();
        if (!_begun)
        {
            _begun = true;
            _player.Duration = Math.Max(0.05, Duration.TotalSeconds);
            _player.Loops = _isLooping;
            _player.Begin(Target, EffectiveMotionLevel);
            if (!_player.IsControlled && _player.IsMoving)
            {
                Announce(EffectiveLabels.LoopingAnnouncement);
            }
            Sync(force: true);
        }
        Drive();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _canvas.ReleasePasses();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        _isScrubDragging = false;
        _isCompareDragging = false;
        _isFreehandDrawing = false;
        _activeFreehandStroke = null;
    }

    protected override Node Build()
    {
        BuildCount++;
        _ = _labelsOverride is null ? SketchToImageLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var tokens = ArcThemeManager.Tokens;
        _tokens = tokens;

        // Sync CompareSplit prop override when prop changes externally.
        if (_lastPropCompareSplit != CompareSplit)
        {
            _lastPropCompareSplit = CompareSplit;
            _compareSplitInternal = CompareSplit;
        }

        // Sync scene & player when props change after mount.
        ApplyScene();
        _player.Duration = Math.Max(0.05, Duration.TotalSeconds);
        bool wasLooping = _player.Loops;
        _player.Loops = _isLooping;

        if (_begun)
        {
            if (_progress is not null || Status is not null)
            {
                _scrubOverride = null;
            }
            var motion = EffectiveMotionLevel;
            _player.Retarget(Target, motion);
            if (_isLooping && !wasLooping && !_player.IsControlled && !_player.IsMoving && _player.T >= 1.0
                && motion == ArcMotionLevel.Full)
            {
                _player.Replay(ArcMotionLevel.Full);
            }
            Sync(force: true);
            Drive();
        }
        else
        {
            // Prepare initial pre-mount visual state so first paint is accurate immediately.
            _player.Begin(Target, EffectiveMotionLevel);
            SyncPreMount();
        }

        var layoutSpec = (Size, _canvasWidthOverride, _canvasHeightOverride);
        if (layoutSpec != _lastLayoutSpec)
        {
            _lastLayoutSpec = layoutSpec;
            _canvasLayoutVersion++;
        }

        _canvasPaintVersion++;
        _progressPaintVersion++;
        _stagePaintVersion++;
        _percentPaintVersion++;

        var labels = EffectiveLabels;
        bool small = Size == ControlSize.Small;
        float maxWidth = _canvasWidthOverride is { } cw
            ? cw + SketchToImageToken.HorizontalChromeFor(Size)
            : SketchToImageToken.MaxWidthFor(Size);
        bool compact = small || (_canvasWidthOverride is { } wOv && (wOv + SketchToImageToken.HorizontalChromeFor(Size)) < SketchToImageToken.CompactWidth) || _isCompactWidth;

        var stageForAttributes = _begun ? _stage : ComputeCurrentStage();
        bool busyForAttributes = stageForAttributes is SketchToImageStatus.Sketching or SketchToImageStatus.Blocking or SketchToImageStatus.Refining;

        // 1. Canvas surface (3:2 fixed aspect ratio, 6-layer retained renderer)
        var canvasSurface = new DrawingSurface(_paintCanvas)
        {
            Ref = _canvasRef,
            Measure = _measureCanvas,
            OnContentBoxChanged = _onCanvasBoxChanged,
            PaintVersion = _canvasPaintVersion,
            LayoutVersion = _canvasLayoutVersion,
            ClipToBounds = true,
            Role = Role.Image,
            AriaLabel = ComputeCanvasName(stageForAttributes),
            Class = AllowFreehandSketch
                ? "block w-full rounded-[12px] cursor-crosshair select-none"
                : EffectiveCompareSplit.HasValue
                    ? "block w-full rounded-[12px] cursor-ew-resize select-none"
                    : "block w-full rounded-[12px] select-none",
            OnPointerDown = HandleCanvasPointerDown,
            OnPointerMove = HandleCanvasPointerMove,
            OnPointerUp = HandleCanvasPointerUp,
            OnPointerLeave = HandleCanvasPointerUp,
        };
        canvasSurface.Attributes["data-slot"] = "arc-sketch-to-image-canvas";

        // 2. Thin 2px progress line (with comfortable 12px hit area for interactive scrubbing)
        var progressSurface = new DrawingSurface(_paintProgress)
        {
            Ref = _progressRef,
            Height = 12f,
            PaintVersion = _progressPaintVersion,
            ClipToBounds = false,
            Role = Role.ProgressBar,
            AriaLabel = labels.Progress,
            Class = InteractiveScrub ? "block w-full cursor-pointer select-none" : "block w-full pointer-events-none select-none",
            Style = "margin-top: 7px; margin-bottom: 5px; height: 12px;",
            OnPointerEnter = HandleProgressPointerEnter,
            OnPointerLeave = HandleProgressPointerLeave,
            OnPointerDown = HandleProgressPointerDown,
            OnPointerMove = HandleProgressPointerMove,
            OnPointerUp = HandleProgressPointerUp,
        };
        progressSurface.Attributes["data-slot"] = "arc-sketch-to-image-progress";
        progressSurface.Attributes["aria-valuemin"] = "0";
        progressSurface.Attributes["aria-valuemax"] = "100";
        progressSurface.Attributes["aria-valuenow"] = Math.Clamp(_shownPercent < 0 ? 0 : _shownPercent, 0, 100).ToString(CultureInfo.InvariantCulture);

        // 3. Stage label surface (16px icon + crossfading shimmering word, 0 DOM rebuilds)
        var stageSurface = new DrawingSurface(_paintStage)
        {
            Ref = _stageRef,
            Height = SketchToImageToken.StageLineHeight,
            PaintVersion = _stagePaintVersion,
            ClipToBounds = false,
            Class = "block w-full pointer-events-none select-none",
            Style = FormattableString.Invariant($"height: {SketchToImageToken.StageLineHeight:0}px;"),
        };
        stageSurface.Attributes["data-slot"] = "arc-sketch-to-image-stage";
        stageSurface.Attributes["data-stage"] = StageKey(stageForAttributes);
        stageSurface.Attributes["data-glyph"] = SketchToImageStageRenderer.GlyphKeyOf(stageForAttributes);

        var leftColChildren = new NodeList(2) { stageSurface };
        string? promptText = Prompt;
        if (!string.IsNullOrEmpty(promptText))
        {
            var promptEl = new UIText(promptText)
            {
                Class = "block truncate text-muted select-none",
                Style = FormattableString.Invariant(
                    $"font-size: {SketchToImageToken.PromptFontSize:0}px; line-height: {SketchToImageToken.PromptLineHeight:0}px;"),
            };
            promptEl.Attributes["data-slot"] = "arc-sketch-to-image-prompt";
            promptEl.Attributes["title"] = promptText;
            leftColChildren.Add(promptEl);
        }

        var leftCol = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col justify-center overflow-hidden",
            Style = FormattableString.Invariant($"gap: {SketchToImageToken.CaptionLineGap:0}px;"),
            Children = leftColChildren,
        };

        // 4. Right-aligned fixed 40px tabular percent surface (0 DOM rebuilds)
        var percentSurface = new DrawingSurface(_paintPercent)
        {
            Ref = _percentRef,
            Width = SketchToImageToken.PercentWidth,
            Height = SketchToImageToken.StageLineHeight,
            PaintVersion = _percentPaintVersion,
            ClipToBounds = false,
            Class = "block shrink-0 pointer-events-none select-none",
            Style = FormattableString.Invariant(
                $"width: {SketchToImageToken.PercentWidth:0}px; height: {SketchToImageToken.StageLineHeight:0}px;"),
        };
        percentSurface.Attributes["data-slot"] = "arc-sketch-to-image-percent";
        percentSurface.Attributes["aria-hidden"] = "true";
        percentSurface.Attributes["data-percent"] = _percentRenderer.Text;

        var captionChildren = new NodeList(4) { leftCol, percentSurface };

        // Optional Play/Pause toggle (backward-compatible slot)
        if (ShowsPlayToggle)
        {
            bool playing = !EffectivelyPaused;
            var toggleBtn = new UIButton
            {
                Class = "inline-flex shrink-0 items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = FormattableString.Invariant($"width: {SketchToImageToken.ReplayHeight:0}px; height: {SketchToImageToken.ReplayHeight:0}px;"),
                OnClick = _ => TogglePlayPause(),
                Children = [ArcSpecialAiParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-3.5 shrink-0 pointer-events-none")],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-label"] = playing ? labels.PauseName : labels.PlayName;
            toggleBtn.Attributes["data-slot"] = "arc-sketch-to-image-toggle";
            captionChildren.Add(toggleBtn);
        }

        // 5. Replay button (Ghost pill, 28px high, icon-only in Small / < 400px)
        if (ShowsReplay)
        {
            var replayText = new Span(labels.Replay)
            {
                Ref = _replayTextRef,
                Class = "text-xs font-medium leading-none",
                Style = compact ? "display: none;" : null,
            };
            replayText.Attributes["data-slot"] = "arc-sketch-to-image-replay-text";

            var replayBtn = new UIButton
            {
                Ref = _replayRef,
                Class = "inline-flex shrink-0 items-center justify-center gap-1.5 rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = FormattableString.Invariant(
                    $"height: {SketchToImageToken.ReplayHeight:0}px; padding-left: {(compact ? SketchToImageToken.ReplayIconPaddingX : SketchToImageToken.ReplayPaddingX):0}px; padding-right: {(compact ? SketchToImageToken.ReplayIconPaddingX : SketchToImageToken.ReplayPaddingX):0}px;"),
                OnClick = _ => Replay(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none"),
                    replayText,
                ],
            };
            replayBtn.Attributes["type"] = "button";
            replayBtn.Attributes["aria-label"] = labels.ReplayName;
            replayBtn.Attributes["data-slot"] = "arc-sketch-to-image-replay";
            captionChildren.Add(replayBtn);
        }

        var captionRow = new Div
        {
            Class = "flex items-center w-full",
            Style = FormattableString.Invariant($"gap: {SketchToImageToken.CaptionGap:0}px;"),
            Children = captionChildren,
        };

        // 6. Polite live-region announcer (sr-only, updated via SetAttributeOverride)
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only pointer-events-none",
            Style = "position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap;",
        };
        announcer.Attributes["data-slot"] = "arc-sketch-to-image-announcer";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        if (_announcements.Count > 0)
        {
            announcer.Attributes["aria-label"] = _announcements[^1];
        }

        string cardPadding = small
            ? FormattableString.Invariant($"{SketchToImageToken.CardPaddingTopSM:0}px {SketchToImageToken.CardPaddingSidesSM:0}px {SketchToImageToken.CardPaddingBottomSM:0}px")
            : FormattableString.Invariant($"{SketchToImageToken.CardPaddingTop:0}px {SketchToImageToken.CardPaddingSides:0}px {SketchToImageToken.CardPaddingBottom:0}px");

        string cardStyle = _canvasWidthOverride.HasValue
            ? FormattableString.Invariant($"width: {maxWidth:0.##}px; max-width: 100%; border-radius: {SketchToImageToken.CardCornerRadius:0}px; padding: {cardPadding};")
            : FormattableString.Invariant($"width: 100%; max-width: {maxWidth:0.##}px; border-radius: {SketchToImageToken.CardCornerRadius:0}px; padding: {cardPadding};");

        var root = new Div
        {
            Ref = _rootRef,
            Style = cardStyle,
            Children = [canvasSurface, progressSurface, captionRow, announcer],
        };
        root.Attributes["data-stage"] = StageKey(stageForAttributes);
        root.Attributes["data-tone"] = Tone == SketchToImageTone.Neutral ? "neutral" : "accent";
        root.Attributes["data-size"] = SizeKey(Size);
        root.Attributes["data-busy"] = busyForAttributes ? "true" : "false";
        root.Attributes["data-compact"] = compact ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-sketch-to-image",
            "flex flex-col border border-border bg-surface text-foreground shadow-resting box-border",
            Class,
            Rest);
    }

    // ------------------------------------------------------------------ Scene, Sync & Frame Loop

    private void ApplyScene()
    {
        var scene = Scene ?? s_blank;
        if (_prepared is null || !ReferenceEquals(_prepared.Scene, scene))
        {
            _prepared = SketchToImagePrepared.From(scene);
        }
        _canvas.SetScene(_prepared, Image);
        _canvas.ShowScanSweep = ShowScanSweep;
    }

    private SketchToImageStatus ComputeCurrentStage()
    {
        bool heading = _player.Target > 0.0 && _player.Phase == SketchToImagePhase.Play;
        return SketchToImageTimeline.StageAt(_player.T, heading);
    }

    private void SyncPreMount()
    {
        var labels = EffectiveLabels;
        _canvas.Show(_player.T, _player.Fade);
        double progress = _player.Progress;
        _progressRenderer.Fraction = progress;
        int percent = (int)Math.Round(progress * 100.0);
        _shownPercent = percent;
        _percentRenderer.Text = labels.Percent(percent);
        var initialStage = ComputeCurrentStage();
        bool busy = initialStage is SketchToImageStatus.Sketching or SketchToImageStatus.Blocking or SketchToImageStatus.Refining;
        _stageRenderer.Configure(initialStage, labels.Of(initialStage), busy, EffectiveMotionLevel, mounted: false);
    }

    private void Sync(bool force)
    {
        var labels = EffectiveLabels;

        bool canvasChanged = _canvas.Show(_player.T, _player.Fade);
        if (canvasChanged || force)
        {
            InvalidateCanvas();
        }

        double progress = _player.Progress;
        bool progressChanged = Math.Abs(progress - _progressRenderer.Fraction) > 1e-6;
        if (progressChanged || force)
        {
            _progressRenderer.Fraction = progress;
            InvalidateProgress();
        }

        int percent = (int)Math.Round(progress * 100.0);
        if (percent != _shownPercent || force)
        {
            _shownPercent = percent;
            string formatted = labels.Percent(percent);
            _percentRenderer.Text = formatted;
            InvalidatePercent();
            _percentRef.Current?.SetAttributeOverride("data-percent", formatted);
            _progressRef.Current?.SetAttributeOverride("aria-valuenow", percent.ToString(CultureInfo.InvariantCulture));
        }

        bool heading = _player.Target > 0.0 && _player.Phase == SketchToImagePhase.Play;
        var nextStage = SketchToImageTimeline.StageAt(_player.T, heading);
        bool stageChanged = nextStage != _stage;
        if (stageChanged || force)
        {
            var previous = _stage;
            _stage = nextStage;
            bool busy = IsBusy;
            string stageText = labels.Of(nextStage);
            _stageRenderer.Configure(nextStage, stageText, busy, EffectiveMotionLevel, mounted: IsMounted);
            InvalidateStage();

            string stageKey = StageKey(nextStage);
            _rootRef.Current?.SetAttributeOverride("data-stage", stageKey);
            _rootRef.Current?.SetAttributeOverride("data-busy", busy ? "true" : "false");
            _stageRef.Current?.SetAttributeOverride("data-stage", stageKey);
            _stageRef.Current?.SetAttributeOverride("data-glyph", SketchToImageStageRenderer.GlyphKeyOf(nextStage));
            _canvasRef.Current?.SetAttributeOverride("aria-label", ComputeCanvasName());

            if (stageChanged && _begun)
            {
                OnStageChanged?.Invoke(nextStage);
                StageChanged?.Invoke(this, new SketchToImageStageChangedEventArgs(nextStage, previous));
                if (_player.IsControlled)
                {
                    Announce(labels.StageAnnouncement(stageText));
                }
            }
        }
    }

    private void Drive()
    {
        var motion = EffectiveMotionLevel;
        if (_player.IsMoving && motion == ArcMotionLevel.Off)
        {
            _player.Land();
        }
        Sync(force: false);

        if (!ShouldRunLoop())
        {
            StopLoop();
            return;
        }
        if (_timer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private bool ShouldRunLoop()
    {
        if (!IsMounted || EffectivelyPaused || Root?.Clock is null)
        {
            return false;
        }
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            return false;
        }
        return _player.IsMoving || _stageRenderer.NeedsFrames();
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
        if (!ShouldRunLoop() || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _timer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && (!_player.IsControlled || !_player.IsMoving) &&
            (_viewport ??= new(_rootRef, Drive)).WaitIfHidden(Root))
            return;

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (dt <= 0.0001 || dt > 0.2)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        Step(dt);

        if (ShouldRunLoop())
        {
            _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
    }

    private void HandleThemeChanged(ArcThemeState next)
    {
        if (!IsMounted) return;
        _tokens = ArcThemeManager.PeekTokens();
        if (EffectiveMotionLevel == ArcMotionLevel.Off && _player.IsMoving)
        {
            _player.Land();
        }
        Sync(force: true);
        Drive();
    }

    private void OnPlayerCompleted()
    {
        OnCompleted?.Invoke();
        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _announcements.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private string ComputeCanvasName() => ComputeCanvasName(_stage);

    private string ComputeCanvasName(SketchToImageStatus stage)
    {
        var labels = EffectiveLabels;
        string? alt = Scene?.Alt;
        if (string.IsNullOrEmpty(alt))
        {
            return labels.Of(stage);
        }
        return stage == SketchToImageStatus.Done
            ? alt
            : labels.CanvasName(labels.Of(stage), alt);
    }

    // ------------------------------------------------------------------ Measure & Paint Callbacks

    private Size MeasureCanvas(DrawingSurfaceMeasureContext ctx)
    {
        float width;
        if (_canvasWidthOverride is { } explicitW)
        {
            width = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
                ? MathF.Min(explicitW, ctx.AvailableWidth)
                : explicitW;
        }
        else if (float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f)
        {
            width = ctx.AvailableWidth;
        }
        else
        {
            width = DefaultCanvasWidthFor(Size);
        }

        float height = _canvasHeightOverride is { } explicitH
            ? explicitH
            : width * (float)(SketchToImageScene.CanvasHeight / SketchToImageScene.CanvasWidth);

        return new Size(MathF.Max(1f, width), MathF.Max(1f, height));
    }

    private void HandleCanvasBoxChanged(Rect box, float scale)
    {
        float estimatedCardWidth = box.Width + SketchToImageToken.HorizontalChromeFor(Size);
        bool nextCompact = Size == ControlSize.Small || (estimatedCardWidth > 1f && estimatedCardWidth < SketchToImageToken.CompactWidth);
        if (nextCompact == _isCompactWidth)
        {
            return;
        }
        _isCompactWidth = nextCompact;
        _rootRef.Current?.SetAttributeOverride("data-compact", IsCompact ? "true" : "false");
        _replayTextRef.Current?.SetStyleOverride("display", IsCompact ? "none" : null);
        if (_replayRef.Current is { } replayEl)
        {
            string px = FormattableString.Invariant($"{(IsCompact ? SketchToImageToken.ReplayIconPaddingX : SketchToImageToken.ReplayPaddingX):0}px");
            replayEl.SetStyleOverride("padding-left", px);
            replayEl.SetStyleOverride("padding-right", px);
        }
    }

    private void PaintCanvasSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        _canvas.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            tokens,
            Tone,
            SketchToImageToken.PencilWidthFor(Size),
            SketchToImageToken.TipSize,
            EffectiveMotionLevel == ArcMotionLevel.Full,
            EffectiveCompareSplit);
    }

    private void PaintProgressSurface(DrawingSurfacePaintContext ctx)
    {
        _progressRenderer.Paint(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), Tone, InteractiveScrub);
    }

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        _stageRenderer.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, ArcThemeManager.PeekTokens(), Tone);
    }

    private void PaintPercentSurface(DrawingSurfacePaintContext ctx)
    {
        _percentRenderer.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, ArcThemeManager.PeekTokens());
    }

    private void InvalidateCanvas()
    {
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateProgress()
    {
        (_progressRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateStage()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidatePercent()
    {
        (_percentRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Interactive Scrub, Compare & Freehand Input

    private void HandleProgressPointerEnter(PointerEvent e)
    {
        if (!InteractiveScrub) return;
        _progressRenderer.IsHovered = true;
        InvalidateProgress();
    }

    private void HandleProgressPointerLeave(PointerEvent e)
    {
        if (!InteractiveScrub) return;
        _progressRenderer.IsHovered = false;
        _progressRenderer.IsScrubbing = false;
        _isScrubDragging = false;
        InvalidateProgress();
    }

    private void HandleProgressPointerDown(PointerEvent e)
    {
        if (!InteractiveScrub) return;
        _isScrubDragging = true;
        _progressRenderer.IsScrubbing = true;
        ScrubFromClientX(e.Position.X);
    }

    private void HandleProgressPointerMove(PointerEvent e)
    {
        if (!_isScrubDragging || !InteractiveScrub) return;
        ScrubFromClientX(e.Position.X);
    }

    private void HandleProgressPointerUp(PointerEvent e)
    {
        if (!_isScrubDragging) return;
        _isScrubDragging = false;
        _progressRenderer.IsScrubbing = false;
        InvalidateProgress();
    }

    private void ScrubFromClientX(float clientX)
    {
        if (_progressRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f) return;
        double frac = Math.Clamp((clientX - rect.Left) / rect.Width, 0.0, 1.0);
        ScrubTo(frac);
    }

    private void HandleCanvasPointerDown(PointerEvent e)
    {
        if (EffectiveCompareSplit.HasValue)
        {
            _isCompareDragging = true;
            UpdateCompareFromClientX(e.Position.X);
            return;
        }
        if (AllowFreehandSketch)
        {
            if (TryMapToCanvasPoint(e.Position, out var pt))
            {
                _isFreehandDrawing = true;
                _activeFreehandStroke = [pt];
                _canvas.FreehandStrokes.Add(_activeFreehandStroke);
                InvalidateCanvas();
            }
        }
    }

    private void HandleCanvasPointerMove(PointerEvent e)
    {
        if (_isCompareDragging && EffectiveCompareSplit.HasValue)
        {
            UpdateCompareFromClientX(e.Position.X);
            return;
        }
        if (_isFreehandDrawing && _activeFreehandStroke is not null)
        {
            if (TryMapToCanvasPoint(e.Position, out var pt))
            {
                var prev = _activeFreehandStroke[^1];
                float dx = pt.X - prev.X;
                float dy = pt.Y - prev.Y;
                if (dx * dx + dy * dy >= 2.25f)
                {
                    _activeFreehandStroke.Add(pt);
                    InvalidateCanvas();
                }
            }
        }
    }

    private void HandleCanvasPointerUp(PointerEvent e)
    {
        _isCompareDragging = false;
        _isFreehandDrawing = false;
        _activeFreehandStroke = null;
    }

    private void UpdateCompareFromClientX(float clientX)
    {
        if (_canvasRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f) return;
        double split = Math.Clamp((clientX - rect.Left) / rect.Width, 0.0, 1.0);
        _compareSplitInternal = split;
        InvalidateCanvas();
        OnCompareSplitChanged?.Invoke(split);
    }

    private bool TryMapToCanvasPoint(Point clientPoint, out Point canvasPoint)
    {
        canvasPoint = default;
        if (_canvasRef.Current is not { } el) return false;
        var rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f || rect.Height <= 1f) return false;
        float nx = Math.Clamp((clientPoint.X - rect.Left) / rect.Width, 0f, 1f);
        float ny = Math.Clamp((clientPoint.Y - rect.Top) / rect.Height, 0f, 1f);
        canvasPoint = new Point(nx * (float)SketchToImageScene.CanvasWidth, ny * (float)SketchToImageScene.CanvasHeight);
        return true;
    }

    // ------------------------------------------------------------------ Helpers

    private static float DefaultCanvasWidthFor(ControlSize size)
        => SketchToImageToken.MaxWidthFor(size) - SketchToImageToken.HorizontalChromeFor(size);

    private static string StageKey(SketchToImageStatus stage) => stage switch
    {
        SketchToImageStatus.Sketching => "sketching",
        SketchToImageStatus.Blocking => "blocking",
        SketchToImageStatus.Refining => "refining",
        SketchToImageStatus.Done => "done",
        _ => "idle",
    };

    private static string SizeKey(ControlSize size) => size switch
    {
        ControlSize.Small => "small",
        ControlSize.Large => "large",
        _ => "medium",
    };
}
