using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arguments of <see cref="Illustration.StepChanged"/>.</summary>
public sealed class IllustrationStepChangedEventArgs(int step, string caption) : EventArgs
{
    /// <summary>The step now shown (0-based).</summary>
    public int Step { get; } = step;

    /// <summary>The caption of the step.</summary>
    public string Caption { get; } = caption;
}

/// <summary>Theme-reactive color palette passed to custom <see cref="Illustration.OnPaint"/> scenes.</summary>
public readonly record struct IllustrationPalette(
    Color Background,
    Color Surface,
    Color SurfaceMuted,
    Color Border,
    Color BorderStrong,
    Color Ink,
    Color Secondary,
    Color Muted,
    Color Accent,
    Color AccentSubtle,
    Color Success,
    Color SuccessSubtle,
    Color Warning,
    Color WarningSubtle,
    Color Danger,
    Color DangerSubtle,
    Color Series1,
    Color Series2,
    Color Series3,
    Color Series4)
{
    public static IllustrationPalette FromTokens(ArcDesignTokens t) => new(
        t.Background,
        t.Surface,
        t.SurfaceMuted,
        t.Border,
        t.BorderStrong,
        t.Foreground,
        t.TextSecondary,
        t.TextMuted,
        t.Accent,
        t.AccentSubtle,
        t.Success,
        t.SuccessSubtle,
        t.Warning,
        t.WarningSubtle,
        t.Danger,
        t.DangerSubtle,
        t.Series1,
        t.Series2,
        t.Series3,
        t.Series4);
}

/// <summary>
/// Shared framed host and retained scene-graph engine for animated Arc technical illustrations
/// (<see cref="DataFlow"/>, <see cref="MultiRegionFailover"/>, <see cref="PaymentFlow"/>, <see cref="VectorSearch"/>).
/// Can also be used directly with <see cref="OnPaint"/> for custom animated architecture diagrams.
/// Renders onto a retained two-layer <see cref="DrawingSurface"/> (cached static <see cref="DisplayList"/> +
/// zero-allocation motion layer) with zero per-frame DOM rebuilds.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timer is disposed in Component.OnUnmount.")]
public partial class Illustration : Component
{
    private const int PacketCapacity = 64;
    private const float NodeRadiusPx = 12f;
    private const float PacketSizePx = 7f;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly VectorPath s_busyArc = CreateBusyArc();
    private static readonly double[] s_speedSteps = [1.0, 2.0, 0.5];

    private Ref<Element>? _rootRef;
    private Ref<Element>? _canvasRef;
    private Ref<Element>? _captionRef;
    private Ref<Element>? _playIconRef;
    private Ref<Element>? _playBtnRef;
    private Ref<Element>? _speedBtnRef;
    private Ref<Element>? _speedSurfaceRef;
    private Ref<Element>? _badgeSurfaceRef;

    private IllustrationRendererPalette? _rendererPalette;
    private IllustrationPacket[]? _packets;
    private List<IllustrationNode>? _nodes;
    private List<IllustrationEdge>? _edges;
    private List<IllustrationGroup>? _groups;
    private List<IllustrationLabel>? _labels;
    private IllustrationScript? _script;
    private List<(double At, Action Act)>? _pending;

    // Cached default PaintScene geometry (zero per-frame CubicCurveLut / VectorPath allocations)
    private Rect _defaultSceneBounds;
    private CubicCurveLut? _defaultIn0, _defaultIn1, _defaultOut0, _defaultOut1;
    private VectorPath? _defaultInPath0, _defaultInPath1, _defaultOutPath0, _defaultOutPath1;

    // Cached live attribute state so SyncLiveAttributes skips redundant DOM writes/restyles
    private bool _attrsSynced;
    private bool _attrPlaying;
    private bool _attrPoster;
    private int _attrStep = int.MinValue;
    private double _attrSpeed = double.NaN;
    private string? _attrCaption;

    private Ref<Element> RootRef => _rootRef ??= new Ref<Element>();
    private Ref<Element> CanvasRef => _canvasRef ??= new Ref<Element>();
    private Ref<Element> CaptionRef => _captionRef ??= new Ref<Element>();
    private Ref<Element> PlayIconRef => _playIconRef ??= new Ref<Element>();
    private Ref<Element> PlayBtnRef => _playBtnRef ??= new Ref<Element>();
    private Ref<Element> SpeedBtnRef => _speedBtnRef ??= new Ref<Element>();
    private Ref<Element> SpeedSurfaceRef => _speedSurfaceRef ??= new Ref<Element>();
    private Ref<Element> BadgeSurfaceRef => _badgeSurfaceRef ??= new Ref<Element>();

    private IllustrationPacket[] Packets => _packets ??= new IllustrationPacket[PacketCapacity];
    private List<IllustrationNode> NodesList => _nodes ??= new List<IllustrationNode>();
    private List<IllustrationEdge> EdgesList => _edges ??= new List<IllustrationEdge>();
    private List<IllustrationGroup> GroupsList => _groups ??= new List<IllustrationGroup>();
    private List<IllustrationLabel> LabelsList => _labels ??= new List<IllustrationLabel>();
    private IllustrationScript ScriptInstance => _script ??= new IllustrationScript();
    private List<(double At, Action Act)> PendingList => _pending ??= new List<(double At, Action Act)>();

    private DisplayList? _staticLayerCache;
    private double _staticLayerScale = -1.0;
    private int _staticLayerPaletteVersion = -1;
    private bool _staticDirty = true;
    private bool _staticWasMoving;
    private bool _built;
    private bool _initialized;
    private bool _poster;
    private bool _isPlaying = true;
    private bool _userToggledPlay;
    private bool? _lastPropIsPlaying;
    private double _speed = 1.0;
    private bool _userSetSpeed;
    private double _time;
    private double _scriptTime;
    private float _livePhase;
    private int _step = -1;
    private string _liveCaption = string.Empty;
    private string _prevCaption = string.Empty;
    private double _captionSwapStart = double.NegativeInfinity;
    private IllustrationNode? _hovered;
    private bool _lastHitCursor;

    private Rect _stageBox;
    private double _stageScale = 1.0;
    private Vector2 _stageOffset;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickClock;
    private bool _hasLastTickClock;
    private Action? _frameTickAction;
    private Action<DrawingSurfacePaintContext>? _paintStageDelegate;
    private Action<DrawingSurfacePaintContext>? _paintCaptionDelegate;
    private Action<DrawingSurfacePaintContext>? _paintPlayGlyphDelegate;
    private Action<DrawingSurfacePaintContext>? _paintSpeedDelegate;
    private Action<DrawingSurfacePaintContext>? _paintBadgeDelegate;
    private Action<Rect, float>? _stageBoxChangedDelegate;
    private ArcDesignTokens? _lastTokens;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    private float _canvasWidth = 560f;
    private float _canvasHeight = 220f;
    private bool _hasCustomCanvasHeight;
    private double _propSpeed = 1.0;

    // ---- Public API (100% backward compatible + full official TKCode.Arc API) -----------------

    /// <summary>Header title displayed above the illustration canvas (optional).</summary>
    public string? Title { get; set; }

    /// <summary>Optional badge pill rendered next to the title.</summary>
    public string? Badge { get; set; }

    /// <summary>Optional static caption override describing the diagram (overrides step captions when set).</summary>
    public string? Caption { get; set; }

    /// <summary>Accessible name of the illustration (defaults per built-in scene).</summary>
    public string? Label { get; set; }

    /// <summary>Canvas width in logical pixels (default 560).</summary>
    public float CanvasWidth
    {
        get => _canvasWidth;
        set => _canvasWidth = value;
    }

    /// <summary>Canvas height in logical pixels (default 220 for base host; auto-scaled for built-in scenes unless explicitly set).</summary>
    public float CanvasHeight
    {
        get => _canvasHeight;
        set
        {
            _canvasHeight = value;
            _hasCustomCanvasHeight = true;
        }
    }

    /// <summary>Controlled playback state.</summary>
    public bool? IsPlaying { get; set; }

    /// <summary>Official Arc alias for pausing playback (<c>paused</c>).</summary>
    public bool? Paused { get; set; }

    /// <summary>Optional custom accent color override (defaults to the active theme accent).</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Initial uncontrolled playback state (default true).</summary>
    public bool DefaultPlaying { get; set; } = true;

    /// <summary>Invoked when playback pauses or resumes.</summary>
    public Action<bool>? IsPlayingChanged { get; set; }

    /// <summary>Playback speed multiplier (clamped to 0.25–4, default 1).</summary>
    public double Speed
    {
        get => _userSetSpeed ? _speed : _propSpeed;
        set => _propSpeed = double.IsFinite(value) ? Math.Clamp(value, 0.25, 4.0) : 1.0;
    }

    /// <summary>Shows playback controls (play/pause, replay, speed) when true (default true).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Shows the caption line under the diagram (default true, matching TKCode.Arc).</summary>
    public bool IsCaptionVisible { get; set; } = true;

    /// <summary>Shows the play / pause button (default true, matching TKCode.Arc).</summary>
    public bool IsPlaybackButtonVisible { get; set; } = true;

