using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Layout;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// An animated "AI is building your app" visual ported 1:1 from official <c>TKCode.Arc.BuildingBlocks</c> onto
/// retained <see cref="DrawingSurface"/>s driven by a single <see cref="UIClock"/> loop with zero per-frame DOM
/// rebuilds and zero per-frame heap allocations.
/// <para>
/// Six rounded blocks (nav bar, hero card with generated gradient photo, sparkline chart, avatar row with generated
/// portraits, settings row with sliding switch, and pill CTA button) fly in on a bounce-free critically damped spring
/// (0.52 s, 40 ms stagger), land as tinted placeholders, crossfade into neutral content while bars and chart lines
/// draw in, and pick up the semantic tint in a styling pass — while the status line steps through Laying out,
/// Adding components, Styling, and Ready.
/// </para>
/// <para>
/// Map your request to <see cref="Status"/>: <see cref="BuildingBlocksStatus.Building"/> while running,
/// <see cref="BuildingBlocksStatus.Done"/> when the result arrives (fast-forwarding remaining layers), or
/// <see cref="BuildingBlocksStatus.Idle"/> before the first prompt. Leave <see cref="Status"/> <see langword="null"/>
/// to play the built-in simulated build.
/// </para>
/// </summary>
public sealed partial class BuildingBlocks : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly BuildingBlocksSchedule _schedule = new();
    private readonly BuildingBlocksStage _stage = new();
    private readonly BuildingBlocksMark _mark = new();
    private readonly BuildingBlocksStatusLabel _label = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageSurfaceRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly Ref<Element> _replayRef = new();

    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureStageDelegate;
    private readonly Action<DrawingSurfacePaintContext> _paintStageDelegate;
    private readonly Action<Rect, float> _stageBoxChangedDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureStatusDelegate;
    private readonly Action<DrawingSurfacePaintContext> _paintStatusDelegate;
    private readonly Action _tickDelegate;
    private readonly Action<ArcThemeState> _onThemeChanged;

    private BuildingBlocksPhase _phase = BuildingBlocksPhase.Idle;
    private BuildingBlocksStatus? _lastStatus;
    private double _lastDurationSeconds = BuildingBlocksSchedule.DefaultDuration;
    private bool _lastIsLooping = true;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private BuildingBlocksTone _lastTone = BuildingBlocksTone.Accent;
    private Color? _lastTint;
    private float _lastTargetWidth = BuildingBlocksToken.WidthMD;
    private float _lastStageWidth;
    private bool _isNarrow;
    private bool _initialized;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;

    private int _buildCount;
    private int _stagePaintVersion;
    private int _stageLayoutVersion;
    private int _statusPaintVersion;

    private ArcDesignTokens _tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    public BuildingBlocks()
    {
        _measureStageDelegate = MeasureStageSurface;
        _paintStageDelegate = PaintStageSurface;
        _stageBoxChangedDelegate = HandleStageBoxChanged;
        _measureStatusDelegate = MeasureStatusSurface;
        _paintStatusDelegate = PaintStatusSurface;
        _tickDelegate = OnTick;
        _onThemeChanged = HandleThemeChanged;
        _schedule.Duration = BuildingBlocksSchedule.DefaultDuration;
    }

    // ---- Public API (100% backward-compatible + official TKCode.Arc parity) ----

    /// <summary>
    /// What the app says about its generation: <see cref="BuildingBlocksStatus.Idle"/> clears to dashed slots,
    /// <see cref="BuildingBlocksStatus.Building"/> runs the phases (re-assembling while <see cref="IsLooping"/>),
    /// <see cref="BuildingBlocksStatus.Done"/> fast-forwards and settles on Ready. <see langword="null"/> plays the
    /// built-in simulated build.
    /// </summary>
    public BuildingBlocksStatus? Status { get; set; }

    /// <summary>One build duration in seconds (split evenly over the three phases; clamped to at least 2.4 s).</summary>
    public double DurationSeconds { get; set; } = BuildingBlocksSchedule.DefaultDuration;

    /// <summary>Optional <see cref="TimeSpan"/> duration override (takes precedence over <see cref="DurationSeconds"/> when set).</summary>
    public TimeSpan? Duration { get; set; }

    /// <summary>
    /// Without a status: replay the build after a 1.6 s hold on Ready (off plays once and shows Replay).
    /// While <see cref="BuildingBlocksStatus.Building"/>: re-assemble until Done (off holds on Styling).
    /// Reduced and Off motion always play once.
    /// </summary>
    public bool IsLooping { get; set; } = true;

    /// <summary>Preset width the frame grows to: Small 280 px, Medium 400 px, Large 560 px (never past the container).</summary>
    public BuildingBlocksSize Size { get; set; } = BuildingBlocksSize.Medium;

    /// <summary>Explicit stage width in pixels overriding <see cref="Size"/> when finite and positive.</summary>
    public float? StageWidth { get; set; }

    /// <summary>Tint source when <see cref="Tint"/> is unset: <see cref="BuildingBlocksTone.Accent"/> or <see cref="BuildingBlocksTone.Neutral"/> (<see cref="BuildingBlocksTone.Monochrome"/>).</summary>
    public BuildingBlocksTone Tone { get; set; } = BuildingBlocksTone.Accent;

    /// <summary>Explicit brand/product tint color overriding <see cref="Tone"/>.</summary>
    public Color? Tint { get; set; }

    /// <summary>Optional photo to fade into the product card as styling finishes. Owned by the caller.</summary>
    public Bitmap? ProductImage { get; set; }

    /// <summary>Up to three portraits for the header and avatar row. Owned by the caller.</summary>
    public IReadOnlyList<Bitmap>? Portraits { get; set; }

    /// <summary>Customizable status and accessibility wording table; defaults to <see cref="BuildingBlocksLabels.Default"/>.</summary>
    private BuildingBlocksLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public BuildingBlocksLabels Labels
    {
        get => _labelsOverride ?? BuildingBlocksLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Shows the status line under the stage: status mark, crossfading phase label, and Replay button.</summary>
    public bool IsLabelVisible { get; set; } = true;

    /// <summary>Shows the Replay button on Ready for app-driven builds (non-looping simulated builds always show Replay on Ready).</summary>
    public bool AllowsReplay { get; set; }

    /// <summary>Freezes the build clock and transitions cleanly with zero active timers.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Callback invoked whenever the visible <see cref="Phase"/> changes.</summary>
    public Action<BuildingBlocksPhase>? OnPhaseChanged { get; set; }

    /// <summary>Event raised whenever the visible <see cref="Phase"/> changes, reporting both old and new phases.</summary>
    public event EventHandler<BuildingBlocksPhaseChangedEventArgs>? PhaseChanged;

    /// <summary>Callback invoked when the user activates Replay.</summary>
    public Action? OnReplay { get; set; }

    /// <summary>Event raised when the user activates Replay.</summary>
    public event EventHandler? ReplayRequested;

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<BuildingBlocks>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only state & telemetry ----

    /// <summary>The phase currently shown in the status line.</summary>
    public BuildingBlocksPhase Phase => _phase;

    /// <summary>Effective wording table.</summary>
    public BuildingBlocksLabels EffectiveLabels =>
        _labelsOverride ?? BuildingBlocksLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>The label currently shown in the status line.</summary>
    public string DisplayedLabel => EffectiveLabels.Of(_phase);

    /// <summary>True when the Replay button is shown (on Ready when <see cref="AllowsReplay"/> or non-looping sample).</summary>
    public bool ShowsReplay => _phase == BuildingBlocksPhase.Ready && (AllowsReplay || (Status is null && !_schedule.Loops));

    /// <summary>Target width the frame grows to before container clamping (Small 280, Medium 400, Large 560, or explicit <see cref="StageWidth"/>).</summary>
    public float TargetWidth
    {
        get
        {
            if (StageWidth is { } width && float.IsFinite(width) && width > 0f)
            {
                return width;
            }
            return BuildingBlocksToken.WidthFor(Size);
        }
    }

    /// <summary>True when the stage width is narrower than 320 px (switches label font from 13 px to 12 px).</summary>
    public bool IsNarrow => _lastStageWidth > 0f
        ? _lastStageWidth < BuildingBlocksToken.NarrowWidth
        : TargetWidth < BuildingBlocksToken.NarrowWidth;

    /// <summary>True when the internal <see cref="UIClock"/> frame timer is currently scheduled.</summary>
    public bool IsLoopActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (strictly constant across animation frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Effective configured duration in seconds (clamped to the 2.4 s floor by the schedule).</summary>
    public double EffectiveDurationSeconds => Duration.HasValue ? Duration.Value.TotalSeconds : DurationSeconds;

    // Internal accessors for 1:1 fidelity tests
    internal BuildingBlocksSchedule Schedule => _schedule;
    internal BuildingBlocksStage Stage => _stage;
    internal BuildingBlocksMark Mark => _mark;
    internal BuildingBlocksStatusLabel StatusLabel => _label;

    // ---- Imperative controls ----

    /// <summary>
    /// Builds again from the first block: the simulated build, or an app build while <see cref="Status"/> is
    /// <see cref="BuildingBlocksStatus.Building"/>. Blocks still on screen fade out first. Idle and Done are the
    /// application's to change.
    /// </summary>
    public void Replay()
    {
        if (Status is not null and not BuildingBlocksStatus.Building)
        {
            return;
        }
        _schedule.Restart(_stage.HasVisibleBlocks);
        ApplyStep(syncDom: IsMounted, raiseEvents: true);
    }

    /// <summary>
    /// Advances the schedule, block springs/tweens, status mark light, and crossfading label deterministically by
    /// <paramref name="seconds"/> without triggering any DOM rebuilds.
    /// </summary>
    public bool Advance(double seconds)
    {
        if (seconds <= 0.0)
        {
            return ShouldRunLoop();
        }

        bool stageDirty = _stage.Advance(seconds);
        bool markDirty = _mark.Advance(seconds);
        bool labelDirty = _label.Advance(seconds);

        if (_schedule.Advance(seconds))
        {
            ApplyStep(syncDom: IsMounted, raiseEvents: true);
        }
        else
        {
            if (stageDirty)
            {
                InvalidateStagePaint();
            }
            if (markDirty || labelDirty)
            {
                InvalidateStatusPaint();
            }
        }

        return ShouldRunLoop();
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        _tokens = ArcThemeManager.PeekTokens();
        _effectiveMotionLevel = ResolveMotionLevel();
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        SyncDomOverrides();
        UpdateLoop();
        InvalidateStagePaint();
        InvalidateStatusPaint();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    // ---- Build ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? BuildingBlocksLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        ArcDesignTokens tokens = ArcThemeManager.Tokens;
        ArcMotionLevel motionLevel = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        _tokens = tokens;
        _effectiveMotionLevel = motionLevel;

        SyncProps(motionLevel);

        float targetW = TargetWidth;
        if (MathF.Abs(targetW - _lastTargetWidth) > 0.01f)
        {
            _lastTargetWidth = targetW;
            _stageLayoutVersion++;
        }

        _stagePaintVersion++;
        _statusPaintVersion++;

        if (IsMounted)
        {
            SyncDomOverrides();
            UpdateLoop();
        }

        var labels = EffectiveLabels;
        bool narrow = IsNarrow;
        bool showsReplay = ShowsReplay;
        bool isLoopingSample = Status is null && _schedule.Loops;

        // 1. Retained stage DrawingSurface (the 6-block mini app over dashed slots)
        var stageSurface = new DrawingSurface(_paintStageDelegate)
        {
            Ref = _stageSurfaceRef,
            Measure = _measureStageDelegate,
            OnContentBoxChanged = _stageBoxChangedDelegate,
            ClipToBounds = false,
            PaintVersion = _stagePaintVersion,
            LayoutVersion = _stageLayoutVersion,
            Role = Role.Image,
            AriaLabel = DisplayedLabel,
            TabIndex = -1,
            Class = "block w-full select-none pointer-events-none",
        };
        stageSurface.Attributes["data-slot"] = "arc-building-blocks-stage";
        stageSurface.Attributes["aria-hidden"] = "true";

        var rootChildren = new NodeList(2) { stageSurface };

        // 2. Fixed-height 28px status line: retained Mark + crossfading Label surface + Replay pill button
        if (IsLabelVisible)
        {
            var statusSurface = new DrawingSurface(_paintStatusDelegate)
            {
                Ref = _statusSurfaceRef,
                Measure = _measureStatusDelegate,
                ClipToBounds = true,
                PaintVersion = _statusPaintVersion,
                Role = Role.Status,
                AriaLabel = DisplayedLabel,
                Class = "block min-w-0 flex-1 select-none pointer-events-none",
            };
            statusSurface.Attributes["data-slot"] = "arc-building-blocks-label";
            statusSurface.Attributes["aria-live"] = isLoopingSample ? "off" : "polite";

            string replayTransition = motionLevel == ArcMotionLevel.Off ? "" : "transition: opacity 160ms ease-out;";
            string replayVisStyle = showsReplay
                ? $"{replayTransition} opacity: 1; pointer-events: auto; visibility: visible;"
                : $"{replayTransition} opacity: 0; pointer-events: none; visibility: hidden;";

            var replayBtn = new UIButton
            {
                Ref = _replayRef,
                TabIndex = showsReplay ? 0 : -1,
                AriaLabel = labels.Replay,
                Style = FormattableString.Invariant(
                    $"height: {BuildingBlocksToken.ReplayHeight:0}px; min-height: {BuildingBlocksToken.ReplayHeight:0}px; padding-left: {BuildingBlocksToken.ReplayPadX:0}px; padding-right: {BuildingBlocksToken.ReplayPadX:0}px; {replayVisStyle}"),
                Class = "shrink-0 inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => HandleReplayActivate(),
                OnKeyDown = e =>
                {
                    if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        HandleReplayActivate();
                    }
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-[13px] shrink-0 pointer-events-none"),
                    new UIText(labels.Replay),
                ],
            };
            replayBtn.Attributes["type"] = "button";
            replayBtn.Attributes["data-slot"] = "arc-building-blocks-replay";
            replayBtn.Attributes["data-visible"] = showsReplay ? "true" : "false";
            if (!showsReplay)
            {
                replayBtn.Attributes["aria-hidden"] = "true";
            }

            var statusRow = new Div
            {
                Style = FormattableString.Invariant($"height: {BuildingBlocksToken.StatusHeight:0}px;"),
                Class = "flex w-full min-w-0 items-center justify-between gap-2 overflow-hidden",
                Children = [statusSurface, replayBtn],
            };
            statusRow.Attributes["data-slot"] = "arc-building-blocks-status";
            rootChildren.Add(statusRow);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant(
                $"width: 100%; max-width: {targetW:0.##}px; gap: {BuildingBlocksToken.StatusGap:0}px;"),
            Children = rootChildren,
        };
        root.Attributes["data-phase"] = PhaseKey(_phase);
        root.Attributes["data-ready"] = _phase == BuildingBlocksPhase.Ready ? "true" : "false";
        root.Attributes["data-narrow"] = narrow ? "true" : "false";
        if (Status is null)
        {
            root.Attributes["aria-description"] = labels.Simulated;
        }

        return ArcSpecialAiParts.Style(
            root,
            "arc-building-blocks",
            "flex flex-col text-secondary select-none",
            Class,
            Rest);
    }

    // ---- Sync & Schedule coordination ----

    private void SyncProps(ArcMotionLevel motionLevel)
    {
        double duration = EffectiveDurationSeconds;
        bool targetLoops = IsLooping && motionLevel == ArcMotionLevel.Full;

        if (!_initialized)
        {
            _initialized = true;
            _lastStatus = Status;
            _lastDurationSeconds = duration;
            _lastIsLooping = IsLooping;
            _lastMotionLevel = motionLevel;
            _lastTone = Tone;
            _lastTint = Tint;
            _lastTargetWidth = TargetWidth;
            _isNarrow = _lastTargetWidth < BuildingBlocksToken.NarrowWidth;

            _schedule.Duration = duration;
            _schedule.Loops = targetLoops;
            StartFromStatus(initial: true);
            return;
        }

        bool statusChanged = _lastStatus != Status;
        bool durationChanged = Math.Abs(_lastDurationSeconds - duration) > 1e-9;
        bool loopingOrMotionChanged = _lastIsLooping != IsLooping || _lastMotionLevel != motionLevel;
        bool motionChanged = _lastMotionLevel != motionLevel;
        bool paletteChanged = _lastTone != Tone || _lastTint != Tint;

        _lastStatus = Status;
        _lastDurationSeconds = duration;
        _lastIsLooping = IsLooping;
        _lastMotionLevel = motionLevel;
        _lastTone = Tone;
        _lastTint = Tint;

        if (paletteChanged)
        {
            _stage.InvalidatePalette();
        }

        if (motionChanged && motionLevel != ArcMotionLevel.Full)
        {
            _stage.Settle();
            if (motionLevel == ArcMotionLevel.Off)
            {
                _mark.Settle();
            }
        }

        if (durationChanged)
        {
            _schedule.Duration = duration;
        }

        if (loopingOrMotionChanged)
        {
            _schedule.Loops = targetLoops;
        }

        if (statusChanged)
        {
            StartFromStatus(initial: false);
        }
        else if (durationChanged || loopingOrMotionChanged)
        {
            ApplyStep(syncDom: false, raiseEvents: true);
        }
        else
        {
            UpdateStatusVisuals(animate: false);
        }
    }

    private void StartFromStatus(bool initial)
    {
        BuildingBlocksMode mode = Status switch
        {
            null => BuildingBlocksMode.Sample,
            BuildingBlocksStatus.Idle => BuildingBlocksMode.Idle,
            BuildingBlocksStatus.Building => BuildingBlocksMode.Building,
            _ => BuildingBlocksMode.Done,
        };

        if (!initial && mode == _schedule.Mode && mode == BuildingBlocksMode.Building)
        {
            return;
        }

        _schedule.Duration = EffectiveDurationSeconds;
        _schedule.SetMode(mode, !initial && _stage.HasVisibleBlocks);
        ApplyStep(syncDom: IsMounted && !initial, raiseEvents: true);

        if (initial && mode is BuildingBlocksMode.Idle or BuildingBlocksMode.Done)
        {
            // A frame that opens idle or done shows its final state immediately.
            _stage.Settle();
            _mark.Settle();
        }
    }

    private void ApplyStep(bool syncDom, bool raiseEvents)
    {
        ArcMotionLevel level = _effectiveMotionLevel;
        _stage.Show(_schedule.Step, level);
        BuildingBlocksPhase nextPhase = _schedule.Phase;
        bool phaseChanged = nextPhase != _phase;
        BuildingBlocksPhase oldPhase = _phase;
        if (phaseChanged)
        {
            _phase = nextPhase;
        }

        UpdateStatusVisuals(animate: syncDom);

        if (syncDom)
        {
            SyncDomOverrides();
            InvalidateStagePaint();
            InvalidateStatusPaint();
        }

        if (phaseChanged && raiseEvents)
        {
            OnPhaseChanged?.Invoke(nextPhase);
            PhaseChanged?.Invoke(this, new BuildingBlocksPhaseChangedEventArgs(oldPhase, nextPhase));
        }

        if (IsMounted)
        {
            UpdateLoop();
        }
    }

    private void UpdateStatusVisuals(bool animate)
    {
        ArcMotionLevel level = _effectiveMotionLevel;
        _mark.Show(_phase, level);
        _label.Configure(DisplayedLabel, level, animate);
    }

    private void SyncDomOverrides()
    {
        string phaseKey = PhaseKey(_phase);
        bool ready = _phase == BuildingBlocksPhase.Ready;
        bool showsReplay = ShowsReplay;
        bool isLoopingSample = Status is null && _schedule.Loops;
        string labelText = DisplayedLabel;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-phase", phaseKey);
            rootEl.SetAttributeOverride("data-ready", ready ? "true" : "false");
            rootEl.SetAttributeOverride("data-narrow", IsNarrow ? "true" : "false");
            rootEl.SetAttributeOverride("aria-description", Status is null ? EffectiveLabels.Simulated : null);
        }

        if (_stageSurfaceRef.Current is { } stageEl)
        {
            stageEl.SetAttributeOverride("aria-label", labelText);
        }

        if (_statusSurfaceRef.Current is { } statusEl)
        {
            statusEl.SetAttributeOverride("aria-label", labelText);
            statusEl.SetAttributeOverride("aria-live", isLoopingSample ? "off" : "polite");
        }

        if (_replayRef.Current is { } replayEl)
        {
            replayEl.SetAttributeOverride("data-visible", showsReplay ? "true" : "false");
            replayEl.SetAttributeOverride("tabindex", showsReplay ? "0" : "-1");
            replayEl.SetAttributeOverride("aria-hidden", showsReplay ? null : "true");
            replayEl.SetAttributeOverride("aria-label", EffectiveLabels.Replay);

            Span<KeyValuePair<string, string>> styles =
            [
                new("opacity", showsReplay ? "1" : "0"),
                new("pointer-events", showsReplay ? "auto" : "none"),
                new("visibility", showsReplay ? "visible" : "hidden"),
            ];
            replayEl.SetStyleOverrides(styles);
        }
    }

    private void HandleReplayActivate()
    {
        if (!ShowsReplay)
        {
            return;
        }
        OnReplay?.Invoke();
        ReplayRequested?.Invoke(this, EventArgs.Empty);
        if (Status is null)
        {
            Replay();
        }
    }

    // ---- Surface Measure & Paint ----

    private Size MeasureStageSurface(DrawingSurfaceMeasureContext ctx)
    {
        float maxW = TargetWidth;
        float w = ctx.Constraints.Width.Kind switch
        {
            AvailableSpaceKind.Definite => MathF.Min(MathF.Max(0f, ctx.AvailableWidth), maxW),
            AvailableSpaceKind.MinContent => MathF.Min(64f, maxW),
            _ => maxW,
        };
        if (!float.IsFinite(w) || w <= 0f)
        {
            w = maxW;
        }
        return new Size(w, w * BuildingBlocksToken.FrameAspect);
    }

    private void HandleStageBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 0f)
        {
            return;
        }
        _lastStageWidth = box.Width;
        bool narrow = box.Width < BuildingBlocksToken.NarrowWidth;
        if (narrow != _isNarrow)
        {
            _isNarrow = narrow;
            _rootRef.Current?.SetAttributeOverride("data-narrow", narrow ? "true" : "false");
            InvalidateStatusPaint();
        }
    }

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        _stage.ProductImage = ProductImage;
        _stage.Portraits = Portraits;
        _stage.Paint(ctx.DrawingContext, ctx.ContentBox, _tokens, Tone, Tint);
    }

    private Size MeasureStatusSurface(DrawingSurfaceMeasureContext ctx)
    {
        // Never grows wider than its allocated flex slot so long labels never stretch the control width.
        float w = ctx.Constraints.Width.Kind switch
        {
            AvailableSpaceKind.Definite => MathF.Max(0f, ctx.AvailableWidth),
            AvailableSpaceKind.MinContent => BuildingBlocksToken.MarkSize,
            _ => MathF.Max(BuildingBlocksToken.MarkSize, TargetWidth - 84f),
        };
        if (!float.IsFinite(w))
        {
            w = BuildingBlocksToken.MarkSize;
        }
        return new Size(w, BuildingBlocksToken.StatusHeight);
    }

    private void PaintStatusSurface(DrawingSurfacePaintContext ctx)
    {
        DrawingContext dc = ctx.DrawingContext;
        Rect box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }

        // Left: 16x16 status mark vertically centered
        float markSize = BuildingBlocksToken.MarkSize;
        float markY = box.Y + (box.Height - markSize) * 0.5f;
        var markBox = new Rect(box.X, markY, markSize, markSize);
        _mark.Paint(dc, markBox, _tokens, Tone, Tint);

        // Right of mark (8px gap): crossfading phase label (13px normal, 12px narrow)
        float labelX = box.X + markSize + BuildingBlocksToken.MarkGap;
        float labelW = MathF.Max(0f, box.Right - labelX);
        if (labelW > 0.5f)
        {
            float fontSize = IsNarrow ? BuildingBlocksToken.NarrowLabelFontSize : BuildingBlocksToken.LabelFontSize;
            var labelRect = new Rect(labelX, box.Y, labelW, box.Height);
            _label.Paint(dc, ctx.TextEngine, labelRect, fontSize, _tokens.TextSecondary);
        }
    }

    // ---- Clock & Theme hooks ----

    private ArcMotionLevel ResolveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool ShouldRunLoop()
    {
        if (!IsMounted || IsPaused || Root?.Clock is null)
        {
            return false;
        }
        if (_effectiveMotionLevel == ArcMotionLevel.Off)
        {
            return false;
        }
        return _schedule.IsRunning
            || _stage.IsMoving
            || _mark.IsLightRunning
            || _mark.IsMoving
            || _label.NeedsFrames;
    }

    private void UpdateLoop()
    {
        if (ShouldRunLoop())
        {
            StartLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void StartLoop()
    {
        if (_timer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _timer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || IsPaused || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate, out _timer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        TimeSpan now = clock.Now;
        double dt = _hasClock ? (now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = now;
        _hasClock = true;
        if (dt <= 0.0 || dt > 0.25)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        bool keepRunning = Advance(dt);
        if (keepRunning && IsMounted && !IsPaused)
        {
            if (_timer is null)
            {
                _timer = clock.Schedule(s_frameInterval, _tickDelegate);
            }
        }
        else
        {
            StopLoop();
        }
    }

    private void HandleThemeChanged(ArcThemeState next)
    {
        if (!IsMounted)
        {
            return;
        }
        _tokens = ArcThemeManager.PeekTokens();
        ArcMotionLevel nextLevel = MotionLevelOverride ?? next.MotionLevel;
        bool levelChanged = nextLevel != _effectiveMotionLevel;
        _effectiveMotionLevel = nextLevel;
        _stage.InvalidatePalette();

        if (levelChanged)
        {
            if (nextLevel != ArcMotionLevel.Full)
            {
                _stage.Settle();
                if (nextLevel == ArcMotionLevel.Off)
                {
                    _mark.Settle();
                }
            }
            _schedule.Loops = IsLooping && nextLevel == ArcMotionLevel.Full;
            ApplyStep(syncDom: true, raiseEvents: true);
        }
        else
        {
            InvalidateStagePaint();
            InvalidateStatusPaint();
            UpdateLoop();
        }
    }

    private void InvalidateStagePaint()
    {
        (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateStatusPaint()
    {
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static string PhaseKey(BuildingBlocksPhase phase) => phase switch
    {
        BuildingBlocksPhase.Layout => "layout",
        BuildingBlocksPhase.Components => "components",
        BuildingBlocksPhase.Styling => "styling",
        BuildingBlocksPhase.Ready => "ready",
        _ => "idle",
    };
}
