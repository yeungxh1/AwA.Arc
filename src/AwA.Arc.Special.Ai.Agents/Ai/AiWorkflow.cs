using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Interactive AI workflow automation card (1:1 fidelity rebuild of official <c>TKCode.Arc.AiWorkflow</c>) built on
/// retained <see cref="DrawingSurface"/> layers and imperative style/attribute overrides driven by a single
/// <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>1 px bordered Surface card (max-width 640 px, radius 16 px) with responsive &lt; 480 px narrow layout.</item>
///   <item>32 px step rows (44 px narrow) on a retained 1 px hairline vertical rail: 20 px app mark squares, crossfading/shimmering detail/activity line, fixed 72 px (64 px narrow) status slot with 450°/s spinner, and hover/focus-revealed remove button.</item>
///   <item>Live step runner with 220 ms pause + 240 ms gliding 5 px Accent dot &amp; filled connector line, spring-animated inline previews for all 6 output types (Email, Label+Confidence+Streamed Reason, Route, Message, Record, Streamed Text), 5-word/34 ms chunked streaming, Branch path tabs with gliding Surface pill &amp; 100 ms/160 ms crossfade + 0.22 s spring height swap, failure error + Retry recovery, and polite screen-reader announcements.</item>
///   <item>Compact Add step command menu with live search filtering, gliding highlight pill, Up/Down/Enter/Escape and 1–9 digit shortcuts, empty-state trigger picker, and 3-row loading skeleton.</item>
/// </list>
/// </summary>
public sealed partial class AiWorkflow : Component, IAiWorkflowRunHost
{
    /// <summary>Below this card width header wraps and step rows grow to 44 px with stacked detail.</summary>
    public const double NarrowWidth = AiWorkflowMetrics.NarrowWidth;

    /// <summary>The wait before the first autoplay run once the card is on screen.</summary>
    internal static readonly TimeSpan AutoPlayDelay = TimeSpan.FromMilliseconds(600);

    /// <summary>The pause between repeated autoplay runs.</summary>
    internal static readonly TimeSpan AutoPlayPause = TimeSpan.FromMilliseconds(2800);

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    internal sealed class RowState
    {
        public required string Id { get; init; }
        public required AiWorkflowStep Step { get; set; }
        public required AiWorkflowDetailEngine DetailEngine { get; init; }
        public required AiWorkflowStatusEngine StatusEngine { get; init; }
        public required AiWorkflowOutputEngine OutputEngine { get; init; }

        public readonly Ref<Element> RowRef = new();
        public readonly Ref<Element> HeadRef = new();
        public readonly Ref<Element> MarkRef = new();
        public readonly Ref<Element> TextWrapRef = new();
        public readonly Ref<Element> TitleRef = new();
        public readonly Ref<Element> DetailSurfaceRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly AiTabStop RemoveButtonRef = new();
        public readonly Ref<Element> OutputSurfaceRef = new();
        public readonly Ref<Element> ErrorContainerRef = new();
        public readonly Ref<Element> ErrorTextSurfaceRef = new();
        public readonly Ref<Element> RetryButtonRef = new();

        public Action<DrawingSurfacePaintContext>? PaintDetail;
        public Action<DrawingSurfacePaintContext>? PaintStatus;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureOutput;
        public Action<DrawingSurfacePaintContext>? PaintOutput;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureErrorText;
        public Action<DrawingSurfacePaintContext>? PaintErrorText;

        public AiWorkflowCachedText ErrorTextCache;
        public string? ErrorMessage;
        public bool Hovered;
        public bool RemoveFocused;
        public bool IsBranchPathRow;
        public string? BranchPathId;
    }

    internal sealed class PathSlotState
    {
        public required string PathId { get; init; }
        public readonly AiTabStop TabButtonRef = new();
        public readonly Ref<Element> ListRef = new();
    }

    // Element refs
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerRef = new();
    private readonly Ref<Element> _headerGridRef = new();
    private readonly Ref<Element> _actionsRef = new();
    private readonly Ref<Element> _simulatedRef = new();
    private readonly Ref<Element> _runButtonRef = new();
    private readonly Ref<Element> _runSurfaceRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly Ref<Element> _railHostRef = new();
    private readonly Ref<Element> _railSurfaceRef = new();
    private readonly Ref<Element> _pathTabsTrackRef = new();
    private readonly Ref<Element> _pathTabsPillRef = new();
    private readonly Ref<Element> _pathSwapRef = new();
    private readonly Ref<Element> _footerRef = new();
    private readonly AiTabStop _addButtonRef = new();
    private readonly Ref<Element> _summarySurfaceRef = new();
    private readonly Ref<Element> _menuSearchRef = new();
    private readonly Ref<Element> _menuListRef = new();
    private readonly Ref<Element> _menuHighlightRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained visual engines
    private readonly AiWorkflowIconCache _icons = new();
    private readonly AiWorkflowRailEngine _railEngine = new();
    private readonly AiWorkflowGlidingPillEngine _pathTabsPill = new();
    private readonly AiWorkflowGlidingPillEngine _menuHighlightPill = new();
    private readonly AiWorkflowPathSwapEngine _pathSwapEngine = new();
    private readonly AiWorkflowRunButtonEngine _runButtonEngine = new();
    private readonly AiWorkflowSummaryEngine _summaryEngine = new();

    // Row & path state caches
    private readonly Dictionary<string, RowState> _rows = new(16, StringComparer.Ordinal);
    private readonly Dictionary<string, PathSlotState> _pathSlots = new(4, StringComparer.Ordinal);
    private readonly List<AiWorkflowRailEngine.MarkPoint> _markScratch = new(16);
    private readonly List<Ref<Element>> _menuRowRefs = new(16);
    private readonly List<AiWorkflowCatalogItem> _filteredCatalog = new(16);
    private readonly List<string> _announcements = new(16);

    // Runner & delegates
    private readonly AiWorkflowRunner _runner;
    private readonly IAgentPlanScheduler _uiScheduler;
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintRail;
    private readonly Action<DrawingSurfacePaintContext> _paintPathTabsPill;
    private readonly Action<DrawingSurfacePaintContext> _paintMenuHighlight;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureRunButton;
    private readonly Action<DrawingSurfacePaintContext> _paintRunButton;
    private readonly Action<DrawingSurfacePaintContext> _paintSummary;

    // Backing fields for public properties
    private string? _title;
    private bool _titleExplicit;
    private string? _description;
    private bool _descriptionExplicit;
    private IReadOnlyList<AiWorkflowStep>? _stepsProp;
    private IReadOnlyList<AiWorkflowCatalogItem>? _catalogProp;
    private AiWorkflowStepRunner? _runStep;
    private AiWorkflowSimulation? _simulation;
    private bool _simulationExplicit;
    private AiWorkflowSimulation? _defaultSimulation;
    private AiWorkflowLabels? _labels;
    private bool _isLoading;
    private bool _autoPlay;
    private bool _isEditable = true;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime state
    private List<AiWorkflowStep>? _localSteps;
    private bool _fromSimulation;
    private string? _selectedPathId;
    private bool _menuOpen;
    private string _menuQuery = string.Empty;
    private int _menuHighlightIndex = -1;
    private bool _isNarrow;
    private bool _touchFooter;
    private float StepRowHeight => !_isNarrow ? AiWorkflowMetrics.RowHeight
        : ActivityLog ? 56f : AiWorkflowMetrics.NarrowRowHeight;
    private string StepRowStyle => !_isNarrow ? "32px" : ActivityLog ? "56px" : "44px";
    private bool _touch;
    private bool _themeSubscribed;
    private bool _readyFired;
    private bool _initialSeeded;
    private string _lastAnnouncement = string.Empty;
    private int _buildCount;

    // Autoplay state
    private bool _onScreen = true;
    private bool _interacted;
    private bool _autoRun;
    private IDisposable? _autoTimer;

    // Frame clock
    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    // The scripted run has its own notion of elapsed time. Time spent outside
    // the scroll viewport must not show up as work in the completed run.
    private sealed class PlaybackScheduler(AiWorkflow owner) : IAgentPlanScheduler
    {
        private readonly AgentPlanUiClockScheduler _clock = new(() => owner.Root?.Clock);
        private TimeSpan _paused;

        public TimeSpan Now => _clock.Now - _paused;

        public IDisposable Schedule(TimeSpan delay, Action action)
        {
            if (!owner.WantsAutoPlay || !owner.FromSimulation || owner._runStep is not null)
                return _clock.Schedule(delay, action);

            var due = _clock.Now + delay;
            return AiVisibleTimer.Schedule(owner.Root, owner._rootRef, delay, () =>
            {
                if (_clock.Now > due) _paused += _clock.Now - due;
                action();
            }) ?? _clock.Schedule(delay, action);
        }
    }

    public AiWorkflow()
    {
        _uiScheduler = new PlaybackScheduler(this);
        _runner = new AiWorkflowRunner(this, _uiScheduler);
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _paintRail = PaintRailSurface;
        _paintPathTabsPill = PaintPathTabsPillSurface;
        _paintMenuHighlight = PaintMenuHighlightSurface;
        _measureRunButton = ctx => _runButtonEngine.Measure(ctx.TextEngine);
        _paintRunButton = PaintRunButtonSurface;
        _paintSummary = PaintSummarySurface;
    }