    /// <summary>Optional per-instance motion level override (<see cref="ArcMotionLevel.Full"/>, <see cref="ArcMotionLevel.Reduced"/>, or <see cref="ArcMotionLevel.Off"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Custom vector scene callback when using <see cref="Illustration"/> directly.</summary>
    public Action<DrawingContext, Rect, float, IllustrationPalette>? OnPaint { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The current step (0-based).</summary>
    public int Step => _step;

    /// <summary>Number of steps in one loop of the story.</summary>
    public virtual int StepCount => 1;

    /// <summary>The live caption text currently displayed (custom <see cref="Caption"/> override or active step caption).</summary>
    public string CurrentCaption => !string.IsNullOrEmpty(Caption) ? Caption! : _liveCaption;

    /// <summary>True when reduced or off motion shows the still poster frame.</summary>
    public bool IsPoster => _poster;

    /// <summary>Current effective playback state.</summary>
    public bool CurrentlyPlaying => _isPlaying;

    /// <summary>True while the animation clock timer is actively scheduled.</summary>
    public bool IsAnimating => _timer is not null;

    /// <summary>Raised when the story moves to another step.</summary>
    public event EventHandler<IllustrationStepChangedEventArgs>? StepChanged;

    /// <summary>Callback invoked when the story moves to another step.</summary>
    public Action<int, string>? OnStepChanged { get; set; }

    // ---- Diagnostic & Performance Counters ----------------------------------------------------

    /// <summary>Total number of times <see cref="Build"/> executed (must stay constant across animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Total number of times the stage <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Total number of times the cached static layer <see cref="DisplayList"/> was re-recorded.</summary>
    public int StaticLayerRebuildCount { get; private set; }

    /// <summary>Nodes in the scene graph (including hidden anchors).</summary>
    public int SceneNodeCount
    {
        get
        {
            EnsureSceneBuilt();
            return _nodes?.Count ?? 0;
        }
    }

    /// <summary>Packets currently alive in the fixed 64-slot pool.</summary>
    public int PacketCount
    {
        get
        {
            if (UseOfficialArcMode)
            {
                return OfficialPacketCount;
            }
            if (_packets is null) return 0;
            int count = 0;
            for (int i = 0; i < _packets.Length; i++)
            {
                if (_packets[i].Alive) count++;
            }
            return count;
        }
    }

    /// <summary>Current hovered node identifier, or null.</summary>
    public string? HoveredNodeId => UseOfficialArcMode ? OfficialHoveredId : _hovered?.Id;

    // ---- Public Imperative Playback API -------------------------------------------------------

    /// <summary>Resumes playback from the current frame.</summary>
    public void Play() => SetPlayingInternal(true, notify: true);

    /// <summary>Pauses playback and holds the current frame (stops <see cref="UIClock"/> immediately).</summary>
    public void Pause() => SetPlayingInternal(false, notify: true);

    /// <summary>Toggles between playing and paused.</summary>
    public void TogglePlay() => SetPlayingInternal(!_isPlaying, notify: true);

    /// <summary>Sets the runtime playback speed multiplier (0.25–4).</summary>
    public void SetSpeed(double speed)
    {
        double clamped = double.IsFinite(speed) ? Math.Clamp(speed, 0.25, 4.0) : 1.0;
        _speed = clamped;
        _userSetSpeed = true;
        SyncLiveAttributes();
        InvalidateSpeedSurface();
    }

    /// <summary>Restarts the story from step 0 and resets counters and per-run state.</summary>
    public void Restart()
    {
        if (UseOfficialArcMode)
        {
            _time = 0.0;
            _scriptTime = 0.0;
            _livePhase = 0f;
            OnOfficialRestart();
            InvalidateStage();
            InvalidateCaptionSurface();
            SyncLiveAttributes();
            return;
        }

        if (!UsesSceneGraph)
        {
            _livePhase = 0f;
            _step = 0;
            InvalidateStage();
            InvalidateCaptionSurface();
            SyncLiveAttributes();
            return;
        }

        EnsureSceneBuilt();
        ResetScene();
        _scriptTime = 0.0;
        _script?.Rewind();
        OnRestart();
        if (_poster)
        {
            ApplyPoster();
        }
        else
        {
            ScriptInstance.Advance(ref _scriptTime, 0.0);
        }
        InvalidateAllLayers();
        InvalidateCaptionSurface();
        InvalidateBadgeSurface();
        SyncLiveAttributes();
    }

    /// <summary>
    /// Deterministically advances the scene clock by <paramref name="seconds"/> (called by the 60fps loop
    /// and directly by tests for frame-exact assertions).
    /// </summary>
    public void Advance(double seconds)
    {
        if (seconds <= 0.0 || !double.IsFinite(seconds))
        {
            return;
        }

        if (UseOfficialArcMode)
        {
            if (_poster) return;
            _time += seconds;
            OnOfficialTick(seconds);
            InvalidateStage();
            SyncLiveAttributes();
            return;
        }

        if (!UsesSceneGraph)
        {
            if (_poster) return;
            _time += seconds;
            float next = (float)((_livePhase + seconds * 0.30) % 1.0);
            _livePhase = next;
            OnTick(next);
            string? cap = EffectiveCaption(next);
            if (!string.IsNullOrEmpty(cap) && !string.Equals(cap, _liveCaption, StringComparison.Ordinal))
            {
                _prevCaption = _liveCaption;
                _liveCaption = cap!;
                _captionSwapStart = _time;
                InvalidateCaptionSurface();
            }
            InvalidateStage();
            SyncLiveAttributes();
            return;
        }

        EnsureSceneBuilt();
        if (_poster)
        {
            return;
        }

        _time += seconds;
        var script = ScriptInstance;
        _livePhase = (float)((script.Length > 0.0 ? _scriptTime / script.Length : (_time * 0.15)) % 1.0);
        OnSceneTick(seconds);
        script.Advance(ref _scriptTime, seconds);
        RunPending();
        UpdatePackets();
        InvalidateAfterTick();
        SyncLiveAttributes();
    }

    // ---- Protected Compatibility Surface ------------------------------------------------------

    protected float CurrentPhase => _livePhase;

    protected virtual string SlotName => "arc-illustration";

    protected virtual string DefaultAccessibleLabel => "System illustration";

    protected virtual string EffectiveTitle => Title ?? "System illustration";

    protected virtual string? EffectiveBadge => Badge;

    protected virtual bool HasDynamicBadge => false;

    protected virtual string? DynamicBadgeText => EffectiveBadge;

    protected virtual string? EffectiveCaption(float phase) => Caption;

    protected virtual Node? BuildHeaderExtra() => null;

    protected virtual Node? BuildStageOverlay(float phase) => null;

    protected virtual Node? BuildFooterExtra(float phase) => null;

    protected virtual void OnTick(float nextPhase)
    {
    }

    protected virtual void PaintScene(DrawingContext dc, Rect bounds, float phase, IllustrationPalette palette)
    {
        if (OnPaint is not null)
        {
            OnPaint(dc, bounds, phase, palette);
            return;
        }

        // Default clean official-Arc minimalist pipeline (Sources → Transform Core → Destinations)
        float w = bounds.Width;
        float h = bounds.Height;
        float cy = bounds.Center.Y;
        float leftX = bounds.X + MathF.Max(24f, w * 0.07f);
        float cardW = MathF.Min(126f, MathF.Max(78f, w * 0.21f));
        float cardH = 42f;
        float rightX = bounds.Right - MathF.Max(24f, w * 0.07f) - cardW;
        float coreSize = MathF.Min(68f, MathF.Max(52f, h * 0.34f));
        var coreRect = new Rect(bounds.Center.X - coreSize * 0.5f, cy - coreSize * 0.5f, coreSize, coreSize);

        float spread = MathF.Min(56f, h * 0.28f);
        float y0 = cy - spread;
        float y1 = cy + spread;
        var strokeLine = IllustrationArcDrawing.GetRoundStroke(1.25f);
        var stroke1 = IllustrationArcDrawing.GetPlainStroke(1f);
        var stroke1_1 = IllustrationArcDrawing.GetPlainStroke(1.1f);
        var stroke1_25 = IllustrationArcDrawing.GetPlainStroke(1.25f);
        var stroke1_7 = IllustrationArcDrawing.GetPlainStroke(1.7f);
        var stroke2 = IllustrationArcDrawing.GetPlainStroke(2f);
        Color accent = AccentColor ?? palette.Accent;

        if (_defaultIn0 is null || _defaultSceneBounds != bounds)
        {
            _defaultSceneBounds = bounds;
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? y0 : y1;
                var p0 = new Point(leftX + cardW + 4f, y);
                var p3 = new Point(coreRect.X - 3f, cy + (i == 0 ? -10f : 10f));
                float dx = (p3.X - p0.X) * 0.52f;
                var inLut = new CubicCurveLut(p0, new Point(p0.X + dx, p0.Y), new Point(p3.X - dx, p3.Y), p3);

                var q0 = new Point(coreRect.Right + 3f, cy + (i == 0 ? -10f : 10f));
                var q3 = new Point(rightX - 4f, y);
                float dx2 = (q3.X - q0.X) * 0.52f;
                var outLut = new CubicCurveLut(q0, new Point(q0.X + dx2, q0.Y), new Point(q3.X - dx2, q3.Y), q3);

                if (i == 0)
                {
                    _defaultIn0 = inLut;
                    _defaultInPath0 = inLut.BuildFullPath();
                    _defaultOut0 = outLut;
                    _defaultOutPath0 = outLut.BuildFullPath();
                }
                else
                {
                    _defaultIn1 = inLut;
                    _defaultInPath1 = inLut.BuildFullPath();
                    _defaultOut1 = outLut;
                    _defaultOutPath1 = outLut.BuildFullPath();
                }
            }
        }

        for (int i = 0; i < 2; i++)
        {
            float y = i == 0 ? y0 : y1;
            var inLut = i == 0 ? _defaultIn0! : _defaultIn1!;
            var inPath = i == 0 ? _defaultInPath0! : _defaultInPath1!;
            var outLut = i == 0 ? _defaultOut0! : _defaultOut1!;
            var outPath = i == 0 ? _defaultOutPath0! : _defaultOutPath1!;
            var p0 = inLut.Start;
            var q3 = outLut.End;

            dc.StrokePath(inPath, palette.BorderStrong, strokeLine);
            dc.StrokePath(outPath, palette.BorderStrong, strokeLine);

            // Moving raw hollow dot on in-path, solid accent square on out-path
            float tIn = (phase + i * 0.5f) % 1f;
            if (tIn < 0.5f)
            {
                float u = IllustrationArcDrawing.EaseInOutCubic(tIn * 2f);
                inLut.DrawSubTrail(dc, MathF.Max(0f, u - 0.16f), u, Oklch.WithAlpha(palette.Ink, 0.55), 1.75f);
                var pt = inLut.SampleByFraction(u);
                dc.FillCircle(pt, 4.2f, palette.Surface);
                dc.StrokeCircle(pt, 4.2f, palette.Ink, stroke1_7);
            }
            else
            {
                float u = IllustrationArcDrawing.EaseInOutCubic((tIn - 0.5f) * 2f);
                outLut.DrawSubTrail(dc, MathF.Max(0f, u - 0.18f), u, Oklch.WithAlpha(accent, 0.72), 1.85f);
                var pt = outLut.SampleByFraction(u);
                dc.FillRoundRect(new RoundRect(new Rect(pt.X - 4.2f, pt.Y - 4.2f, 8.4f, 8.4f), 2f), accent);
            }

            // Source & destination rounded cards + ports
            var srcRect = new Rect(leftX, y - cardH * 0.5f, cardW, cardH);
            var dstRect = new Rect(rightX, y - cardH * 0.5f, cardW, cardH);
            dc.FillRoundRect(new RoundRect(srcRect, 12f), palette.Surface);
            dc.StrokeRoundRect(new RoundRect(srcRect, 12f), palette.BorderStrong, stroke1);
            dc.FillCircle(p0, 3.2f, palette.Surface);
            dc.StrokeCircle(p0, 3.2f, palette.BorderStrong, stroke1_1);

            dc.FillRoundRect(new RoundRect(dstRect, 12f), palette.Surface);
            dc.StrokeRoundRect(new RoundRect(dstRect, 12f), palette.BorderStrong, stroke1);
            dc.FillCircle(q3, 3.2f, palette.Surface);
            dc.StrokeCircle(q3, 3.2f, palette.BorderStrong, stroke1_1);

            // Mini placeholder bars inside cards
            dc.FillRoundRect(new RoundRect(new Rect(srcRect.X + 14f, srcRect.Y + 12f, cardW * 0.44f, 6f), 3f), palette.Ink);
            dc.FillRoundRect(new RoundRect(new Rect(srcRect.X + 14f, srcRect.Y + 23f, cardW * 0.62f, 4.5f), 2.25f), palette.BorderStrong);
            dc.FillRoundRect(new RoundRect(new Rect(dstRect.X + 14f, dstRect.Y + 12f, cardW * 0.48f, 6f), 3f), palette.Ink);
            dc.FillRoundRect(new RoundRect(new Rect(dstRect.X + 14f, dstRect.Y + 23f, cardW * 0.58f, 4.5f), 2.25f), palette.BorderStrong);
        }

        // Central processing core with double ring & rotating dashed circle
        dc.FillRoundRect(new RoundRect(coreRect, 16f), palette.Surface);
        dc.StrokeRoundRect(new RoundRect(coreRect, 16f), palette.BorderStrong, stroke1_25);
        dc.StrokeRoundRect(new RoundRect(coreRect.Inflate(-3f), 13.5f), palette.Border, stroke1);
        IllustrationArcDrawing.DrawEllipseOutline(
            dc,
            coreRect.Center,
            coreSize * 0.27f,
            coreSize * 0.27f,
            palette.Muted,
            1.2f,
            dashed: true,
            dashLen: 3.5f,
            gapLen: 4f,
            phaseOffset: -phase * 48f);
        dc.FillCircle(coreRect.Center, 4.5f, palette.Surface);
        dc.StrokeCircle(coreRect.Center, 4.5f, palette.Secondary, stroke2);
    }

