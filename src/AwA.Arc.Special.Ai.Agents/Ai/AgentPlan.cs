using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Interactive agent plan card (1:1 fidelity rebuild of official <c>TKCode.Arc.AgentPlan</c>) built on retained
/// <see cref="DrawingSurface"/> layers and imperative style/attribute overrides driven by a single <see cref="UIClock"/>
/// loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Header with model mark, <c>"Plan · N steps"</c> rolling tabular counter, crossfading model name / <c>"M of N"</c> rolling position, goal subtitle, and 2 px spring-animated bottom Accent progress hairline.</item>
///   <item>Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming.</item>
///   <item>Live run checklist: 6 distinct vector step glyphs (Pending ring, Active 450°/s quarter-arc spinner with Reduced-motion breath pulse, Paused ring+bars, Done with a 45 ms delayed 220 ms check stroke draw-in, Failed ring+exclamation, Skipped dashed ring+bar), 1.8 s bell-band active title shimmer, 240 ms OKLab title settling, spring-animated verb-icon activity lines, mid-run agent-inserted 8% Accent wash, and inline Failure block with Retry &amp; Skip.</item>
///   <item>Built-in 6-step <see cref="AgentPlanSimulation"/> with exact measured beats, Light/Dark OKLCH palette, responsive &lt; 420 px narrow layout, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class AgentPlan : Component, IAgentPlanSimulationHost
{
    /// <summary>Below this card width header/list/footer tighten and draft buttons share equal columns.</summary>
    public const double NarrowWidth = AgentPlanTokens.NarrowWidth;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    internal sealed class RowState
    {
        public required string Id { get; init; }
        public required AgentPlanStep Step { get; set; }
        public required AgentPlanGlyphEngine GlyphEngine { get; init; }
        public required AgentPlanTextEngine TitleEngine { get; init; }
        public required AgentPlanActivitiesEngine ActivitiesEngine { get; init; }
        public required AgentPlanSwapLabelEngine TrailEngine { get; init; }
        public required AgentPlanRowVisualEngine VisualEngine { get; init; }

        public readonly Ref<Element> RowRef = new();
        public readonly Ref<Element> BackdropRef = new();
        public readonly Ref<Element> GripRef = new();
        public readonly Ref<Element> GlyphSurfaceRef = new();
        public readonly Ref<Element> TitleInputRef = new();
        public readonly Ref<Element> TitleSurfaceRef = new();
        public readonly Ref<Element> ActivitiesSurfaceRef = new();
        public readonly Ref<Element> FailContainerRef = new();
        public readonly Ref<Element> FailTextSurfaceRef = new();
        public readonly Ref<Element> RetryButtonRef = new();
        public readonly Ref<Element> SkipButtonRef = new();
        public readonly Ref<Element> RemoveButtonRef = new();
        public readonly Ref<Element> TrailSurfaceRef = new();

        public string EscapeBase = string.Empty;
        public bool IsStreaming;
        public float LastTop = float.NaN;
        public float LastHeight = 44f;

        public Action<DrawingSurfacePaintContext>? PaintBackdrop;
        public Action<DrawingSurfacePaintContext>? PaintGlyph;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureTitle;
        public Action<DrawingSurfacePaintContext>? PaintTitle;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureActivities;
        public Action<DrawingSurfacePaintContext>? PaintActivities;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureFailText;
        public Action<DrawingSurfacePaintContext>? PaintFailText;
        public Action<DrawingSurfacePaintContext>? PaintTrail;

        public AgentPlanCachedText FailPrefixCache;
        public AgentPlanCachedText FailReasonCache;
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerSurfaceRef = new();
    private readonly Ref<Element> _progressRef = new();
    private readonly Ref<Element> _listWrapRef = new();
    private readonly Ref<Element> _footerWrapRef = new();
    private readonly Ref<Element> _draftRowRef = new();
    private readonly Ref<Element> _keepButtonRef = new();
    private readonly Ref<Element> _addButtonRef = new();
    private readonly Ref<Element> _keepSpinnerRef = new();
    private readonly Ref<Element> _approveButtonRef = new();
    private readonly Ref<Element> _statusTextSurfaceRef = new();
    private readonly Ref<Element> _pauseButtonRef = new();
    private readonly Ref<Element> _resumeButtonRef = new();
    private readonly Ref<Element> _doneTextSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    private readonly AgentPlanIconCache _icons = new();
    private readonly AgentPlanHeaderEngine _headerEngine = new();
    private readonly AgentPlanSwapLabelEngine _statusTextEngine = new();
    private readonly AgentPlanTextEngine _doneTextEngine = new();
    private readonly AgentPlanSpinnerEngine _keepSpinnerEngine = new();

    private readonly Dictionary<string, RowState> _rowMap = new(16, StringComparer.Ordinal);
    private readonly List<AgentPlanStep> _steps = new(16);
    private readonly List<string> _announcements = new(16);

    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureHeader;
    private readonly Action<DrawingSurfacePaintContext> _paintHeader;
    private readonly Action<DrawingSurfacePaintContext> _paintStatusText;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDoneText;
    private readonly Action<DrawingSurfacePaintContext> _paintDoneText;
    private readonly Action<DrawingSurfacePaintContext> _paintKeepSpinner;
    private readonly IAgentPlanScheduler _uiScheduler;

    // Public property backing fields
    private string? _goal;
    private bool _goalExplicit;
    private string? _modelName;
    private bool _modelNameExplicit;
    private AgentPlanModel? _model;
    private string? _summary;
    private bool _summaryExplicit;
    private IReadOnlyList<AgentPlanStep>? _stepsProp;
    private AgentPlanStatus? _statusProp;
    private AgentPlanSimulation? _simulation;
    private bool _simulationExplicit;
    private AgentPlanSimulation? _defaultSimulation;
    private AgentPlanSimulation? _attachedSimulation;
    private bool _simulationFilled;
    private AgentPlanLabels? _labels;
    private bool _isPlanning;
    private bool _canKeepPlanning = true;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime state
    private AgentPlanStatus _simulatedStatus = AgentPlanStatus.Draft;
    private AgentPlanStatus _lastRenderedStatus = AgentPlanStatus.Draft;
    private AgentPlanStatus _lastDoneStreamStatus = AgentPlanStatus.Draft;
    private bool _initialSynced;
    private bool _themeSubscribed;
    private bool _readyFired;
    private bool _isNarrow;
    private float _lastCardWidth = AgentPlanTokens.CardMaxWidth;
    private string _lastAnnouncement = string.Empty;
    private int _buildCount;

    // Frame clock
    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    // Drag state
    private RowState? _dragRow;
    private int _dragStartIndex = -1;
    private long _dragPointerId = -1;
    private float _dragGrabOffsetY;
    private float _dragListOriginY;

    // Structural build guard
    private AgentPlanStatus _builtStatus = AgentPlanStatus.Draft;
    private bool _builtEmpty;
    private bool _builtHasFailed;
    private bool _builtIsPlanning;
    private bool _builtCanKeepPlanning = true;

    public AgentPlan()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _measureHeader = ctx => _headerEngine.Measure(ctx.AvailableWidth);
        _paintHeader = PaintHeaderSurface;
        _paintStatusText = PaintStatusTextSurface;
        _measureDoneText = MeasureDoneTextSurface;
        _paintDoneText = PaintDoneTextSurface;
        _paintKeepSpinner = PaintKeepSpinnerSurface;
        _uiScheduler = new AgentPlanUiClockScheduler(() => Root?.Clock);
    }

    protected override bool PropsEqual(Component other) => other is AgentPlan o
        && _goalExplicit == o._goalExplicit
        && string.Equals(_goal, o._goal, StringComparison.Ordinal)
        && _modelNameExplicit == o._modelNameExplicit
        && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
        && Equals(_model, o._model)
        && _summaryExplicit == o._summaryExplicit
        && string.Equals(_summary, o._summary, StringComparison.Ordinal)
        && ReferenceEquals(_stepsProp, o._stepsProp)
        && _statusProp == o._statusProp
        && _simulationExplicit == o._simulationExplicit
        && ReferenceEquals(_simulation, o._simulation)
        && ReferenceEquals(_labels, o._labels)
        && _isPlanning == o._isPlanning
        && _canKeepPlanning == o._canKeepPlanning
        && _motionLevelOverride == o._motionLevelOverride
        && OnApproved == o.OnApproved
        && OnStatusChanged == o.OnStatusChanged
        && OnStepRemoved == o.OnStepRemoved
        && OnChanged == o.OnChanged
        && OnStepAction == o.OnStepAction
        && OnKeepPlanningRequested == o.OnKeepPlanningRequested
        && OnPauseChanged == o.OnPauseChanged
        && OnStartOverRequested == o.OnStartOverRequested
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (AgentPlan)other;
        if (o._goalExplicit) Goal = o._goal;
        else if (_goalExplicit) { _goalExplicit = false; _goal = null; if (IsMounted) { SyncHeader(animate: false); SyncRootAttributes(); } }
        if (o._modelNameExplicit) ModelName = o._modelName ?? string.Empty;
        else if (_modelNameExplicit) { _modelNameExplicit = false; _modelName = null; if (IsMounted) { SyncHeader(animate: false); SyncRootAttributes(); } }
        Model = o._model;
        if (o._summaryExplicit) Summary = o._summary;
        else if (_summaryExplicit) { _summaryExplicit = false; _summary = null; if (IsMounted && CurrentStatus == AgentPlanStatus.Completed) SyncDoneText(stream: false); }
        Steps = o._stepsProp;
        Status = o._statusProp;
        if (o._simulationExplicit) Simulation = o._simulation;
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
            if (IsMounted && _statusProp is null) { ReleaseSimulation(clearDraft: true); EnsureSimulationAttached(); Invalidate(); }
        }
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        IsPlanning = o._isPlanning;
        CanKeepPlanning = o._canKeepPlanning;
        MotionLevelOverride = o._motionLevelOverride;
        OnApproved = o.OnApproved;
        OnStatusChanged = o.OnStatusChanged;
        OnStepRemoved = o.OnStepRemoved;
        OnChanged = o.OnChanged;
        OnStepAction = o.OnStepAction;
        OnKeepPlanningRequested = o.OnKeepPlanningRequested;
        OnPauseChanged = o.OnPauseChanged;
        OnStartOverRequested = o.OnStartOverRequested;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>What the plan is for, shown under the header and in the plan's accessible name.</summary>
    public string? Goal
    {
        get => _goalExplicit ? _goal : EffectiveGoal;
        set
        {
            _goalExplicit = true;
            if (string.Equals(_goal, value, StringComparison.Ordinal)) return;
            _goal = value;
            if (IsMounted)
            {
                SyncHeader(animate: false);
                SyncRootAttributes();
            }
        }
    }

    /// <summary>Model name shown in Draft header (backward-compatible string property; prefer <see cref="Model"/> for custom mark/color).</summary>
    public string ModelName
    {
        get => _modelNameExplicit ? (_modelName ?? string.Empty) : (EffectiveModel?.Name ?? string.Empty);
        set
        {
            _modelNameExplicit = true;
            if (string.Equals(_modelName, value, StringComparison.Ordinal)) return;
            _modelName = value;
            if (IsMounted)
            {
                SyncHeader(animate: false);
                SyncRootAttributes();
            }
        }
    }

    /// <summary>Model identity (name, optional 24×24 SVG mark, optional color) leading the header and agent-originated notes.</summary>
    public AgentPlanModel? Model
    {
        get => _model;
        set
        {
            if (Equals(_model, value)) return;
            _model = value;
            if (IsMounted)
            {
                SyncHeader(animate: false);
                SyncRootAttributes();
            }
        }
    }

    /// <summary>One-line summary streamed after <c>"Done in …"</c> when the plan finishes.</summary>
    public string? Summary
    {
        get => _summaryExplicit ? _summary : EffectiveSummary;
        set
        {
            _summaryExplicit = true;
            if (string.Equals(_summary, value, StringComparison.Ordinal)) return;
            _summary = value;
            if (IsMounted && CurrentStatus == AgentPlanStatus.Completed)
            {
                SyncDoneText(stream: false);
            }
        }
    }

    /// <summary>
    /// Steps in order. Setting a new list replaces the plan steps. Leaving null with no <see cref="Status"/>
    /// lets the active <see cref="Simulation"/> supply its draft steps.
    /// </summary>
    public IReadOnlyList<AgentPlanStep>? Steps
    {
        get => _stepsProp;
        set
        {
            if (ReferenceEquals(_stepsProp, value)) return;
            _stepsProp = value;
            if (IsMounted)
            {
                ApplyExternalSteps(value, animate: true);
            }
        }
    }

    /// <summary>
    /// Controlled lifecycle status. Null (default) runs <see cref="Simulation"/>; a non-null value makes the plan
    /// controlled so every action reports via callbacks without mutating status automatically.
    /// </summary>
    public AgentPlanStatus? Status
    {
        get => _statusProp;
        set
        {
            if (_statusProp == value) return;
            var oldStatus = CurrentStatus;
            _statusProp = value;
            if (IsMounted)
            {
                if (_statusProp is not null)
                {
                    ReleaseSimulation(clearDraft: false);
                }
                else
                {
                    EnsureSimulationAttached();
                }
                HandleStatusTransition(oldStatus, CurrentStatus, animate: true);
            }
        }
    }

    /// <summary>
    /// Optional scripted simulation used while <see cref="Status"/> is null.
    /// Leave unset to auto-attach <see cref="AgentPlanSimulation.CreateDefault"/>; set explicitly to <c>null</c> for an empty draft.
    /// </summary>
    public AgentPlanSimulation? Simulation
    {
        get => _simulation;
        set
        {
            _simulationExplicit = true;
            if (ReferenceEquals(_simulation, value)) return;
            _simulation = value;
            if (IsMounted && _statusProp is null)
            {
                ReleaseSimulation(clearDraft: true);
                EnsureSimulationAttached();
                Invalidate();
            }
        }
    }

    /// <summary>Localizable strings, formatters, and screen-reader announcements.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AgentPlanLabels Labels
    {
        get => _labels ?? AgentPlanLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                SyncAll(animate: false);
                Invalidate();
            }
        }
    }

    /// <summary>True while Keep planning is waiting for a suggested step (renders spinner in the button).</summary>
    public bool IsPlanning
    {
        get => _isPlanning;
        set
        {
            if (_isPlanning == value) return;
            _isPlanning = value;
            _keepSpinnerEngine.SetActive(value);
            if (IsMounted)
            {
                SyncFooterImperative(animate: false);
                if (_builtIsPlanning != value) Invalidate();
                UpdateClock();
            }
        }
    }

    /// <summary>False disables Keep planning (the agent has no more suggestions).</summary>
    public bool CanKeepPlanning
    {
        get => _canKeepPlanning;
        set
        {
            if (_canKeepPlanning == value) return;
            _canKeepPlanning = value;
            if (IsMounted)
            {
                SyncFooterImperative(animate: false);
                if (_builtCanKeepPlanning != value) Invalidate();
            }
        }
    }

    /// <summary>Optional per-instance motion override (defaults to <see cref="ArcThemeManager.Current"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                OnMotionLevelChanged();
            }
        }
    }

    /// <summary>Effective status shown on screen (<see cref="Status"/> or the simulation's status).</summary>
    public AgentPlanStatus CurrentStatus => _statusProp ?? _simulatedStatus;

    /// <summary>Live steps currently displayed in the plan.</summary>
    public IReadOnlyList<AgentPlanStep> CurrentSteps => _steps;

    /// <summary>Finished (Done + Skipped) steps divided by total steps (0 when empty).</summary>
    public double Progress => AgentPlanFormat.Progress(_steps);

    /// <summary>Sum of Done steps' durations (Skipped and Failed steps excluded).</summary>
    public TimeSpan TotalDuration => AgentPlanFormat.Total(_steps);

    /// <summary>Effective model shown in header and notes.</summary>
    public AgentPlanModel? EffectiveModel
    {
        get
        {
            if (_model is not null) return _model;
            if (_modelNameExplicit)
            {
                return string.IsNullOrWhiteSpace(_modelName) ? null : new AgentPlanModel(_modelName, ArcIcons.Sparkles);
            }
            return ActiveSimulation?.Model;
        }
    }

    /// <summary>Effective goal shown under the header.</summary>
    public string? EffectiveGoal => _goalExplicit ? _goal : ActiveSimulation?.Goal;

    /// <summary>Effective summary streamed when Done.</summary>
    public string? EffectiveSummary => _summaryExplicit ? _summary : (_statusProp is null ? ActiveSimulation?.Summary : null);

    // Callbacks (backward compatible + full TKCode.Arc)
    public Action<IReadOnlyList<AgentPlanStep>>? OnApproved { get; set; }
    public Action<AgentPlanStatus>? OnStatusChanged { get; set; }
    public Action<AgentPlanStep>? OnStepRemoved { get; set; }
    public Action<AgentPlanChange>? OnChanged { get; set; }
    public Action<AgentPlanStepAction>? OnStepAction { get; set; }
    public Action? OnKeepPlanningRequested { get; set; }
    public Action<bool>? OnPauseChanged { get; set; }
    public Action? OnStartOverRequested { get; set; }
    public Action<AgentPlan>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for fidelity & extreme-performance tests
    internal int BuildCount => _buildCount;
    internal bool IsClockRunning => _frameTimer is not null;
    internal bool IsNarrow => _isNarrow;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal string LastAnnouncement => _lastAnnouncement;
    internal AgentPlanHeaderEngine HeaderEngine => _headerEngine;
    internal AgentPlanTextEngine DoneTextEngine => _doneTextEngine;
    internal AgentPlanSwapLabelEngine StatusTextEngine => _statusTextEngine;
    internal AgentPlanSimulation? ActiveSimulation => _statusProp is null ? _attachedSimulation : null;
    internal RowState? GetRowState(string stepId) => _rowMap.TryGetValue(stepId, out var r) ? r : null;

    /// <summary>Advances visual animation engines deterministically by <paramref name="seconds"/> (tests).</summary>
    internal void Advance(double seconds)
    {
        StepEngines(Math.Max(0.0, seconds), EffectiveMotionLevel);
    }

    private ArcDesignTokens PlanTokens => ActiveSimulation?.IsRateLimit == true
        ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;
    private AgentPlanLabels EffectiveLabels =>
        _labels ?? AgentPlanLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private AgentPlanSimulation? ResolveConfiguredSimulation()
    {
        if (_statusProp is not null) return null;
        if (_simulationExplicit) return _simulation;
        if (_stepsProp is not null)
        {
            // Caller supplied custom uncontrolled steps without explicit Simulation: provide lightweight generic runner
            return _defaultSimulation ??= new AgentPlanSimulation
            {
                GenericScript = new(["Inspecting context", "Applying changes", "Verifying checks"], TimeSpan.FromSeconds(2)),
            };
        }
        return _defaultSimulation ??= AgentPlanSimulation.CreateDefault();
    }

    // ------------------------------------------------------------------ Public Actions (exact TKCode.Arc semantics)

    /// <summary>
    /// Approves the draft: trims titles, drops empty steps, fires <see cref="OnApproved"/>, and starts the simulation if attached.
    /// Does nothing unless the plan is a draft with at least one non-empty step.
    /// </summary>
    public void Approve()
    {
        if (CurrentStatus != AgentPlanStatus.Draft)
        {
            return;
        }
        bool mutated = false;
        for (int i = _steps.Count - 1; i >= 0; i--)
        {
            string trimmed = _steps[i].Title.Trim();
            if (trimmed.Length == 0)
            {
                string removedId = _steps[i].Id;
                _steps.RemoveAt(i);
                _rowMap.Remove(removedId);
                mutated = true;
            }
            else if (!string.Equals(trimmed, _steps[i].Title, StringComparison.Ordinal))
            {
                _steps[i] = _steps[i] with { Title = trimmed };
                if (_rowMap.TryGetValue(_steps[i].Id, out var row))
                {
                    row.Step = _steps[i];
                }
                mutated = true;
            }
        }
        if (_steps.Count == 0)
        {
            if (mutated)
            {
                SyncAll(animate: false);
                Invalidate();
            }
            return;
        }

        var snapshot = _steps.ToList();
        OnApproved?.Invoke(snapshot);
        ActiveSimulation?.OnApproved();
        if (mutated && _statusProp is not null)
        {
            SyncAll(animate: false);
            Invalidate();
        }
    }

    /// <summary>Pauses an active run.</summary>
    public void Pause() => SetPaused(true);

    /// <summary>Resumes a paused run.</summary>
    public void Resume() => SetPaused(false);

    private void SetPaused(bool paused)
    {
        var status = CurrentStatus;
        if ((paused && status != AgentPlanStatus.Running) || (!paused && status != AgentPlanStatus.Paused))
        {
            return;
        }
        OnPauseChanged?.Invoke(paused);
        ActiveSimulation?.OnPauseChanged(paused);
    }

    /// <summary>Requests a retry on a failed step.</summary>
    public void Retry(AgentPlanStep step) => RequestStepAction(AgentPlanStepActionKind.Retry, step);

    /// <summary>Requests skipping a failed step.</summary>
    public void Skip(AgentPlanStep step) => RequestStepAction(AgentPlanStepActionKind.Skip, step);

    private void RequestStepAction(AgentPlanStepActionKind kind, AgentPlanStep step)
    {
        if (step.State != AgentPlanStepState.Failed)
        {
            return;
        }
        OnStepAction?.Invoke(new AgentPlanStepAction(kind, step));
        ActiveSimulation?.OnStepAction(kind, step);
    }

    /// <summary>Requests one more suggested step from the agent.</summary>
    public void KeepPlanning()
    {
        if (CurrentStatus != AgentPlanStatus.Draft || _isPlanning || !_canKeepPlanning)
        {
            return;
        }
        Announce(EffectiveLabels.AnnouncePlanning);
        OnKeepPlanningRequested?.Invoke();
        ActiveSimulation?.OnKeepPlanning();
    }

    /// <summary>Resets a completed/failed plan back to its Draft.</summary>
    public void StartOver()
    {
        if (CurrentStatus is not (AgentPlanStatus.Completed or AgentPlanStatus.Failed))
        {
            return;
        }
        OnStartOverRequested?.Invoke();
        ActiveSimulation?.OnStartOver();
    }

    /// <summary>Appends a new empty step in Draft mode and focuses its title field.</summary>
    public void AddStep()
    {
        if (CurrentStatus != AgentPlanStatus.Draft)
        {
            return;
        }
        var step = new AgentPlanStep();
        _steps.Add(step);
        var row = EnsureRow(step);
        RaiseChanged(AgentPlanChangeKind.Add, step);
        Announce(EffectiveLabels.AnnounceAdded);
        SyncAll(animate: true);
        Invalidate();
        Root?.RequestAfterLayout(() => row.TitleInputRef.Current?.Focus());
        UpdateClock();
    }

    /// <summary>
    /// Inserts a suggested step (before the last step unless <paramref name="index"/> is specified),
    /// streams its title in chunks of 3-5 words, then switches it to an editable draft field and fires
    /// <see cref="OnChanged"/> with <see cref="AgentPlanChangeKind.SuggestionStreamed"/>.
    /// </summary>
    public void StreamSuggestion(AgentPlanStep step, int? index = null)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (step.NoteKind == AgentPlanNoteKind.None)
        {
            step = step with { NoteKind = AgentPlanNoteKind.Suggested };
        }
        int at = Math.Clamp(index ?? Math.Max(0, _steps.Count - 1), 0, _steps.Count);
        InsertStepCore(at, step, streamSuggestion: true);
    }

    /// <summary>Renames a draft step by id.</summary>
    public void RenameStep(string stepId, string title, bool announce = true)
    {
        if (CurrentStatus != AgentPlanStatus.Draft) return;
        int idx = FindStepIndex(stepId);
        if (idx < 0) return;
        var updated = _steps[idx] with { Title = title };
        _steps[idx] = updated;
        if (_rowMap.TryGetValue(stepId, out var row))
        {
            row.Step = updated;
            row.EscapeBase = title;
            SyncRowImperative(row, idx, animate: false);
        }
        RaiseChanged(AgentPlanChangeKind.Rename, updated);
        if (announce)
        {
            Announce(EffectiveLabels.AnnounceRenamed(title));
        }
    }

    /// <summary>Moves a draft step up (<paramref name="delta"/> &lt; 0) or down (&gt; 0) with FLIP spring settling.</summary>
    public void MoveStep(string stepId, int delta)
    {
        if (CurrentStatus != AgentPlanStatus.Draft || delta == 0) return;
        int from = FindStepIndex(stepId);
        int to = from + delta;
        if (from < 0 || to < 0 || to >= _steps.Count) return;

        CaptureRowPositions();
        var item = _steps[from];
        _steps.RemoveAt(from);
        _steps.Insert(to, item);

        ApplyFlipOffsets(excludeRow: null);
        RaiseChanged(AgentPlanChangeKind.Move, item);
        Announce(EffectiveLabels.AnnounceMoved(to + 1, _steps.Count));
        SyncHeader(animate: true);
        Invalidate();
        UpdateClock();
    }

    /// <summary>Removes a draft step by id.</summary>
    public void RemoveStep(string stepId)
    {
        if (CurrentStatus != AgentPlanStatus.Draft) return;
        int idx = FindStepIndex(stepId);
        if (idx < 0) return;
        var step = _steps[idx];
        bool wasEmpty = string.IsNullOrWhiteSpace(step.Title);
        _steps.RemoveAt(idx);
        _rowMap.Remove(stepId);
        OnStepRemoved?.Invoke(step);
        RaiseChanged(AgentPlanChangeKind.Remove, step);
        Announce(wasEmpty ? EffectiveLabels.AnnounceRemovedEmpty : EffectiveLabels.AnnounceRemoved(step.Title));
        SyncAll(animate: true);
        Invalidate();
        UpdateClock();
    }

    // ------------------------------------------------------------------ IAgentPlanSimulationHost

    IReadOnlyList<AgentPlanStep> IAgentPlanSimulationHost.Steps => _steps;
    IAgentPlanScheduler IAgentPlanSimulationHost.Scheduler => _uiScheduler;

    void IAgentPlanSimulationHost.ReplaceSteps(IReadOnlyList<AgentPlanStep> steps)
    {
        _steps.Clear();
        var keepIds = new HashSet<string>(steps.Count, StringComparer.Ordinal);
        for (int i = 0; i < steps.Count; i++)
        {
            _steps.Add(steps[i]);
            keepIds.Add(steps[i].Id);
            var row = EnsureRow(steps[i]);
            row.Step = steps[i];
            row.IsStreaming = false;
        }
        PruneRows(keepIds);
        if (IsMounted)
        {
            SyncAll(animate: false);
            Invalidate();
            UpdateClock();
        }
    }

    void IAgentPlanSimulationHost.UpdateStep(string stepId, Func<AgentPlanStep, AgentPlanStep> updater)
    {
        int idx = FindStepIndex(stepId);
        if (idx < 0) return;
        var oldStep = _steps[idx];
        var nextStep = updater(oldStep);
        if (ReferenceEquals(oldStep, nextStep)) return;

        _steps[idx] = nextStep;
        if (_rowMap.TryGetValue(stepId, out var row))
        {
            row.Step = nextStep;
            if (oldStep.State != nextStep.State)
            {
                AnnounceStepState(nextStep, oldStep.State, nextStep.State, idx + 1);
            }
            // Zero DOM rebuilds: update glyph, title, activities, fail block, and trail imperatively!
            SyncRowImperative(row, idx, animate: true);
        }

        SyncHeader(animate: true);
        SyncFooterImperative(animate: true);
        SyncRootAttributes();
        UpdateClock();
    }

    void IAgentPlanSimulationHost.InsertStep(int index, AgentPlanStep step, bool streamSuggestion)
        => InsertStepCore(index, step, streamSuggestion);

    void IAgentPlanSimulationHost.SetSimulatedStatus(AgentPlanStatus status)
    {
        if (_simulatedStatus == status) return;
        var oldStatus = CurrentStatus;
        _simulatedStatus = status;
        var nextStatus = CurrentStatus;
        if (oldStatus != nextStatus)
        {
            OnStatusChanged?.Invoke(nextStatus);
            if (IsMounted)
            {
                HandleStatusTransition(oldStatus, nextStatus, animate: true);
            }
        }
    }

    void IAgentPlanSimulationHost.SetPlanning(bool busy, bool canKeepPlanning)
    {
        bool structural = _isPlanning != busy || _canKeepPlanning != canKeepPlanning;
        _isPlanning = busy;
        _canKeepPlanning = canKeepPlanning;
        _keepSpinnerEngine.SetActive(busy);
        if (IsMounted)
        {
            SyncFooterImperative(animate: false);
            if (structural) Invalidate();
            UpdateClock();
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
        EnsureInitialized();
        if (_statusProp is null)
        {
            _attachedSimulation?.Wake();
        }
        SyncAll(animate: false);
        SyncRootAttributes();
        UpdateClock();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        if (_dragPointerId >= 0)
        {
            _listWrapRef.Current?.ReleasePointerCapture(_dragPointerId);
            _dragPointerId = -1;
        }
        _dragRow = null;
        _dragStartIndex = -1;
        StopClock();
        _attachedSimulation?.Suspend();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialSynced) return;
        _initialSynced = true;
        if (_stepsProp is not null)
        {
            for (int i = 0; i < _stepsProp.Count; i++)
            {
                _steps.Add(_stepsProp[i]);
                EnsureRow(_stepsProp[i]);
            }
        }
        if (_statusProp is null)
        {
            EnsureSimulationAttached();
        }
        _lastRenderedStatus = CurrentStatus;
        _lastDoneStreamStatus = CurrentStatus;
    }

    private void EnsureSimulationAttached()
    {
        var desired = ResolveConfiguredSimulation();
        if (ReferenceEquals(_attachedSimulation, desired))
        {
            return;
        }
        _attachedSimulation?.Detach();
        _attachedSimulation = desired;
        _simulationFilled = desired is not null && desired.Attach(this);
    }

    private void ReleaseSimulation(bool clearDraft)
    {
        if (_attachedSimulation is null) return;
        _attachedSimulation.Detach();
        _attachedSimulation = null;
        if (clearDraft)
        {
            if (_simulationFilled)
            {
                _steps.Clear();
                _rowMap.Clear();
            }
            _isPlanning = false;
            _canKeepPlanning = true;
            _keepSpinnerEngine.SetActive(false);
            _simulatedStatus = AgentPlanStatus.Draft;
        }
        _simulationFilled = false;
    }

    private void ApplyExternalSteps(IReadOnlyList<AgentPlanStep>? nextSteps, bool animate)
    {
        var oldById = new Dictionary<string, AgentPlanStep>(_steps.Count, StringComparer.Ordinal);
        for (int i = 0; i < _steps.Count; i++) oldById[_steps[i].Id] = _steps[i];

        bool orderOrMembershipChanged = nextSteps is null || nextSteps.Count != _steps.Count;
        if (!orderOrMembershipChanged && nextSteps is not null)
        {
            for (int i = 0; i < nextSteps.Count; i++)
            {
                if (!string.Equals(nextSteps[i].Id, _steps[i].Id, StringComparison.Ordinal))
                {
                    orderOrMembershipChanged = true;
                    break;
                }
            }
        }

        _steps.Clear();
        var keep = new HashSet<string>(StringComparer.Ordinal);
        if (nextSteps is not null)
        {
            for (int i = 0; i < nextSteps.Count; i++)
            {
                var step = nextSteps[i];
                _steps.Add(step);
                keep.Add(step.Id);
                bool isNew = !oldById.ContainsKey(step.Id);
                var row = EnsureRow(step);
                row.Step = step;
                if (isNew && step.NoteKind == AgentPlanNoteKind.AddedByAgent && CurrentStatus != AgentPlanStatus.Draft)
                {
                    row.VisualEngine.TriggerWash(EffectiveMotionLevel);
                    Announce(EffectiveLabels.AnnounceInserted(step.Title));
                }
                else if (oldById.TryGetValue(step.Id, out var prev) && prev.State != step.State)
                {
                    AnnounceStepState(step, prev.State, step.State, i + 1);
                }
            }
        }
        PruneRows(keep);

        SyncAll(animate);
        if (orderOrMembershipChanged)
        {
            Invalidate();
        }
        UpdateClock();
    }

    private void InsertStepCore(int index, AgentPlanStep step, bool streamSuggestion)
    {
        int clamped = Math.Clamp(index, 0, _steps.Count);
        _steps.Insert(clamped, step);
        var row = EnsureRow(step);
        row.Step = step;

        if (streamSuggestion)
        {
            row.IsStreaming = true;
            var tokens = PlanTokens;
            row.TitleEngine.Configure(step.Title, null, tokens.Foreground, isShimmering: false, EffectiveMotionLevel, animate: false);
            row.TitleEngine.Stream(0, EffectiveMotionLevel, IsMounted);
        }
        else if (step.NoteKind == AgentPlanNoteKind.AddedByAgent && CurrentStatus != AgentPlanStatus.Draft)
        {
            row.VisualEngine.TriggerWash(EffectiveMotionLevel);
            Announce(EffectiveLabels.AnnounceInserted(step.Title));
        }

        if (IsMounted)
        {
            SyncAll(animate: true);
            Invalidate();
            UpdateClock();
        }
    }

    private void HandleStatusTransition(AgentPlanStatus oldStatus, AgentPlanStatus newStatus, bool animate)
    {
        if (oldStatus != newStatus)
        {
            AnnouncePlanStatus(oldStatus, newStatus);
        }
        _lastRenderedStatus = newStatus;

        bool streamDone = newStatus == AgentPlanStatus.Completed && _lastDoneStreamStatus != AgentPlanStatus.Completed;
        _lastDoneStreamStatus = newStatus;

        SyncAll(animate);
        if (streamDone)
        {
            SyncDoneText(stream: animate);
        }
        SyncRootAttributes();
        if (_builtStatus != newStatus)
        {
            Invalidate();
        }
        UpdateClock();
    }

    // ------------------------------------------------------------------ Build (structural DOM only — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? AgentPlanLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureInitialized();

        var status = CurrentStatus;
        bool isDraft = status == AgentPlanStatus.Draft;
        var labels = EffectiveLabels;
        var tokens = PlanTokens;
        var motion = EffectiveMotionLevel;

        SyncHeader(animate: false);
        SyncFooterImperative(animate: false);

        _builtStatus = status;
        _builtEmpty = _steps.Count == 0;
        _builtHasFailed = AgentPlanFormat.FailedIndex(_steps) >= 0;
        _builtIsPlanning = _isPlanning;
        _builtCanKeepPlanning = _canKeepPlanning;

        // 1. Header DrawingSurface (mark, "Plan · N steps" rolling count, meta swap, goal, 2px bottom progress hairline)
        var headerSurface = new DrawingSurface(_paintHeader)
        {
            Ref = _headerSurfaceRef,
            Measure = _measureHeader,
            ClipToBounds = false,
            Class = "block w-full select-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 0f)
                {
                    UpdateCardWidth(box.Width);
                }
            },
        };
        headerSurface.Attributes["data-slot"] = "arc-agent-plan-header";

        // Accessible progressbar overlay (0px visual footprint, synced imperatively)
        int finished = AgentPlanFormat.Finished(_steps);
        var progressA11y = new Div
        {
            Ref = _progressRef,
            Class = "pointer-events-none sr-only",
        };
        progressA11y.Attributes["role"] = "progressbar";
        progressA11y.Attributes["aria-label"] = labels.ProgressName;
        progressA11y.Attributes["aria-valuemin"] = "0";
        progressA11y.Attributes["aria-valuemax"] = Math.Max(1, _steps.Count).ToString(CultureInfo.InvariantCulture);
        progressA11y.Attributes["aria-valuenow"] = finished.ToString(CultureInfo.InvariantCulture);
        progressA11y.Attributes["aria-valuetext"] = labels.ProgressValue(finished, _steps.Count);
        progressA11y.Attributes["aria-hidden"] = isDraft ? "true" : "false";
        progressA11y.Attributes["data-slot"] = "arc-agent-plan-progress";

        var headerWrap = new Div
        {
            Class = "relative w-full",
            Children = [headerSurface, progressA11y],
        };

        // 2. Step list container
        var listChildren = new NodeList(_steps.Count + 2);

        if (isDraft && _steps.Count == 0)
        {
            var emptyBox = new Div
            {
                Class = "pl-[44px] pr-3 py-2 text-sm leading-5 text-muted",
                Children = [new UIText(labels.EmptyPlan)],
            };
            emptyBox.Attributes["data-slot"] = "arc-agent-plan-empty";
            listChildren.Add(emptyBox);
        }

        for (int i = 0; i < _steps.Count; i++)
        {
            var step = _steps[i];
            var row = EnsureRow(step);
            row.Step = step;
            SyncRowEnginesOnly(row, i, tokens, motion, animate: false);
            listChildren.Add(BuildRowNode(row, i, isDraft, labels));
        }

        if (isDraft)
        {
            var addBtn = new UIButton
            {
                Ref = _addButtonRef,
                AriaLabel = labels.AddStep,
                Class = "mt-0.5 flex h-8 w-full cursor-pointer items-center justify-start gap-2.5 rounded-[14px] border-0 bg-transparent px-3 text-left text-[13px] leading-5 text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                OnClick = _ => AddStep(),
                Children =
                [
                    new Div
                    {
                        Class = "flex w-5 shrink-0 items-center justify-center text-muted",
                        Children = [ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-4 pointer-events-none")],
                    },
                    new UIText(labels.AddStep) { Class = "text-[13px] font-medium leading-5 tracking-[-0.01em]" },
                ],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["data-slot"] = "arc-agent-plan-add";
            listChildren.Add(addBtn);
        }

        var listWrap = new Div
        {
            Ref = _listWrapRef,
            Role = Role.List,
            AriaLabel = labels.StepsName,
            Class = "flex w-full flex-col p-1",
            OnPointerMove = OnListPointerMove,
            OnPointerUp = OnListPointerUp,
            OnPointerCancel = OnListPointerCancel,
            Children = listChildren,
        };
        listWrap.Attributes["data-slot"] = "arc-agent-plan-list";

        // 3. Footer
        var footerWrap = new Div
        {
            Ref = _footerWrapRef,
            Class = _isNarrow ? "w-full border-t border-border px-3 pt-[9px] pb-2.5" : "w-full border-t border-border px-4 pt-[9px] pb-2.5",
            Key = isDraft ? "draft-footer" : status == AgentPlanStatus.Completed ? "done-footer" : "run-footer",
            Children = [BuildFooterContent(status, labels)],
        };
        footerWrap.Attributes["data-slot"] = "arc-agent-plan-footer";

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
        announcer.Attributes["data-slot"] = "arc-agent-plan-announcer";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = labels.PlanName(EffectiveModel?.Name, EffectiveGoal),
            Children = [headerWrap, listWrap, footerWrap, announcer],
        };
        ApplyRootDataAttributes(root);

        return ArcSpecialAiParts.Style(
            root,
            "arc-agent-plan",
            "relative flex w-full max-w-[560px] flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private Node BuildRowNode(RowState row, int index, bool isDraft, AgentPlanLabels labels)
    {
        var step = row.Step;
        int pos = index + 1;
        string titleLabel = string.IsNullOrWhiteSpace(step.Title) ? labels.TitlePlaceholder : step.Title;
        bool isFailed = !isDraft && step.State == AgentPlanStepState.Failed;

        // Ambient row backdrop surface (wash + drag lift)
        var backdrop = new DrawingSurface(row.PaintBackdrop!)
        {
            Ref = row.BackdropRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        backdrop.Attributes["aria-hidden"] = "true";

        // Lead cell (20px)
        Node leadNode;
        if (isDraft)
        {
            var grip = new UIButton
            {
                Ref = row.GripRef,
                AriaLabel = labels.MoveName(pos, titleLabel),
                Class = "inline-flex size-6 -mx-0.5 -my-0.5 cursor-grab items-center justify-center rounded-[8px] border-0 bg-transparent text-muted transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                OnKeyDown = e => OnGripKeyDown(row, e),
                OnPointerDown = e => OnGripPointerDown(row, e),
                OnPointerMove = e => OnGripPointerMove(row, e),
                OnPointerUp = e => OnGripPointerUp(row, e),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.GripVertical, "size-4 pointer-events-none")],
            };
            grip.Attributes["type"] = "button";
            grip.Attributes["data-slot"] = "arc-agent-plan-grip";
            leadNode = grip;
        }
        else
        {
            var glyphSurface = new DrawingSurface(row.PaintGlyph!)
            {
                Ref = row.GlyphSurfaceRef,
                Measure = static _ => new Size(AgentPlanTokens.GlyphSlotSize, AgentPlanTokens.GlyphSlotSize),
                ClipToBounds = false,
                Role = Role.Image,
                AriaLabel = labels.StateWord(step.State),
                Class = "block size-5 shrink-0 select-none",
            };
            glyphSurface.Attributes["data-slot"] = "arc-agent-plan-glyph";
            leadNode = glyphSurface;
        }

        // Body cell: title + optional note + activities surface + failure block
        var bodyChildren = new NodeList(4);
        if (isDraft && !row.IsStreaming)
        {
            var titleInput = new TextArea
            {
                Ref = row.TitleInputRef,
                Value = step.Title,
                Placeholder = labels.TitlePlaceholder,
                AriaLabel = labels.TitleName(pos),
                Style = "min-height:0;resize:none;padding:3px 7px",
                Class = "absolute inset-0 min-w-0 h-full w-full rounded-[12px] border border-transparent bg-transparent text-left text-[13px] leading-5 tracking-[-0.01em] text-foreground placeholder:text-muted transition-colors hover:bg-surface-muted focus:border-border-strong focus:bg-surface focus:outline-none",
                OnFocus = _ => row.EscapeBase = row.Step.Title,
                OnInput = e =>
                {
                    row.Step = row.Step with { Title = e.Value };
                    int curIdx = FindStepIndex(row.Id);
                    if (curIdx >= 0) _steps[curIdx] = row.Step;
                    row.TitleEngine.Configure(e.Value, null, PlanTokens.Foreground,
                        isShimmering: false, EffectiveMotionLevel, animate: false);
                    (row.TitleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
                },
                OnBlur = _ => OnTitleBlur(row),
                OnKeyDown = e => OnTitleKeyDown(row, e),
            };
            titleInput.Attributes["data-slot"] = "arc-agent-plan-title-input";
            // Measure the same wrapped title used outside edit mode. The input
            // stays mounted while the row expands, preserving the caret and IME.
            var measure = new DrawingSurface
            {
                Ref = row.TitleSurfaceRef,
                Class = "block w-full pointer-events-none",
                Measure = row.MeasureTitle,
            };
            measure.Attributes["aria-hidden"] = "true";
            bodyChildren.Add(new Div
            {
                Key = "editor",
                Class = "relative -mx-2 -my-1 px-2 py-1",
                Children = [measure, titleInput],
            });
        }
        else
        {
            var titleSurface = new DrawingSurface(row.PaintTitle!)
            {
                Ref = row.TitleSurfaceRef,
                Measure = row.MeasureTitle!,
                ClipToBounds = false,
                Class = "block w-full select-none",
            };
            titleSurface.Attributes["data-slot"] = "arc-agent-plan-title";
            bodyChildren.Add(titleSurface);
        }

        // Optional note row (Suggested / Added by agent / custom Note / legacy Detail)
        string? noteText = ResolveNoteText(step, labels);
        if (!string.IsNullOrEmpty(noteText))
        {
            var noteItems = new NodeList(2);
            if (step.NoteKind != AgentPlanNoteKind.None && EffectiveModel is { } model)
            {
                var mark = ArcSpecialAiParts.Glyph(model.Mark ?? ArcIcons.Sparkles, "size-3 shrink-0 pointer-events-none");
                if (model.MarkColor is { } mc)
                {
                    mark.Style = "color:" + ArcSpecialAiParts.CssColor(mc) + ";";
                }
                else
                {
                    mark.Class = "size-3 shrink-0 pointer-events-none text-foreground";
                }
                noteItems.Add(mark);
            }
            noteItems.Add(new UIText(noteText) { Class = "text-xs leading-4 tracking-[-0.01em] text-muted" });
            var noteRow = new Div
            {
                Class = "flex items-center gap-1 min-h-[16px]",
                Children = noteItems,
            };
            noteRow.Attributes["data-slot"] = "arc-agent-plan-note";
            bodyChildren.Add(noteRow);
        }

        // Retained activities surface (0 height when closed; springs open/closed with 0 DOM rebuilds)
        if (!isDraft)
        {
            var actSurface = new DrawingSurface(row.PaintActivities!)
            {
                Ref = row.ActivitiesSurfaceRef,
                Measure = row.MeasureActivities!,
                ClipToBounds = true,
                Role = Role.List,
                AriaLabel = labels.ActivityName,
                Class = "block w-full select-none",
            };
            actSurface.Attributes["data-slot"] = "arc-agent-plan-activities";
            bodyChildren.Add(actSurface);

            // Failure block (mounted once per running row, shown/hidden imperatively with 0 DOM rebuilds!)
            var failTextSurface = new DrawingSurface(row.PaintFailText!)
            {
                Ref = row.FailTextSurfaceRef,
                Measure = row.MeasureFailText!,
                ClipToBounds = false,
                Class = "block w-full select-none",
            };

            var retryBtn = new UIButton
            {
                Ref = row.RetryButtonRef,
                AriaLabel = labels.Retry + ": " + step.Title,
                Class = "inline-flex h-8 cursor-pointer items-center justify-center gap-2 rounded-[13px] border border-accent bg-accent px-3 text-[13px] font-medium leading-5 text-accent-foreground transition-colors hover:bg-accent-strong focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                OnClick = _ => RequestStepAction(AgentPlanStepActionKind.Retry, row.Step),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-4 pointer-events-none"),
                    new UIText(labels.Retry),
                ],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-agent-plan-retry";

            var skipBtn = new UIButton
            {
                Ref = row.SkipButtonRef,
                AriaLabel = labels.Skip + ": " + step.Title,
                Class = "inline-flex h-8 cursor-pointer items-center justify-center gap-2 rounded-[13px] border border-border bg-surface px-3 text-[13px] font-medium leading-5 text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                OnClick = _ => RequestStepAction(AgentPlanStepActionKind.Skip, row.Step),
                Children =
                [
                    ArcSpecialAiParts.Glyph(AgentPlanIcons.SkipForward, "size-4 pointer-events-none"),
                    new UIText(labels.Skip),
                ],
            };
            skipBtn.Attributes["type"] = "button";
            skipBtn.Attributes["data-slot"] = "arc-agent-plan-skip";

            var failContainer = new Div
            {
                Key = "failure",
                Ref = row.FailContainerRef,
                Style = isFailed ? "display:flex;" : "display:none;",
                Class = "mt-1 mb-0.5 flex-col gap-1.5",
                Children =
                [
                    failTextSurface,
                    new Div { Class = "flex items-center gap-1.5", Children = [retryBtn, skipBtn] },
                ],
            };
            failContainer.Attributes["data-slot"] = "arc-agent-plan-fail";
            bodyChildren.Add(failContainer);
        }

        // Trail cell (48px)
        Node trailNode;
        if (isDraft)
        {
            var removeBtn = new UIButton
            {
                Ref = row.RemoveButtonRef,
                AriaLabel = labels.RemoveName(pos, titleLabel),
                Class = "inline-flex size-8 -my-1.5 cursor-pointer items-center justify-center rounded-[13px] border-0 bg-transparent text-secondary opacity-0 group-hover:opacity-100 group-focus-within:opacity-100 transition-all hover:bg-surface-muted hover:text-foreground hover:opacity-100 focus-visible:opacity-100 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                OnClick = _ => RemoveStep(row.Id),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
            };
            removeBtn.Attributes["type"] = "button";
            removeBtn.Attributes["data-slot"] = "arc-agent-plan-remove";
            trailNode = new Div { Class = "flex w-11 shrink-0 justify-end", Children = [removeBtn] };
        }
        else
        {
            var trailSurface = new DrawingSurface(row.PaintTrail!)
            {
                Ref = row.TrailSurfaceRef,
                Measure = static _ => new Size(AgentPlanTokens.TrailWidth, 20f),
                ClipToBounds = false,
                Class = "block h-5 w-11 shrink-0 select-none",
            };
            trailSurface.Attributes["data-slot"] = "arc-agent-plan-trail";
            trailNode = trailSurface;
        }

        double offsetY = row.VisualEngine.OffsetY;
        string? rowStyle = Math.Abs(offsetY) > 0.1
            ? FormattableString.Invariant($"transform:translateY({offsetY:0.##}px);")
            : null;

        var rowDiv = new Div
        {
            Key = row.Id,
            Ref = row.RowRef,
            Role = Role.ListItem,
            AriaLabel = isDraft ? titleLabel : labels.StateWord(step.State) + ": " + step.Title,
            Style = rowStyle,
            Class = "group relative flex w-full items-start gap-2.5 rounded-[14px] px-3 py-1.5",
            Children =
            [
                backdrop,
                new Div { Class = "relative z-10 flex h-5 w-5 shrink-0 items-center justify-center", Children = [leadNode] },
                new Div { Key = isDraft ? "draft" : "run", Class = "relative z-10 flex min-w-0 flex-1 flex-col", Children = bodyChildren },
                new Div { Class = "relative z-10 flex h-5 w-11 shrink-0 items-start justify-end", Children = [trailNode] },
            ],
        };
        rowDiv.Attributes["data-slot"] = "arc-agent-plan-step";
        rowDiv.Attributes["data-step-id"] = row.Id;
        rowDiv.Attributes["data-step-state"] = StepStateAttribute(step.State);
        return rowDiv;
    }

    private Node BuildFooterContent(AgentPlanStatus status, AgentPlanLabels labels)
    {
        if (status == AgentPlanStatus.Draft)
        {
            var keepChildren = new NodeList(2);
            if (_isPlanning)
            {
                var spinSurface = new DrawingSurface(_paintKeepSpinner)
                {
                    Ref = _keepSpinnerRef,
                    Measure = static _ => new Size(14f, 14f),
                    ClipToBounds = false,
                    Class = "block size-3.5 shrink-0",
                };
                keepChildren.Add(spinSurface);
            }
            keepChildren.Add(new UIText(labels.KeepPlanning) { Class = "min-w-0 truncate" });

            var keepBtn = new UIButton
            {
                Ref = _keepButtonRef,
                AriaLabel = labels.KeepPlanning,
                Disabled = !_canKeepPlanning || _isPlanning,
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex h-8 min-w-0 cursor-pointer items-center justify-center gap-1.5 rounded-[13px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted disabled:cursor-not-allowed disabled:opacity-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    _isNarrow ? "flex-1" : null),
                OnClick = _ => KeepPlanning(),
                Children = keepChildren,
            };
            keepBtn.Attributes["type"] = "button";
            keepBtn.Attributes["data-slot"] = "arc-agent-plan-suggest";

            var approveBtn = new UIButton
            {
                Ref = _approveButtonRef,
                AriaLabel = labels.Approve,
                Disabled = _steps.Count == 0,
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex h-8 min-w-0 cursor-pointer items-center justify-center gap-1.5 rounded-[13px] border border-accent bg-accent px-3 text-[13px] font-medium text-accent-foreground transition-colors hover:bg-accent-strong disabled:cursor-not-allowed disabled:opacity-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    _isNarrow ? "flex-1" : null),
                OnClick = _ => Approve(),
                Children = [new UIText(labels.Approve) { Class = "min-w-0 truncate" }],
            };
            approveBtn.Attributes["type"] = "button";
            approveBtn.Attributes["data-slot"] = "arc-agent-plan-approve";

            return new Div
            {
                Ref = _draftRowRef,
                Class = "flex w-full items-center justify-end gap-1.5",
                Children = [keepBtn, approveBtn],
            };
        }

        if (status == AgentPlanStatus.Completed)
        {
            var doneSurface = new DrawingSurface(_paintDoneText)
            {
                Ref = _doneTextSurfaceRef,
                Measure = _measureDoneText,
                ClipToBounds = false,
                Class = "block min-w-0 flex-1 py-1.5 select-none",
            };
            doneSurface.Attributes["data-slot"] = "arc-agent-plan-done-summary";

            var resetBtn = new UIButton
            {
                AriaLabel = labels.StartOver,
                Class = "inline-flex h-8 shrink-0 cursor-pointer items-center gap-2 rounded-[13px] border-0 bg-transparent px-3 text-[13px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => StartOver(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-4 pointer-events-none"),
                    new UIText(labels.StartOver),
                ],
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["data-slot"] = "arc-agent-plan-reset";

            return new Div
            {
                Class = "flex w-full items-start justify-between gap-1.5",
                Children = [doneSurface, resetBtn],
            };
        }

        if (status == AgentPlanStatus.Failed)
        {
            var statusSurfaceFail = new DrawingSurface(_paintStatusText)
            {
                Ref = _statusTextSurfaceRef,
                Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 260f, 32f),
                ClipToBounds = false,
                Class = "block min-w-0 flex-1 select-none",
            };
            statusSurfaceFail.Attributes["data-slot"] = "arc-agent-plan-status-text";

            var resetFailBtn = new UIButton
            {
                AriaLabel = labels.StartOver,
                Class = "inline-flex h-8 shrink-0 cursor-pointer items-center gap-2 rounded-[13px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => StartOver(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-4 pointer-events-none"),
                    new UIText(labels.StartOver),
                ],
            };
            resetFailBtn.Attributes["type"] = "button";
            resetFailBtn.Attributes["data-slot"] = "arc-agent-plan-reset";

            return new Div
            {
                Class = "flex w-full items-center justify-between gap-1.5",
                Children = [statusSurfaceFail, resetFailBtn],
            };
        }

        // Running / Paused footer
        bool paused = status == AgentPlanStatus.Paused;
        bool hasFailedStep = AgentPlanFormat.FailedIndex(_steps) >= 0;

        var statusSurface = new DrawingSurface(_paintStatusText)
        {
            Ref = _statusTextSurfaceRef,
            Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 260f, 32f),
            ClipToBounds = false,
            Class = "block min-w-0 flex-1 select-none",
        };
        statusSurface.Attributes["data-slot"] = "arc-agent-plan-status-text";

        var pauseBtn = new UIButton
        {
            Ref = paused ? _resumeButtonRef : _pauseButtonRef,
            AriaLabel = paused ? labels.Resume : labels.Pause,
            Style = hasFailedStep ? "display:none;" : null,
            Class = "inline-flex h-8 shrink-0 cursor-pointer items-center gap-2 rounded-[13px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SetPaused(!paused),
            Children =
            [
                ArcSpecialAiParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-4 pointer-events-none"),
                new UIText(paused ? labels.Resume : labels.Pause),
            ],
        };
        pauseBtn.Attributes["type"] = "button";
        pauseBtn.Attributes["data-slot"] = paused ? "arc-agent-plan-resume" : "arc-agent-plan-pause";

        return new Div
        {
            Class = "flex w-full items-center justify-between gap-1.5",
            Children = [statusSurface, pauseBtn],
        };
    }

    // ------------------------------------------------------------------ Imperative Sync & Paint (0 DOM rebuilds!)

    private RowState EnsureRow(AgentPlanStep step)
    {
        if (_rowMap.TryGetValue(step.Id, out var existing))
        {
            return existing;
        }
        var row = new RowState
        {
            Id = step.Id,
            Step = step,
            GlyphEngine = new AgentPlanGlyphEngine(),
            TitleEngine = new AgentPlanTextEngine(),
            ActivitiesEngine = new AgentPlanActivitiesEngine(),
            TrailEngine = new AgentPlanSwapLabelEngine(),
            VisualEngine = new AgentPlanRowVisualEngine(),
            EscapeBase = step.Title,
        };
        row.TitleEngine.StreamCompleted += () => OnRowStreamCompleted(row);
        row.PaintBackdrop = ctx => row.VisualEngine.PaintBackdrop(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), PlanTokens);
        row.PaintGlyph = ctx => row.GlyphEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), PlanTokens, EffectiveMotionLevel);
        row.MeasureTitle = ctx => row.TitleEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, PlanTokens.Foreground);
        row.PaintTitle = ctx =>
        {
            var t = PlanTokens;
            row.TitleEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), t.Foreground, t.TextMuted, EffectiveMotionLevel);
        };
        row.MeasureActivities = ctx => row.ActivitiesEngine.Measure(ctx.AvailableWidth);
        row.PaintActivities = ctx => row.ActivitiesEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), PlanTokens, _icons);
        row.MeasureFailText = ctx => MeasureRowFailText(row, ctx);
        row.PaintFailText = ctx => PaintRowFailText(row, ctx);
        row.PaintTrail = ctx => row.TrailEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            AgentPlanTokens.MetaFontSize,
            AgentPlanTokens.MetaLineHeight,
            PlanTokens.TextMuted,
            alignRight: true,
            tabular: true);

        _rowMap[step.Id] = row;
        return row;
    }

    private void PruneRows(HashSet<string> keepIds)
    {
        List<string>? toRemove = null;
        foreach (var id in _rowMap.Keys)
        {
            if (!keepIds.Contains(id))
            {
                toRemove ??= new List<string>(4);
                toRemove.Add(id);
            }
        }
        if (toRemove is not null)
        {
            for (int i = 0; i < toRemove.Count; i++)
            {
                _rowMap.Remove(toRemove[i]);
            }
        }
    }

    private void SyncAll(bool animate)
    {
        SyncHeader(animate);
        var tokens = PlanTokens;
        var motion = EffectiveMotionLevel;
        for (int i = 0; i < _steps.Count; i++)
        {
            var row = EnsureRow(_steps[i]);
            row.Step = _steps[i];
            SyncRowImperative(row, i, animate);
        }
        SyncFooterImperative(animate);
        SyncRootAttributes();
    }

    private void SyncHeader(bool animate)
    {
        var labels = EffectiveLabels;
        var status = CurrentStatus;
        _headerEngine.Sync(EffectiveModel, EffectiveGoal, status, _steps, labels, _isNarrow, EffectiveMotionLevel, animate);
        (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (_progressRef.Current is { } prog)
        {
            int finished = AgentPlanFormat.Finished(_steps);
            prog.SetAttributeOverride("aria-valuemax", Math.Max(1, _steps.Count).ToString(CultureInfo.InvariantCulture));
            prog.SetAttributeOverride("aria-valuenow", finished.ToString(CultureInfo.InvariantCulture));
            prog.SetAttributeOverride("aria-valuetext", labels.ProgressValue(finished, _steps.Count));
            prog.SetAttributeOverride("aria-hidden", status == AgentPlanStatus.Draft ? "true" : "false");
        }
    }

    private void SyncRowEnginesOnly(RowState row, int index, ArcDesignTokens tokens, ArcMotionLevel motion, bool animate)
    {
        var status = CurrentStatus;
        bool isDraft = status == AgentPlanStatus.Draft;
        var step = row.Step;
        var labels = EffectiveLabels;

        var glyphKind = isDraft ? AgentPlanGlyphKind.Pending : step.State switch
        {
            AgentPlanStepState.Running => status == AgentPlanStatus.Paused ? AgentPlanGlyphKind.Paused : AgentPlanGlyphKind.Active,
            AgentPlanStepState.Done => AgentPlanGlyphKind.Done,
            AgentPlanStepState.Failed => AgentPlanGlyphKind.Failed,
            AgentPlanStepState.Skipped => AgentPlanGlyphKind.Skipped,
            _ => AgentPlanGlyphKind.Pending,
        };
        row.GlyphEngine.SetKind(glyphKind, motion, animate);

        Color titleColor = isDraft ? tokens.Foreground : step.State switch
        {
            AgentPlanStepState.Done => tokens.TextSecondary,
            AgentPlanStepState.Skipped => tokens.TextMuted,
            _ => tokens.Foreground,
        };
        bool shimmer = !isDraft && step.State == AgentPlanStepState.Running && status == AgentPlanStatus.Running;
        row.TitleEngine.Configure(step.Title, null, titleColor, shimmer, motion, animate);

        bool actOpen = !isDraft
            && step.State is AgentPlanStepState.Running or AgentPlanStepState.Failed
            && step.Activities is { Count: > 0 };
        row.ActivitiesEngine.Sync(step.Activities, actOpen, motion, animate);

        string trailText = isDraft ? string.Empty : step.State switch
        {
            AgentPlanStepState.Done => AgentPlanFormat.FormatStepDuration(step, labels),
            AgentPlanStepState.Skipped => labels.SkippedTag,
            _ => string.Empty,
        };
        row.TrailEngine.SetText(trailText, motion, animate);
    }

    private void SyncRowImperative(RowState row, int index, bool animate)
    {
        var tokens = PlanTokens;
        var motion = EffectiveMotionLevel;
        var labels = EffectiveLabels;
        bool isDraft = CurrentStatus == AgentPlanStatus.Draft;

        SyncRowEnginesOnly(row, index, tokens, motion, animate);
        if (isDraft) ArcSpecialAiParts.SyncInput(row.TitleInputRef.Current, row.Step.Title);

        (row.BackdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (row.GlyphSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (row.GlyphSurfaceRef.Current is { } glyphEl)
        {
            glyphEl.SetAttributeOverride("aria-label", labels.StateWord(row.Step.State));
        }

        if (row.TitleSurfaceRef.Current is DrawingSurfaceElement titleEl)
        {
            titleEl.InvalidateLayout();
            titleEl.InvalidatePaint();
        }

        if (row.ActivitiesSurfaceRef.Current is DrawingSurfaceElement actEl)
        {
            actEl.InvalidateLayout();
            actEl.InvalidatePaint();
        }

        if (row.FailContainerRef.Current is { } failEl)
        {
            bool showFail = !isDraft && row.Step.State == AgentPlanStepState.Failed;
            failEl.SetStyleOverride("display", showFail ? "flex" : "none");
            if (showFail && row.FailTextSurfaceRef.Current is DrawingSurfaceElement ftEl)
            {
                ftEl.InvalidateLayout();
                ftEl.InvalidatePaint();
            }
        }

        (row.TrailSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (row.RowRef.Current is { } rowEl)
        {
            rowEl.SetAttributeOverride("data-step-state", StepStateAttribute(row.Step.State));
            string titleLabel = string.IsNullOrWhiteSpace(row.Step.Title) ? labels.TitlePlaceholder : row.Step.Title;
            rowEl.SetAttributeOverride("aria-label", isDraft ? titleLabel : labels.StateWord(row.Step.State) + ": " + row.Step.Title);
        }
    }

    private void SyncFooterImperative(bool animate)
    {
        var labels = EffectiveLabels;
        var status = CurrentStatus;
        var motion = EffectiveMotionLevel;
        int failedIdx = AgentPlanFormat.FailedIndex(_steps);
        int pos = AgentPlanFormat.Position(_steps);

        string statusText = failedIdx >= 0
            ? labels.Failed(failedIdx + 1)
            : status == AgentPlanStatus.Paused
                ? labels.Paused(pos)
                : status == AgentPlanStatus.Failed
                    ? labels.Failed(pos)
                    : status == AgentPlanStatus.Completed
                        ? string.Empty
                        : labels.Working(pos);

        _statusTextEngine.SetText(statusText, motion, animate);
        (_statusTextSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        // Hide Pause/Resume while a step is Failed (exact TKCode.Arc parity)
        if (_pauseButtonRef.Current is { } pauseEl)
        {
            pauseEl.SetStyleOverride("display", failedIdx >= 0 ? "none" : "inline-flex");
        }
        if (_resumeButtonRef.Current is { } resumeEl)
        {
            resumeEl.SetStyleOverride("display", failedIdx >= 0 ? "none" : "inline-flex");
        }

        if (status == AgentPlanStatus.Completed)
        {
            SyncDoneText(stream: false);
        }
    }

    private void SyncDoneText(bool stream)
    {
        var labels = EffectiveLabels;
        var tokens = PlanTokens;
        var motion = EffectiveMotionLevel;
        string total = labels.Duration(AgentPlanFormat.Total(_steps));
        string prefix = labels.DoneIn(total);
        string summary = EffectiveSummary ?? string.Empty;

        _doneTextEngine.Configure(summary, prefix, tokens.TextSecondary, isShimmering: false, motion, animate: false);
        if (stream && !string.IsNullOrEmpty(summary))
        {
            _doneTextEngine.Stream(prefix.Length, motion, IsMounted);
        }
        if (_doneTextSurfaceRef.Current is DrawingSurfaceElement doneEl)
        {
            doneEl.InvalidateLayout();
            doneEl.InvalidatePaint();
        }
    }

    private void SyncRootAttributes()
    {
        if (_rootRef.Current is not { } root) return;
        var status = CurrentStatus;
        root.SetAttributeOverride("aria-label", EffectiveLabels.PlanName(EffectiveModel?.Name, EffectiveGoal));
        root.SetAttributeOverride("data-status", StatusAttribute(status));
        root.SetAttributeOverride("data-failed", (AgentPlanFormat.FailedIndex(_steps) >= 0 || status == AgentPlanStatus.Failed) ? "true" : "false");
        root.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");
        root.SetAttributeOverride("data-empty", _steps.Count == 0 ? "true" : "false");
        root.SetAttributeOverride("data-simulated", ActiveSimulation is not null ? "true" : "false");
    }

    private void ApplyRootDataAttributes(Div root)
    {
        var status = CurrentStatus;
        root.Attributes["data-status"] = StatusAttribute(status);
        root.Attributes["data-failed"] = (AgentPlanFormat.FailedIndex(_steps) >= 0 || status == AgentPlanStatus.Failed) ? "true" : "false";
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-empty"] = _steps.Count == 0 ? "true" : "false";
        root.Attributes["data-simulated"] = ActiveSimulation is not null ? "true" : "false";
    }

    // Surface paint callbacks
    private void PaintHeaderSurface(DrawingSurfacePaintContext ctx)
        => _headerEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), PlanTokens, _icons);

    private void PaintStatusTextSurface(DrawingSurfacePaintContext ctx)
        => _statusTextEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            AgentPlanTokens.BodyFontSize,
            AgentPlanTokens.BodyLineHeight,
            PlanTokens.TextSecondary,
            alignRight: false);

    private Size MeasureDoneTextSurface(DrawingSurfaceMeasureContext ctx)
        => _doneTextEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, PlanTokens.Foreground);

    private void PaintDoneTextSurface(DrawingSurfacePaintContext ctx)
    {
        var t = PlanTokens;
        _doneTextEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), t.Foreground, t.TextMuted, EffectiveMotionLevel);
    }

    private void PaintKeepSpinnerSurface(DrawingSurfacePaintContext ctx)
        => _keepSpinnerEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), PlanTokens);

    private Size MeasureRowFailText(RowState row, DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 16f ? ctx.AvailableWidth : 400f;
        var labels = EffectiveLabels;
        string combined = string.IsNullOrWhiteSpace(row.Step.Error)
            ? labels.FailedPrefix
            : labels.FailedPrefix + " " + row.Step.Error;
        var layout = row.FailReasonCache.Get(ctx.TextEngine, combined, AgentPlanTokens.SubFontSize, AgentPlanTokens.SubLineHeight, FontWeight.Normal, w, singleLine: false);
        return new Size(w, MathF.Max(AgentPlanTokens.SubLineHeight, layout.Height));
    }

    private void PaintRowFailText(RowState row, DrawingSurfacePaintContext ctx)
    {
        float width = ctx.ContentBox.Width;
        float height = ctx.ContentBox.Height;
        if (width <= 1f || height <= 1f) return;
        var tokens = PlanTokens;
        var labels = EffectiveLabels;
        string prefix = labels.FailedPrefix;
        string reason = row.Step.Error ?? string.Empty;

        var baseStyle = new TextStyle
        {
            FontFamilies = AgentPlanTokens.UiFonts,
            FontSize = AgentPlanTokens.SubFontSize,
            FontWeight = FontWeight.Normal,
            Color = tokens.TextSecondary,
            LetterSpacing = AgentPlanTokens.LetterSpacingTight,
            LineHeight = new LineHeight(new PixelLineHeight(AgentPlanTokens.SubLineHeight)),
        };
        var prefixStyle = new TextStyle
        {
            FontFamilies = AgentPlanTokens.UiFonts,
            FontSize = AgentPlanTokens.SubFontSize,
            FontWeight = FontWeight.Medium,
            Color = tokens.Danger,
            LetterSpacing = AgentPlanTokens.LetterSpacingTight,
            LineHeight = new LineHeight(new PixelLineHeight(AgentPlanTokens.SubLineHeight)),
        };
        var para = new ParagraphStyle { TextStyle = baseStyle, MaxLines = 0 };
        var pb = ctx.TextEngine.CreateParagraphBuilder(para);
        pb.PushStyle(prefixStyle);
        pb.AddText(prefix);
        pb.Pop();
        if (!string.IsNullOrEmpty(reason))
        {
            pb.AddText(" ");
            pb.AddText(reason);
        }
        var built = pb.Build();
        built.Layout(width);
        built.Paint(ctx.DrawingContext, default);
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 idle timers!)

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        var motion = EffectiveMotionLevel;

        if (_headerEngine.IsAnimating(motion)) return true;
        if (_statusTextEngine.IsAnimating && motion != ArcMotionLevel.Off) return true;
        if (_doneTextEngine.IsAnimating(motion)) return true;
        if (_keepSpinnerEngine.IsActive && motion == ArcMotionLevel.Full) return true;

        foreach (var row in _rowMap.Values)
        {
            if (row.GlyphEngine.IsAnimating(motion)
                || row.TitleEngine.IsAnimating(motion)
                || row.ActivitiesEngine.IsAnimating
                || (row.TrailEngine.IsAnimating && motion != ArcMotionLevel.Off)
                || row.VisualEngine.IsAnimating)
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateClock()
    {
        if (!NeedsClock())
        {
            StopClock();
            return;
        }
        if (_frameTimer is not null)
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
            _hasClock = false;
            return;
        }

        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        StepEngines(dt, EffectiveMotionLevel);

        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void StepEngines(double dt, ArcMotionLevel motion)
    {
        if (_headerEngine.Step(dt, motion))
        {
            (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_statusTextEngine.Step(dt, motion))
        {
            (_statusTextSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_doneTextEngine.Step(dt, motion))
        {
            (_doneTextSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_keepSpinnerEngine.Step(dt, motion))
        {
            (_keepSpinnerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        foreach (var row in _rowMap.Values)
        {
            if (row.GlyphEngine.Step(dt, motion))
            {
                (row.GlyphSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (row.TitleEngine.Step(dt, motion))
            {
                (row.TitleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (row.ActivitiesEngine.IsAnimating)
            {
                row.ActivitiesEngine.Step(dt, motion, out bool heightChanged);
                if (row.ActivitiesSurfaceRef.Current is DrawingSurfaceElement actEl)
                {
                    if (heightChanged) actEl.InvalidateLayout();
                    actEl.InvalidatePaint();
                }
            }
            if (row.TrailEngine.Step(dt, motion))
            {
                (row.TrailSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (row.VisualEngine.Step(dt, motion, out bool backdropChanged, out bool offsetChanged))
            {
                if (backdropChanged)
                {
                    (row.BackdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
                }
                if (offsetChanged && row.RowRef.Current is { } rowEl)
                {
                    double oy = row.VisualEngine.OffsetY;
                    rowEl.SetStyleOverride("transform", Math.Abs(oy) > 0.1
                        ? FormattableString.Invariant($"translateY({oy:0.##}px)")
                        : "none");
                }
            }
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _icons.Clear();
        OnMotionLevelChanged();
    }

    private void OnMotionLevelChanged()
    {
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            _headerEngine.Snap();
            _statusTextEngine.Snap();
            _doneTextEngine.Snap();
            foreach (var row in _rowMap.Values)
            {
                row.GlyphEngine.Snap();
                row.TitleEngine.Snap();
                row.ActivitiesEngine.Snap();
                row.TrailEngine.Snap();
                row.VisualEngine.Snap();
            }
        }
        SyncAll(animate: false);
        UpdateClock();
    }

    // ------------------------------------------------------------------ Responsive Narrow Breakpoint (0 DOM rebuilds)

    private void UpdateCardWidth(float width)
    {
        if (!(width > 0f)) return;
        _lastCardWidth = width;
        bool nextNarrow = width < NarrowWidth;
        if (nextNarrow == _isNarrow) return;

        _isNarrow = nextNarrow;
        SyncHeader(animate: false);
        SyncRootAttributes();

        if (_footerWrapRef.Current is { } footEl)
        {
            string px = _isNarrow ? "12px" : "16px";
            footEl.SetStyleOverride("padding-left", px);
            footEl.SetStyleOverride("padding-right", px);
        }
        if (_draftRowRef.Current is { } draftEl)
        {
            draftEl.SetStyleOverride("justify-content", _isNarrow ? "stretch" : "flex-end");
        }
        if (_keepButtonRef.Current is { } keepEl)
        {
            keepEl.SetStyleOverride("flex", _isNarrow ? "1 1 0%" : "0 0 auto");
        }
        if (_approveButtonRef.Current is { } approveEl)
        {
            approveEl.SetStyleOverride("flex", _isNarrow ? "1 1 0%" : "0 0 auto");
        }
    }

    // ------------------------------------------------------------------ Draft Editing & Drag-to-Reorder

    private void OnRowStreamCompleted(RowState row)
    {
        if (!row.IsStreaming) return;
        row.IsStreaming = false;
        RaiseChanged(AgentPlanChangeKind.SuggestionStreamed, row.Step);
        Announce(EffectiveLabels.AnnounceSuggested(row.Step.Title));
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void OnTitleBlur(RowState row)
    {
        if (CurrentStatus != AgentPlanStatus.Draft) return;
        string text = row.Step.Title;
        if (string.IsNullOrWhiteSpace(text))
        {
            RemoveStep(row.Id);
            return;
        }
        if (!string.Equals(text, row.EscapeBase, StringComparison.Ordinal))
        {
            RenameStep(row.Id, text, announce: false);
        }
    }

    private void OnTitleKeyDown(RowState row, KeyEvent e)
    {
        if (CurrentStatus != AgentPlanStatus.Draft) return;
        bool alt = (e.Modifiers & KeyModifiers.Alt) != 0;

        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            e.PreventDefault();
            string text = row.Step.Title;
            if (!string.Equals(text, row.EscapeBase, StringComparison.Ordinal))
            {
                RenameStep(row.Id, text, announce: true);
            }
        }
        else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            int idx = FindStepIndex(row.Id);
            if (idx >= 0)
            {
                row.Step = row.Step with { Title = row.EscapeBase };
                _steps[idx] = row.Step;
                SyncRowImperative(row, idx, animate: false);
            }
        }
        else if (string.Equals(e.Key, "Backspace", StringComparison.Ordinal) && string.IsNullOrEmpty(row.Step.Title))
        {
            e.PreventDefault();
            int index = FindStepIndex(row.Id);
            if (index < 0) return;
            RemoveStep(row.Id);
            var focus = _steps.Count > 0 && _rowMap.TryGetValue(_steps[Math.Max(0, index - 1)].Id, out var neighbor)
                ? neighbor.TitleInputRef : _addButtonRef;
            Root?.RequestAfterLayout(() => focus.Current?.Focus());
        }
        else if (alt && string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveStep(row.Id, -1);
        }
        else if (alt && string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveStep(row.Id, 1);
        }
    }

    private void OnGripKeyDown(RowState row, KeyEvent e)
    {
        if (CurrentStatus != AgentPlanStatus.Draft || e.Modifiers != KeyModifiers.None) return;
        if (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveStep(row.Id, -1);
        }
        else if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveStep(row.Id, 1);
        }
    }

    private void OnGripPointerDown(RowState row, PointerEvent e)
    {
        if (CurrentStatus != AgentPlanStatus.Draft || _dragRow is not null) return;
        if ((e.Buttons & PointerButtons.Left) == 0 && e.Button != PointerButtons.Left) return;

        int idx = FindStepIndex(row.Id);
        if (idx < 0) return;

        e.PreventDefault();
        CaptureRowPositions();
        _dragRow = row;
        _dragStartIndex = idx;
        _dragPointerId = e.PointerId;
        _listWrapRef.Current?.SetPointerCapture(e.PointerId);
        _dragListOriginY = _listWrapRef.Current is { } listEl && listEl.BoundingRect.IsFinite ? listEl.BoundingRect.Y : 0f;
        float rowTop = float.IsFinite(row.LastTop) ? row.LastTop : idx * 44f;
        _dragGrabOffsetY = (e.Position.Y - _dragListOriginY) - rowTop;

        row.VisualEngine.SetLifted(true, EffectiveMotionLevel, animate: true);
        if (row.RowRef.Current is { } rowEl)
        {
            rowEl.SetStyleOverride("z-index", "20");
        }
        (row.BackdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    private void OnListPointerMove(PointerEvent e)
    {
        if (_dragRow is { } active)
        {
            OnGripPointerMove(active, e);
        }
    }

    private void OnListPointerUp(PointerEvent e)
    {
        if (_dragRow is { } active)
        {
            OnGripPointerUp(active, e);
        }
    }

    private void OnListPointerCancel(PointerEvent e)
    {
        if (_dragRow is { } active)
        {
            OnGripPointerUp(active, e);
        }
    }

    private void OnGripPointerMove(RowState row, PointerEvent e)
    {
        if (!ReferenceEquals(_dragRow, row)) return;
        if (e.PointerType == PointerType.Mouse && (e.Buttons & PointerButtons.Left) == 0)
        {
            OnGripPointerUp(row, e);
            return;
        }
        float pointerY = e.Position.Y - _dragListOriginY;

        float totalH = 0f;
        for (int i = 0; i < _steps.Count; i++)
        {
            totalH += _rowMap.TryGetValue(_steps[i].Id, out var r) ? r.LastHeight : 44f;
        }
        float top = Math.Clamp(pointerY - _dragGrabOffsetY, 0f, MathF.Max(0f, totalH - row.LastHeight));

        int current = FindStepIndex(row.Id);
        if (current < 0) return;

        float slotTop = 0f;
        for (int i = 0; i < current; i++)
        {
            slotTop += _rowMap.TryGetValue(_steps[i].Id, out var r) ? r.LastHeight : 44f;
        }

        int target = current;
        while (true)
        {
            float delta = top - slotTop;
            if (delta > 0f && target + 1 < _steps.Count)
            {
                float nextH = _rowMap.TryGetValue(_steps[target + 1].Id, out var nr) ? nr.LastHeight : 44f;
                if (delta > nextH * 0.5f)
                {
                    slotTop += nextH;
                    target++;
                    continue;
                }
            }
            else if (delta < 0f && target > 0)
            {
                float prevH = _rowMap.TryGetValue(_steps[target - 1].Id, out var pr) ? pr.LastHeight : 44f;
                if (-delta > prevH * 0.5f)
                {
                    slotTop -= prevH;
                    target--;
                    continue;
                }
            }
            break;
        }

        if (target != current)
        {
            CaptureRowPositions();
            var step = _steps[current];
            _steps.RemoveAt(current);
            _steps.Insert(target, step);
            ApplyFlipOffsets(excludeRow: row);
            Invalidate();
        }

        float newSlotTop = 0f;
        for (int i = 0; i < _steps.Count; i++)
        {
            if (string.Equals(_steps[i].Id, row.Id, StringComparison.Ordinal)) break;
            newSlotTop += _rowMap.TryGetValue(_steps[i].Id, out var r) ? r.LastHeight : 44f;
        }

        double offset = top - newSlotTop;
        row.VisualEngine.JumpOffset(offset);
        if (row.RowRef.Current is { } rowEl)
        {
            rowEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({offset:0.##}px)"));
        }
        UpdateClock();
    }

    private void OnGripPointerUp(RowState row, PointerEvent _)
    {
        if (!ReferenceEquals(_dragRow, row)) return;
        if (_dragPointerId >= 0)
        {
            _listWrapRef.Current?.ReleasePointerCapture(_dragPointerId);
            _dragPointerId = -1;
        }
        _dragRow = null;
        int endIdx = FindStepIndex(row.Id);
        row.VisualEngine.SetLifted(false, EffectiveMotionLevel, animate: true);
        row.VisualEngine.SpringOffsetToZero(AgentPlanMotion.Drop, EffectiveMotionLevel, animate: true);
        if (row.RowRef.Current is { } rowEl)
        {
            rowEl.SetStyleOverride("z-index", "0");
            if (EffectiveMotionLevel != ArcMotionLevel.Full)
            {
                rowEl.SetStyleOverride("transform", "none");
            }
        }
        (row.BackdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (endIdx >= 0 && endIdx != _dragStartIndex)
        {
            RaiseChanged(AgentPlanChangeKind.Move, row.Step);
        }
        _dragStartIndex = -1;
        UpdateClock();
    }

    private void CaptureRowPositions()
    {
        float listY = _listWrapRef.Current is { } listEl && listEl.BoundingRect.IsFinite ? listEl.BoundingRect.Y : 0f;
        float runningTop = 0f;
        for (int i = 0; i < _steps.Count; i++)
        {
            if (!_rowMap.TryGetValue(_steps[i].Id, out var r)) continue;
            if (r.RowRef.Current is { } el && el.BoundingRect.IsFinite && el.BoundingRect.Height > 0f)
            {
                r.LastTop = el.BoundingRect.Y - listY;
                r.LastHeight = el.BoundingRect.Height;
                runningTop = r.LastTop + r.LastHeight;
            }
            else
            {
                r.LastTop = runningTop;
                runningTop += r.LastHeight;
            }
        }
    }

    private void ApplyFlipOffsets(RowState? excludeRow)
    {
        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full) return;
        float y = 0f;
        for (int i = 0; i < _steps.Count; i++)
        {
            if (!_rowMap.TryGetValue(_steps[i].Id, out var r)) continue;
            if (!ReferenceEquals(r, excludeRow) && float.IsFinite(r.LastTop))
            {
                double delta = r.LastTop - y;
                if (Math.Abs(delta) > 0.5)
                {
                    r.VisualEngine.JumpOffset(r.VisualEngine.OffsetY + delta);
                    r.VisualEngine.SpringOffsetToZero(AgentPlanMotion.Layout, motion, animate: true);
                }
            }
            y += r.LastHeight;
        }
    }

    // ------------------------------------------------------------------ Helpers & Announcements

    private int FindStepIndex(string stepId)
    {
        for (int i = 0; i < _steps.Count; i++)
        {
            if (string.Equals(_steps[i].Id, stepId, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void RaiseChanged(AgentPlanChangeKind kind, AgentPlanStep? step)
        => OnChanged?.Invoke(new AgentPlanChange(_steps.ToList(), kind, step));

    private void Announce(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        if (_announcements.Count > 64)
        {
            _announcements.RemoveAt(0);
        }
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private void AnnouncePlanStatus(AgentPlanStatus oldStatus, AgentPlanStatus newStatus)
    {
        var labels = EffectiveLabels;
        switch (newStatus)
        {
            case AgentPlanStatus.Running when oldStatus == AgentPlanStatus.Draft:
                string approved = labels.AnnounceApproved(_steps.Count);
                Announce(_statusProp is null ? approved + " " + labels.AnnounceSimulated : approved);
                break;
            case AgentPlanStatus.Running when oldStatus == AgentPlanStatus.Paused:
                Announce(labels.AnnounceResumed);
                break;
            case AgentPlanStatus.Paused:
                Announce(labels.AnnouncePaused);
                break;
            case AgentPlanStatus.Completed:
                Announce(labels.AnnounceFinished(labels.Duration(AgentPlanFormat.Total(_steps)), EffectiveSummary));
                break;
            case AgentPlanStatus.Draft when oldStatus != AgentPlanStatus.Draft:
                Announce(labels.AnnounceBackToDraft);
                break;
        }
    }

    private void AnnounceStepState(AgentPlanStep step, AgentPlanStepState oldState, AgentPlanStepState newState, int position)
    {
        if (CurrentStatus == AgentPlanStatus.Draft) return;
        var labels = EffectiveLabels;
        switch (newState)
        {
            case AgentPlanStepState.Done:
                Announce(labels.AnnounceDone(step.Title));
                break;
            case AgentPlanStepState.Failed:
                Announce(labels.AnnounceFailed(position, step.Error ?? string.Empty));
                break;
            case AgentPlanStepState.Skipped:
                Announce(labels.AnnounceSkipped(step.Title));
                break;
            case AgentPlanStepState.Running when oldState == AgentPlanStepState.Failed:
                Announce(labels.AnnounceRetrying(step.Title));
                break;
        }
    }

    private static string? ResolveNoteText(AgentPlanStep step, AgentPlanLabels labels)
    {
        if (!string.IsNullOrEmpty(step.Note)) return step.Note;
        if (step.NoteKind == AgentPlanNoteKind.Suggested) return labels.Suggested;
        if (step.NoteKind == AgentPlanNoteKind.AddedByAgent) return labels.AddedByAgent;
        return !string.IsNullOrEmpty(step.Detail) ? step.Detail : null;
    }

    private static string StatusAttribute(AgentPlanStatus status) => status switch
    {
        AgentPlanStatus.Draft => "draft",
        AgentPlanStatus.Running => "running",
        AgentPlanStatus.Paused => "paused",
        AgentPlanStatus.Completed => "done",
        AgentPlanStatus.Failed => "failed",
        _ => "draft",
    };

    private static string StepStateAttribute(AgentPlanStepState state) => state switch
    {
        AgentPlanStepState.Running => "active",
        AgentPlanStepState.Done => "done",
        AgentPlanStepState.Failed => "failed",
        AgentPlanStepState.Skipped => "skipped",
        _ => "pending",
    };
}