    protected override bool PropsEqual(Component other) => other is AiWorkflow o
        && _titleExplicit == o._titleExplicit
        && string.Equals(_title, o._title, StringComparison.Ordinal)
        && _descriptionExplicit == o._descriptionExplicit
        && string.Equals(_description, o._description, StringComparison.Ordinal)
        && ReferenceEquals(_stepsProp, o._stepsProp)
        && ReferenceEquals(_catalogProp, o._catalogProp)
        && _runStep == o._runStep
        && _isLoading == o._isLoading
        && _autoPlay == o._autoPlay
        && _isEditable == o._isEditable
        && _simulationExplicit == o._simulationExplicit
        && ReferenceEquals(_simulation, o._simulation)
        && ReferenceEquals(_labels, o._labels)
        && _motionLevelOverride == o._motionLevelOverride
        && OnStepsChanged == o.OnStepsChanged
        && OnStepsChangedDetail == o.OnStepsChangedDetail
        && OnRunCompleted == o.OnRunCompleted
        && OnRunCompletedDetail == o.OnRunCompletedDetail
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (AiWorkflow)other;
        if (o._titleExplicit) Title = o._title;
        else if (_titleExplicit) { _titleExplicit = false; _title = null; if (IsMounted) Invalidate(); }
        if (o._descriptionExplicit) Description = o._description;
        else if (_descriptionExplicit) { _descriptionExplicit = false; _description = null; if (IsMounted) Invalidate(); }
        if (!ReferenceEquals(_stepsProp, o._stepsProp)) Steps = o._stepsProp;
        if (!ReferenceEquals(_catalogProp, o._catalogProp)) Catalog = o._catalogProp;
        RunStep = o._runStep;
        IsLoading = o._isLoading;
        AutoPlay = o._autoPlay;
        IsEditable = o._isEditable;
        if (o._simulationExplicit)
        {
            Simulation = o._simulation;
        }
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
            if (_stepsProp is null) { _localSteps = null; _fromSimulation = false; _autoRun = false; _runner.Reset(); }
            if (IsMounted) OnFlowReplaced();
        }
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        MotionLevelOverride = o._motionLevelOverride;
        OnStepsChanged = o.OnStepsChanged;
        OnStepsChangedDetail = o.OnStepsChangedDetail;
        OnRunCompleted = o.OnRunCompleted;
        OnRunCompletedDetail = o.OnRunCompletedDetail;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward-compatible + 1:1 TKCode.Arc)

    /// <summary>The workflow's name in the header. Null shows the simulation's name while its flow is shown.</summary>
    public string? Title
    {
        get => _titleExplicit ? _title : DisplayedTitle;
        set
        {
            _titleExplicit = true;
            if (string.Equals(_title, value, StringComparison.Ordinal)) return;
            _title = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>One line of context under the name. Null shows the simulation's description while its flow is shown.</summary>
    public string? Description
    {
        get => _descriptionExplicit ? _description : DisplayedDescription;
        set
        {
            _descriptionExplicit = true;
            if (string.Equals(_description, value, StringComparison.Ordinal)) return;
            _description = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>
    /// The steps, in order. A branch carries its paths and must be the last top-level step.
    /// Null plays <see cref="Simulation"/>'s flow (or shows the empty state when <see cref="Simulation"/> is null).
    /// An empty list shows the empty state.
    /// </summary>
    public IReadOnlyList<AiWorkflowStep>? Steps
    {
        get => _localSteps ?? _stepsProp;
        set
        {
            _stepsProp = value;
            _localSteps = value is not null ? CloneSteps(value) : null;
            _fromSimulation = false;
            if (IsMounted)
            {
                OnFlowReplaced();
            }
        }
    }

    /// <summary>
    /// Entries of the add-step menu. Triggers are offered in the empty state; everything else in the menu.
    /// Null uses the simulation's catalog while its flow is shown.
    /// </summary>
    public IReadOnlyList<AiWorkflowCatalogItem>? Catalog
    {
        get => _catalogProp;
        set
        {
            _catalogProp = value;
            if (IsMounted)
            {
                RefreshCatalogFilter();
                Invalidate();
            }
        }
    }

    /// <summary>
    /// Real async step runner. Null simulates each step from its output/duration/error and displays the Simulated badge.
    /// </summary>
    public AiWorkflowStepRunner? RunStep
    {
        get => _runStep;
        set
        {
            if (ReferenceEquals(_runStep, value)) return;
            _runStep = value;
            if (IsMounted)
            {
                SyncChromeImperative();
            }
        }
    }

    /// <summary>Shows three skeleton steps while the workflow loads; Test run and Add step are unavailable.</summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading == value) return;
            _isLoading = value;
            if (_isLoading)
            {
                _runner.Reset();
                _menuOpen = false;
            }
            if (IsMounted)
            {
                Invalidate();
                UpdateAutoPlay();
                UpdateClock();
            }
        }
    }

    /// <summary>
    /// Plays a test run automatically while on screen and repeats it after <see cref="AutoPlayPause"/>,
    /// until someone presses or types inside the card. Defaults to <c>false</c> for zero idle timers.
    /// </summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted)
            {
                UpdateAutoPlay();
            }
        }
    }

    /// <summary>Shows the add-step menu and row remove buttons. Triggers cannot be removed.</summary>
    public bool IsEditable
    {
        get => _isEditable;
        set
        {
            if (_isEditable == value) return;
            _isEditable = value;
            if (!_isEditable)
            {
                _menuOpen = false;
            }
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>
    /// The flow the card shows and test-runs while <see cref="Steps"/> is null.
    /// Defaults to <see cref="AiWorkflowSimulation.CreateDefault"/>; set explicitly to <c>null</c> to show the empty state.
    /// </summary>
    public AiWorkflowSimulation? Simulation
    {
        get => _simulationExplicit ? _simulation : (_defaultSimulation ??= AiWorkflowSimulation.CreateDefault());
        set
        {
            _simulationExplicit = true;
            if (ReferenceEquals(_simulation, value)) return;
            _simulation = value;
            if (_stepsProp is null)
            {
                _localSteps = null;
                _fromSimulation = false;
                _autoRun = false;
                _runner.Reset();
            }
            else
            {
                _fromSimulation = false;
            }
            if (IsMounted)
            {
                OnFlowReplaced();
            }
        }
    }

    /// <summary>Every visible and spoken word in the card.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AiWorkflowLabels Labels
    {
        get => _labels ?? AiWorkflowLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                SyncChromeImperative();
                SyncAllRowsImperative(animate: false);
                Invalidate();
            }
        }
    }

    /// <summary>Optional per-instance motion override (defaults to active <see cref="ArcThemeManager"/> motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                UpdateClock();
                InvalidateAllSurfaces();
            }
        }
    }

    /// <summary>True while a test run is in progress.</summary>
    public bool IsRunning => _runner.IsRunning;

    /// <summary>Backward-compatible callback invoked whenever steps are added, removed, or reordered.</summary>
    public Action<IReadOnlyList<AiWorkflowStep>>? OnStepsChanged { get; set; }

    /// <summary>Rich 1:1 TKCode.Arc callback with change kind and affected step.</summary>
    public Action<AiWorkflowStepsChangedEvent>? OnStepsChangedDetail { get; set; }

    /// <summary>Backward-compatible callback invoked when a test run finishes.</summary>
    public Action? OnRunCompleted { get; set; }

    /// <summary>Rich 1:1 TKCode.Arc callback with status, total duration, outputs dictionary, and failed step id.</summary>
    public Action<AiWorkflowRunCompletedEvent>? OnRunCompletedDetail { get; set; }

    /// <summary>Optional callback invoked once when the component mounts (useful for host/test handles).</summary>
    public Action<AiWorkflow>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal test & host inspection

    internal AiWorkflowSimulation? EffectiveSimulation => _simulationExplicit ? _simulation : (_defaultSimulation ??= AiWorkflowSimulation.CreateDefault());

    private bool ActivityLog => FromSimulation && EffectiveSimulation?.ShowActivityLog == true;
    private static readonly Color ActivityAccent = Color.FromRgb(10, 103, 230);
    private string AddLabel
    {
        get
        {
            var path = ActivityLog ? AiWorkflowFormat.Branch(EffectiveSteps)?.Paths.FirstOrDefault(p => p.Id == SelectedPathId) : null;
            return path is null ? EffectiveLabels.AddStep : EffectiveLabels.AddTo(path.Label);
        }
    }

    internal bool ShowsSimulation => _stepsProp is null && _localSteps is null && EffectiveSimulation is not null;

    private bool FromSimulation => EffectiveSimulation is not null && ((_stepsProp is null && _localSteps is null) || _fromSimulation);

    internal string DisplayedTitle => _titleExplicit
        ? (_title ?? string.Empty)
        : (FromSimulation ? EffectiveSimulation!.Title ?? string.Empty : string.Empty);

    internal string DisplayedDescription => _descriptionExplicit
        ? (_description ?? string.Empty)
        : (FromSimulation ? EffectiveSimulation!.Description ?? string.Empty : string.Empty);

    internal IReadOnlyList<AiWorkflowStep> EffectiveSteps
    {
        get
        {
            if (_localSteps is not null) return _localSteps;
            if (_stepsProp is not null) return _stepsProp;
            if (EffectiveSimulation?.Steps is { } simSteps)
            {
                return simSteps as IReadOnlyList<AiWorkflowStep> ?? [.. simSteps];
            }
            return [];
        }
    }

    internal IReadOnlyList<AiWorkflowCatalogItem> EffectiveCatalog
    {
        get
        {
            if (_catalogProp is not null) return _catalogProp;
            if (FromSimulation && EffectiveSimulation?.Catalog is { } simCatalog)
            {
                return simCatalog as IReadOnlyList<AiWorkflowCatalogItem> ?? [.. simCatalog];
            }
            return [];
        }
    }

    internal string? SelectedPathId
    {
        get
        {
            var branch = AiWorkflowFormat.Branch(EffectiveSteps);
            if (branch is null || branch.Paths.Count == 0)
            {
                return null;
            }
            if (_selectedPathId is not null)
            {
                for (int i = 0; i < branch.Paths.Count; i++)
                {
                    if (string.Equals(branch.Paths[i].Id, _selectedPathId, StringComparison.Ordinal))
                    {
                        return _selectedPathId;
                    }
                }
            }
            return branch.Paths[0].Id;
        }
    }

    private bool CanOpenMenu => _isEditable && !_isLoading && EffectiveSteps.Count > 0
        && AiWorkflowFormat.Filter(EffectiveCatalog, null, AiWorkflowFormat.Branch(EffectiveSteps) is null).Count > 0;

    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    private AiWorkflowLabels EffectiveLabels =>
        _labels ?? AiWorkflowLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    internal IAgentPlanScheduler Scheduler
    {
        get => _runner.Scheduler;
        set => _runner.Scheduler = value ?? _uiScheduler;
    }

    internal AiWorkflowRunner Runner => _runner;
    internal AiWorkflowRailEngine RailEngine => _railEngine;
    internal AiWorkflowPathSwapEngine PathSwapEngine => _pathSwapEngine;
    internal AiWorkflowGlidingPillEngine PathTabsPillEngine => _pathTabsPill;
    internal AiWorkflowGlidingPillEngine MenuHighlightPillEngine => _menuHighlightPill;
    internal AiWorkflowSummaryEngine SummaryEngine => _summaryEngine;
    internal AiWorkflowRunButtonEngine RunButtonEngine => _runButtonEngine;
    internal bool IsMenuOpen => _menuOpen;
    internal int MenuHighlightIndex => _menuHighlightIndex;
    internal IReadOnlyList<AiWorkflowCatalogItem> FilteredCatalog => _filteredCatalog;
    internal bool IsNarrow => _isNarrow;
    internal bool HasInteracted => _interacted;
    internal bool IsAutoPlayScheduled => _autoTimer is not null;
    internal bool IsClockActive => _frameTimer is not null;
    internal int BuildCount => _buildCount;
    internal IReadOnlyList<string> Announcements => _announcements;

    internal RowState? RowOf(string id) => _rows.TryGetValue(id, out var row) ? row : null;

    internal void SetOnScreen(bool onScreen)
    {
        _onScreen = onScreen;
        UpdateAutoPlay();
    }

    // ------------------------------------------------------------------ Public imperative actions

    /// <summary>Starts a test run from the first step. Does nothing while loading or empty.</summary>
    public void StartRun()
    {
        if (_isLoading || EffectiveSteps.Count == 0)
        {
            return;
        }
        _autoRun = false;
        if (_menuOpen)
        {
            CloseAddMenu();
        }
        _runner.Start();
        UpdateClock();
    }

    /// <summary>Stops the test run in progress and cancels any active async <see cref="RunStep"/>.</summary>
    public void StopRun()
    {
        _autoRun = false;
        _runner.Stop();
        UpdateClock();
    }

    /// <summary>Runs the failed step again and resumes the test run from it.</summary>
    public void Retry()
    {
        _autoRun = false;
        _runner.Retry();
        UpdateClock();
    }

    /// <summary>The runtime status of a step in the current or last run.</summary>
    public AiWorkflowStepStatus GetStepStatus(string stepId) => _runner.StatusOf(stepId);

    /// <summary>The output of a step in the current or last run, or null.</summary>
    public AiWorkflowOutput? GetStepOutput(string stepId)
        => _runner.Outputs.TryGetValue(stepId, out var output) ? output : null;

    /// <summary>
    /// Adds a step made from <paramref name="item"/>: triggers go first, anything else at the end of the flow
    /// (or at the end of the active branch path when the flow ends in a branch).
    /// </summary>
    public AiWorkflowStep AddStep(AiWorkflowCatalogItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var steps = EffectiveSteps;
        var step = item.ToStep(AiWorkflowFormat.NewId(steps, item.Kind));
        var updated = AiWorkflowFormat.Add(steps, step, SelectedPathId);
        Commit(updated, AiWorkflowChangeKind.Added, step);
        return step;
    }

    /// <summary>Removes the step with <paramref name="stepId"/> (never a trigger, not while running).</summary>
    public bool RemoveStep(string stepId)
    {
        if (IsRunning)
        {
            return false;
        }
        var steps = EffectiveSteps;
        AiWorkflowStep? step = null;
        foreach (var s in AiWorkflowFormat.All(steps))
        {
            if (string.Equals(s.Id, stepId, StringComparison.Ordinal))
            {
                step = s;
                break;
            }
        }
        if (step is null || step.Kind == AiWorkflowStepKind.Trigger)
        {
            return false;
        }
        var updated = AiWorkflowFormat.Remove(steps, stepId);
        foreach (var gone in AiWorkflowFormat.All([step]))
        {
            _runner.Forget(gone.Id);
        }
        Commit(updated, AiWorkflowChangeKind.Removed, step);
        return true;
    }

    /// <summary>Reorders a non-trigger, non-branch step by <paramref name="delta"/> (-1 up, +1 down).</summary>
    public bool MoveStep(string stepId, int delta)
    {
        if (IsRunning || !_isEditable)
        {
            return false;
        }
        var steps = EffectiveSteps;
        var updated = AiWorkflowFormat.Move(steps, stepId, delta);
        if (updated is null)
        {
            return false;
        }
        AiWorkflowStep? moved = null;
        foreach (var s in AiWorkflowFormat.All(updated))
        {
            if (string.Equals(s.Id, stepId, StringComparison.Ordinal))
            {
                moved = s;
                break;
            }
        }
        if (moved is null)
        {
            return false;
        }
        Commit(updated, AiWorkflowChangeKind.Reordered, moved);
        return true;
    }

    /// <summary>Opens the add-step command menu (when editable, not loading, and catalog has eligible entries).</summary>
    public void OpenAddMenu()
    {
        if (_runner.IsRunning || !CanOpenMenu)
        {
            return;
        }
        _menuOpen = true;
        _menuQuery = string.Empty;
        RefreshCatalogFilter();
        _menuHighlightIndex = _filteredCatalog.Count > 0 ? 0 : -1;
        _menuHighlightPill.Hide(animate: false);
        Invalidate();
    }

    /// <summary>Closes the add-step command menu.</summary>
    public void CloseAddMenu(bool returnFocus = false)
    {
        if (!_menuOpen)
        {
            return;
        }
        _menuOpen = false;
        _menuQuery = string.Empty;
        _menuHighlightIndex = -1;
        _menuHighlightPill.Hide(animate: false);
        if (returnFocus)
        {
            _addButtonRef.Current?.Focus();
        }
        Invalidate();
    }

    /// <summary>Selects a branch path by id (slides the tab highlight pill and crossfades the path lists).</summary>
    public void SelectPath(string pathId) => SelectPathCore(pathId, animate: true);

    private void Commit(List<AiWorkflowStep> updated, AiWorkflowChangeKind kind, AiWorkflowStep step)
    {
        _fromSimulation = FromSimulation;
        _localSteps = updated;
        _stepsProp = updated;

        string spoken = kind switch
        {
            AiWorkflowChangeKind.Added => EffectiveLabels.AnnounceAdded(step.Title),
            AiWorkflowChangeKind.Removed => EffectiveLabels.AnnounceRemoved(step.Title),
            _ => EffectiveLabels.AnnounceReordered(step.Title),
        };
        AnnounceCore(spoken);

        SyncRowMapWithSteps(updated);
        if (IsMounted)
        {
            Invalidate();
            UpdateClock();
            UpdateAutoPlay();
        }

        OnStepsChanged?.Invoke(updated);
        OnStepsChangedDetail?.Invoke(new AiWorkflowStepsChangedEvent(updated, kind, step));
    }

    // ------------------------------------------------------------------ IAiWorkflowRunHost

    IReadOnlyList<AiWorkflowStep> IAiWorkflowRunHost.RunSteps => EffectiveSteps;

    AiWorkflowStepRunner? IAiWorkflowRunHost.StepRunner => _runStep;

    TimeSpan IAiWorkflowRunHost.StepGap => ActivityLog ? TimeSpan.FromMilliseconds(120) : AiWorkflowRunner.Gap;

    AiWorkflowLabels IAiWorkflowRunHost.Labels => EffectiveLabels;

    void IAiWorkflowRunHost.OnTravel(AiWorkflowStep step)
    {
        _railEngine.BeginTravel(step.Id, AiWorkflowRunner.TravelDuration, EffectiveMotionLevel);
        (_railSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    void IAiWorkflowRunHost.OnStepChanged(AiWorkflowStep step)
    {
        if (_rows.TryGetValue(step.Id, out var row))
        {
            if (string.Equals(_railEngine.TravelingTo, step.Id, StringComparison.Ordinal)
                && _runner.StatusOf(step.Id) != AiWorkflowStepStatus.Idle)
            {
                _railEngine.EndTravel();
            }
            ApplyRowImperative(row, animate: true);
        }
        (_railSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    void IAiWorkflowRunHost.OnRouted(AiWorkflowStep branch, string pathId)
        => SelectPathCore(pathId, animate: true);

    void IAiWorkflowRunHost.OnRunChanged()
    {
        if (!_runner.IsRunning && _railEngine.TravelingTo is not null)
        {
            _railEngine.EndTravel();
        }
        SyncChromeImperative();
        SyncAllRowsImperative(animate: true);
        (_railSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    void IAiWorkflowRunHost.Announce(string text) => AnnounceCore(text);

    void IAiWorkflowRunHost.OnCompleted(
        AiWorkflowRunStatus status,
        TimeSpan duration,
        IReadOnlyDictionary<string, AiWorkflowOutput> outputs,
        string? failedStepId)
    {
        OnRunCompleted?.Invoke();
        OnRunCompletedDetail?.Invoke(new AiWorkflowRunCompletedEvent(status, duration, outputs, failedStepId));
        UpdateAutoPlay();
        UpdateClock();
    }

    private void AnnounceCore(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", text);
        }
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        if (!_initialSeeded)
        {
            _initialSeeded = true;
            _runner.SeedFromSteps(EffectiveSteps);
        }

        SyncRowMapWithSteps(EffectiveSteps);
        EnsureSelectedPathInitialized();
        SyncChromeImperative();
        SyncAllRowsImperative(animate: false);
        SyncPathDisplayImperative(animatePill: false);
        SyncResponsiveLayout();
        UpdateAutoPlay();
        UpdateClock();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopClock();
        CancelAutoPlayTimer();
        _onScreen = false;
        _menuOpen = false;
        if (_runner.IsRunning)
        {
            _autoRun = false;
            _runner.Reset();
        }
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void OnFlowReplaced()
    {
        var steps = EffectiveSteps;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in AiWorkflowFormat.All(steps))
        {
            ids.Add(s.Id);
        }
        bool shared = false;
        foreach (var key in _rows.Keys)
        {
            if (ids.Contains(key))
            {
                shared = true;
                break;
            }
        }
        if (!shared && _rows.Count > 0)
        {
            _runner.Reset();
            _runner.SeedFromSteps(steps);
        }
        _menuOpen = false;
        SyncRowMapWithSteps(steps);
        EnsureSelectedPathInitialized();
        Invalidate();
        UpdateAutoPlay();
        UpdateClock();
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _icons.Clear();
        if (IsMounted)
        {
            InvalidateAllSurfaces();
            UpdateClock();
        }
    }

    // ------------------------------------------------------------------ Autoplay

    private bool WantsAutoPlay => _autoPlay && !_interacted && !_isLoading && _onScreen && IsMounted && EffectiveSteps.Count > 0;

    private void CancelAutoPlayTimer()
    {
        _autoTimer?.Dispose();
        _autoTimer = null;
    }

    private void UpdateAutoPlay()
    {
        if (!WantsAutoPlay)
        {
            CancelAutoPlayTimer();
            if (!_onScreen && _autoRun && _runner.IsRunning)
            {
                _autoRun = false;
                _runner.Reset();
            }
            return;
        }
        if (_runner.IsRunning || _autoTimer is not null)
        {
            return;
        }
        var delay = ActivityLog
            ? (_runner.HasRun ? TimeSpan.FromMilliseconds(4200) : TimeSpan.FromMilliseconds(350))
            : _runner.HasRun ? AutoPlayPause : AutoPlayDelay;
        _autoTimer = Scheduler.Schedule(delay, () =>
        {
            _autoTimer = null;
            if (WantsAutoPlay && !_runner.IsRunning)
            {
                _autoRun = true;
                _runner.Start();
                UpdateClock();
            }
        });
    }

    private void StopAutoPlayOnInteraction()
    {
        if (_interacted) return;
        _interacted = true;
        _autoRun = false;
        CancelAutoPlayTimer();
    }

    // ------------------------------------------------------------------ Clock & Frame Loop (0 idle timers, 0 DOM rebuilds)

    private bool NeedsAnimationFrame()
    {
        if (!IsMounted) return false;
        var level = EffectiveMotionLevel;
        if (_railEngine.IsAnimating) return true;
        if (_pathTabsPill.IsAnimating) return true;
        if (_menuOpen && _menuHighlightPill.IsAnimating) return true;
        if (_pathSwapEngine.IsSwapping) return true;
        foreach (var row in _rows.Values)
        {
            if (row.DetailEngine.IsAnimating(level)) return true;
            if (row.StatusEngine.IsAnimating(level)) return true;
            if (row.OutputEngine.IsAnimating(level)) return true;
        }
        return false;
    }

    private void UpdateClock()
    {
        if (NeedsAnimationFrame())
        {
            EnsureClockRunning();
        }
        else
        {
            StopClock();
        }
    }

    private void EnsureClockRunning()
    {
        if (_frameTimer is not null || !IsMounted)
        {
            return;
        }
        if (Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopClock()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            StopClock();
            return;
        }
        if (_autoRun && FromSimulation && _runStep is null && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        double dt = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.001, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        var level = EffectiveMotionLevel;
        bool railDirty = false;

        if (_railEngine.Step(dt, level))
        {
            railDirty = true;
        }

        if (_pathTabsPill.Step(dt, level))
        {
            (_pathTabsPillRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_menuOpen && _menuHighlightPill.Step(dt, level))
        {
            (_menuHighlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_pathSwapEngine.Step(dt, level))
        {
            SyncPathSwapStylesImperative();
            railDirty = true;
        }

        foreach (var row in _rows.Values)
        {
            if (row.DetailEngine.Step(dt, level))
            {
                (row.DetailSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (row.StatusEngine.Step(dt, level))
            {
                (row.StatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            bool wasHeightMoving = row.OutputEngine.IsMoving;
            if (row.OutputEngine.Step(dt, level))
            {
                if (row.OutputSurfaceRef.Current is DrawingSurfaceElement outEl)
                {
                    if (wasHeightMoving || row.OutputEngine.IsMoving)
                    {
                        outEl.InvalidateLayout();
                        railDirty = true;
                    }
                    outEl.InvalidatePaint();
                }
            }
        }

        SyncResponsiveLayout();

        if (railDirty)
        {
            (_railSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (NeedsAnimationFrame() && Root?.Clock is { } nextClock)
        {
            _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            StopClock();
        }
    }

    // ------------------------------------------------------------------ Row & Path Synchronization

    private void SyncRowMapWithSteps(IReadOnlyList<AiWorkflowStep> steps)
    {
        var branch = AiWorkflowFormat.Branch(steps);
        var keep = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < steps.Count; i++)
        {
            var s = steps[i];
            keep.Add(s.Id);
            var row = EnsureRow(s);
            row.Step = s;
            row.IsBranchPathRow = false;
            row.BranchPathId = null;
        }

        if (branch is not null)
        {
            for (int p = 0; p < branch.Paths.Count; p++)
            {
                var path = branch.Paths[p];
                if (!_pathSlots.ContainsKey(path.Id))
                {
                    _pathSlots[path.Id] = new PathSlotState { PathId = path.Id };
                }
                for (int k = 0; k < path.Steps.Count; k++)
                {
                    var ps = path.Steps[k];
                    keep.Add(ps.Id);
                    var row = EnsureRow(ps);
                    row.Step = ps;
                    row.IsBranchPathRow = true;
                    row.BranchPathId = path.Id;
                }
            }
            foreach (var stalePath in _pathSlots.Keys.Where(id => branch.Paths.All(p => !string.Equals(p.Id, id, StringComparison.Ordinal))).ToList())
            {
                _pathSlots.Remove(stalePath);
            }
        }
        else
        {
            _pathSlots.Clear();
            _selectedPathId = null;
        }

        foreach (var staleId in _rows.Keys.Where(id => !keep.Contains(id)).ToList())
        {
            _rows.Remove(staleId);
        }
    }

    private RowState EnsureRow(AiWorkflowStep step)
    {
        if (_rows.TryGetValue(step.Id, out var existing))
        {
            return existing;
        }
        var row = new RowState
        {
            Id = step.Id,
            Step = step,
            DetailEngine = new AiWorkflowDetailEngine(),
            StatusEngine = new AiWorkflowStatusEngine(),
            OutputEngine = new AiWorkflowOutputEngine(),
        };
        row.PaintDetail = ctx =>
            row.DetailEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        row.PaintStatus = ctx =>
            row.StatusEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons, EffectiveMotionLevel);
        row.MeasureOutput = ctx =>
            row.OutputEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, EffectiveMotionLevel);
        row.PaintOutput = ctx =>
            row.OutputEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons);
        row.MeasureErrorText = ctx => MeasureRowErrorText(row, ctx.TextEngine, ctx.AvailableWidth);
        row.PaintErrorText = ctx => PaintRowErrorText(row, ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height));

        _rows[step.Id] = row;
        return row;
    }

    private void EnsureSelectedPathInitialized()
    {
        string? selected = SelectedPathId;
        _selectedPathId = selected;
        if (selected is not null && !string.Equals(_pathSwapEngine.CurrentPathId, selected, StringComparison.Ordinal))
        {
            _pathSwapEngine.Show(selected, 0f, 0f, EffectiveMotionLevel, animate: false);
        }
        else if (selected is null && _pathSwapEngine.CurrentPathId is not null)
        {
            _pathSwapEngine.Show(null, 0f, 0f, EffectiveMotionLevel, animate: false);
        }
    }

    private void SelectPathCore(string pathId, bool animate)
    {
        var branch = AiWorkflowFormat.Branch(EffectiveSteps);
        if (branch is null || branch.Paths.All(p => !string.Equals(p.Id, pathId, StringComparison.Ordinal)))
        {
            return;
        }
        if (string.Equals(_selectedPathId, pathId, StringComparison.Ordinal))
        {
            return;
        }

        float curH = _pathSwapRef.Current?.GetBoundingClientRect().Height ?? 0f;
        float targetH = EstimatePathHeight(branch, pathId);

        _selectedPathId = pathId;
        if (ActivityLog) Invalidate();
        _pathSwapEngine.Show(pathId, curH, targetH, EffectiveMotionLevel, animate && IsMounted);

        SyncPathDisplayImperative(animatePill: animate && IsMounted);
        (_railSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    private float EstimatePathHeight(AiWorkflowStep branch, string pathId)
    {
        var path = branch.Paths.FirstOrDefault(p => string.Equals(p.Id, pathId, StringComparison.Ordinal));
        if (path is null) return 0f;
        float rowH = StepRowHeight;
        float total = 0f;
        for (int i = 0; i < path.Steps.Count; i++)
        {
            total += rowH + (ActivityLog ? 16f : 0f);
            if (_rows.TryGetValue(path.Steps[i].Id, out var r))
            {
                total += (float)r.OutputEngine.DisplayedHeight;
            }
        }
        return total;
    }

    private void SyncPathDisplayImperative(bool animatePill)
    {
        string? selected = SelectedPathId;
        var tokens = ArcThemeManager.PeekTokens();

        // Update tab radio buttons & gliding pill
        Rect? selectedRect = null;
        if (_pathTabsTrackRef.Current is { } trackEl)
        {
            var trackBounds = trackEl.GetBoundingClientRect();
            foreach (var (pid, slot) in _pathSlots)
            {
                bool isSel = string.Equals(pid, selected, StringComparison.Ordinal);
                if (slot.TabButtonRef.Current is { } tabEl)
                {
                    slot.TabButtonRef.SetTabStop(isSel);
                    tabEl.SetStyleOverride("color", ArcSpecialAiParts.CssColor(isSel ? (ActivityLog ? ActivityAccent : tokens.Foreground) : tokens.TextMuted));
                    if (isSel)
                    {
                        var tb = tabEl.GetBoundingClientRect();
                        if (tb.Width > 0.5f && tb.Height > 0.5f)
                        {
                            selectedRect = new Rect(tb.Left - trackBounds.Left, tb.Top - trackBounds.Top, tb.Width, tb.Height);
                        }
                    }
                }
            }
        }
        if (selectedRect is { } rect)
        {
            _pathTabsPill.MoveTo(rect, EffectiveMotionLevel, animatePill);
            (_pathTabsPillRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        // Update step data-slots so FindAllBySlot("arc-ai-workflow-step") only matches visible steps on the rail
        foreach (var row in _rows.Values)
        {
            if (row.IsBranchPathRow && row.RowRef.Current is { } rowEl)
            {
                bool active = string.Equals(row.BranchPathId, selected, StringComparison.Ordinal);
                rowEl.SetAttributeOverride("data-slot", active ? "arc-ai-workflow-step" : "arc-ai-workflow-step-hidden");
            }
        }

        SyncPathSwapStylesImperative();
    }

    private void SyncPathSwapStylesImperative()
    {
        string? current = _pathSwapEngine.CurrentPathId ?? SelectedPathId;
        string? leaving = _pathSwapEngine.LeavingPathId;

        if (_pathSwapRef.Current is { } swapEl)
        {
            if (_pathSwapEngine.ConstrainedHeight is { } h)
            {
                swapEl.SetStyleOverride("height", FormattableString.Invariant($"{h:0.##}px"));
                swapEl.SetStyleOverride("overflow", "hidden");
            }
            else
            {
                swapEl.SetStyleOverride("height", null);
                swapEl.SetStyleOverride("overflow", null);
            }
        }

        foreach (var (pid, slot) in _pathSlots)
        {
            if (slot.ListRef.Current is not { } listEl) continue;
            if (string.Equals(pid, current, StringComparison.Ordinal))
            {
                listEl.SetStyleOverride("display", "flex");
                listEl.SetStyleOverride("position", "relative");
                listEl.SetStyleOverride("top", null);
                listEl.SetStyleOverride("left", null);
                listEl.SetStyleOverride("right", null);
                listEl.SetStyleOverride("pointer-events", "auto");
                listEl.SetStyleOverride("opacity", FormattableString.Invariant($"{_pathSwapEngine.CurrentOpacity:0.###}"));
            }
            else if (leaving is not null && string.Equals(pid, leaving, StringComparison.Ordinal))
            {
                listEl.SetStyleOverride("display", "flex");
                listEl.SetStyleOverride("position", "absolute");
                listEl.SetStyleOverride("top", "0px");
                listEl.SetStyleOverride("left", "0px");
                listEl.SetStyleOverride("right", "0px");
                listEl.SetStyleOverride("pointer-events", "none");
                listEl.SetStyleOverride("opacity", FormattableString.Invariant($"{_pathSwapEngine.LeavingOpacity:0.###}"));
            }
            else
            {
                listEl.SetStyleOverride("display", "none");
                listEl.SetStyleOverride("position", "relative");
                listEl.SetStyleOverride("opacity", "1");
            }
        }
    }

    private void SyncAllRowsImperative(bool animate)
    {
        foreach (var row in _rows.Values)
        {
            ApplyRowImperative(row, animate);
        }
    }

    private void ApplyRowImperative(RowState row, bool animate)
    {
        var step = row.Step;
        var state = _runner.Peek(step.Id);
        var status = state?.Status ?? AiWorkflowStepStatus.Idle;
        var level = EffectiveMotionLevel;
        bool running = _runner.IsRunning;

        // Detail / shimmering activity
        bool showActivity = status == AiWorkflowStepStatus.Running && !string.IsNullOrEmpty(step.Activity);
        string detail = showActivity ? step.Activity! : (step.Detail ?? string.Empty);
        if (row.DetailEngine.Configure(detail, status == AiWorkflowStepStatus.Running, level, animate))
        {
            (row.DetailSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (row.DetailSurfaceRef.Current is { } detEl)
        {
            detEl.SetStyleOverride("display", string.IsNullOrEmpty(detail) ? "none" : "block");
        }

        // Status slot
        if (row.StatusEngine.Configure(status, state?.Duration, EffectiveLabels, level, animate))
        {
            (row.StatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        // Skipped row dimming (0.6 opacity)
        string rowOpacity = status == AiWorkflowStepStatus.Skipped ? "0.6" : "1";
        row.TitleRef.Current?.SetStyleOverride("opacity", rowOpacity);
        row.MarkRef.Current?.SetStyleOverride("opacity", rowOpacity);

        // Output preview + spring height + chunked streaming
        var output = status == AiWorkflowStepStatus.Done ? state?.Output : null;
        if (ActivityLog && output is AiWorkflowRouteOutput) output = null;
        if (row.OutputEngine.SetOutput(output, step, EffectiveLabels, level, animate))
        {
            if (row.OutputSurfaceRef.Current is DrawingSurfaceElement outEl)
            {
                outEl.InvalidateLayout();
                outEl.InvalidatePaint();
            }
        }

        // Error & Retry block
        bool failed = status == AiWorkflowStepStatus.Failed;
        row.ErrorMessage = failed ? state?.Error : null;
        if (row.ErrorContainerRef.Current is { } errEl)
        {
            errEl.SetStyleOverride("display", failed ? "flex" : "none");
        }
        if (failed && row.ErrorTextSurfaceRef.Current is DrawingSurfaceElement errTxtEl)
        {
            errTxtEl.InvalidateLayout();
            errTxtEl.InvalidatePaint();
        }
        if (row.RetryButtonRef.Current is { } retryEl)
        {
            retryEl.SetAttributeOverride("aria-label", EffectiveLabels.Retry + " " + step.Title);
        }

        // Remove button visibility & enabled state
        UpdateRowRemoveReveal(row);

        // Accessible row attributes
        string spoken = status switch
        {
            AiWorkflowStepStatus.Running => EffectiveLabels.Running,
            AiWorkflowStepStatus.Done => EffectiveLabels.DoneSpoken(state?.Duration),
            AiWorkflowStepStatus.Failed => EffectiveLabels.Failed + ": " + state?.Error,
            AiWorkflowStepStatus.Skipped => EffectiveLabels.Skipped,
            _ => EffectiveLabels.NotRun,
        };
        row.StatusSurfaceRef.Current?.SetAttributeOverride("aria-label", spoken);
        if (row.RowRef.Current is { } rowEl)
        {
            rowEl.SetAttributeOverride("data-step-status", StepStatusAttribute(status));
            rowEl.SetAttributeOverride("aria-label", EffectiveLabels.StepName(step.Title, step.ResolveAppName(), spoken));
        }
    }

    private void UpdateRowRemoveReveal(RowState row)
    {
        if (row.RemoveButtonRef.Current is not { } remEl)
        {
            return;
        }
        bool canShow = _isEditable && row.Step.Kind != AiWorkflowStepKind.Trigger;
        bool disabled = _runner.IsRunning;
        row.RemoveButtonRef.SetTabStop(canShow && !disabled);
        bool revealed = canShow && !disabled && (_touch || row.Hovered || row.RemoveFocused);
        remEl.SetStyleOverride("visibility", canShow ? "visible" : "hidden");
        if (ActivityLog) remEl.SetStyleOverride("width", revealed ? "24px" : "0px");
        remEl.SetStyleOverride("opacity", revealed ? "1" : "0");
        remEl.SetStyleOverride("pointer-events", canShow && !disabled ? "auto" : "none");
        remEl.SetAttributeOverride("disabled", disabled ? "true" : null);
        remEl.SetAttributeOverride("aria-label", EffectiveLabels.Remove(row.Step.Title));
    }

    private void SyncChromeImperative()
    {
        var steps = EffectiveSteps;
        bool loading = _isLoading;
        bool empty = !loading && steps.Count == 0;
        bool running = _runner.IsRunning;

        _addButtonRef.SetTabStop(!running && (CanOpenMenu || _menuOpen));

        // Simulated pill badge
        if (_simulatedRef.Current is { } simEl)
        {
            simEl.SetStyleOverride("display", !ActivityLog && _runStep is null && !loading && !empty ? "inline-flex" : "none");
        }

        // Run / Stop button
        if (_runButtonEngine.Configure(running, EffectiveLabels, ActivityLog, _runner.HasRun))
        {
            if (_runSurfaceRef.Current is DrawingSurfaceElement rEl)
            {
                rEl.InvalidateLayout();
                rEl.InvalidatePaint();
            }
        }
        if (_runButtonRef.Current is { } runBtnEl)
        {
            bool enabled = !loading && !empty;
            runBtnEl.SetAttributeOverride("disabled", enabled ? null : "true");
            runBtnEl.SetAttributeOverride("aria-label", _runButtonEngine.Label);
            runBtnEl.SetStyleOverride("opacity", enabled ? "1" : "0.5");
            runBtnEl.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }

        // Footer summary
        string summary = ResolveSummaryText(steps);
        if (_summaryEngine.Configure(summary))
        {
            (_summarySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        // Root data attributes
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("aria-label", loading ? EffectiveLabels.Loading : DisplayedTitle);
            rootEl.SetAttributeOverride("data-running", running ? "true" : "false");
            rootEl.SetAttributeOverride("data-loading", loading ? "true" : "false");
            rootEl.SetAttributeOverride("data-empty", empty ? "true" : "false");
            rootEl.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");
            rootEl.SetAttributeOverride("data-editable", _isEditable ? "true" : "false");
        }
    }

    private string ResolveSummaryText(IReadOnlyList<AiWorkflowStep> steps)
    {
        if (ActivityLog)
        {
            var labels = EffectiveLabels;
            if (_isLoading) return labels.LoadingSteps;
            if (steps.Count == 0) return labels.NoSteps;
            if (_runner.IsRunning) return labels.RunningTest;
            if (_runStep is null)
            {
                var all = AiWorkflowFormat.All(steps);
                if (_runner.LastStatus == AiWorkflowRunStatus.Passed)
                {
                    // A test run reports work time. Connector travel and pauses only pace the presentation.
                    var elapsed = TimeSpan.Zero;
                    foreach (var step in all)
                    {
                        if (_runner.Peek(step.Id) is { Status: AiWorkflowStepStatus.Done, Duration: { } duration })
                            elapsed += duration;
                    }
                    return _touchFooter ? labels.Passed(elapsed) : labels.SimulatedPassed(labels.Duration(elapsed));
                }
                if (!_runner.HasRun) return labels.StepsReady(all.Count());
            }
        }
        if (_runner.IsRunning) return EffectiveLabels.Testing;
        if (_runner.LastStatus == AiWorkflowRunStatus.Passed) return EffectiveLabels.Passed(_runner.LastDuration);
        if (_runner.LastStatus == AiWorkflowRunStatus.Failed && _runner.FailedStepId is { } failedId)
        {
            string title = failedId;
            foreach (var s in AiWorkflowFormat.All(steps))
            {
                if (string.Equals(s.Id, failedId, StringComparison.Ordinal))
                {
                    title = s.Title;
                    break;
                }
            }
            return EffectiveLabels.FailedAt(title);
        }
        if (_runner.WasStopped) return EffectiveLabels.Stopped;
        return EffectiveLabels.Ready;
    }

    private void SyncResponsiveLayout()
    {
        if (_rootRef.Current is not { } rootEl) return;
        float w = rootEl.GetBoundingClientRect().Width;
        if (w <= 1f) return;
        UpdateCardWidth(w);
    }

    private void UpdateCardWidth(float width)
    {
        if (width <= 1f) return;
        bool narrow = ActivityLog ? width <= 336 : width < NarrowWidth;
        bool touchFooter = ActivityLog && width < 555;
        if (narrow == _isNarrow && touchFooter == _touchFooter) return;

        _isNarrow = narrow;
        _touchFooter = touchFooter;
        if (ActivityLog) Invalidate();
        ApplyNarrowImperative();
    }

    private void ApplyNarrowImperative()
    {
        _rootRef.Current?.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");

        if (_headerRef.Current is { } headerEl)
        {
            headerEl.SetStyleOverride("padding", ActivityLog ? "12px 12px 12px 16px" : _isNarrow ? "12px 12px 12px 14px" : "14px 14px 12px 16px");
        }
        if (_headerGridRef.Current is { } hgEl)
        {
            hgEl.SetStyleOverride("flex-direction", !ActivityLog && _isNarrow ? "column" : "row");
            hgEl.SetStyleOverride("align-items", !ActivityLog && _isNarrow ? "flex-start" : "center");
        }
        if (_actionsRef.Current is { } actEl)
        {
            actEl.SetStyleOverride("margin-top", !ActivityLog && _isNarrow ? "10px" : "0px");
        }
        if (_bodyRef.Current is { } bodyEl)
        {
            bodyEl.SetStyleOverride("padding", ActivityLog ? "12px 14px" : _isNarrow ? "8px 12px" : "10px 16px");
        }
        if (_footerRef.Current is { } footerEl)
        {
            footerEl.SetStyleOverride("padding", ActivityLog ? "8px 8px 8px 10px" : _isNarrow ? "8px 6px" : "8px 10px");
        }

        string rowH = StepRowStyle;
        string statusW = _isNarrow ? "64px" : "72px";
        foreach (var row in _rows.Values)
        {
            row.HeadRef.Current?.SetStyleOverride("min-height", rowH);
            row.TextWrapRef.Current?.SetStyleOverride("flex-direction", _isNarrow ? "column" : "row");
            row.TextWrapRef.Current?.SetStyleOverride("align-items", _isNarrow ? "flex-start" : "center");
            row.DetailSurfaceRef.Current?.SetStyleOverride("margin-left", _isNarrow ? "0px" : "6px");
            row.StatusSurfaceRef.Current?.SetStyleOverride("width", statusW);
            (row.DetailSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (row.StatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        (_railSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateAllSurfaces()
    {
        (_railSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_pathTabsPillRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_menuHighlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_runSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_summarySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        foreach (var row in _rows.Values)
        {
            (row.DetailSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (row.StatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (row.OutputSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (row.ErrorTextSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    // ------------------------------------------------------------------ Surface paint callbacks

    private void PaintRailSurface(DrawingSurfacePaintContext ctx)
    {
        _markScratch.Clear();
        if (_railHostRef.Current is { } railHostEl)
        {
            var hostRect = railHostEl.GetBoundingClientRect();
            float fallbackHalf = StepRowHeight * 0.5f;
            var steps = EffectiveSteps;
            for (int i = 0; i < steps.Count; i++)
            {
                CollectMark(steps[i].Id, hostRect.Top, fallbackHalf);
            }
            var branch = AiWorkflowFormat.Branch(steps);
            string? selected = SelectedPathId;
            if (branch is not null && selected is not null)
            {
                var path = branch.Paths.FirstOrDefault(p => string.Equals(p.Id, selected, StringComparison.Ordinal));
                if (path is not null)
                {
                    for (int k = 0; k < path.Steps.Count; k++)
                    {
                        CollectMark(path.Steps[k].Id, hostRect.Top, fallbackHalf);
                    }
                }
            }
        }
        _railEngine.SetMarks(_markScratch);
        _railEngine.Paint(ctx.DrawingContext, ArcThemeManager.PeekTokens(), EffectiveMotionLevel, ActivityLog ? ActivityAccent : null);
    }

    private void CollectMark(string stepId, float hostTop, float fallbackHalf)
    {
        if (!_rows.TryGetValue(stepId, out var row)) return;
        float centerY;
        if (row.MarkRef.Current is { } markEl)
        {
            var mr = markEl.GetBoundingClientRect();
            if (mr.Height <= 0.5f) return;
            centerY = mr.Center.Y - hostTop;
        }
        else if (row.RowRef.Current is { } rowEl)
        {
            var rr = rowEl.GetBoundingClientRect();
            if (rr.Height <= 0.5f) return;
            centerY = rr.Top - hostTop + fallbackHalf;
        }
        else
        {
            return;
        }
        var status = _runner.StatusOf(stepId);
        bool reached = status is AiWorkflowStepStatus.Running or AiWorkflowStepStatus.Done or AiWorkflowStepStatus.Failed;
        _markScratch.Add(new AiWorkflowRailEngine.MarkPoint(stepId, centerY, reached));
    }

    private void PaintPathTabsPillSurface(DrawingSurfacePaintContext ctx)
    {
        if (!_pathTabsPill.HasTarget)
        {
            SyncPathDisplayImperative(animatePill: false);
        }
        var tokens = ArcThemeManager.PeekTokens();
        _pathTabsPill.Paint(ctx.DrawingContext,
            ActivityLog ? ArcSpecialAiParts.WithAlpha(ActivityAccent, .09f) : tokens.Surface,
            6f, shadow: !ActivityLog, tokens.Foreground);
    }

    private void PaintMenuHighlightSurface(DrawingSurfacePaintContext ctx)
    {
        if (!_menuHighlightPill.HasTarget && _menuHighlightIndex >= 0)
        {
            MoveMenuHighlight(_menuHighlightIndex, animate: false);
        }
        var tokens = ArcThemeManager.PeekTokens();
        _menuHighlightPill.Paint(ctx.DrawingContext, tokens.SurfaceMuted, 8f, shadow: false, Color.Transparent);
    }

    private void PaintRunButtonSurface(DrawingSurfacePaintContext ctx)
        => _runButtonEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons);

    private void PaintSummarySurface(DrawingSurfacePaintContext ctx)
        => _summaryEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(), ActivityLog, _icons, _runner.LastStatus);

    private static Size MeasureRowErrorText(RowState row, TextEngine engine, float availableWidth)
    {
        if (string.IsNullOrEmpty(row.ErrorMessage))
        {
            return default;
        }
        float w = float.IsFinite(availableWidth) && availableWidth > 16f ? availableWidth : 440f;
        var layout = row.ErrorTextCache.Get(engine, row.ErrorMessage, AiWorkflowMetrics.OutputFontSize, AiWorkflowMetrics.OutputLineHeight, FontWeight.Normal, w, maxLines: 0);
        return new Size(w, layout.Height);
    }

    private static void PaintRowErrorText(RowState row, DrawingContext dc, TextEngine engine, Size size)
    {
        if (string.IsNullOrEmpty(row.ErrorMessage) || size.Width <= 1f || size.Height <= 0.5f)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        var layout = row.ErrorTextCache.Get(engine, row.ErrorMessage, AiWorkflowMetrics.OutputFontSize, AiWorkflowMetrics.OutputLineHeight, FontWeight.Normal, size.Width, maxLines: 0);
        layout.Paint(dc, Point.Zero, new Paint(row.OutputEngine.ActivityLog ? tokens.TextSecondary : tokens.Danger));
    }

    // ------------------------------------------------------------------ Add-Step Command Menu Logic

    private void RefreshCatalogFilter()
    {
        _filteredCatalog.Clear();
        bool allowsBranch = AiWorkflowFormat.Branch(EffectiveSteps) is null;
        var items = AiWorkflowFormat.Filter(EffectiveCatalog, _menuQuery, allowsBranch);
        for (int i = 0; i < items.Count; i++)
        {
            _filteredCatalog.Add(items[i]);
        }
    }

    private void MoveMenuHighlight(int index, bool animate)
    {
        _menuHighlightIndex = index;
        if (index < 0 || index >= _filteredCatalog.Count || index >= _menuRowRefs.Count)
        {
            _menuHighlightPill.Hide(animate);
            (_menuHighlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }
        if (_menuListRef.Current is { } listEl && _menuRowRefs[index].Current is { } rowEl)
        {
            var lb = listEl.GetBoundingClientRect();
            var rb = rowEl.GetBoundingClientRect();
            if (rb.Width > 0.5f && rb.Height > 0.5f)
            {
                _menuHighlightPill.MoveTo(
                    new Rect(rb.Left - lb.Left, rb.Top - lb.Top, rb.Width, rb.Height),
                    EffectiveMotionLevel,
                    animate);
                (_menuHighlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
                UpdateClock();
            }
        }
    }

    private void PickCatalogItem(AiWorkflowCatalogItem item)
    {
        CloseAddMenu(returnFocus: true);
        AddStep(item);
    }

    private void OnMenuSearchKeyDown(KeyEvent e)
    {
        StopAutoPlayOnInteraction();
        if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
        {
            e.PreventDefault();
            if (_filteredCatalog.Count > 0)
            {
                MoveMenuHighlight((_menuHighlightIndex + 1) % _filteredCatalog.Count, animate: true);
            }
            return;
        }
        if (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
        {
            e.PreventDefault();
            if (_filteredCatalog.Count > 0)
            {
                MoveMenuHighlight(_menuHighlightIndex <= 0 ? _filteredCatalog.Count - 1 : _menuHighlightIndex - 1, animate: true);
            }
            return;
        }
        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            e.PreventDefault();
            if (_menuHighlightIndex >= 0 && _menuHighlightIndex < _filteredCatalog.Count)
            {
                PickCatalogItem(_filteredCatalog[_menuHighlightIndex]);
            }
            return;
        }
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            CloseAddMenu(returnFocus: true);
            return;
        }
        if (string.IsNullOrEmpty(_menuQuery) && e.Key.Length == 1 && e.Key[0] is >= '1' and <= '9')
        {
            int idx = e.Key[0] - '1';
            if (idx >= 0 && idx < _filteredCatalog.Count)
            {
                e.PreventDefault();
                PickCatalogItem(_filteredCatalog[idx]);
            }
        }
    }

    private void OnPathTabKeyDown(string pathId, KeyEvent e)
    {
        StopAutoPlayOnInteraction();
        var branch = AiWorkflowFormat.Branch(EffectiveSteps);
        if (branch is null || branch.Paths.Count == 0) return;

        int cur = -1;
        for (int i = 0; i < branch.Paths.Count; i++)
        {
            if (string.Equals(branch.Paths[i].Id, pathId, StringComparison.Ordinal))
            {
                cur = i;
                break;
            }
        }
        if (cur < 0) return;

        int next = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => (cur + 1) % branch.Paths.Count,
            "ArrowLeft" or "ArrowUp" => (cur - 1 + branch.Paths.Count) % branch.Paths.Count,
            "Home" => 0,
            "End" => branch.Paths.Count - 1,
            _ => -1,
        };
        if (next < 0) return;
        e.PreventDefault();
        string targetId = branch.Paths[next].Id;
        SelectPathCore(targetId, animate: true);
        if (_pathSlots.TryGetValue(targetId, out var slot))
        {
            slot.TabButtonRef.Current?.Focus();
        }
    }

    private void OnRowKeyDown(RowState row, KeyEvent e)
    {
        StopAutoPlayOnInteraction();
        if ((e.Modifiers & KeyModifiers.Alt) == 0 || !_isEditable || _runner.IsRunning)
        {
            return;
        }
        if (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveStep(row.Id, -1);
        }
        else if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveStep(row.Id, +1);
        }
    }

    // ------------------------------------------------------------------ Build (structural only; 0 rebuilds during runs/animations)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? AiWorkflowLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var steps = EffectiveSteps;
        var labels = EffectiveLabels;
        bool loading = _isLoading;
        bool empty = !loading && steps.Count == 0;
        bool running = _runner.IsRunning;

        SyncRowMapWithSteps(steps);
        EnsureSelectedPathInitialized();

        // Sync engines before painting initial build
        _runButtonEngine.Configure(running, labels, ActivityLog, _runner.HasRun);
        _summaryEngine.Configure(ResolveSummaryText(steps));
        foreach (var row in _rows.Values)
        {
            var st = _runner.Peek(row.Id);
            var status = st?.Status ?? AiWorkflowStepStatus.Idle;
            bool act = status == AiWorkflowStepStatus.Running && !string.IsNullOrEmpty(row.Step.Activity);
            string det = act ? row.Step.Activity! : (row.Step.Detail ?? string.Empty);
            row.DetailEngine.Configure(det, status == AiWorkflowStepStatus.Running, EffectiveMotionLevel, animate: false);
            row.StatusEngine.IdleText = !ActivityLog ? string.Empty : row.Step.Kind switch
            {
                AiWorkflowStepKind.Trigger => labels.Trigger,
                AiWorkflowStepKind.Ai => labels.AiStep,
                AiWorkflowStepKind.Branch => labels.Branch,
                _ => labels.ActionStep,
            };
            row.OutputEngine.ActivityLog = ActivityLog;
            row.StatusEngine.Configure(status, st?.Duration, labels, EffectiveMotionLevel, animate: false);
            var outp = status == AiWorkflowStepStatus.Done ? st?.Output : null;
            if (ActivityLog && outp is AiWorkflowRouteOutput) outp = null;
            row.OutputEngine.SetOutput(outp, row.Step, labels, EffectiveMotionLevel, animate: false);
            row.ErrorMessage = status == AiWorkflowStepStatus.Failed ? st?.Error : null;
        }

        // 1. Header
        var headingChildren = new NodeList(2);
        string title = DisplayedTitle;
        if (!string.IsNullOrEmpty(title))
        {
            headingChildren.Add(new UIText(title)
            {
                Class = ActivityLog ? "truncate text-[13px] leading-[14px] font-medium text-foreground" : "truncate text-sm font-medium leading-5 tracking-[-0.01em] text-foreground",
            });
        }
        string desc = DisplayedDescription;
        if (!string.IsNullOrEmpty(desc))
        {
            headingChildren.Add(new UIText(desc)
            {
                Class = ActivityLog ? "truncate text-xs leading-4 text-muted" : "truncate text-xs leading-[18px] text-muted",
            });
        }

        var simulatedBadge = new Div
        {
            Ref = _simulatedRef,
            Class = "inline-flex h-[22px] shrink-0 items-center rounded-pill border border-border px-2 text-[11.5px] text-muted",
            Style = (!ActivityLog && _runStep is null && !loading && !empty) ? "display:inline-flex;" : "display:none;",
            Children = [new UIText(labels.Simulated)],
        };
        simulatedBadge.Attributes["data-slot"] = "arc-ai-workflow-simulated";

        var runSurface = new DrawingSurface(_paintRunButton)
        {
            Ref = _runSurfaceRef,
            Measure = _measureRunButton,
            ClipToBounds = false,
            Class = "block pointer-events-none select-none",
        };
        runSurface.Attributes["aria-hidden"] = "true";

        var runButton = new UIButton
        {
            Ref = _runButtonRef,
            Disabled = loading || empty,
            AriaLabel = _runButtonEngine.Label,
            Class = ActivityLog
                ? "inline-flex h-8 min-w-28 shrink-0 items-center justify-center rounded-[13px] bg-accent hover:bg-accent-strong cursor-pointer transition-colors disabled:opacity-50"
                : "inline-flex h-7 shrink-0 cursor-pointer items-center justify-center rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50",
            OnClick = _ =>
            {
                StopAutoPlayOnInteraction();
                if (_runner.IsRunning) StopRun();
                else StartRun();
            },
            Children = [runSurface],
        };
        runButton.Attributes["type"] = "button";
        runButton.Attributes["data-slot"] = "arc-ai-workflow-run";

        var actions = new Div
        {
            Ref = _actionsRef,
            Class = "flex shrink-0 items-center gap-2",
            Children = [simulatedBadge, runButton],
        };

        var headerGrid = new Div
        {
            Ref = _headerGridRef,
            Class = "flex items-center justify-between gap-3",
            Style = !ActivityLog && _isNarrow ? "flex-direction:column;align-items:flex-start;" : "flex-direction:row;align-items:center;",
            Children =
            [
                new Div { Class = "flex min-w-0 flex-1 flex-col gap-[1px]", Children = headingChildren },
                actions,
            ],
        };

        var header = new Div
        {
            Ref = _headerRef,
            Class = ActivityLog ? "w-full border-b border-border-subtle" : "w-full",
            Style = ActivityLog ? "padding:12px 12px 12px 16px;" : _isNarrow ? "padding:12px 12px 12px 14px;" : "padding:14px 14px 12px 16px;",
            Children = [headerGrid],
        };
        header.Attributes["data-slot"] = "arc-ai-workflow-header";

        // 2. Body (Rail + Steps OR Empty OR Skeleton)
        var bodyChildren = new NodeList(2);
        if (loading)
        {
            bodyChildren.Add(BuildSkeletonNode());
        }
        else if (empty)
        {
            bodyChildren.Add(BuildEmptyNode(labels));
        }
        else
        {
            bodyChildren.Add(BuildRailAndStepsNode(steps, labels));
        }

        var body = new Div
        {
            Ref = _bodyRef,
            Class = "relative w-full",
            Style = ActivityLog ? "padding:12px 14px;" : _isNarrow ? "padding:8px 12px;" : "padding:10px 16px;",
            Children = bodyChildren,
        };
        body.Attributes["data-slot"] = "arc-ai-workflow-body";

        // 3. Footer (Add step button + Summary + optional Add menu popover)
        var rootChildren = new NodeList(5) { header, body };
        if (ActivityLog || (!loading && !empty))
        {
            rootChildren.Add(BuildFooterNode(labels));
        }

        // 4. Polite screen-reader announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-ai-workflow-announcer";
        rootChildren.Add(announcer);

        var widthProbe = new DrawingSurface(static _ => { })
        {
            Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : AiWorkflowMetrics.CardMaxWidth, 1f),
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f)
                {
                    UpdateCardWidth(ActivityLog ? box.Width + 2 : box.Width);
                }
            },
            Class = "pointer-events-none absolute top-0 left-0 right-0 block h-[1px]",
        };
        widthProbe.Attributes["aria-hidden"] = "true";
        rootChildren.Add(widthProbe);

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = loading ? labels.Loading : title,
            OnPointerDown = e =>
            {
                if (e.PointerType == PointerType.Touch && !_touch)
                {
                    _touch = true;
                    foreach (var r in _rows.Values) UpdateRowRemoveReveal(r);
                }
                StopAutoPlayOnInteraction();
            },
            OnKeyDown = _ => StopAutoPlayOnInteraction(),
            Children = rootChildren,
        };
        root.Attributes["data-running"] = running ? "true" : "false";
        root.Attributes["data-loading"] = loading ? "true" : "false";
        root.Attributes["data-empty"] = empty ? "true" : "false";
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-editable"] = _isEditable ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-ai-workflow",
            "relative flex w-full max-w-[640px] flex-col border border-border bg-surface text-foreground "
                + (ActivityLog ? "rounded-[20px]" : "rounded-[16px]"),
            Class,
            Rest);
    }

    private Node BuildRailAndStepsNode(IReadOnlyList<AiWorkflowStep> steps, AiWorkflowLabels labels)
    {
        var branch = AiWorkflowFormat.Branch(steps);
        string? selectedPath = SelectedPathId;

        var railSurface = new DrawingSurface(_paintRail)
        {
            Ref = _railSurfaceRef,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = labels.StepsName,
            Class = "pointer-events-none absolute inset-0 block",
            Style = "z-index:0;",
        };
        railSurface.Attributes["data-slot"] = "arc-ai-workflow-rail";

        var stackChildren = new NodeList(steps.Count + 1);
        for (int i = 0; i < steps.Count; i++)
        {
            var st = steps[i];
            var row = _rows[st.Id];
            bool isActiveBranch = ReferenceEquals(st, branch);
            stackChildren.Add(BuildStepRowNode(row, labels, isActiveBranch ? branch : null, selectedPath, isVisiblePath: true));
        }

        if (branch is not null && branch.Paths.Count > 0)
        {
            var swapChildren = new NodeList(branch.Paths.Count);
            for (int p = 0; p < branch.Paths.Count; p++)
            {
                var path = branch.Paths[p];
                bool isSel = string.Equals(path.Id, selectedPath, StringComparison.Ordinal);
                var slot = _pathSlots[path.Id];
                var pathRowNodes = new NodeList(path.Steps.Count);
                for (int k = 0; k < path.Steps.Count; k++)
                {
                    var pRow = _rows[path.Steps[k].Id];
                    pathRowNodes.Add(BuildStepRowNode(pRow, labels, branchForTabs: null, selectedPath, isVisiblePath: isSel));
                }

                var pathList = new Div
                {
                    Key = "path-" + path.Id,
                    Ref = slot.ListRef,
                    AriaLabel = labels.PathName(path.Label),
                    Class = "flex w-full flex-col",
                    Style = isSel ? "display:flex;position:relative;opacity:1;" : "display:none;position:relative;opacity:1;",
                    Children = pathRowNodes,
                };
                pathList.Attributes["data-slot"] = "arc-ai-workflow-path";
                pathList.Attributes["data-path-id"] = path.Id;
                swapChildren.Add(pathList);
            }

            var pathSwap = new Div
            {
                Ref = _pathSwapRef,
                Class = "relative flex w-full flex-col",
                Children = swapChildren,
            };
            pathSwap.Attributes["data-slot"] = "arc-ai-workflow-path-swap";
            stackChildren.Add(pathSwap);
        }

        var stack = new Div
        {
            Class = "relative flex w-full flex-col",
            Style = "z-index:1;",
            Children = stackChildren,
        };

        var host = new Div
        {
            Ref = _railHostRef,
            AriaLabel = labels.StepsName,
            Class = "relative flex w-full flex-col",
            Children = [railSurface, stack],
        };
        return host;
    }

    private Node BuildStepRowNode(
        RowState row,
        AiWorkflowLabels labels,
        AiWorkflowStep? branchForTabs,
        string? selectedPath,
        bool isVisiblePath)
    {
        var step = row.Step;
        var st = _runner.Peek(step.Id);
        var status = st?.Status ?? AiWorkflowStepStatus.Idle;
        bool skipped = status == AiWorkflowStepStatus.Skipped;
        bool failed = status == AiWorkflowStepStatus.Failed;
        bool canRemove = _isEditable && step.Kind != AiWorkflowStepKind.Trigger;
        bool running = _runner.IsRunning;

        // 20x20 hairline app mark on Surface so the 1px rail passes cleanly behind it
        var app = step.ResolveApp();
        var markDoc = app?.Mark ?? step.Kind switch
        {
            AiWorkflowStepKind.Trigger => ArcIcons.Zap,
            AiWorkflowStepKind.Ai => ArcIcons.Sparkles,
            AiWorkflowStepKind.Branch => ArcIcons.GitBranch,
            _ => ArcIcons.Circle,
        };
        bool accentMark = app?.IsAccent ?? step.Kind == AiWorkflowStepKind.Ai;

        var mark = new Div
        {
            Ref = row.MarkRef,
            Class = ArcSpecialAiParts.Cn(
                ActivityLog ? "flex size-5 shrink-0 items-center justify-center bg-surface"
                    : "flex size-5 shrink-0 items-center justify-center rounded-[6px] border border-border bg-surface",
                accentMark ? "text-accent" : "text-foreground"),
            Style = skipped ? "opacity:0.6;" : "opacity:1;",
            Children = [ArcSpecialAiParts.Glyph(markDoc, ActivityLog ? "size-4 pointer-events-none" : "size-3 pointer-events-none")],
        };
        mark.Attributes["data-slot"] = "arc-ai-workflow-step-mark";

        // Title + detail/shimmering activity surface
        var titleText = new UIText(step.Title)
        {
            Ref = row.TitleRef,
            Class = "shrink-0 truncate text-[13px] font-medium leading-[18px] text-foreground",
            Style = skipped ? "opacity:0.6;" : "opacity:1;",
        };

        var detailSurface = new DrawingSurface(row.PaintDetail!)
        {
            Ref = row.DetailSurfaceRef,
            Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? MathF.Max(16f, ctx.AvailableWidth) : 180f, AiWorkflowMetrics.TitleLineHeight),
            ClipToBounds = false,
            Class = "block min-w-0 flex-1 select-none",
            Style = (string.IsNullOrEmpty(row.DetailEngine.Text) ? "display:none;" : "display:block;")
                + (_isNarrow ? "margin-left:0px;height:18px;" : "margin-left:6px;height:18px;"),
        };
        detailSurface.Attributes["data-slot"] = "arc-ai-workflow-step-detail";

        var textWrap = new Div
        {
            Ref = row.TextWrapRef,
            Class = "flex min-w-0 flex-1 overflow-hidden",
            Style = _isNarrow
                ? "margin-left:10px;margin-right:8px;flex-direction:column;align-items:flex-start;"
                : "margin-left:10px;margin-right:8px;flex-direction:row;align-items:center;",
            Children = [titleText, detailSurface],
        };

        // Fixed-width right status slot (72px / 64px narrow)
        var statusSurface = new DrawingSurface(row.PaintStatus!)
        {
            Ref = row.StatusSurfaceRef,
            Measure = _ => new Size(_isNarrow ? AiWorkflowMetrics.NarrowStatusWidth : AiWorkflowMetrics.StatusWidth, 20f),
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = status.ToString(),
            Class = "block shrink-0 select-none",
            Style = _isNarrow ? "width:64px;height:20px;" : "width:72px;height:20px;",
        };
        statusSurface.Attributes["data-slot"] = "arc-ai-workflow-step-status";

        // 24x24 hover/focus-revealed remove button
        bool revealed = canRemove && !running && (_touch || row.Hovered || row.RemoveFocused);
        var removeBtn = row.RemoveButtonRef.Render("remove", canRemove && !running, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                AriaLabel = labels.Remove(step.Title),
                Class = (ActivityLog ? "" : "ml-1 ") + "inline-flex size-6 shrink-0 cursor-pointer items-center justify-center rounded-[8px] border-0 bg-transparent text-muted transition-opacity hover:bg-surface-muted hover:text-foreground focus-visible:opacity-100 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = (ActivityLog && !revealed ? "width:0;" : "") + (canRemove ? "visibility:visible;" : "visibility:hidden;")
                    + (revealed ? "opacity:1;" : "opacity:0;")
                    + (enabled ? "pointer-events:auto;" : "pointer-events:none;"),
                OnClick = _ =>
                {
                    StopAutoPlayOnInteraction();
                    RemoveStep(row.Id);
                },
                OnFocus = _ =>
                {
                    row.RemoveFocused = true;
                    UpdateRowRemoveReveal(row);
                },
                OnBlur = _ =>
                {
                    row.RemoveFocused = false;
                    UpdateRowRemoveReveal(row);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["data-slot"] = "arc-ai-workflow-remove";
            return inner;
        });

        var head = new Div
        {
            Ref = row.HeadRef,
            Class = "flex w-full items-center",
            Style = "min-height:" + StepRowStyle + ";",
            Children = [mark, textWrap, statusSurface, removeBtn],
        };

        // Body aligned under title (BodyIndent = 30px)
        var bodyChildren = new NodeList(3);

        // Inline output preview surface (spring height + streaming)
        var outputSurface = new DrawingSurface(row.PaintOutput!)
        {
            Ref = row.OutputSurfaceRef,
            Measure = row.MeasureOutput!,
            ClipToBounds = false,
            Class = "block w-full select-none",
        };
        outputSurface.Attributes["data-slot"] = "arc-ai-workflow-step-output";
        bodyChildren.Add(outputSurface);

        // Inline error + Retry container
        var errorTextSurface = new DrawingSurface(row.PaintErrorText!)
        {
            Ref = row.ErrorTextSurfaceRef,
            Measure = row.MeasureErrorText!,
            ClipToBounds = false,
            Class = ActivityLog && !_isNarrow ? "block min-w-0 flex-1 select-none" : "block w-full select-none",
        };
        var retryBtn = new UIButton
        {
            Ref = row.RetryButtonRef,
            AriaLabel = labels.Retry + " " + step.Title,
            Class = ActivityLog
                ? "inline-flex h-8 shrink-0 cursor-pointer items-center gap-2 self-start rounded-[13px] border border-border-subtle bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted"
                : "inline-flex h-[26px] cursor-pointer items-center self-start rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                StopAutoPlayOnInteraction();
                Retry();
            },
            Children = ActivityLog ? [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText(labels.Retry)] : [new UIText(labels.Retry)],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-ai-workflow-retry";

        var errorBox = new Div
        {
            Ref = row.ErrorContainerRef,
            Class = ActivityLog && !_isNarrow ? "flex-row gap-6 pb-2" : "flex-col gap-1.5 pb-2",
            Style = failed ? "display:flex;" : "display:none;",
            Children = [errorTextSurface, retryBtn],
        };
        errorBox.Attributes["data-slot"] = "arc-ai-workflow-step-error";
        bodyChildren.Add(errorBox);

        // Branch path tabs (only on the active branch when it has > 1 path)
        if (branchForTabs is not null && branchForTabs.Paths.Count > 1)
        {
            bodyChildren.Add(BuildBranchPathTabsNode(branchForTabs, selectedPath, labels));
        }

        var rowBody = new Div
        {
            Class = "flex flex-col",
            Style = ActivityLog ? "margin-left:28px;" : "margin-left:30px;",
            Children = bodyChildren,
        };

        string spoken = status switch
        {
            AiWorkflowStepStatus.Running => labels.Running,
            AiWorkflowStepStatus.Done => labels.DoneSpoken(st?.Duration),
            AiWorkflowStepStatus.Failed => labels.Failed + ": " + st?.Error,
            AiWorkflowStepStatus.Skipped => labels.Skipped,
            _ => labels.NotRun,
        };

        if (ActivityLog)
        {
            textWrap.Style = "margin-left:" + (_isNarrow ? "4px;" : "8px;") + "margin-right:8px;"
                + (_isNarrow ? "flex-direction:column;align-items:flex-start;" : "flex-direction:row;align-items:center;");
            if (_isNarrow) rowBody.Class += " pt-0.5";
        }

        var rowRoot = new Div
        {
            Key = "row-" + step.Id,
            Ref = row.RowRef,
            AriaLabel = labels.StepName(step.Title, step.ResolveAppName(), spoken),
            Class = ActivityLog && !ReferenceEquals(step, EffectiveSteps[0]) ? "flex w-full flex-col pt-4" : "flex w-full flex-col",
            OnPointerEnter = _ =>
            {
                row.Hovered = true;
                UpdateRowRemoveReveal(row);
            },
            OnPointerLeave = _ =>
            {
                row.Hovered = false;
                UpdateRowRemoveReveal(row);
            },
            OnKeyDown = e => OnRowKeyDown(row, e),
            Children = [head, rowBody],
        };
        rowRoot.Attributes["data-slot"] = isVisiblePath ? "arc-ai-workflow-step" : "arc-ai-workflow-step-hidden";
        rowRoot.Attributes["data-step-id"] = step.Id;
        rowRoot.Attributes["data-step-kind"] = step.Kind.ToString().ToLowerInvariant();
        rowRoot.Attributes["data-step-status"] = StepStatusAttribute(status);
        return rowRoot;
    }

    private Node BuildBranchPathTabsNode(AiWorkflowStep branch, string? selectedPath, AiWorkflowLabels labels)
    {
        var pillSurface = new DrawingSurface(_paintPathTabsPill)
        {
            Ref = _pathTabsPillRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
            Style = "z-index:0;",
        };
        pillSurface.Attributes["aria-hidden"] = "true";

        var tabButtons = new NodeList(branch.Paths.Count);
        for (int i = 0; i < branch.Paths.Count; i++)
        {
            var path = branch.Paths[i];
            string pathId = path.Id;
            bool isSel = string.Equals(pathId, selectedPath, StringComparison.Ordinal);
            var slot = _pathSlots[pathId];

            tabButtons.Add(slot.TabButtonRef.Render("tab-" + pathId, isSel, active =>
            {
                var btn = new UIButton
                {
                    AriaLabel = path.Label,
                    Class = ArcSpecialAiParts.Cn(
                        (ActivityLog ? "h-7 " : "h-6 ") + "relative inline-flex cursor-pointer items-center justify-center rounded-[6px] border-0 bg-transparent px-2.5 text-xs font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        active ? "text-foreground" : "text-muted hover:text-secondary"),
                    OnClick = _ =>
                    {
                        StopAutoPlayOnInteraction();
                        SelectPathCore(pathId, animate: true);
                    },
                    OnKeyDown = e => OnPathTabKeyDown(pathId, e),
                    Children = [new UIText(path.Label)],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["role"] = "radio";
                btn.Attributes["aria-checked"] = active ? "true" : "false";
                btn.Attributes["data-slot"] = "arc-ai-workflow-path-tab";
                btn.Attributes["data-path-id"] = pathId;
                btn.Attributes["data-selected"] = active ? "true" : "false";
                return btn;
            }));
        }

        var strip = new Div
        {
            Class = "relative flex items-center",
            Style = "z-index:1;",
            Children = tabButtons,
        };

        var track = new Div
        {
            Ref = _pathTabsTrackRef,
            Class = "relative inline-flex items-center",
            Children = [pillSurface, strip],
        };

        var frame = new Div
        {
            AriaLabel = labels.Paths,
            Class = ActivityLog ? "my-0.5 inline-flex self-start" : "mt-0.5 mb-2 inline-flex self-start rounded-[8px] bg-surface-muted p-0.5",
            Children = [track],
        };
        frame.Attributes["role"] = "radiogroup";
        frame.Attributes["data-slot"] = "arc-ai-workflow-path-tabs";
        return frame;
    }

    private Node BuildFooterNode(AiWorkflowLabels labels)
    {
        bool showAdd = CanOpenMenu || _menuOpen;

        var addBtn = _addButtonRef.Render("add", showAdd && !_runner.IsRunning, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                AriaLabel = AddLabel,
                Class = (_touchFooter ? "h-11 text-[13px] " : ActivityLog ? "h-8 text-[13px] " : "h-7 text-xs ") + "inline-flex shrink-0 cursor-pointer items-center gap-1.5 rounded-[8px] border-0 bg-transparent px-2 font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = showAdd ? "display:inline-flex;" : "display:none;",
                OnClick = _ =>
                {
                    StopAutoPlayOnInteraction();
                    if (_menuOpen) CloseAddMenu(returnFocus: true);
                    else OpenAddMenu();
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none"),
                    new UIText(AddLabel),
                ],
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["aria-expanded"] = _menuOpen ? "true" : "false";
            inner.Attributes["data-slot"] = "arc-ai-workflow-add";
            return inner;
        });

        var summarySurface = new DrawingSurface(_paintSummary)
        {
            Ref = _summarySurfaceRef,
            Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? MathF.Max(48f, ctx.AvailableWidth) : 180f, 18f),
            ClipToBounds = false,
            Class = "block min-w-0 flex-1 select-none",
            Style = ActivityLog ? (_isNarrow ? "height:36px;margin-left:6px;" : "height:20px;margin-left:6px;")
                : "height:18px;margin-left:12px;margin-right:6px;",
        };
        summarySurface.Attributes["data-slot"] = "arc-ai-workflow-summary";

        var row = new Div
        {
            Class = "flex w-full items-center justify-between",
            Children = ActivityLog ? [summarySurface, addBtn] : [addBtn, summarySurface],
        };

        var footerChildren = new NodeList(2) { row };
        if (_menuOpen)
        {
            footerChildren.Add(BuildAddMenuNode(labels));
        }

        var footer = new Div
        {
            Ref = _footerRef,
            Class = "relative flex w-full flex-col border-t border-border-subtle",
            Style = ActivityLog ? "padding:8px 8px 8px 10px;" : _isNarrow ? "padding:8px 6px;" : "padding:8px 10px;",
            Children = footerChildren,
        };
        footer.Attributes["data-slot"] = "arc-ai-workflow-footer";
        return footer;
    }

    private Node BuildAddMenuNode(AiWorkflowLabels labels)
    {
        RefreshCatalogFilter();
        _menuRowRefs.Clear();
        bool numbered = string.IsNullOrEmpty(_menuQuery);

        var searchInput = new UIInput
        {
            Ref = _menuSearchRef,
            Value = _menuQuery,
            Placeholder = labels.SearchPlaceholder,
            AriaLabel = labels.SearchPlaceholder,
            Class = "h-7 w-full rounded-[8px] border border-border bg-surface pl-7 pr-2 text-xs text-foreground placeholder:text-muted focus:border-border-strong focus:outline-none",
            OnInput = e =>
            {
                StopAutoPlayOnInteraction();
                _menuQuery = e.Value ?? string.Empty;
                RefreshCatalogFilter();
                _menuHighlightIndex = _filteredCatalog.Count > 0 ? 0 : -1;
                _menuHighlightPill.Hide(animate: false);
                Invalidate();
            },
            OnKeyDown = OnMenuSearchKeyDown,
        };
        searchInput.Attributes["data-slot"] = "arc-ai-workflow-menu-search";

        var searchWrap = new Div
        {
            Class = "relative mx-1.5 mt-1.5 mb-1 flex items-center",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Search, "pointer-events-none absolute left-2 size-3.5 text-muted"),
                searchInput,
            ],
        };

        Node listBody;
        if (_filteredCatalog.Count == 0)
        {
            listBody = new Div
            {
                Class = "px-3 pt-1.5 pb-2.5 text-xs text-muted",
                Children = [new UIText(labels.NoMatches)],
            };
        }
        else
        {
            var highlightSurface = new DrawingSurface(_paintMenuHighlight)
            {
                Ref = _menuHighlightRef,
                ClipToBounds = false,
                Class = "pointer-events-none absolute inset-0 block",
                Style = "z-index:0;",
            };
            highlightSurface.Attributes["aria-hidden"] = "true";

            var itemNodes = new NodeList(_filteredCatalog.Count);
            for (int i = 0; i < _filteredCatalog.Count; i++)
            {
                var item = _filteredCatalog[i];
                int idx = i;
                var rowRef = new Ref<Element>();
                _menuRowRefs.Add(rowRef);

                int? shortcut = numbered && i < 9 ? i + 1 : null;
                itemNodes.Add(BuildMenuRowButton(item, shortcut, rowRef, isTrigger: false, onHover: () => MoveMenuHighlight(idx, animate: true), onClick: () => PickCatalogItem(item)));
            }

            var rowsStack = new Div
            {
                AriaLabel = labels.MenuName,
                Class = "relative flex flex-col",
                Style = "z-index:1;",
                Children = itemNodes,
            };

            listBody = new Div
            {
                Ref = _menuListRef,
                Class = "relative mx-1 mb-1 max-h-[288px] overflow-y-auto",
                Children = [highlightSurface, rowsStack],
            };
        }

        var menu = new Div
        {
            Class = (ActivityLog ? "self-end " : "") + "mt-1.5 flex w-full max-w-[300px] flex-col rounded-[12px] border border-border bg-surface-raised shadow-raised",
            Children = [searchWrap, listBody],
        };
        menu.Attributes["data-slot"] = "arc-ai-workflow-menu";
        return menu;
    }

    private Node BuildEmptyNode(AiWorkflowLabels labels)
    {
        var triggers = AiWorkflowFormat.Triggers(EffectiveCatalog);
        var children = new NodeList(triggers.Count + 1)
        {
            new UIText(triggers.Count > 0 ? (ActivityLog ? labels.TriggerHeading : labels.ChooseTrigger) : labels.NoSteps)
            {
                Class = ActivityLog ? "text-[14px] font-medium text-foreground" : "mb-1.5 text-xs text-muted",
            },
        };
        if (ActivityLog && triggers.Count > 0)
            children.Add(new UIText(labels.TriggerHint) { Class = "mb-2 text-xs text-muted" });

        for (int i = 0; i < triggers.Count; i++)
        {
            var trigger = triggers[i];
            children.Add(BuildMenuRowButton(
                trigger,
                shortcut: null,
                rowRef: null,
                isTrigger: true,
                onHover: null,
                onClick: () =>
                {
                    if (!_isEditable) return;
                    StopAutoPlayOnInteraction();
                    AddStep(trigger);
                }));
        }

        var empty = new Div
        {
            Class = "flex w-full flex-col gap-0.5",
            Children = children,
        };
        empty.Attributes["data-slot"] = "arc-ai-workflow-empty";
        return empty;
    }

    private Node BuildMenuRowButton(
        AiWorkflowCatalogItem item,
        int? shortcut,
        Ref<Element>? rowRef,
        bool isTrigger,
        Action? onHover,
        Action onClick)
    {
        var markDoc = item.App?.Mark ?? item.Kind switch
        {
            AiWorkflowStepKind.Trigger => ArcIcons.Zap,
            AiWorkflowStepKind.Ai => ArcIcons.Sparkles,
            AiWorkflowStepKind.Branch => ArcIcons.GitBranch,
            _ => ArcIcons.Circle,
        };
        bool accent = item.App?.IsAccent ?? item.Kind == AiWorkflowStepKind.Ai;

        var mark = new Div
        {
            Class = ArcSpecialAiParts.Cn(
                ActivityLog ? "flex size-5 shrink-0 items-center justify-center bg-surface"
                    : "flex size-5 shrink-0 items-center justify-center rounded-[6px] border border-border bg-surface",
                accent ? "text-accent" : "text-foreground"),
            Children = [ArcSpecialAiParts.Glyph(markDoc, ActivityLog ? "size-4 pointer-events-none" : "size-3 pointer-events-none")],
        };

        var rowChildren = new NodeList(4)
        {
            mark,
            new UIText(item.Title) { Class = "shrink-0 truncate text-[13px] font-medium text-foreground" },
        };

        string? detail = isTrigger ? item.Detail : (item.App?.Name ?? item.Detail);
        if (!string.IsNullOrEmpty(detail) && !(isTrigger && _isNarrow))
        {
            rowChildren.Add(new UIText(detail) { Class = "min-w-0 flex-1 truncate text-xs text-muted" });
        }
        else
        {
            rowChildren.Add(new Div { Class = "flex-1" });
        }

        if (shortcut is { } n)
        {
            rowChildren.Add(new Span(n.ToString(CultureInfo.InvariantCulture))
            {
                Class = "inline-flex h-[18px] min-w-[18px] shrink-0 items-center justify-center rounded-[5px] border border-border px-1 font-mono text-[11px] text-muted",
            });
        }

        var btn = new UIButton
        {
            Key = (isTrigger ? "trig-" : "cat-") + item.Title,
            Ref = rowRef,
            Disabled = isTrigger && !_isEditable,
            AriaLabel = item.App is { } a ? item.Title + ", " + a.Name : item.Title,
            Class = isTrigger
                ? "flex h-9 w-full cursor-pointer items-center gap-2 rounded-[8px] border-0 bg-transparent pr-2 text-left transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "flex h-8 w-full cursor-pointer items-center gap-2 rounded-[8px] border-0 bg-transparent px-2 text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerEnter = onHover is not null ? _ => onHover() : null,
            OnClick = _ => onClick(),
            Children = rowChildren,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = isTrigger ? "arc-ai-workflow-trigger-item" : "arc-ai-workflow-menu-item";
        return btn;
    }

    private Node BuildSkeletonNode()
    {
        string[] widths = ["w-[42%]", "w-[58%]", "w-[34%]"];
        var rows = new NodeList(3);
        for (int i = 0; i < widths.Length; i++)
        {
            rows.Add(new Div
            {
                Key = "skel-" + i.ToString(CultureInfo.InvariantCulture),
                Class = "flex h-8 items-center gap-2.5",
                Children =
                [
                    new Div { Class = "size-5 shrink-0 rounded-[6px] bg-surface-muted" },
                    new Div { Class = "h-2.5 rounded-pill bg-surface-muted " + widths[i] },
                ],
            });
        }

        var skel = new Div
        {
            Class = ActivityLog ? "flex w-full flex-col gap-4 arc-ai-pulse" : "flex w-full flex-col gap-1",
            Children = rows,
        };
        skel.Attributes["data-slot"] = "arc-ai-workflow-skeleton";
        return skel;
    }

    private static List<AiWorkflowStep> CloneSteps(IReadOnlyList<AiWorkflowStep> source)
    {
        var copy = new List<AiWorkflowStep>(source.Count);
        for (int i = 0; i < source.Count; i++)
        {
            copy.Add(source[i].DeepClone());
        }
        return copy;
    }

    private static string StepStatusAttribute(AiWorkflowStepStatus status) => status switch
    {
        AiWorkflowStepStatus.Running => "running",
        AiWorkflowStepStatus.Done => "done",
        AiWorkflowStepStatus.Failed => "failed",
        AiWorkflowStepStatus.Skipped => "skipped",
        _ => "idle",
    };
}