    // ---- Official Arc Custom Stage Extension Points -------------------------------------------

    internal virtual bool UseOfficialArcMode => false;

    internal virtual bool ShowDottedBackdrop => !UseOfficialArcMode;

    internal virtual int OfficialPacketCount => 0;

    internal virtual string? OfficialHoveredId => null;

    internal virtual void OnOfficialTick(double dt)
    {
    }

    internal virtual void OnOfficialRestart()
    {
    }

    internal virtual void OnOfficialHover(Point? scenePoint)
    {
    }

    internal virtual void OnOfficialClick(Point scenePoint)
    {
    }

    internal virtual bool OnOfficialKeyDown(KeyEvent e) => false;

    internal virtual bool IsOfficialPointInteractive(Point scenePoint) => false;

    internal virtual bool RenderOfficialArcStage(DrawingContext dc, TextEngine? textEngine, Rect box, double scale) => false;

    protected Color ResolveAccent(ArcDesignTokens tokens) => AccentColor ?? tokens.Accent;

    protected void SetOfficialStep(int step, string caption) => SetStep(step, caption);

    protected void SetOfficialPhase(float phase) => _livePhase = Math.Clamp(phase, 0f, 1f);

    protected void MarkStageDirty() => InvalidateStage();

    protected void SyncExternalAttributes() => SyncLiveAttributes();

    // ---- Internal Scene Graph Extension Points for Official Subclasses ------------------------

    internal virtual bool UsesSceneGraph => false;

    internal virtual double SceneWidth => 844.0;

    internal virtual double SceneHeight => 264.0;

    internal double Now => _time;

    internal IllustrationRendererPalette RendererPalette => _rendererPalette ??= new IllustrationRendererPalette();

    internal IReadOnlyList<IllustrationNode> Nodes => NodesList;

    internal IReadOnlyList<IllustrationEdge> Edges => EdgesList;

    internal IReadOnlyList<IllustrationGroup> Groups => GroupsList;

    internal virtual void BuildScene()
    {
    }

    internal virtual void BuildScript(IllustrationScript script)
    {
    }

    internal virtual void ApplyPoster()
    {
    }

    internal virtual void OnRestart()
    {
    }

    internal virtual void OnSceneTick(double dt)
    {
    }

    internal virtual void OnPacketArrived(IllustrationEdge edge, int tag, IllustrationTone tone)
    {
    }

    internal virtual void RenderUnderlay(DrawingContext context, TextEngine? textEngine, double scale)
    {
    }

    internal virtual void RenderOverlay(DrawingContext context, TextEngine? textEngine, double scale)
    {
    }

    internal virtual void RenderMotionOverlay(DrawingContext context, TextEngine? textEngine, double scale)
    {
    }

    internal virtual bool IsMoving(double now) => false;

    internal virtual bool NeedsMotionFrame(double now) => false;

    internal virtual bool IsScenePointInteractive(Point scenePoint, IllustrationNode? hitNode) => hitNode is not null;

    internal virtual void OnSceneClick(Point scenePoint, IllustrationNode? hitNode)
    {
    }

    internal IllustrationNode AddNode(IllustrationNode node)
    {
        NodesList.Add(node);
        return node;
    }

    internal IllustrationEdge AddEdge(IllustrationEdge edge)
    {
        EdgesList.Add(edge);
        return edge;
    }

    internal IllustrationGroup AddGroup(IllustrationGroup group)
    {
        GroupsList.Add(group);
        return group;
    }

    internal IllustrationLabel AddLabel(IllustrationLabel label)
    {
        LabelsList.Add(label);
        return label;
    }

    internal void ShowBadge(IllustrationNode node, string text, IllustrationTone tone, SvgDocument? icon = null, bool below = false)
    {
        node.Badge ??= new IllustrationBadge();
        var badge = node.Badge;
        badge.Text = text;
        badge.Tone = tone;
        badge.Icon = icon;
        badge.Below = below;
        if (_poster)
        {
            badge.Visible.Jump(1.0);
        }
        else
        {
            badge.Visible.Jump(Math.Min(badge.Visible.Value(_time), 0.6));
            badge.Visible.Spring(1.0, _time, ArcMotionPresets.Snappy);
        }
        _staticDirty = true;
    }

    internal void HideBadge(IllustrationNode node)
    {
        if (node.Badge is { } badge)
        {
            badge.Visible.Tween(0.0, _time, 0.16);
            _staticDirty = true;
        }
    }

    internal bool Spawn(
        IllustrationEdge edge,
        double duration,
        IllustrationTone tone = IllustrationTone.Accent,
        bool reverse = false,
        double lane = 0.0,
        int tag = 0,
        double delay = 0.0,
        double dropAt = double.NaN,
        bool eased = false)
    {
        int index = _edges is not null ? _edges.IndexOf(edge) : -1;
        if (index < 0) return false;
        var packets = Packets;
        for (int i = 0; i < packets.Length; i++)
        {
            if (packets[i].Alive) continue;
            packets[i] = new IllustrationPacket
            {
                Alive = true,
                Edge = index,
                Start = _time + delay,
                Duration = Math.Max(0.05, duration),
                Reverse = reverse,
                Tone = tone,
                Lane = lane,
                Tag = tag,
                DroppedAt = double.NaN,
                DropAt = dropAt,
                Eased = eased,
            };
            return true;
        }
        return false;
    }

    internal void DropPackets(IllustrationEdge edge)
    {
        if (_edges is null || _packets is null) return;
        int index = _edges.IndexOf(edge);
        if (index < 0) return;
        for (int i = 0; i < _packets.Length; i++)
        {
            ref var packet = ref _packets[i];
            if (packet.Alive && packet.Edge == index && double.IsNaN(packet.DroppedAt) && packet.Start <= _time)
            {
                packet.DroppedAt = _time;
            }
            else if (packet.Alive && packet.Edge == index && packet.Start > _time)
            {
                packet.Alive = false;
            }
        }
    }

    internal void After(double seconds, Action action)
    {
        if (_poster) return;
        PendingList.Add((_time + seconds, action));
    }

    internal void CancelPending() => _pending?.Clear();

    internal void ClearPackets()
    {
        if (_packets is null) return;
        for (int i = 0; i < _packets.Length; i++)
        {
            _packets[i].Alive = false;
        }
    }

    internal void SetStep(int step, string caption)
    {
        if (step == _step && string.Equals(caption, _liveCaption, StringComparison.Ordinal))
        {
            return;
        }
        _prevCaption = _liveCaption;
        _step = step;
        _liveCaption = caption ?? string.Empty;
        _captionSwapStart = _poster ? double.NegativeInfinity : _time;
        InvalidateCaptionSurface();
        SyncLiveAttributes();
        StepChanged?.Invoke(this, new IllustrationStepChangedEventArgs(step, _liveCaption));
        OnStepChanged?.Invoke(step, _liveCaption);
    }

    internal void RebuildScene()
    {
        if (!UsesSceneGraph)
        {
            InvalidateStage();
            return;
        }

        _built = false;
        _nodes?.Clear();
        _edges?.Clear();
        _groups?.Clear();
        _labels?.Clear();
        _hovered = null;
        ClearPackets();
        EnsureSceneBuilt();
        Restart();
    }

    internal void NotifySceneMutated()
    {
        InvalidateAllLayers();
        InvalidateBadgeSurface();
        InvalidateCaptionSurface();
        SyncLiveAttributes();
    }

    // ---- Lifecycle & Build (ZERO per-frame DOM rebuilds!) -------------------------------------

    protected override void OnMount()
    {
        SyncMotionMode(forceRestart: false);
        UpdateClock();
        SyncLiveAttributes();
    }

    protected override void OnUnmount()
    {
        StopClock();
        _lastHitCursor = false;
    }

    protected virtual void SyncSubclassProps()
    {
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var effectiveMotion = ResolveEffectiveMotion();
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        // Sync controlled IsPlaying / Paused props without State writes
        bool? controlledPlaying = Paused.HasValue ? !Paused.Value : IsPlaying;
        if (controlledPlaying.HasValue)
        {
            if (_lastPropIsPlaying != controlledPlaying)
            {
                _lastPropIsPlaying = controlledPlaying;
                _isPlaying = controlledPlaying.Value;
                _userToggledPlay = false;
            }
        }
        else if (!_initialized)
        {
            _isPlaying = DefaultPlaying;
        }

        if (!_userSetSpeed)
        {
            _speed = _propSpeed;
        }

        bool motionChanged = _initialized && effectiveMotion != _lastMotionLevel;
        _lastMotionLevel = effectiveMotion;
        bool shouldPoster = effectiveMotion != ArcMotionLevel.Full;

        if (!_initialized)
        {
            _initialized = true;
            _poster = shouldPoster;
            SyncSubclassProps();
            if (UseOfficialArcMode)
            {
                OnOfficialRestart();
            }
            else if (UsesSceneGraph)
            {
                EnsureSceneBuilt();
                Restart();
            }
            else
            {
                _step = 0;
                _liveCaption = EffectiveCaption(_livePhase) ?? string.Empty;
            }
        }
        else
        {
            SyncSubclassProps();
            if (motionChanged && shouldPoster != _poster)
            {
                _poster = shouldPoster;
                if (UseOfficialArcMode)
                {
                    OnOfficialRestart();
                }
                else if (UsesSceneGraph)
                {
                    Restart();
                }
            }
        }

        if (themeChanged)
        {
            _staticDirty = true;
            _staticLayerCache = null;
        }

        bool animate = ShouldRunClock();
        UseEffect(() =>
        {
            UpdateClock();
            return StopClock;
        }, animate, _poster);

        _paintStageDelegate ??= PaintStageSurface;
        _paintCaptionDelegate ??= PaintCaptionSurface;
        _paintPlayGlyphDelegate ??= PaintPlayGlyphSurface;
        _paintSpeedDelegate ??= PaintSpeedSurface;
        _paintBadgeDelegate ??= PaintBadgeSurface;
        _stageBoxChangedDelegate ??= OnStageBoxChanged;

        float targetW = (UsesSceneGraph || UseOfficialArcMode) ? MathF.Max(320f, _canvasWidth > 0f ? _canvasWidth : (float)SceneWidth) : MathF.Max(260f, _canvasWidth);
        float targetH = ResolveStageHeight();

        // Official Arc illustrations render cleanly inside a minimalist figure container without heavy chrome
        if (UseOfficialArcMode)
        {
            var officialSurface = new DrawingSurface(_paintStageDelegate)
            {
                Ref = CanvasRef,
                Width = targetW,
                Height = targetH,
                OnContentBoxChanged = _stageBoxChangedDelegate,
                Class = "block w-full select-none",
                Style = FormattableString.Invariant($"height: {targetH:0.##}px;"),
                OnPointerMove = OnStagePointerMove,
                OnPointerLeave = OnStagePointerLeave,
                OnPointerDown = OnStagePointerDown,
            };
            officialSurface.Attributes["data-slot"] = SlotName + "-canvas";

            var officialChildren = new NodeList(3) { officialSurface };
            if (BuildFooterExtra(_livePhase) is { } officialExtra)
            {
                officialChildren.Add(officialExtra);
            }
            if (!string.IsNullOrEmpty(Caption) && IsCaptionVisible)
            {
                officialChildren.Add(new Div
                {
                    Class = "mt-2 text-center text-xs text-muted px-2",
                    Children = [new UIText(Caption!)],
                });
            }

            var officialRoot = new Div
            {
                Ref = RootRef,
                TabIndex = 0,
                Role = Role.Region,
                AriaLabel = Label ?? DefaultAccessibleLabel,
                OnKeyDown = OnRootKeyDown,
                Children = officialChildren,
            };
            officialRoot.Attributes["aria-description"] = CurrentCaption;
            officialRoot.Attributes["data-playing"] = _isPlaying ? "true" : "false";
            officialRoot.Attributes["data-poster"] = _poster ? "true" : "false";
            officialRoot.Attributes["data-step"] = Math.Max(0, _step).ToString(CultureInfo.InvariantCulture);
            officialRoot.Attributes["data-phase"] = _livePhase.ToString("0.###", CultureInfo.InvariantCulture);
            officialRoot.Attributes["data-speed"] = Speed.ToString("0.##", CultureInfo.InvariantCulture);
            officialRoot.Attributes["data-caption"] = CurrentCaption;

            return ArcParts.Style(
                officialRoot,
                SlotName,
                "flex w-full flex-col overflow-hidden rounded-surface bg-surface outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Class,
                Rest);
        }

        // ---- Header ----
        var titleNodes = new NodeList(2)
        {
            new UIText(EffectiveTitle) { Class = "text-xs font-semibold text-foreground truncate" },
        };

        if (HasDynamicBadge || !string.IsNullOrEmpty(EffectiveBadge))
        {
            if (HasDynamicBadge)
            {
                var badgeSurface = new DrawingSurface(_paintBadgeDelegate)
                {
                    Ref = BadgeSurfaceRef,
                    Width = 148f,
                    Height = 20f,
                    Class = "block shrink-0",
                    Style = "width: 148px; height: 20px;",
                };
                badgeSurface.Attributes["data-slot"] = SlotName + "-badge";
                titleNodes.Add(badgeSurface);
            }
            else
            {
                titleNodes.Add(new Span(EffectiveBadge!)
                {
                    Class = "inline-flex shrink-0 items-center rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-semibold text-accent",
                });
            }
        }

        var headerRight = new NodeList(4);
        if (BuildHeaderExtra() is { } extraHeader)
        {
            headerRight.Add(extraHeader);
        }

        if (ShowControls && IsPlaybackButtonVisible)
        {
            var speedSurface = new DrawingSurface(_paintSpeedDelegate)
            {
                Ref = SpeedSurfaceRef,
                Width = 30f,
                Height = 16f,
                Class = "block pointer-events-none",
                Style = "width: 30px; height: 16px;",
            };
            var speedBtn = new UIButton
            {
                Ref = SpeedBtnRef,
                Class = "inline-flex h-7 items-center justify-center rounded-pill border border-border bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = _poster ? "display: none;" : null,
                OnClick = _ => CycleSpeed(),
                Children = [speedSurface],
            };
            speedBtn.Attributes["type"] = "button";
            speedBtn.Attributes["aria-label"] = "Cycle playback speed";
            speedBtn.Attributes["data-slot"] = SlotName + "-speed";
            headerRight.Add(speedBtn);

            var replayBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-pill border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = _poster ? "display: none;" : null,
                OnClick = _ => Restart(),
                Children = [ArcParts.Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none")],
            };
            replayBtn.Attributes["type"] = "button";
            replayBtn.Attributes["aria-label"] = "Restart illustration";
            replayBtn.Attributes["data-slot"] = SlotName + "-replay";
            headerRight.Add(replayBtn);
        }

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-4 py-2.5",
            Children =
            [
                new Div { Class = "flex min-w-0 items-center gap-2", Children = titleNodes },
                new Div { Class = "flex items-center gap-1.5", Children = headerRight },
            ],
        };

        // ---- Main Retained DrawingSurface Stage ----
        var surface = new DrawingSurface(_paintStageDelegate)
        {
            Ref = CanvasRef,
            Width = targetW,
            Height = targetH,
            OnContentBoxChanged = _stageBoxChangedDelegate,
            Class = "block w-full select-none",
            Style = FormattableString.Invariant($"height: {targetH:0.##}px;"),
            OnPointerMove = OnStagePointerMove,
            OnPointerLeave = OnStagePointerLeave,
            OnPointerDown = OnStagePointerDown,
        };
        surface.Attributes["data-slot"] = SlotName + "-canvas";

        var stageChildren = new NodeList(2) { surface };
        if (BuildStageOverlay(_livePhase) is { } overlay)
        {
            stageChildren.Add(overlay);
        }

        var stage = new Div
        {
            Class = "relative w-full overflow-hidden",
            Children = stageChildren,
        };

        var cardChildren = new NodeList(4) { header, stage };

        if (BuildFooterExtra(_livePhase) is { } extraFooter)
        {
            cardChildren.Add(extraFooter);
        }

        // ---- Official TKCode.Arc Caption & Round Play/Pause Footer ----
        if (IsCaptionVisible || (ShowControls && IsPlaybackButtonVisible))
        {
            var footerChildren = new NodeList(2);

            if (IsCaptionVisible)
            {
                var captionSurface = new DrawingSurface(_paintCaptionDelegate)
                {
                    Ref = CaptionRef,
                    Width = 480f,
                    Height = 28f,
                    Class = "block flex-1 min-w-0",
                    Style = "height: 28px;",
                };
                captionSurface.Attributes["data-slot"] = SlotName + "-caption";
                captionSurface.Attributes["data-caption"] = CurrentCaption;
                footerChildren.Add(captionSurface);
            }

            if (ShowControls && IsPlaybackButtonVisible)
            {
                var playGlyph = new DrawingSurface(_paintPlayGlyphDelegate)
                {
                    Ref = PlayIconRef,
                    Width = 14f,
                    Height = 14f,
                    Class = "block pointer-events-none",
                    Style = "width: 14px; height: 14px;",
                };
                var playBtn = new UIButton
                {
                    Ref = PlayBtnRef,
                    Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    Style = _poster ? "display: none;" : null,
                    OnClick = _ => TogglePlay(),
                    Children = [playGlyph],
                };
                playBtn.Attributes["type"] = "button";
                playBtn.Attributes["aria-label"] = _isPlaying ? "Pause illustration" : "Play illustration";
                playBtn.Attributes["data-slot"] = SlotName + "-play-toggle";
                footerChildren.Add(playBtn);
            }

            var footer = new Div
            {
                Class = "flex items-center justify-between gap-3 border-t border-border-subtle bg-surface-muted/30 px-4 py-2",
                Children = footerChildren,
            };
            cardChildren.Add(footer);
        }

        var root = new Div
        {
            Ref = RootRef,
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = Label ?? DefaultAccessibleLabel,
            OnKeyDown = OnRootKeyDown,
            Children = cardChildren,
        };
        root.Attributes["aria-description"] = CurrentCaption;
        root.Attributes["data-playing"] = _isPlaying ? "true" : "false";
        root.Attributes["data-poster"] = _poster ? "true" : "false";
        root.Attributes["data-step"] = Math.Max(0, _step).ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-phase"] = _livePhase.ToString("0.###", CultureInfo.InvariantCulture);
        root.Attributes["data-speed"] = Speed.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["data-caption"] = CurrentCaption;

        return ArcParts.Style(
            root,
            SlotName,
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private float ResolveStageHeight()
    {
        if (_hasCustomCanvasHeight)
        {
            return MathF.Max(140f, _canvasHeight);
        }
        if (UseOfficialArcMode)
        {
            return MathF.Max(180f, (float)SceneHeight);
        }
        if (UsesSceneGraph)
        {
            return MathF.Max(180f, (float)SceneHeight + 24f);
        }
        return MathF.Max(140f, _canvasHeight);
    }

    // ---- Clock & Mode Management --------------------------------------------------------------

    private ArcMotionLevel ResolveEffectiveMotion()
        => MotionLevelOverride ?? ArcThemeManager.MotionLevel;

    private bool ShouldRunClock()
        => IsMounted && _isPlaying && !_poster && ResolveEffectiveMotion() == ArcMotionLevel.Full;

    private void SyncMotionMode(bool forceRestart)
    {
        bool shouldPoster = ResolveEffectiveMotion() != ArcMotionLevel.Full;
        if (shouldPoster != _poster || forceRestart)
        {
            _poster = shouldPoster;
            if (UseOfficialArcMode)
            {
                OnOfficialRestart();
                InvalidateStage();
            }
            else if (UsesSceneGraph)
            {
                EnsureSceneBuilt();
                Restart();
            }
            else
            {
                InvalidateStage();
            }
            UpdateClock();
            SyncLiveAttributes();
        }
    }

    private void SetPlayingInternal(bool playing, bool notify)
    {
        if (_isPlaying == playing && _userToggledPlay)
        {
            return;
        }
        _isPlaying = playing;
        _userToggledPlay = true;
        UpdateClock();
        InvalidatePlayGlyphSurface();
        if (UseOfficialArcMode)
        {
            InvalidateStage();
        }
        SyncLiveAttributes();
        if (notify)
        {
            IsPlayingChanged?.Invoke(playing);
        }
    }

    private void CycleSpeed()
    {
        double cur = Speed;
        int idx = 0;
        for (int i = 0; i < s_speedSteps.Length; i++)
        {
            if (Math.Abs(s_speedSteps[i] - cur) < 0.05)
            {
                idx = (i + 1) % s_speedSteps.Length;
                break;
            }
        }
        SetSpeed(s_speedSteps[idx]);
    }

    private void UpdateClock()
    {
        if (!ShouldRunClock() || Root?.Clock is not { } clock)
        {
            StopClock();
            return;
        }
        if (_timer is not null)
        {
            return;
        }
        _lastTickClock = clock.Now;
        _hasLastTickClock = true;
        ScheduleNextFrame(clock);
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastTickClock = false;
    }

    private void ScheduleNextFrame(UIClock clock)
    {
        _timer?.Dispose();
        _frameTickAction ??= OnFrameTick;
        _timer = clock.Schedule(s_frameInterval, _frameTickAction);
    }

    private void OnFrameTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            _hasLastTickClock = false;
            return;
        }

        // React immediately if global motion level switched to Reduced or Off
        var motion = ResolveEffectiveMotion();
        if (motion != _lastMotionLevel)
        {
            _lastMotionLevel = motion;
            SyncMotionMode(forceRestart: false);
            if (_poster)
            {
                return;
            }
        }

        if (!ShouldRunClock() || Root?.Clock is not { } clock)
        {
            _hasLastTickClock = false;
            return;
        }

        // The gallery pause switch passes Paused=false while a demo runs.
        // Respect its value above and keep external playback clocks independent.
        if (DemoViewport.Enabled && IsPlaying is null && IsPlayingChanged is null && OnStepChanged is null &&
            (_viewport ??= new(RootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        double dt = _hasLastTickClock
            ? Math.Clamp((clock.Now - _lastTickClock).TotalSeconds, 0.001, 0.1)
            : 0.016;
        _lastTickClock = clock.Now;
        _hasLastTickClock = true;

        Advance(dt * Speed);

        if (ShouldRunClock() && Root?.Clock is { } nextClock)
        {
            ScheduleNextFrame(nextClock);
        }
    }

    private void SyncLiveAttributes()
    {
        bool playing = _isPlaying;
        bool poster = _poster;
        int step = Math.Max(0, _step);
        double speed = Speed;
        string caption = CurrentCaption;

        if (_attrsSynced
            && playing == _attrPlaying
            && poster == _attrPoster
            && step == _attrStep
            && speed == _attrSpeed
            && string.Equals(caption, _attrCaption, StringComparison.Ordinal))
        {
            return;
        }

        bool first = !_attrsSynced;
        bool playingChanged = first || playing != _attrPlaying;
        bool posterChanged = first || poster != _attrPoster;
        bool stepChanged = first || step != _attrStep;
        bool speedChanged = first || speed != _attrSpeed;
        bool captionChanged = first || !string.Equals(caption, _attrCaption, StringComparison.Ordinal);

        if (_rootRef?.Current is { } root)
        {
            _attrsSynced = true;
            _attrPlaying = playing;
            _attrPoster = poster;
            _attrStep = step;
            _attrSpeed = speed;
            _attrCaption = caption;

            if (playingChanged) root.SetAttributeOverride("data-playing", playing ? "true" : "false");
            if (posterChanged) root.SetAttributeOverride("data-poster", poster ? "true" : "false");
            if (stepChanged) root.SetAttributeOverride("data-step", step.ToString(CultureInfo.InvariantCulture));
            if (speedChanged) root.SetAttributeOverride("data-speed", speed.ToString("0.##", CultureInfo.InvariantCulture));
            if (captionChanged)
            {
                root.SetAttributeOverride("data-caption", caption);
                root.SetAttributeOverride("aria-description", caption);
            }
        }
        if (captionChanged && _captionRef?.Current is { } capEl)
        {
            capEl.SetAttributeOverride("data-caption", caption);
        }
        if (_playBtnRef?.Current is { } playEl)
        {
            if (playingChanged) playEl.SetAttributeOverride("aria-label", playing ? "Pause illustration" : "Play illustration");
            if (posterChanged) playEl.SetStyleOverride("display", poster ? "none" : null);
        }
        if (posterChanged && _speedBtnRef?.Current is { } speedEl)
        {
            speedEl.SetStyleOverride("display", poster ? "none" : null);
        }
    }

    // ---- Scene Clock Internals ----------------------------------------------------------------

    private void EnsureSceneBuilt()
    {
        if (_built) return;
        _built = true;
        if (!UsesSceneGraph) return;
        BuildScene();
        var script = ScriptInstance;
        script.Clear();
        BuildScript(script);
    }

    private void RunPending()
    {
        if (_pending is null || _pending.Count == 0) return;
        while (true)
        {
            int due = -1;
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].At <= _time && (due < 0 || _pending[i].At < _pending[due].At))
                {
                    due = i;
                }
            }
            if (due < 0) return;
            var action = _pending[due].Act;
            _pending.RemoveAt(due);
            action();
        }
    }

    private void UpdatePackets()
    {
        if (_packets is null) return;
        for (int i = 0; i < _packets.Length; i++)
        {
            ref var packet = ref _packets[i];
            if (!packet.Alive) continue;

            if (!double.IsNaN(packet.DroppedAt))
            {
                if (_time - packet.DroppedAt > 0.3)
                {
                    packet.Alive = false;
                }
                continue;
            }
            if (!double.IsNaN(packet.DropAt) && _time >= packet.Start + packet.Duration * packet.DropAt)
            {
                packet.DroppedAt = packet.Start + packet.Duration * packet.DropAt;
                continue;
            }
            if (_time >= packet.Start + packet.Duration)
            {
                packet.Alive = false;
                if (_edges is not null && packet.Edge >= 0 && packet.Edge < _edges.Count)
                {
                    OnPacketArrived(_edges[packet.Edge], packet.Tag, packet.Tone);
                }
            }
        }
    }

    private void ResetScene()
    {
        ClearPackets();
        _pending?.Clear();
        if (_nodes is not null)
        {
            for (int i = 0; i < _nodes.Count; i++) _nodes[i].Reset();
        }
        if (_edges is not null)
        {
            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                e.Active.Jump(0.0);
                e.Dim.Jump(0.0);
                e.Shown.Jump(1.0);
                e.ActiveTone = IllustrationTone.Accent;
            }
        }
        if (_groups is not null)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                var g = _groups[i];
                g.SetTone(IllustrationTone.Success, _time, animate: false);
                g.Alarm.Jump(0.0);
            }
        }
        if (_hovered is { } hovered)
        {
            hovered.Emphasis.Jump(1.0);
        }
        _staticDirty = true;
    }

    private bool IsStaticMoving(double now)
    {
        if (_nodes is not null)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (n.ToneMix.IsMoving(now) || n.Emphasis.IsMoving(now) || n.Muted.IsMoving(now) ||
                    (n.Badge is { } b && b.Visible.IsMoving(now)))
                {
                    return true;
                }
            }
        }
        if (_edges is not null)
        {
            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                if (e.Active.IsMoving(now) || e.Dim.IsMoving(now) || e.Hover.IsMoving(now) || e.Shown.IsMoving(now))
                {
                    return true;
                }
            }
        }
        if (_groups is not null)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                var g = _groups[i];
                if (g.ToneMix.IsMoving(now) || g.Alarm.IsMoving(now))
                {
                    return true;
                }
            }
        }
        if (_labels is not null)
        {
            for (int i = 0; i < _labels.Count; i++)
            {
                if (_labels[i].Opacity.IsMoving(now))
                {
                    return true;
                }
            }
        }
        return IsMoving(now);
    }

    private bool TextChanged()
    {
        if (_nodes is not null)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (n.IsHidden) continue;
                if (!ReferenceEquals(n.Title, n.DrawnTitle) || !ReferenceEquals(n.Subtitle, n.DrawnSubtitle) ||
                    (n.Badge is { } b && (!ReferenceEquals(b.Text, b.DrawnText) || b.Tone != b.DrawnTone)))
                {
                    return true;
                }
            }
        }
        if (_groups is not null)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                if (!ReferenceEquals(_groups[i].Status, _groups[i].DrawnStatus))
                {
                    return true;
                }
            }
        }
        if (_labels is not null)
        {
            for (int i = 0; i < _labels.Count; i++)
            {
                if (!ReferenceEquals(_labels[i].Text, _labels[i].DrawnText))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private bool HasMotion()
    {
        if (_packets is not null)
        {
            for (int i = 0; i < _packets.Length; i++)
            {
                if (_packets[i].Alive) return true;
            }
        }
        if (_nodes is not null)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (n.IsBusy || n.Meter.IsMoving(_time)) return true;
            }
        }
        return NeedsMotionFrame(_time);
    }

    private void InvalidateAfterTick()
    {
        bool moving = IsStaticMoving(_time);
        bool staticNeedsRedraw = _staticDirty || moving || _staticWasMoving || TextChanged();
        if (staticNeedsRedraw)
        {
            _staticDirty = true;
        }
        _staticWasMoving = moving;

        if (staticNeedsRedraw || HasMotion())
        {
            InvalidateStage();
        }
        if (_time - _captionSwapStart <= 0.30)
        {
            InvalidateCaptionSurface();
        }
    }

    private void InvalidateAllLayers()
    {
        _staticDirty = true;
        InvalidateStage();
    }

    private void InvalidateStage()
        => (_canvasRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateCaptionSurface()
        => (_captionRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidatePlayGlyphSurface()
        => (_playIconRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSpeedSurface()
        => (_speedSurfaceRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();

    internal void InvalidateBadgeSurface()
        => (_badgeSurfaceRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ---- Pointer & Keyboard Input -------------------------------------------------------------

    private void OnStageBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && box.Height > 1f)
        {
            _stageBox = box;
            ComputeStageTransform(box);
        }
    }

    private void ComputeStageTransform(Rect box)
    {
        if ((!UsesSceneGraph && !UseOfficialArcMode) || box.Width <= 1f || box.Height <= 1f)
        {
            _stageScale = 1.0;
            _stageOffset = new Vector2(box.X, box.Y);
            return;
        }
        double padX = UseOfficialArcMode ? 8.0 : 16.0;
        double padY = UseOfficialArcMode ? 6.0 : 12.0;
        double availW = Math.Max(1.0, box.Width - padX * 2.0);
        double availH = Math.Max(1.0, box.Height - padY * 2.0);
        double sw = SceneWidth;
        double sh = SceneHeight;
        _stageScale = Math.Max(0.01, Math.Min(1.0, Math.Min(availW / sw, availH / sh)));
        _stageOffset = new Vector2(
            (float)(box.X + (box.Width - sw * _stageScale) * 0.5),
            (float)(box.Y + (box.Height - sh * _stageScale) * 0.5));
    }

    internal Point ToScenePoint(Point localPoint)
    {
        if (_stageScale <= 0.001) return localPoint;
        return new Point(
            (float)((localPoint.X - _stageOffset.X) / _stageScale),
            (float)((localPoint.Y - _stageOffset.Y) / _stageScale));
    }

    private IllustrationNode? HitTestNode(Point scenePoint)
    {
        if (_nodes is null) return null;
        for (int i = _nodes.Count - 1; i >= 0; i--)
        {
            if (!_nodes[i].IsHidden && _nodes[i].Bounds.Inflate(4f).Contains(scenePoint))
            {
                return _nodes[i];
            }
        }
        return null;
    }

    internal void SetHoverScenePoint(Point? scenePoint)
    {
        if (UseOfficialArcMode)
        {
            OnOfficialHover(scenePoint);
            bool officialInteractive = scenePoint is { } oPt && IsOfficialPointInteractive(oPt);
            if (officialInteractive != _lastHitCursor)
            {
                _lastHitCursor = officialInteractive;
                _canvasRef?.Current?.SetStyleOverride("cursor", officialInteractive ? "pointer" : "default");
            }
            InvalidateStage();
            return;
        }

        if (!UsesSceneGraph) return;
        EnsureSceneBuilt();

        IllustrationNode? hit = scenePoint is { } p ? HitTestNode(p) : null;
        bool interactive = scenePoint is { } pt && IsScenePointInteractive(pt, hit);
        if (interactive != _lastHitCursor)
        {
            _lastHitCursor = interactive;
            _canvasRef?.Current?.SetStyleOverride("cursor", interactive ? "pointer" : "default");
        }

        if (ReferenceEquals(hit, _hovered))
        {
            return;
        }
        _hovered?.Emphasis.Tween(0.0, _time, 0.24);
        _hovered = hit;
        hit?.Emphasis.Tween(1.0, _time, 0.16);
        if (_edges is not null)
        {
            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                bool connected = hit is not null && (ReferenceEquals(e.From, hit) || ReferenceEquals(e.To, hit));
                e.Hover.Tween(connected ? 1.0 : 0.0, _time, 0.2);
            }
        }
        if (_timer is null)
        {
            if (_nodes is not null)
            {
                for (int i = 0; i < _nodes.Count; i++) _nodes[i].Emphasis.Jump(_nodes[i].Emphasis.Target);
            }
            if (_edges is not null)
            {
                for (int i = 0; i < _edges.Count; i++) _edges[i].Hover.Jump(_edges[i].Hover.Target);
            }
        }
        InvalidateAllLayers();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        if (!UsesSceneGraph && !UseOfficialArcMode) return;
        var local = ToLocalCanvasPoint(e);
        SetHoverScenePoint(ToScenePoint(local));
    }

    private void OnStagePointerLeave(PointerEvent e)
    {
        if (!UsesSceneGraph && !UseOfficialArcMode) return;
        SetHoverScenePoint(null);
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        if (UseOfficialArcMode)
        {
            var local = ToLocalCanvasPoint(e);
            var scenePt = ToScenePoint(local);
            OnOfficialClick(scenePt);
            InvalidateStage();
            return;
        }
        if (!UsesSceneGraph) return;
        EnsureSceneBuilt();
        var local2 = ToLocalCanvasPoint(e);
        var scenePt2 = ToScenePoint(local2);
        var hit = HitTestNode(scenePt2);
        OnSceneClick(scenePt2, hit);
    }

    private Point ToLocalCanvasPoint(PointerEvent e)
    {
        if (_canvasRef?.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 0f)
            {
                return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
            }
        }
        return e.Position;
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        if (UseOfficialArcMode && OnOfficialKeyDown(e))
        {
            InvalidateStage();
            return;
        }
        if (e.Key is " " or "Space" or "Enter" || e.PhysicalKey is PhysicalKey.Space or PhysicalKey.Enter)
        {
            TogglePlay();
            e.PreventDefault();
        }
        else if (e.Key is "r" or "R" || e.PhysicalKey == PhysicalKey.KeyR)
        {
            Restart();
            e.PreventDefault();
        }
    }

    // ---- Retained Two-Layer Stage Painting ----------------------------------------------------

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        _stageBox = box;
        var tokens = ArcThemeManager.PeekTokens();
        var rendererPalette = RendererPalette;
        bool paletteChanged = rendererPalette.Capture(tokens, ctx.TextEngine);

        if (UseOfficialArcMode)
        {
            ComputeStageTransform(box);
            double oScale = _stageScale;
            var oTransform = Matrix3x2.CreateScale((float)oScale) * Matrix3x2.CreateTranslation(_stageOffset.X, _stageOffset.Y);
            dc.Save();
            dc.Transform(oTransform);
            RenderOfficialArcStage(dc, ctx.TextEngine, new Rect(0f, 0f, (float)SceneWidth, (float)SceneHeight), oScale);
            dc.Restore();
            return;
        }

        // 1. Cached dotted frame backdrop (16px grid, 0.9px dots — single DisplayList replay!)
        if (ShowDottedBackdrop)
        {
            rendererPalette.DrawDotGrid(dc, box);
        }

        if (!UsesSceneGraph)
        {
            PaintScene(dc, box, _livePhase, IllustrationPalette.FromTokens(tokens));
            return;
        }

        EnsureSceneBuilt();
        ComputeStageTransform(box);

        double scale = _stageScale;
        var sceneTransform = Matrix3x2.CreateScale((float)scale) * Matrix3x2.CreateTranslation(_stageOffset.X, _stageOffset.Y);

        // 2. Cached static layer DisplayList (groups, edges, cards, badges, readouts, underlay/overlay)
        bool scaleChanged = Math.Abs(scale - _staticLayerScale) > 0.001;
        bool needStaticRecord = _staticLayerCache is null
            || _staticDirty
            || paletteChanged
            || scaleChanged
            || _staticLayerPaletteVersion != rendererPalette.Version
            || IsStaticMoving(_time)
            || TextChanged();

        if (needStaticRecord)
        {
            _staticDirty = false;
            _staticLayerScale = scale;
            _staticLayerPaletteVersion = rendererPalette.Version;
            StaticLayerRebuildCount++;
            using var rec = new DrawingContext(4096);
            RenderStatic(rec, ctx.TextEngine, scale);
            _staticLayerCache = rec.Finish();
        }

        dc.Save();
        dc.Transform(sceneTransform);

        if (_staticLayerCache is not null && !_staticLayerCache.IsEmpty)
        {
            dc.DrawDisplayList(_staticLayerCache);
        }

        // 3. Zero-allocation motion layer (packets, busy rings, meters, subclass motion overlays)
        RenderMotion(dc, ctx.TextEngine, scale);

        dc.Restore();
    }

    private void RenderStatic(DrawingContext dc, TextEngine? textEngine, double scale)
    {
        int lod = scale < 0.5 ? 2 : scale < 0.72 ? 1 : 0;
        RenderUnderlay(dc, textEngine, scale);

        if (_groups is not null)
        {
            for (int i = 0; i < _groups.Count; i++) DrawGroup(dc, _groups[i]);
        }
        if (_edges is not null)
        {
            for (int i = 0; i < _edges.Count; i++) DrawEdge(dc, _edges[i]);
        }
        if (_groups is not null)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                DrawGroupTitle(dc, textEngine, _groups[i]);
                _groups[i].DrawnStatus = _groups[i].Status;
            }
        }
        if (_nodes is not null)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (!_nodes[i].IsHidden) DrawNode(dc, textEngine, _nodes[i], lod);
            }
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].Badge is { } badge) DrawBadge(dc, textEngine, _nodes[i], badge);
            }
        }
        if (_labels is not null)
        {
            for (int i = 0; i < _labels.Count; i++)
            {
                DrawLabel(dc, textEngine, _labels[i]);
                _labels[i].DrawnText = _labels[i].Text;
            }
        }
        RenderOverlay(dc, textEngine, scale);
    }

    private void RenderMotion(DrawingContext dc, TextEngine? textEngine, double scale)
    {
        DrawPackets(dc);
        var p = RendererPalette;

        if (_nodes is not null)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                if (node.IsHidden) continue;
                var b = node.Bounds;

                if (node.IsBusy)
                {
                    var center = scale < 0.5 || string.IsNullOrEmpty(node.Title)
                        ? b.Center
                        : new Point(b.X + 24f, b.Center.Y);
                    float angle = (float)((_time * 450.0 % 360.0) * Math.PI / 180.0);
                    dc.Save();
                    dc.Transform(Matrix3x2.CreateRotation(angle) * Matrix3x2.CreateTranslation(center.X, center.Y));
                    dc.StrokePath(s_busyArc, p.ColorOf(IllustrationInk.Accent), IllustrationRendererPalette.Stroke1_5);
                    dc.Restore();
                }

                double meter = node.Meter.Value(_time);
                if (meter >= 0.0)
                {
                    var track = new Rect(b.X + 14f, b.Bottom - 6f, MathF.Max(2f, b.Width - 28f), 2f);
                    dc.FillRoundRect(new RoundRect(track, 1f), p.ColorOf(IllustrationInk.SubtleLine));
                    float fillW = track.Width * (float)Math.Clamp(meter, 0.0, 1.0);
                    if (fillW > 0.5f)
                    {
                        dc.FillRoundRect(
                            new RoundRect(new Rect(track.X, track.Y, fillW, track.Height), 1f),
                            p.Tint(IllustrationInk.Accent, 0.7));
                    }
                }
            }
        }

        RenderMotionOverlay(dc, textEngine, scale);
    }

    private void DrawGroup(DrawingContext dc, IllustrationGroup group)
    {
        var p = RendererPalette;
        var frame = new RoundRect(group.Bounds, 16f);
        dc.FillRoundRect(frame, p.Tint(IllustrationInk.SurfaceMuted, 0.55));
        dc.StrokeRoundRect(frame, p.ColorOf(IllustrationInk.StrongLine), IllustrationRendererPalette.DashedStroke1);

        double alarm = group.Alarm.Value(_time);
        if (alarm > 0.01)
        {
            dc.FillRoundRect(frame, p.Tint(IllustrationInk.Danger, 0.06 * alarm));
        }
    }

    private void DrawGroupTitle(DrawingContext dc, TextEngine? textEngine, IllustrationGroup group)
    {
        var p = RendererPalette;
        var dot = new Point(group.Bounds.X + 16f, group.Bounds.Y + 17f);
        var title = p.GetText(textEngine, group.Title, small: true, medium: true, mono: true);
        var status = string.IsNullOrEmpty(group.Status)
            ? null
            : p.GetText(textEngine, group.Status!, small: true, medium: false, mono: false);

        float titleW = title?.Width ?? 0f;
        float titleH = title?.Height ?? 14f;
        float statusW = status?.Width ?? 0f;
        float statusH = status?.Height ?? 14f;
        float width = 9f + titleW + (status is null ? 0f : 8f + statusW);
        var backing = new Rect(dot.X - 8f, dot.Y - titleH * 0.5f - 3f, width + 14f, titleH + 6f);
        var pill = new RoundRect(backing, backing.Height * 0.5f);

        dc.FillRoundRect(pill, p.ColorOf(IllustrationInk.Surface));
        dc.FillRoundRect(pill, p.Tint(IllustrationInk.SurfaceMuted, 0.55));

        double mix = Math.Clamp(group.ToneMix.Value(_time), 0.0, 1.0);
        if (mix < 0.995)
        {
            dc.FillCircle(dot, 3.5f, p.Tint(IllustrationRendererPalette.InkOf(group.PreviousTone), 1.0 - mix));
        }
        dc.FillCircle(dot, 3.5f, p.Tint(IllustrationRendererPalette.InkOf(group.Tone), mix));

        p.DrawText(dc, title, new Point(dot.X + 9f, dot.Y - titleH * 0.5f), IllustrationInk.Secondary);
        if (status is not null)
        {
            p.DrawText(
                dc,
                status,
                new Point(dot.X + 9f + titleW + 8f, dot.Y - statusH * 0.5f),
                IllustrationRendererPalette.InkOf(group.Tone));
        }
    }

    private void DrawEdge(DrawingContext dc, IllustrationEdge edge)
    {
        var p = RendererPalette;
        double shown = Math.Clamp(edge.Shown.Value(_time), 0.0, 1.0);
        if (shown <= 0.01) return;

        double dim = Math.Clamp(edge.Dim.Value(_time), 0.0, 1.0);
        double baseAlpha = shown * (1.0 - 0.65 * dim);
        if (baseAlpha > 0.01)
        {
            dc.StrokePath(
                edge.Path,
                p.Tint(IllustrationInk.StrongLine, baseAlpha),
                IllustrationRendererPalette.GetStroke(1f, edge.IsDashed));
        }

        double active = Math.Clamp(Math.Max(edge.Active.Value(_time), edge.Hover.Value(_time)), 0.0, 1.0);
        if (active > 0.01)
        {
            dc.StrokePath(
                edge.Path,
                p.Tint(IllustrationRendererPalette.InkOf(edge.ActiveTone), shown * active),
                IllustrationRendererPalette.GetStroke(1.5f, edge.IsDashed));
        }
    }

    private void DrawPackets(DrawingContext dc)
    {
        if (_packets is null || _edges is null) return;
        var p = RendererPalette;
        const float size = PacketSizePx;

        for (int i = 0; i < _packets.Length; i++)
        {
            ref var packet = ref _packets[i];
            if (!packet.Alive || packet.Start > _time || packet.Edge < 0 || packet.Edge >= _edges.Count)
            {
                continue;
            }

            var edge = _edges[packet.Edge];
            double t;
            double opacity = 1.0;
            var ink = IllustrationRendererPalette.InkOf(packet.Tone);

            if (!double.IsNaN(packet.DroppedAt))
            {
                t = Math.Clamp((packet.DroppedAt - packet.Start) / packet.Duration, 0.0, 1.0);
                if (packet.Eased) t = IllustrationEasings.Evaluate(IllustrationEasing.InOut, t);
                opacity = 1.0 - Math.Clamp((_time - packet.DroppedAt) / 0.3, 0.0, 1.0);
                ink = IllustrationInk.Danger;
            }
            else
            {
                t = Math.Clamp((_time - packet.Start) / packet.Duration, 0.0, 1.0);
                if (packet.Eased) t = IllustrationEasings.Evaluate(IllustrationEasing.InOut, t);
            }

            double along = packet.Reverse ? 1.0 - t : t;
            var (point, direction) = edge.Sample(along);
            if (packet.Lane != 0.0)
            {
                point = new Point(
                    point.X + (float)(-direction.Y * packet.Lane),
                    point.Y + (float)(direction.X * packet.Lane));
            }

            double grow = Math.Clamp((_time - packet.Start) / 0.08, 0.0, 1.0);
            float radius = size * 0.5f * (float)(0.4 + 0.6 * grow);

            // Fade smoothly in/out at the card boundaries (motion layer paints over cards)
            opacity *= Math.Clamp(Math.Min(along, 1.0 - along) / 0.08, 0.0, 1.0);
            if (opacity <= 0.01) continue;

            // Direct alpha-modulated circles (zero PushLayer allocations!)
            dc.FillCircle(point, radius * 1.7f, p.Tint(ink, 0.14 * opacity));
            dc.FillCircle(point, radius, p.Tint(ink, opacity));
        }
    }

    private void DrawNode(DrawingContext dc, TextEngine? textEngine, IllustrationNode node, int lod)
    {
        var p = RendererPalette;
        var b = node.Bounds;
        double muted = Math.Clamp(node.Muted.Value(_time), 0.0, 1.0);
        double nodeAlpha = 1.0 - 0.55 * muted;

        bool pushedLayer = nodeAlpha < 0.995;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)nodeAlpha, BlendMode.SrcOver, b.Inflate(10f)));
        }

        double emphasis = Math.Clamp(node.Emphasis.Value(_time), 0.0, 1.0);
        if (emphasis > 0.01)
        {
            dc.FillRoundRect(
                new RoundRect(b.Inflate(4f), NodeRadiusPx + 4f),
                p.Tint(IllustrationInk.Accent, 0.14 * emphasis));
        }

        var card = new RoundRect(b, NodeRadiusPx);
        dc.DrawBoxShadow(card, p.RestingShadow);
        dc.FillRoundRect(card, p.ColorOf(IllustrationInk.Surface));
        dc.StrokeRoundRect(card, p.ColorOf(IllustrationInk.Line), IllustrationRendererPalette.Stroke1);

        double mix = Math.Clamp(node.ToneMix.Value(_time), 0.0, 1.0);
        DrawToneLayer(dc, card, node.PreviousTone, 1.0 - mix);
        DrawToneLayer(dc, card, node.Tone, mix);

        var tile = (lod == 2 || string.IsNullOrEmpty(node.Title))
            ? new Rect(b.Center.X - 14f, b.Center.Y - 14f, 28f, 28f)
            : new Rect(b.X + 10f, b.Center.Y - 14f, 28f, 28f);
        var tileRect = new RoundRect(tile, 8f);
        dc.FillRoundRect(tileRect, p.ColorOf(IllustrationInk.SurfaceMuted));
        DrawToneTile(dc, tileRect, node.PreviousTone, 1.0 - mix);
        DrawToneTile(dc, tileRect, node.Tone, mix);

        if (node.Icon is { } icon)
        {
            var glyph = new Rect(tile.Center.X - 8f, tile.Center.Y - 8f, 16f, 16f);
            p.DrawIcon(dc, icon, glyph, IllustrationRendererPalette.NodeInkOf(node.PreviousTone), 1.0 - mix);
            p.DrawIcon(dc, icon, glyph, IllustrationRendererPalette.NodeInkOf(node.Tone), mix);
        }

        if (lod < 2 && !string.IsNullOrEmpty(node.Title))
        {
            float x = tile.Right + 10f;
            double room = Math.Max(8.0, b.Right - x - 8.0);
            var title = p.GetText(textEngine, node.Title, small: false, medium: true, mono: false, maxWidth: room);
            var subtitle = lod == 0 && !string.IsNullOrEmpty(node.Subtitle)
                ? p.GetText(textEngine, node.Subtitle!, small: true, medium: false, mono: false, maxWidth: room)
                : null;
            float titleH = title?.Height ?? 15f;
            float subH = subtitle?.Height ?? 0f;
            float y = b.Center.Y - (titleH + subH) * 0.5f;
            p.DrawText(dc, title, new Point(x, y), IllustrationInk.Foreground);
            if (subtitle is not null)
            {
                p.DrawText(dc, subtitle, new Point(x, y + titleH), IllustrationInk.Muted);
            }
        }

        if (pushedLayer)
        {
            dc.PopLayer();
        }

        node.DrawnTitle = node.Title;
        node.DrawnSubtitle = node.Subtitle;
    }

    private void DrawToneLayer(DrawingContext dc, in RoundRect card, IllustrationTone tone, double amount)
    {
        if (tone == IllustrationTone.Neutral || amount <= 0.01) return;
        var ink = IllustrationRendererPalette.InkOf(tone);
        var p = RendererPalette;
        dc.FillRoundRect(card, p.Tint(ink, 0.06 * amount));
        dc.StrokeRoundRect(card, p.Tint(ink, 0.45 * amount), IllustrationRendererPalette.Stroke1);
    }

    private void DrawToneTile(DrawingContext dc, in RoundRect tile, IllustrationTone tone, double amount)
    {
        if (tone == IllustrationTone.Neutral || amount <= 0.01) return;
        dc.FillRoundRect(tile, RendererPalette.Tint(IllustrationRendererPalette.InkOf(tone), 0.14 * amount));
    }

    private void DrawBadge(DrawingContext dc, TextEngine? textEngine, IllustrationNode node, IllustrationBadge badge)
    {
        badge.DrawnText = badge.Text;
        badge.DrawnTone = badge.Tone;
        double v = badge.Visible.Value(_time);
        if (v <= 0.01) return;

        var p = RendererPalette;
        var ink = IllustrationRendererPalette.NodeInkOf(badge.Tone);
        var text = p.GetText(textEngine, badge.Text, small: true, medium: true);
        float textW = text?.Width ?? (badge.Text.Length * 6.5f);
        float textH = text?.Height ?? 14f;
        float width = 16f + textW + (badge.Icon is null ? 0f : 16f);
        const float height = 22f;
        float x = node.Bounds.Center.X - width * 0.5f;
        float y = badge.Below ? node.Bounds.Bottom + 8f : node.Bounds.Top - 8f - height;
        var rect = new Rect(x, y, width, height);

        float scale = (float)(0.6 + 0.4 * Math.Max(0.0, v));
        double alpha = Math.Clamp(v, 0.0, 1.0);
        var center = rect.Center;

        bool pushedLayer = alpha < 0.995;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)alpha, BlendMode.SrcOver, rect.Inflate(8f)));
        }
        else
        {
            dc.Save();
        }

        if (MathF.Abs(scale - 1f) > 0.002f)
        {
            dc.Transform(
                Matrix3x2.CreateTranslation(-center.X, -center.Y)
                * Matrix3x2.CreateScale(scale)
                * Matrix3x2.CreateTranslation(center.X, center.Y));
        }

        var pill = new RoundRect(rect, height * 0.5f);
        dc.FillRoundRect(pill, p.ColorOf(IllustrationInk.Raised));
        dc.StrokeRoundRect(pill, p.ColorOf(IllustrationInk.Line), IllustrationRendererPalette.Stroke1);
        if (badge.Tone != IllustrationTone.Neutral)
        {
            var toneInk = IllustrationRendererPalette.InkOf(badge.Tone);
            dc.FillRoundRect(pill, p.Tint(toneInk, 0.1));
            dc.StrokeRoundRect(pill, p.Tint(toneInk, 0.4), IllustrationRendererPalette.Stroke1);
        }

        float tx = x + 8f;
        if (badge.Icon is { } icon)
        {
            p.DrawIcon(dc, icon, new Rect(tx, y + 5f, 12f, 12f), ink);
            tx += 16f;
        }
        p.DrawText(dc, text, new Point(tx, y + (height - textH) * 0.5f), ink);

        if (pushedLayer)
        {
            dc.PopLayer();
        }
        else
        {
            dc.Restore();
        }
    }

    private void DrawLabel(DrawingContext dc, TextEngine? textEngine, IllustrationLabel label)
    {
        double opacity = Math.Clamp(label.Opacity.Value(_time), 0.0, 1.0);
        if (opacity <= 0.01 || string.IsNullOrEmpty(label.Text)) return;

        var p = RendererPalette;
        var layout = p.GetText(textEngine, label.Text, label.IsSmall, label.IsMedium, label.IsMono);
        float textW = layout?.Width ?? 0f;
        float x = label.Align switch
        {
            0 => label.Anchor.X - textW * 0.5f,
            > 0 => label.Anchor.X - textW,
            _ => label.Anchor.X,
        };
        p.DrawText(dc, layout, new Point(x, label.Anchor.Y), label.Ink, opacity);
    }

    // ---- Retained Chrome Surfaces (Caption, Play/Pause, Speed, Dynamic Badge) -----------------

    private void PaintCaptionSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        var tokens = ArcThemeManager.PeekTokens();
        var p = RendererPalette;
        p.Capture(tokens, ctx.TextEngine);

        float textX = box.X;
        // Draw compact step indicator pills when scene has multiple steps and is not in poster mode
        int steps = StepCount;
        if (UsesSceneGraph && steps > 1 && !_poster)
        {
            float cy = box.Center.Y;
            for (int i = 0; i < steps; i++)
            {
                bool active = i == _step;
                float w = active ? 14f : 5f;
                var pill = new RoundRect(new Rect(textX, cy - 2.5f, w, 5f), 2.5f);
                dc.FillRoundRect(pill, active ? tokens.Accent : tokens.BorderStrong);
                textX += w + 4f;
            }
            textX += 6f;
        }

        string current = CurrentCaption;
        double maxW = Math.Max(20.0, box.Right - textX - 4.0);
        double swapProgress = double.IsNegativeInfinity(_captionSwapStart)
            ? 1.0
            : Math.Clamp((_time - _captionSwapStart) / 0.24, 0.0, 1.0);

        if (swapProgress < 0.995 && !string.IsNullOrEmpty(_prevCaption) && !string.Equals(_prevCaption, current, StringComparison.Ordinal))
        {
            double eased = IllustrationEasings.Evaluate(IllustrationEasing.Standard, swapProgress);
            var prevLayout = p.GetText(ctx.TextEngine, _prevCaption, small: true, medium: false, mono: false, maxWidth: maxW);
            var curLayout = p.GetText(ctx.TextEngine, current, small: true, medium: false, mono: false, maxWidth: maxW);
            if (prevLayout is not null)
            {
                float py = box.Center.Y - prevLayout.Height * 0.5f - (float)(eased * 4.0);
                p.DrawText(dc, prevLayout, new Point(textX, py), IllustrationInk.Secondary, 1.0 - eased);
            }
            if (curLayout is not null)
            {
                float cy = box.Center.Y - curLayout.Height * 0.5f + (float)((1.0 - eased) * 4.0);
                p.DrawText(dc, curLayout, new Point(textX, cy), IllustrationInk.Secondary, eased);
            }
            return;
        }

        var layout = p.GetText(ctx.TextEngine, current, small: true, medium: false, mono: false, maxWidth: maxW);
        if (layout is not null)
        {
            p.DrawText(dc, layout, new Point(textX, box.Center.Y - layout.Height * 0.5f), IllustrationInk.Secondary);
        }
    }

    private void PaintPlayGlyphSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        var tokens = ArcThemeManager.PeekTokens();
        var p = RendererPalette;
        p.Capture(tokens, ctx.TextEngine);
        var glyph = _isPlaying ? ArcIcons.Pause : ArcIcons.Play;
        p.DrawIcon(dc, glyph, new Rect(box.X, box.Y, MathF.Min(box.Width, 14f), MathF.Min(box.Height, 14f)), IllustrationInk.Secondary);
    }

    private void PaintSpeedSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        var tokens = ArcThemeManager.PeekTokens();
        var p = RendererPalette;
        p.Capture(tokens, ctx.TextEngine);
        string label = Speed switch
        {
            < 0.75 => "0.5×",
            > 1.5 => "2×",
            _ => "1×",
        };
        var layout = p.GetText(ctx.TextEngine, label, small: true, medium: true, mono: true);
        if (layout is not null)
        {
            p.DrawText(
                dc,
                layout,
                new Point(box.Center.X - layout.Width * 0.5f, box.Center.Y - layout.Height * 0.5f),
                IllustrationInk.Secondary);
        }
    }

    private void PaintBadgeSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        string? text = DynamicBadgeText;
        if (string.IsNullOrEmpty(text)) return;

        var tokens = ArcThemeManager.PeekTokens();
        var p = RendererPalette;
        p.Capture(tokens, ctx.TextEngine);

        var layout = p.GetText(ctx.TextEngine, text!, small: true, medium: true, mono: true, maxWidth: box.Width - 16f);
        float textW = layout?.Width ?? MathF.Min(box.Width - 16f, text!.Length * 6.5f);
        float textH = layout?.Height ?? 12f;
        float pillW = MathF.Min(box.Width, textW + 16f);
        var pill = new RoundRect(new Rect(box.X, box.Y, pillW, box.Height), box.Height * 0.5f);

        dc.FillRoundRect(pill, tokens.AccentSubtle);
        if (layout is not null)
        {
            p.DrawText(
                dc,
                layout,
                new Point(box.X + 8f, box.Center.Y - textH * 0.5f),
                IllustrationInk.Accent);
        }
    }

    // ---- Static Helpers (100% Backward Compatible) --------------------------------------------

    protected static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);

    protected static void PaintBackgroundGrid(DrawingContext dc, Rect bounds, IllustrationPalette p)
    {
        var dotColor = new Color(p.BorderStrong.R, p.BorderStrong.G, p.BorderStrong.B, 0.35f);
        for (float y = bounds.Y + 16f; y < bounds.Bottom - 8f; y += 22f)
        {
            for (float x = bounds.X + 16f; x < bounds.Right - 8f; x += 22f)
            {
                dc.FillCircle(new Point(x, y), 1f, dotColor);
            }
        }
    }

    protected static void PaintConnector(DrawingContext dc, Point p0, Point p1, Color color, float width = 1.75f)
    {
        dc.DrawLine(p0, p1, color, new Stroke(width, StrokeCap.Round, StrokeJoin.Round));
    }

    protected static void PaintNodeBox(
        DrawingContext dc,
        Rect rect,
        Color fill,
        Color border,
        bool highlighted,
        Color highlightColor)
    {
        var rr = new RoundRect(rect, 10f);
        dc.FillRoundRect(rr, fill);
        dc.StrokeRoundRect(rr, highlighted ? highlightColor : border, new Stroke(highlighted ? 2f : 1.25f));
    }

    private static VectorPath CreateBusyArc()
    {
        // Three quarters of a 17px ring around a 28px icon tile, centered on the origin.
        const float r = 17f;
        const int segments = 18;
        var pb = new PathBuilder();
        for (int i = 0; i <= segments; i++)
        {
            double angle = (i / (double)segments) * (Math.PI * 1.5);
            float x = (float)(Math.Cos(angle) * r);
            float y = (float)(Math.Sin(angle) * r);
            if (i == 0) pb.MoveTo(new Point(x, y));
            else pb.LineTo(new Point(x, y));
        }
        return pb.ToPath();
    }
}
