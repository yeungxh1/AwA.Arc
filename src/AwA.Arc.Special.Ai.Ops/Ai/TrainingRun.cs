using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Fine-tuning and model training dashboard (1:1 port of official <c>TKCode.Arc.TrainingRun</c>) built on retained
/// <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Header with base-model 24 px SVG mark or rounded monogram, job name, model &amp; hardware details, and
///     spinning/semantic status glyph with 160 ms crossfading status word (<c>Queued</c>, <c>Starting</c>,
///     <c>Training</c>, <c>Paused</c>, <c>Completed</c>, <c>Failed</c>, <c>Cancelled</c>).</item>
///   <item>Interactive dual-curve loss chart (<c>TrainingRunChartEngine</c>) with fixed Y-axis from initial samples,
///     alternating epoch bands, raw + debiased EMA-smoothed train curve, validation curve with sample dots,
///     exponential 120 ms head &amp; progress easing, pulsing live head dot, empty-chart activity shimmer,
///     pointer/touch/keyboard crosshair scrubbing with smart floating tooltip, and segmented epoch progress bar.</item>
///   <item>4-cell KPI readout grid (2×2 below 440 px) with rolling tabular digit wheels (<c>Step</c>,
///     <c>Learning rate</c>, <c>Elapsed</c>, <c>ETA</c>) that crossfades into completion results without height shift.</item>
///   <item>Newest-3 chronological event &amp; checkpoint log with 0.24 s bounce-free critically damped spring slide.</item>
///   <item>Footer with crossfading dataset/error/deployed-endpoint info, Copy endpoint button, and lifecycle actions
///     (<c>Pause</c>, <c>Resume</c>, two-step 3 s <c>Cancel / Confirm cancel</c>, <c>Retry from checkpoint</c>,
///     <c>Run again</c>, async <c>Deploy</c> with spinner &amp; error recovery).</item>
/// </list>
/// </summary>
public sealed partial class TrainingRun : Component
{
    internal enum DeployState
    {
        Idle,
        Deploying,
        Deployed,
        Failed,
    }

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> HeadSurfaceRef = new();
        public readonly Ref<Element> ChartSurfaceRef = new();
        public readonly Ref<Element> StatsSurfaceRef = new();
        public readonly Ref<Element> EventsSurfaceRef = new();
        public readonly Ref<Element> FooterInfoSurfaceRef = new();
        public readonly Ref<Element> DeploySpinnerRef = new();
        public readonly Ref<Element> CopyIconSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly TrainingRunHeaderEngine Header = new();
        public readonly TrainingRunChartEngine Chart = new();
        public readonly TrainingRunStatsEngine Stats = new();
        public readonly TrainingRunEventListEngine EventList = new();
        public readonly TrainingRunFooterInfoEngine FooterInfo = new();
        public readonly TrainingRunActionIconEngine ActionIcons = new();

        public readonly List<TrainingRunLossPoint> ImperativeLoss = new(128);
        public readonly List<TrainingRunEvent> ImperativeEvents = new(32);
        public readonly List<string> Announcements = new(16);

        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureHead = null!;
        public Action<DrawingSurfacePaintContext> PaintHead = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureChart = null!;
        public Action<DrawingSurfacePaintContext> PaintChart = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureStats = null!;
        public Action<DrawingSurfacePaintContext> PaintStats = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureEvents = null!;
        public Action<DrawingSurfacePaintContext> PaintEvents = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureFooterInfo = null!;
        public Action<DrawingSurfacePaintContext> PaintFooterInfo = null!;
        public Action<DrawingSurfacePaintContext> PaintDeploySpinner = null!;
        public Action<DrawingSurfacePaintContext> PaintCopyIcon = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = HandleThemeChanged;

        rt.MeasureHead = ctx => rt.Header.Measure(ctx.AvailableWidth);
        rt.PaintHead = PaintHeadSurface;
        rt.MeasureChart = ctx => rt.Chart.Measure(ctx.AvailableWidth);
        rt.PaintChart = PaintChartSurface;
        rt.MeasureStats = ctx => rt.Stats.Measure(ctx.AvailableWidth);
        rt.PaintStats = PaintStatsSurface;
        rt.MeasureEvents = ctx => rt.EventList.Measure(ctx.AvailableWidth);
        rt.PaintEvents = PaintEventsSurface;
        rt.MeasureFooterInfo = ctx => rt.FooterInfo.Measure(ctx.TextEngine, ctx.AvailableWidth);
        rt.PaintFooterInfo = PaintFooterInfoSurface;
        rt.PaintDeploySpinner = ctx => rt.ActionIcons.PaintDeploySpinner(ctx, ArcThemeManager.Tokens, EffectiveMotionLevel);
        rt.PaintCopyIcon = ctx => rt.ActionIcons.PaintCopyIcon(ctx, ArcThemeManager.Tokens);
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _headSurfaceRef => Rt.HeadSurfaceRef;
    private Ref<Element> _chartSurfaceRef => Rt.ChartSurfaceRef;
    private Ref<Element> _statsSurfaceRef => Rt.StatsSurfaceRef;
    private Ref<Element> _eventsSurfaceRef => Rt.EventsSurfaceRef;
    private Ref<Element> _footerInfoSurfaceRef => Rt.FooterInfoSurfaceRef;
    private Ref<Element> _deploySpinnerRef => Rt.DeploySpinnerRef;
    private Ref<Element> _copyIconSurfaceRef => Rt.CopyIconSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private TrainingRunHeaderEngine _header => Rt.Header;
    private TrainingRunChartEngine _chart => Rt.Chart;
    private TrainingRunStatsEngine _stats => Rt.Stats;
    private TrainingRunEventListEngine _eventList => Rt.EventList;
    private TrainingRunFooterInfoEngine _footerInfo => Rt.FooterInfo;
    private TrainingRunActionIconEngine _actionIcons => Rt.ActionIcons;

    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Func<DrawingSurfaceMeasureContext, Size> _measureHead => Rt.MeasureHead;
    private Action<DrawingSurfacePaintContext> _paintHead => Rt.PaintHead;
    private Func<DrawingSurfaceMeasureContext, Size> _measureChart => Rt.MeasureChart;
    private Action<DrawingSurfacePaintContext> _paintChart => Rt.PaintChart;
    private Func<DrawingSurfaceMeasureContext, Size> _measureStats => Rt.MeasureStats;
    private Action<DrawingSurfacePaintContext> _paintStats => Rt.PaintStats;
    private Func<DrawingSurfaceMeasureContext, Size> _measureEvents => Rt.MeasureEvents;
    private Action<DrawingSurfacePaintContext> _paintEvents => Rt.PaintEvents;
    private Func<DrawingSurfaceMeasureContext, Size> _measureFooterInfo => Rt.MeasureFooterInfo;
    private Action<DrawingSurfacePaintContext> _paintFooterInfo => Rt.PaintFooterInfo;
    private Action<DrawingSurfacePaintContext> _paintDeploySpinner => Rt.PaintDeploySpinner;
    private Action<DrawingSurfacePaintContext> _paintCopyIcon => Rt.PaintCopyIcon;

    private List<TrainingRunLossPoint> _imperativeLoss => Rt.ImperativeLoss;
    private List<TrainingRunEvent> _imperativeEvents => Rt.ImperativeEvents;
    private List<string> _announcements => Rt.Announcements;

    // Backing fields for public properties
    private TrainingRunStatus? _status;
    private string? _jobName;
    private bool _jobNameExplicit;
    private TrainingRunModel? _model;
    private string _baseModel = "llama-3.3-8b";
    private bool _baseModelExplicit;
    private IReadOnlyList<string>? _details;
    private TrainingRunDataset? _dataset;
    private string _datasetName = "org/support-tickets-18k";
    private bool _datasetNameExplicit;
    private int _step;
    private int _totalSteps = 1200;
    private int _epochs = 3;
    private double? _learningRate;
    private TimeSpan? _elapsed;
    private TimeSpan? _eta;
    private IReadOnlyList<TrainingRunMetric>? _metrics;
    private string? _activity;
    private string? _errorText;
    private string? _notice;
    private TrainingRunActions _actions = TrainingRunActions.All;
    private Func<CancellationToken, Task<string?>>? _deployHandler;
    private TrainingRunScenario _scenario = TrainingRunScenario.Healthy;
    private TrainingRunSimulation? _simulation;
    private bool _simulationExplicit;
    private TrainingRunSimulation? _defaultSimulation;
    private TrainingRunLabels? _labels;
    private IReadOnlyList<TrainingRunLossPoint>? _curveProp;
    private IReadOnlyList<TrainingRunEvent>? _eventsProp;
    private bool _autoPlay = true;
    private bool _isPaused;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    // Player & runtime state
    private TrainingRunPlayer? _player;
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _isNarrow;
    private bool _tight;
    private bool _shown;
    private bool _readyFired;
    private int _buildCount;
    private int _lossVersion;
    private int _eventsVersion;
    private int _shownLossVersion = -1;
    private int _shownEventsVersion = -1;
    private bool? _shownSimulated;
    private string? _shownSpokenStatus;
    private string _lastAnnouncement = string.Empty;

    // Actions & deploy state
    private bool _confirmingCancel;
    private IDisposable? _confirmTimer;
    private long _confirmToken;
    private DeployState _deployState;
    private CancellationTokenSource? _deployCts;
    private IDisposable? _simDeployTimer;
    private string? _endpoint;
    private string? _deployError;

    // Structural snapshot to prevent unnecessary Build() calls
    private int _builtStructureHash;

    public TrainingRun()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not TrainingRun o) return false;
        return _status == o._status
            && _jobNameExplicit == o._jobNameExplicit
            && string.Equals(_jobName, o._jobName, StringComparison.Ordinal)
            && ModelEquals(_model, o._model)
            && _baseModelExplicit == o._baseModelExplicit
            && string.Equals(_baseModel, o._baseModel, StringComparison.Ordinal)
            && SeqEquals(_details, o._details)
            && DatasetEquals(_dataset, o._dataset)
            && _datasetNameExplicit == o._datasetNameExplicit
            && string.Equals(_datasetName, o._datasetName, StringComparison.Ordinal)
            && _step == o._step
            && _totalSteps == o._totalSteps
            && _epochs == o._epochs
            && _learningRate == o._learningRate
            && _elapsed == o._elapsed
            && _eta == o._eta
            && SeqEquals(_metrics, o._metrics)
            && string.Equals(_activity, o._activity, StringComparison.Ordinal)
            && string.Equals(_errorText, o._errorText, StringComparison.Ordinal)
            && string.Equals(_notice, o._notice, StringComparison.Ordinal)
            && _actions == o._actions
            && Equals(_deployHandler, o._deployHandler)
            && _scenario == o._scenario
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || ReferenceEquals(_simulation, o._simulation))
            && ReferenceEquals(_labels, o._labels)
            && SeqEquals(_curveProp, o._curveProp)
            && SeqEquals(_eventsProp, o._eventsProp)
            && _autoPlay == o._autoPlay
            && _isPaused == o._isPaused
            && _motionLevelOverride == o._motionLevelOverride
            && _containerWidthOverride == o._containerWidthOverride
            && Equals(OnStatusChanged, o.OnStatusChanged)
            && Equals(OnDeploy, o.OnDeploy)
            && Equals(OnDeployed, o.OnDeployed)
            && Equals(OnPauseRequested, o.OnPauseRequested)
            && Equals(OnResumeRequested, o.OnResumeRequested)
            && Equals(OnCancelRequested, o.OnCancelRequested)
            && Equals(OnRetryRequested, o.OnRetryRequested)
            && Equals(OnRestartRequested, o.OnRestartRequested)
            && Equals(OnInspectedChanged, o.OnInspectedChanged)
            && Equals(OnCopyEndpoint, o.OnCopyEndpoint)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (TrainingRun)other;
        Status = o._status;
        if (o._jobNameExplicit) JobName = o._jobName;
        else { _jobName = null; _jobNameExplicit = false; }
        Model = o._model;
        if (o._baseModelExplicit) BaseModel = o._baseModel;
        else { _baseModel = "llama-3.3-8b"; _baseModelExplicit = false; }
        Details = o._details;
        Dataset = o._dataset;
        if (o._datasetNameExplicit) DatasetName = o._datasetName;
        else { _datasetName = "org/support-tickets-18k"; _datasetNameExplicit = false; }
        Step = o._step;
        TotalSteps = o._totalSteps;
        Epochs = o._epochs;
        LearningRate = o._learningRate;
        Elapsed = o._elapsed;
        Eta = o._eta;
        Metrics = o._metrics;
        Activity = o._activity;
        ErrorText = o._errorText;
        Notice = o._notice;
        Actions = o._actions;
        DeployHandler = o._deployHandler;
        Scenario = o._scenario;
        if (o._simulationExplicit)
        {
            Simulation = o._simulation;
        }
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
            _player = null;
            ResetDeploy();
            if (IsMounted) { SyncAll(instant: false); UpdateClock(); }
        }
        if (!ReferenceEquals(_labels, o._labels))
        {
            _labels = o._labels;
            if (IsMounted) SyncAll(instant: false);
        }
        if (!SeqEquals(_curveProp, o._curveProp)) Curve = o._curveProp;
        if (!SeqEquals(_eventsProp, o._eventsProp)) Events = o._eventsProp;
        AutoPlay = o._autoPlay;
        IsPaused = o._isPaused;
        MotionLevelOverride = o._motionLevelOverride;
        ContainerWidthOverride = o._containerWidthOverride;
        OnStatusChanged = o.OnStatusChanged;
        OnDeploy = o.OnDeploy;
        OnDeployed = o.OnDeployed;
        OnPauseRequested = o.OnPauseRequested;
        OnResumeRequested = o.OnResumeRequested;
        OnCancelRequested = o.OnCancelRequested;
        OnRetryRequested = o.OnRetryRequested;
        OnRestartRequested = o.OnRestartRequested;
        OnInspectedChanged = o.OnInspectedChanged;
        OnCopyEndpoint = o.OnCopyEndpoint;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    private static bool ModelEquals(TrainingRunModel? a, TrainingRunModel? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return string.Equals(a.Name, b.Name, StringComparison.Ordinal)
            && ReferenceEquals(a.Mark, b.Mark)
            && a.MarkColor == b.MarkColor;
    }

    private static bool DatasetEquals(TrainingRunDataset? a, TrainingRunDataset? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return string.Equals(a.Name, b.Name, StringComparison.Ordinal)
            && a.Examples == b.Examples
            && ReferenceEquals(a.Mark, b.Mark);
    }

    private static bool SeqEquals<T>(IReadOnlyList<T>? a, IReadOnlyList<T>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        var cmp = EqualityComparer<T>.Default;
        for (int i = 0; i < a.Count; i++)
        {
            if (!cmp.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ Public API (100% Backward Compatible + 1:1 TKCode.Arc)

    /// <summary>
    /// Explicit job status. Leave null to play <see cref="Simulation"/> (or the default simulation),
    /// or set both <see cref="Status"/> and <see cref="Simulation"/> to null to show a queued job with no data yet.
    /// </summary>
    public TrainingRunStatus? Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            var old = _status;
            _status = value;
            if ((old is null && value is not null) || (value is null && old is not null))
            {
                ResetDeploy();
            }
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>The job or output model name; null falls back to the simulation's name, then <see cref="TrainingRunLabels.DefaultName"/>.</summary>
    public string? JobName
    {
        get => _jobNameExplicit ? _jobName : (EffectiveSimulation?.JobName ?? "arc-support-triage-v3");
        set
        {
            _jobName = value;
            _jobNameExplicit = true;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Base model identity and optional 24px SVG mark. Takes precedence over <see cref="BaseModel"/>.</summary>
    public TrainingRunModel? Model
    {
        get => _model;
        set
        {
            if (ReferenceEquals(_model, value)) return;
            _model = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Backward-compatible base model name string (e.g. "llama-3.3-8b").</summary>
    public string BaseModel
    {
        get => _baseModel;
        set
        {
            _baseModel = value ?? string.Empty;
            _baseModelExplicit = true;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Short facts after the model name, such as "LoRA r16" and "8× H200".</summary>
    public IReadOnlyList<string>? Details
    {
        get => _details;
        set
        {
            _details = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>The training dataset shown in the footer with its 14px mark and example count.</summary>
    public TrainingRunDataset? Dataset
    {
        get => _dataset;
        set
        {
            _dataset = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Backward-compatible dataset name string.</summary>
    public string DatasetName
    {
        get => _datasetName;
        set
        {
            _datasetName = value ?? string.Empty;
            _datasetNameExplicit = true;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Optimizer steps completed.</summary>
    public int Step
    {
        get => _step;
        set
        {
            int coerced = Math.Max(0, value);
            if (_step == coerced) return;
            _step = coerced;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Total optimizer steps in the run; fixes the chart X-axis from sample 0.</summary>
    public int TotalSteps
    {
        get => _totalSteps;
        set
        {
            int coerced = Math.Max(1, value);
            if (_totalSteps == coerced) return;
            _totalSteps = coerced;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Total epochs in the run; splits the chart into alternating bands and progress segments.</summary>
    public int Epochs
    {
        get => _epochs;
        set
        {
            int coerced = Math.Max(1, value);
            if (_epochs == coerced) return;
            _epochs = coerced;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Current learning rate (formatted as "1.84e-4").</summary>
    public double? LearningRate
    {
        get => _learningRate;
        set
        {
            if (_learningRate == value) return;
            _learningRate = value;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Time spent training so far, excluding pauses.</summary>
    public TimeSpan? Elapsed
    {
        get => _elapsed;
        set
        {
            if (_elapsed == value) return;
            _elapsed = value;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Estimated time remaining. Shown as "About 18m 40s" while queued.</summary>
    public TimeSpan? Eta
    {
        get => _eta;
        set
        {
            if (_eta == value) return;
            _eta = value;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Up to 4 results replacing live stats upon completion; null computes default results.</summary>
    public IReadOnlyList<TrainingRunMetric>? Metrics
    {
        get => _metrics;
        set
        {
            _metrics = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Activity line shown over the empty chart while queued or starting.</summary>
    public string? Activity
    {
        get => _activity;
        set
        {
            if (string.Equals(_activity, value, StringComparison.Ordinal)) return;
            _activity = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Failure reason shown in the footer in place of the dataset.</summary>
    public string? ErrorText
    {
        get => _errorText;
        set
        {
            if (string.Equals(_errorText, value, StringComparison.Ordinal)) return;
            _errorText = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>One-off screen-reader announcement message.</summary>
    public string? Notice
    {
        get => _notice;
        set
        {
            _notice = value;
            if (!string.IsNullOrEmpty(value))
            {
                Announce(value);
            }
        }
    }

    /// <summary>Which action buttons may appear (default <see cref="TrainingRunActions.All"/>).</summary>
    public TrainingRunActions Actions
    {
        get => _actions;
        set
        {
            if (_actions == value) return;
            _actions = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>Async deploy handler invoked when Deploy is clicked. Returns deployed endpoint or null.</summary>
    public Func<CancellationToken, Task<string?>>? DeployHandler
    {
        get => _deployHandler;
        set
        {
            _deployHandler = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    /// <summary>How <see cref="Simulation"/> plays while <see cref="Status"/> is null: Healthy or Oom.</summary>
    public TrainingRunScenario Scenario
    {
        get => _scenario;
        set
        {
            if (_scenario == value) return;
            _scenario = value;
            if (_player is not null)
            {
                _player.Play(value);
                ResetDeploy();
            }
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Simulated job played while <see cref="Status"/> is null. Set explicitly to null for an empty queued card.</summary>
    public TrainingRunSimulation? Simulation
    {
        get => _simulation;
        set
        {
            _simulation = value;
            _simulationExplicit = true;
            _player = null;
            ResetDeploy();
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Localization &amp; formatting strings (defaults to <see cref="TrainingRunLabels.Default"/>).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public TrainingRunLabels Labels
    {
        get => _labels ?? TrainingRunLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted) SyncAll(instant: false);
        }
    }

    private TrainingRunLabels EffectiveLabels =>
        _labels ?? TrainingRunLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Backward-compatible loss curve samples list (oldest first).</summary>
    public IReadOnlyList<TrainingRunLossPoint>? Curve
    {
        get => _curveProp;
        set
        {
            _curveProp = value;
            _lossVersion++;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Alias for <see cref="Curve"/> matching TKCode.Arc terminology.</summary>
    public IReadOnlyList<TrainingRunLossPoint>? Loss
    {
        get => _curveProp ?? _imperativeLoss;
        set
        {
            _curveProp = value;
            _lossVersion++;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Chronological event log (oldest first; newest 3 display on top).</summary>
    public IReadOnlyList<TrainingRunEvent>? Events
    {
        get => _eventsProp ?? _imperativeEvents;
        set
        {
            _eventsProp = value;
            _eventsVersion++;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Whether the built-in simulation auto-advances on mount (default true).</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted) UpdateClock();
        }
    }

    /// <summary>Freezes all animations and simulation clock when true (ideal for inspection/demos).</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value) return;
            _isPaused = value;
            if (IsMounted) UpdateClock();
        }
    }

    /// <summary>Optional motion level override (<see cref="ArcMotionLevel.Full"/>, <see cref="ArcMotionLevel.Reduced"/>, <see cref="ArcMotionLevel.Off"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted) HandleMotionChanged();
        }
    }

    /// <summary>Optional explicit container width (px) for testing/showcasing the narrow (&lt; 440 px) layout.</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            if (_containerWidthOverride == value) return;
            _containerWidthOverride = value;
            if (IsMounted)
            {
                if (value is > 0) UpdateNarrow((float)value.Value);
                Invalidate();
            }
        }
    }

    // Callbacks
    public Action<TrainingRunStatus>? OnStatusChanged { get; set; }
    public Action? OnDeploy { get; set; }
    public Action<string?>? OnDeployed { get; set; }
    public Action? OnPauseRequested { get; set; }
    public Action? OnResumeRequested { get; set; }
    public Action? OnCancelRequested { get; set; }
    public Action? OnRetryRequested { get; set; }
    public Action? OnRestartRequested { get; set; }
    public Action<int?>? OnInspectedChanged { get; set; }
    public Action<string>? OnCopyEndpoint { get; set; }
    public Action<TrainingRun>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Imperative Streaming API (1:1 TKCode.Arc)

    /// <summary>
    /// Applies one update of a running job: every non-null field replaces the card's value,
    /// its loss sample and event are appended. Zero DOM rebuilds when status button mask is unchanged.
    /// </summary>
    public void Apply(TrainingRunProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        if (progress.Step is { } step) _step = Math.Max(0, step);
        if (progress.LearningRate is { } lr) _learningRate = lr;
        if (progress.Elapsed is { } el) _elapsed = el;
        if (progress.Eta is { } eta) _eta = eta;
        if (progress.Activity is { } act) _activity = act;
        if (progress.ErrorText is { } err) _errorText = err;
        if (progress.Loss is { } loss)
        {
            EnsureMutableLoss();
            _imperativeLoss.Add(loss);
            _lossVersion++;
        }
        if (progress.Event is { } ev)
        {
            EnsureMutableEvents();
            _imperativeEvents.Add(ev);
            _eventsVersion++;
        }
        if (progress.Status is { } status)
        {
            if (_status != status)
            {
                _status = status;
                OnStatusChanged?.Invoke(status);
            }
        }

        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    /// <summary>Follows a stream of job updates until completion or cancellation.</summary>
    public async Task FollowAsync(IAsyncEnumerable<TrainingRunProgress> updates, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(updates);
        await foreach (var update in updates.WithCancellation(cancellation).ConfigureAwait(true))
        {
            Apply(update);
        }
    }

    /// <summary>Appends a single loss sample (switches to imperative loss list if needed).</summary>
    public void AddLossPoint(TrainingRunLossPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        EnsureMutableLoss();
        _imperativeLoss.Add(point);
        _lossVersion++;
        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    /// <summary>Clears all loss samples (e.g. run reset).</summary>
    public void ClearLoss()
    {
        _curveProp = null;
        _imperativeLoss.Clear();
        _lossVersion++;
        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    /// <summary>Drops all loss samples after <paramref name="step"/> (e.g. checkpoint rollback).</summary>
    public void RollbackLossAfter(int step)
    {
        EnsureMutableLoss();
        int removed = _imperativeLoss.RemoveAll(p => p.Step > step);
        if (removed > 0)
        {
            _lossVersion++;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Appends an event to the chronological log (oldest first; newest 3 shown).</summary>
    public void AddEvent(TrainingRunEvent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureMutableEvents();
        _imperativeEvents.Add(item);
        _eventsVersion++;
        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    /// <summary>Clears all events.</summary>
    public void ClearEvents()
    {
        _eventsProp = null;
        _imperativeEvents.Clear();
        _eventsVersion++;
        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    /// <summary>Deterministically advances the active simulation by <paramref name="seconds"/> (for tests &amp; demos).</summary>
    public void AdvanceSimulation(double seconds)
    {
        if (!IsSimulated || seconds <= 0.0) return;
        var prevStatus = Player.Status;
        Player.Advance(seconds);
        if (Player.Status != prevStatus)
        {
            OnStatusChanged?.Invoke(Player.Status);
        }
        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    // ------------------------------------------------------------------ Internal Inspection Properties (Tests & Telemetry)

    internal int BuildCount => _buildCount;
    internal bool HasActiveTimer => _timer is not null;
    internal bool IsSimulated => _status is null && EffectiveSimulation is not null && _curveProp is null && _imperativeLoss.Count == 0;
    private bool Triage => IsSimulated && EffectiveSimulation!.SupportTriage;
    private double _replayDelay;

    internal TrainingRunPlayer Player => _player ??= new TrainingRunPlayer(_scenario, EffectiveSimulation);
    internal TrainingRunChartEngine ChartEngine => _chart;
    internal TrainingRunHeaderEngine HeaderEngine => _header;
    internal TrainingRunStatsEngine StatsEngine => _stats;
    internal TrainingRunEventListEngine EventListEngine => _eventList;
    internal TrainingRunFooterInfoEngine FooterInfoEngine => _footerInfo;
    internal bool IsNarrow => _isNarrow;
    internal bool IsConfirmingCancel => _confirmingCancel;
    internal DeployState CurrentDeployState => _deployState;
    internal string? Endpoint => _endpoint;
    internal string? DeployError => _deployError;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal string LastAnnouncement => _lastAnnouncement;

    internal TrainingRunSimulation? EffectiveSimulation
    {
        get
        {
            if (_simulationExplicit) return _simulation;
            return _defaultSimulation ??= TrainingRunSimulation.CreateDefault();
        }
    }

    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Tokens.MotionLevel;

    internal TrainingRunStatus EffectiveStatus
    {
        get
        {
            if (_status is { } explicitStatus) return explicitStatus;
            if (IsSimulated) return Player.Status;
            if (_curveProp is { Count: > 0 } || _imperativeLoss.Count > 0) return TrainingRunStatus.Running;
            return TrainingRunStatus.Queued;
        }
    }

    internal int EffectiveStep
    {
        get
        {
            if (IsSimulated) return Player.Step;
            if (_step > 0) return _step;
            var loss = EffectiveLoss;
            return loss.Count > 0 ? loss[^1].Step : 0;
        }
    }

    internal int EffectiveTotalSteps => IsSimulated ? Triage ? TrainingRunPlayer.TriageTotal : TrainingRunPlayer.TotalSteps : Math.Max(1, _totalSteps);
    internal int EffectiveEpochs => IsSimulated ? TrainingRunPlayer.Epochs : Math.Max(1, _epochs);
    internal IReadOnlyList<TrainingRunLossPoint> EffectiveLoss => IsSimulated ? Player.Loss : (_curveProp ?? _imperativeLoss);
    internal IReadOnlyList<TrainingRunEvent> EffectiveEvents => IsSimulated ? Player.Events : (_eventsProp ?? _imperativeEvents);
    internal double? EffectiveLearningRate => IsSimulated ? Player.LearningRate : _learningRate;
    internal TimeSpan? EffectiveElapsed => IsSimulated ? Player.Elapsed : _elapsed;
    internal TimeSpan? EffectiveEta => IsSimulated ? Player.Eta : _eta;
    internal string? EffectiveActivity => IsSimulated ? Player.Activity : _activity;
    internal string? EffectiveError => IsSimulated ? Player.ErrorText : _errorText;
    internal bool IsStartingUp => EffectiveStatus == TrainingRunStatus.Running && EffectiveLoss.Count == 0;

    internal string DisplayName =>
        (_jobNameExplicit ? _jobName : null)
        ?? (IsSimulated ? EffectiveSimulation?.JobName : null)
        ?? EffectiveLabels.DefaultName;

    internal TrainingRunModel? DisplayModel =>
        _model
        ?? (_baseModelExplicit && !string.IsNullOrWhiteSpace(_baseModel) ? new TrainingRunModel(_baseModel) : null)
        ?? (IsSimulated ? EffectiveSimulation?.Model : null);

    internal IReadOnlyList<string> DisplayDetails =>
        _details
        ?? (IsSimulated ? EffectiveSimulation?.Details : null)
        ?? [];

    internal TrainingRunDataset? DisplayDataset =>
        _dataset
        ?? (_datasetNameExplicit && !string.IsNullOrWhiteSpace(_datasetName) ? new TrainingRunDataset(_datasetName) : null)
        ?? (IsSimulated ? EffectiveSimulation?.Dataset : null);

    internal string StatusText => EffectiveStatus switch
    {
        TrainingRunStatus.Queued => EffectiveLabels.Queued,
        TrainingRunStatus.Running => IsStartingUp ? EffectiveLabels.Starting : EffectiveLabels.Training,
        TrainingRunStatus.Paused => EffectiveLabels.Paused,
        TrainingRunStatus.Completed when Triage && _deployState == DeployState.Deployed => EffectiveLabels.Deployed,
        TrainingRunStatus.Completed => EffectiveLabels.Completed,
        TrainingRunStatus.Failed => EffectiveLabels.Failed,
        _ => EffectiveLabels.Cancelled,
    };

    private int CurrentLossVersion => IsSimulated ? Player.LossVersion : _lossVersion;
    private int CurrentEventsVersion => IsSimulated ? Player.EventsVersion : _eventsVersion;

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
        SyncAll(instant: true);
        UpdateClock();
    }

    protected override void OnUnmount()
    {
        StopClock();
        EndConfirmCancel();
        ResetDeploy();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (Zero Idle Timers)

    private bool WantsFrameLoop()
    {
        if (!IsMounted || _isPaused)
        {
            return false;
        }

        var motion = EffectiveMotionLevel;

        // 1. Visual animations
        if (_header.IsAnimating(motion)
            || _chart.IsAnimating(motion)
            || _stats.IsAnimating(motion)
            || (_eventList.IsSliding && motion == ArcMotionLevel.Full)
            || _footerInfo.IsAnimating(motion)
            || _actionIcons.IsCopied
            || (_deployState == DeployState.Deploying && motion == ArcMotionLevel.Full))
        {
            return true;
        }

        // 2. Active simulation content (runs at all motion levels when AutoPlay is enabled, 1:1 TKCode.Arc)
        if (IsSimulated && _autoPlay && (Player.IsMoving || CanReplayTriage))
        {
            return true;
        }

        return false;
    }

    private void UpdateClock()
    {
        if (WantsFrameLoop())
        {
            if (_timer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && IsSimulated && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _timer))
        {
            _hasClock = false;
            return;
        }

        // Fixed examples animate their spinner even without a simulation. Real
        // status updates and deployment callbacks arrive outside this paint loop.
        if (DemoViewport.Enabled &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (dt <= 0.0001 || dt > 0.25)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        AdvanceFrame(dt);

        if (_timer is null && WantsFrameLoop())
        {
            _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else if (_timer is null)
        {
            _hasClock = false;
        }
    }

    private bool CanReplayTriage => Triage && _autoPlay && EffectiveMotionLevel == ArcMotionLevel.Full
        && Player.Status == TrainingRunStatus.Completed && _deployState == DeployState.Idle;

    internal void AdvanceFrame(double dt)
    {
        var motion = EffectiveMotionLevel;

        // 1. Advance simulation content if active
        if (CanReplayTriage && !_isPaused)
        {
            _replayDelay += dt;
            if (_replayDelay >= 9.0)
            {
                _replayDelay = 0;
                Player.Restart();
                OnStatusChanged?.Invoke(Player.Status);
                SyncAll(instant: false);
            }
        }
        else _replayDelay = 0;
        if (IsSimulated && _autoPlay && !_isPaused && Player.IsMoving)
        {
            var prevStatus = Player.Status;
            if (Player.Advance(dt))
            {
                if (Player.Status != prevStatus)
                {
                    OnStatusChanged?.Invoke(Player.Status);
                }
                SyncAll(instant: false);
            }
        }

        // 2. Step visual engines & invalidate only dirty surfaces (0 DOM rebuilds!)
        if (_header.Step(dt, motion)) InvalidateHeadPaint();
        if (_chart.Step(dt, motion)) InvalidateChartPaint();
        if (_stats.Step(dt, motion)) InvalidateStatsPaint();
        if (_eventList.Step(dt, motion)) InvalidateEventsPaint();
        if (_footerInfo.Step(dt, motion)) InvalidateFooterInfoPaint();
        if (_actionIcons.Step(dt, _deployState == DeployState.Deploying, motion))
        {
            InvalidateDeploySpinnerPaint();
            InvalidateCopyIconPaint();
        }
    }

    // ------------------------------------------------------------------ Sync All Retained Engines (0 DOM Rebuilds on Live Steps)

    internal void SyncAll(bool instant)
    {
        var labels = EffectiveLabels;
        var status = EffectiveStatus;
        var motion = EffectiveMotionLevel;
        bool mounted = IsMounted;

        if (status != TrainingRunStatus.Completed && _deployState != DeployState.Idle)
        {
            ResetDeploy();
        }

        bool live = status is TrainingRunStatus.Queued or TrainingRunStatus.Running or TrainingRunStatus.Paused;
        if (!live || !_actions.HasFlag(TrainingRunActions.Cancel))
        {
            EndConfirmCancel();
        }

        // 1. Header
        var model = DisplayModel;
        var details = DisplayDetails;
        string subtitle = BuildSubtitle(model, details);
        bool triage = Triage;
        _header.Triage = _chart.Triage = _stats.Triage = _eventList.Triage = _footerInfo.Triage = triage;
        _footerInfo.Narrow = _isNarrow;
        _header.Deployed = _deployState == DeployState.Deployed;
        _header.Sync(DisplayName, subtitle, model, status, StatusText, motion, instant || !_shown);

        // Live-region announcements on status change (Starting is part of Training)
        string spoken = status == TrainingRunStatus.Running ? labels.Training : StatusText;
        if (_shownSpokenStatus is not null && !string.Equals(_shownSpokenStatus, spoken, StringComparison.Ordinal))
        {
            Announce(spoken);
        }
        _shownSpokenStatus = spoken;

        // 2. Chart
        var loss = EffectiveLoss;
        bool simChanged = _shownSimulated != IsSimulated;
        if (simChanged || _shownLossVersion != CurrentLossVersion)
        {
            _shownLossVersion = CurrentLossVersion;
            _chart.SetSamples(loss, motion, mounted && !instant);
        }
        _chart.SetState(status, EffectiveTotalSteps, EffectiveEpochs, EffectiveStep, _isNarrow, EffectiveActivity, labels, motion, mounted && !instant);

        // 3. Event list + checkpoint markers
        var events = EffectiveEvents;
        if (simChanged || _shownEventsVersion != CurrentEventsVersion)
        {
            _shownEventsVersion = CurrentEventsVersion;
            _eventList.SetEvents(events, labels, motion, mounted && !instant);
            _chart.SetCheckpoints(events);
        }
        _shownSimulated = IsSimulated;

        // 4. Stats / Completion results
        var completionMetrics = status == TrainingRunStatus.Completed ? (_metrics ?? ComputeDefaultMetrics(labels)) : [];
        _stats.Sync(status, EffectiveStep, EffectiveTotalSteps, EffectiveLearningRate, EffectiveElapsed, EffectiveEta, completionMetrics, labels, _isNarrow, motion, instant || !_shown);

        // 5. Footer context info
        SyncFooterInfo(status, labels, motion, instant || !_shown);

        _shown = true;

        // Invalidate painted surfaces
        InvalidateHeadPaint();
        InvalidateChartPaint();
        InvalidateStatsPaint();
        InvalidateEventsPaint();
        InvalidateFooterInfoPaint();
        SyncElementAttributes(status);

        // Only trigger DOM rebuild when the discrete button/layout structure changed!
        int structureHash = ComputeStructureHash(status);
        if (mounted && structureHash != _builtStructureHash)
        {
            Invalidate();
        }
    }

    private void SyncFooterInfo(TrainingRunStatus status, TrainingRunLabels labels, ArcMotionLevel motion, bool instant)
    {
        if (status == TrainingRunStatus.Completed && _deployState == DeployState.Deployed)
        {
            string key = "deployed:" + (_endpoint ?? string.Empty);
            _footerInfo.Sync(TrainingRunFooterInfoEngine.Mode.Deployed, key, labels.DeployedTo, _endpoint, null, motion, instant);
        }
        else if (status == TrainingRunStatus.Completed && _deployState == DeployState.Failed)
        {
            string msg = _deployError ?? labels.DeployFailed;
            _footerInfo.Sync(TrainingRunFooterInfoEngine.Mode.DeployFailed, "deploy-failed:" + msg, msg, null, null, motion, instant);
        }
        else if (status == TrainingRunStatus.Failed && !string.IsNullOrEmpty(EffectiveError))
        {
            string err = EffectiveError!;
            _footerInfo.Sync(TrainingRunFooterInfoEngine.Mode.Error, "error:" + err, err, null, null, motion, instant);
        }
        else if (DisplayDataset is { } ds)
        {
            string? countText = ds.Examples is { } n ? (Triage ? "" : "· ") + labels.Examples(n) : null;
            string key = "dataset:" + ds.Name + "|" + ds.Examples + "|" + (ds.Mark is null ? "" : "m");
            _footerInfo.Sync(TrainingRunFooterInfoEngine.Mode.Dataset, key, ds.Name, countText, ds.Mark, motion, instant);
        }
        else
        {
            _footerInfo.Sync(TrainingRunFooterInfoEngine.Mode.None, string.Empty, string.Empty, null, null, motion, instant);
        }
    }

    internal IReadOnlyList<TrainingRunMetric> ComputeDefaultMetrics(TrainingRunLabels labels)
    {
        if (Triage)
        {
            return
            [
                new("Validation loss", "0.474", "from 1.92"),
                new("Eval accuracy", "0.86", "from 0.58"),
                new("Train loss", "0.262", "smoothed"),
                new("Cost", "$9.70", "Sample"),
            ];
        }
        var loss = EffectiveLoss;
        double? firstTrain = null;
        double? lastTrain = null;
        double? lastValidation = null;
        double? bestValidation = null;
        int bestStep = 0;

        for (int i = 0; i < loss.Count; i++)
        {
            var pt = loss[i];
            if (pt.Train is { } train)
            {
                firstTrain ??= train;
                lastTrain = train;
            }
            if (pt.Validation is { } val)
            {
                lastValidation = val;
                if (bestValidation is null || val < bestValidation)
                {
                    bestValidation = val;
                    bestStep = pt.Step;
                }
            }
        }

        return
        [
            new TrainingRunMetric(
                labels.FinalTrainLoss,
                lastTrain is { } lt ? TrainingRunFormat.Loss(lt) : labels.Missing,
                firstTrain is { } ft ? labels.From(TrainingRunFormat.Loss(ft)) : null),
            new TrainingRunMetric(
                labels.FinalValidationLoss,
                lastValidation is { } lv ? TrainingRunFormat.Loss(lv) : labels.Missing,
                bestValidation is not null ? labels.BestAt(bestStep) : null),
            new TrainingRunMetric(
                labels.Steps,
                TrainingRunFormat.Count(EffectiveStep),
                labels.EpochCount(EffectiveEpochs)),
            new TrainingRunMetric(
                labels.Duration,
                EffectiveElapsed is { } el ? TrainingRunFormat.Time(el, labels) : labels.Missing),
        ];
    }

    private int ComputeStructureHash(TrainingRunStatus status)
    {
        bool live = status is TrainingRunStatus.Queued or TrainingRunStatus.Running or TrainingRunStatus.Paused;
        bool showCancel = live && _actions.HasFlag(TrainingRunActions.Cancel);
        bool showPause = status == TrainingRunStatus.Running && _actions.HasFlag(TrainingRunActions.Pause);
        bool showResume = status == TrainingRunStatus.Paused && _actions.HasFlag(TrainingRunActions.Resume);
        bool showRetry = status == TrainingRunStatus.Failed && _actions.HasFlag(TrainingRunActions.Retry);
        bool showRestart = status is TrainingRunStatus.Completed or TrainingRunStatus.Failed or TrainingRunStatus.Cancelled
                           && _actions.HasFlag(TrainingRunActions.Restart);
        bool canDeploy = _actions.HasFlag(TrainingRunActions.Deploy) && (_deployHandler is not null || OnDeploy is not null || IsSimulated);
        bool showDeploy = status == TrainingRunStatus.Completed && canDeploy && _deployState != DeployState.Deployed;
        bool showCopyEndpoint = status == TrainingRunStatus.Completed && _deployState == DeployState.Deployed && !string.IsNullOrEmpty(_endpoint);

        return HashCode.Combine(
            _isNarrow,
            showCancel,
            _confirmingCancel,
            showPause,
            showResume,
            showRetry,
            showRestart,
            HashCode.Combine(showDeploy, _deployState, showCopyEndpoint));
    }

    private void SyncElementAttributes(TrainingRunStatus status)
    {
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-status", TrainingRunFormat.StatusKey(status));
            rootEl.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");
            rootEl.SetAttributeOverride("data-inspecting", _chart.InspectedIndex.HasValue ? "true" : "false");
            rootEl.SetAttributeOverride("data-simulated", IsSimulated ? "true" : "false");
        }
        _headSurfaceRef.Current?.SetAttributeOverride("aria-label", DisplayName + ", " + StatusText);
        if (_chartSurfaceRef.Current is { } chartEl)
        {
            chartEl.SetAttributeOverride("aria-label", _chart.AccessibleChartName);
        }
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    // ------------------------------------------------------------------ Actions & Deploy

    public void TriggerPause()
    {
        OnPauseRequested?.Invoke();
        if (IsSimulated)
        {
            Player.Pause();
            OnStatusChanged?.Invoke(Player.Status);
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    public void TriggerResume()
    {
        OnResumeRequested?.Invoke();
        if (IsSimulated)
        {
            Player.Resume();
            OnStatusChanged?.Invoke(Player.Status);
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    public void TriggerCancel()
    {
        if (!_confirmingCancel)
        {
            _confirmingCancel = true;
            long token = ++_confirmToken;
            _confirmTimer?.Dispose();
            _confirmTimer = null;
            if (Root?.Clock is { } clock)
            {
                _confirmTimer = clock.Schedule(TrainingRunTokens.ConfirmCancelWindow, () =>
                {
                    if (token == _confirmToken)
                    {
                        EndConfirmCancel();
                        if (IsMounted) SyncAll(instant: false);
                    }
                });
            }
            Announce(EffectiveLabels.ConfirmCancelNotice);
            if (IsMounted) SyncAll(instant: false);
            return;
        }

        EndConfirmCancel();
        OnCancelRequested?.Invoke();
        if (IsSimulated)
        {
            Player.Cancel();
            OnStatusChanged?.Invoke(Player.Status);
            SyncAll(instant: false);
            UpdateClock();
        }
        else if (IsMounted)
        {
            SyncAll(instant: false);
        }
    }

    private void EndConfirmCancel()
    {
        _confirmToken++;
        _confirmTimer?.Dispose();
        _confirmTimer = null;
        _confirmingCancel = false;
    }

    public void TriggerRetry()
    {
        OnRetryRequested?.Invoke();
        if (IsSimulated)
        {
            Player.Retry();
            OnStatusChanged?.Invoke(Player.Status);
            SyncAll(instant: false);
            UpdateClock();
        }
    }

    public void TriggerRestart()
    {
        OnRestartRequested?.Invoke();
        ResetDeploy();
        if (IsSimulated)
        {
            Player.Restart();
            OnStatusChanged?.Invoke(Player.Status);
            SyncAll(instant: false);
            UpdateClock();
        }
        else if (IsMounted)
        {
            SyncAll(instant: false);
        }
    }

    public void TriggerDeploy()
    {
        if (_deployState == DeployState.Deploying || EffectiveStatus != TrainingRunStatus.Completed)
        {
            return;
        }

        if (_deployHandler is { } handler)
        {
            _ = RunDeployHandlerAsync(handler);
            return;
        }

        if (IsSimulated)
        {
            _deployCts?.Cancel();
            _simDeployTimer?.Dispose();
            var cts = new CancellationTokenSource();
            _deployCts = cts;
            _deployState = DeployState.Deploying;
            _deployError = null;
            OnDeploy?.Invoke();
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }

            if (Root?.Clock is { } clock)
            {
                _simDeployTimer = clock.Schedule(TrainingRunTokens.SimulatedDeployDuration, () =>
                {
                    if (cts.IsCancellationRequested || !ReferenceEquals(_deployCts, cts)) return;
                    _simDeployTimer = null;
                    FinishDeploy(EffectiveSimulation?.Endpoint);
                });
            }
            else
            {
                FinishDeploy(EffectiveSimulation?.Endpoint);
            }
            return;
        }

        if (OnDeploy is { } legacyDeploy)
        {
            legacyDeploy();
            FinishDeploy(null);
        }
    }

    private async Task RunDeployHandlerAsync(Func<CancellationToken, Task<string?>> handler)
    {
        _deployCts?.Cancel();
        _simDeployTimer?.Dispose();
        _simDeployTimer = null;
        var cts = new CancellationTokenSource();
        _deployCts = cts;
        _deployState = DeployState.Deploying;
        _deployError = null;
        OnDeploy?.Invoke();
        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }

        try
        {
            string? endpoint = await handler(cts.Token).ConfigureAwait(true);
            if (cts.IsCancellationRequested || !ReferenceEquals(_deployCts, cts)) return;
            FinishDeploy(endpoint);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Aborted cleanly on unmount or leaving Completed
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(_deployCts, cts)) return;
            _deployState = DeployState.Failed;
            _deployError = string.IsNullOrWhiteSpace(ex.Message) ? null : ex.Message;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
            Announce(_deployError ?? EffectiveLabels.DeployFailed);
        }
    }

    private void FinishDeploy(string? endpoint)
    {
        _endpoint = endpoint;
        _deployState = DeployState.Deployed;
        _deployError = null;
        if (IsMounted)
        {
            SyncAll(instant: false);
            UpdateClock();
        }
        Announce(EffectiveLabels.Deployed);
        OnDeployed?.Invoke(endpoint);
    }

    private void ResetDeploy()
    {
        _simDeployTimer?.Dispose();
        _simDeployTimer = null;
        if (_deployState == DeployState.Idle && _deployCts is null) return;
        _deployCts?.Cancel();
        _deployCts = null;
        _deployState = DeployState.Idle;
        _endpoint = null;
        _deployError = null;
    }

    public void TriggerCopyEndpoint()
    {
        if (string.IsNullOrEmpty(_endpoint)) return;
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(_endpoint);
        }
        _actionIcons.TriggerCopied();
        InvalidateCopyIconPaint();
        OnCopyEndpoint?.Invoke(_endpoint);
        UpdateClock();
    }

    // ------------------------------------------------------------------ Chart Pointer & Keyboard Handlers (0 DOM Rebuilds!)

    private void OnChartPointerDown(PointerEvent e)
    {
        if (_chartSurfaceRef.Current is not { } el) return;
        Point local = ToLocal(el, e.Position);
        bool isTouch = e.PointerType == PointerType.Touch;
        if (_chart.HandlePointerDown(local, isTouch))
        {
            AfterChartInspectionChanged();
        }
    }

    private void OnChartPointerMove(PointerEvent e)
    {
        if (_chartSurfaceRef.Current is not { } el) return;
        Point local = ToLocal(el, e.Position);
        bool isTouch = e.PointerType == PointerType.Touch;
        var (changed, consumed) = _chart.HandlePointerMove(local, isTouch);
        if (consumed)
        {
            e.PreventDefault();
            e.StopPropagation();
        }
        if (changed)
        {
            AfterChartInspectionChanged();
        }
    }

    private void OnChartPointerUp(PointerEvent e)
    {
        if (_chart.HandlePointerUp(e.PointerType == PointerType.Touch))
        {
            AfterChartInspectionChanged();
        }
    }

    private void OnChartPointerLeave(PointerEvent e)
    {
        if (_chart.HandlePointerLeave(e.PointerType == PointerType.Touch))
        {
            AfterChartInspectionChanged();
        }
    }

    private void OnChartKeyDown(KeyEvent e)
    {
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        var (changed, handled) = _chart.HandleKeyDown(e.PhysicalKey, shift);
        if (handled)
        {
            e.PreventDefault();
            e.StopPropagation();
        }
        if (changed)
        {
            AfterChartInspectionChanged();
        }
    }

    private void OnChartFocus(FocusEvent _)
    {
        if (_chart.SetKeyboardFocused(true))
        {
            InvalidateChartPaint();
        }
    }

    private void OnChartBlur(FocusEvent _)
    {
        if (_chart.SetKeyboardFocused(false))
        {
            AfterChartInspectionChanged();
        }
    }

    private void AfterChartInspectionChanged()
    {
        InvalidateChartPaint();
        SyncElementAttributes(EffectiveStatus);
        OnInspectedChanged?.Invoke(_chart.InspectedIndex);
        UpdateClock();
    }

    private static Point ToLocal(Element el, Point clientPos)
    {
        var rect = el.GetBoundingClientRect();
        return new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
    }

    // ------------------------------------------------------------------ Theme, Motion & Breakpoint Handlers

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        HandleMotionChanged();
        InvalidateAllSurfaces();
    }

    private void HandleMotionChanged()
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _header.Snap();
            _chart.Snap();
            _stats.Snap();
            _eventList.Snap();
            _footerInfo.Snap();
        }
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void UpdateNarrow(float cardWidth)
    {
        if (cardWidth <= 0f) return;
        bool narrow = Triage ? cardWidth <= TrainingRunTokens.TriageNarrowWidth : cardWidth < TrainingRunTokens.NarrowBreakpoint;
        bool tight = Triage && cardWidth <= TrainingRunTokens.TriageTightWidth;
        if (_isNarrow == narrow && _tight == tight) return;
        _isNarrow = narrow;
        _tight = tight;
        if (IsMounted)
        {
            SyncAll(instant: true);
            (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            Invalidate();
        }
    }

    // ------------------------------------------------------------------ Paint Callbacks & Invalidation

    private void PaintHeadSurface(DrawingSurfacePaintContext ctx)
        => _header.Paint(ctx, ArcThemeManager.Tokens, EffectiveMotionLevel);

    private void PaintChartSurface(DrawingSurfacePaintContext ctx)
        => _chart.Paint(ctx, ArcThemeManager.Tokens, EffectiveMotionLevel);

    private void PaintStatsSurface(DrawingSurfacePaintContext ctx)
        => _stats.Paint(ctx, ArcThemeManager.Tokens);

    private void PaintEventsSurface(DrawingSurfacePaintContext ctx)
        => _eventList.Paint(ctx, ArcThemeManager.Tokens);

    private void PaintFooterInfoSurface(DrawingSurfacePaintContext ctx)
        => _footerInfo.Paint(ctx, ArcThemeManager.Tokens);

    private void InvalidateHeadPaint() => (_headSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateChartPaint() => (_chartSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateStatsPaint() => (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateEventsPaint() => (_eventsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateFooterInfoPaint() => (_footerInfoSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateDeploySpinnerPaint() => (_deploySpinnerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCopyIconPaint() => (_copyIconSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateHeadPaint();
        InvalidateChartPaint();
        InvalidateStatsPaint();
        InvalidateEventsPaint();
        InvalidateFooterInfoPaint();
        InvalidateDeploySpinnerPaint();
        InvalidateCopyIconPaint();
    }

    // ------------------------------------------------------------------ Build (DOM Built Once per Discrete Layout; 0 Per-Frame Rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? TrainingRunLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        if (_containerWidthOverride is > 0)
        {
            _isNarrow = Triage ? _containerWidthOverride.Value <= TrainingRunTokens.TriageNarrowWidth
                : _containerWidthOverride.Value < TrainingRunTokens.NarrowBreakpoint;
            _tight = Triage && _containerWidthOverride.Value <= TrainingRunTokens.TriageTightWidth;
        }

        SyncAll(instant: !_shown);

        var status = EffectiveStatus;
        var labels = EffectiveLabels;
        _builtStructureHash = ComputeStructureHash(status);

        // 1. Header DrawingSurface
        var headSurface = new DrawingSurface(_paintHead)
        {
            Ref = _headSurfaceRef,
            Measure = _measureHead,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = DisplayName + ", " + StatusText,
            Class = "block w-full select-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (_containerWidthOverride is > 0) return;
                float pad = Triage ? (_tight ? 26f : 42f)
                    : _isNarrow ? TrainingRunTokens.CardPaddingNarrow * 2f : TrainingRunTokens.CardPadding * 2f;
                float cardW = _rootRef.Current is { } r && r.BoundingRect.IsFinite && r.BoundingRect.Width > 0f
                    ? r.BoundingRect.Width
                    : box.Width + pad;
                UpdateNarrow(cardW);
            },
        };
        headSurface.Attributes["data-slot"] = "arc-training-run-head";

        // 2. Legend + Dual-Curve Loss Chart + Crosshair + Tooltip + Segmented Epoch Bar DrawingSurface
        var chartSurface = new DrawingSurface(_paintChart)
        {
            Ref = _chartSurfaceRef,
            Measure = _measureChart,
            ClipToBounds = false,
            TabIndex = 0,
            Role = Role.Image,
            AriaLabel = _chart.AccessibleChartName,
            Class = "block w-full select-none cursor-crosshair outline-none",
            OnPointerDown = OnChartPointerDown,
            OnPointerMove = OnChartPointerMove,
            OnPointerUp = OnChartPointerUp,
            OnPointerLeave = OnChartPointerLeave,
            OnKeyDown = OnChartKeyDown,
            OnFocus = OnChartFocus,
            OnBlur = OnChartBlur,
        };
        chartSurface.Attributes["data-slot"] = "arc-training-run-chart";

        // 3. Rolling KPI Stats / Completion Results Grid DrawingSurface
        var statsSurface = new DrawingSurface(_paintStats)
        {
            Ref = _statsSurfaceRef,
            Measure = _measureStats,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = labels.Stats,
            Class = "block w-full select-none",
        };
        statsSurface.Attributes["data-slot"] = "arc-training-run-stats";

        // 4. Newest-3 Event & Checkpoint Log DrawingSurface
        var eventsSurface = new DrawingSurface(_paintEvents)
        {
            Ref = _eventsSurfaceRef,
            Measure = _measureEvents,
            ClipToBounds = true,
            Role = Role.Image,
            AriaLabel = labels.EventLog,
            Class = "block w-full select-none",
        };
        eventsSurface.Attributes["data-slot"] = "arc-training-run-events";

        // 5. Footer: context info + action buttons
        var footerNode = BuildFooter(status, labels);

        // 6. Screen reader polite live region
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
            Role = Role.Status,
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-training-run-announcer";

        string padClass = _isNarrow ? "p-4" : "p-5";
        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = DisplayName,
            Children = Triage ?
            [
                new Div
                {
                    Class = _tight ? "flex w-full flex-col gap-3 p-3" : "flex w-full flex-col gap-4 px-5 pt-5 pb-4",
                    Children = [headSurface, chartSurface, statsSurface],
                },
                new Div
                {
                    Class = "flex w-full flex-col border-t border-border-subtle pt-1.5 " + (_tight ? "px-3" : "px-5"),
                    Style = _tight ? "height:111px" : "height:115px",
                    Children = [eventsSurface],
                },
                footerNode,
                announcer,
            ] : [headSurface, chartSurface, statsSurface, eventsSurface, footerNode, announcer],
        };

        if (_containerWidthOverride is > 0)
        {
            root.Style = FormattableString.Invariant($"width: {_containerWidthOverride.Value:0}px; max-width: 100%;");
        }

        root.Attributes["data-status"] = TrainingRunFormat.StatusKey(status);
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-inspecting"] = _chart.InspectedIndex.HasValue ? "true" : "false";
        root.Attributes["data-simulated"] = IsSimulated ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-training-run",
            Triage ? "flex w-full max-w-[640px] flex-col rounded-[20px] border border-border bg-surface text-foreground"
                : ArcSpecialAiParts.Cn(
                "flex w-full max-w-[640px] flex-col gap-4 rounded-[20px] border border-border bg-surface text-foreground shadow-resting",
                padClass),
            Class,
            Rest);
    }

    private Node BuildFooter(TrainingRunStatus status, TrainingRunLabels labels)
    {
        bool live = status is TrainingRunStatus.Queued or TrainingRunStatus.Running or TrainingRunStatus.Paused;
        bool showCancel = live && _actions.HasFlag(TrainingRunActions.Cancel);
        bool showPause = status == TrainingRunStatus.Running && _actions.HasFlag(TrainingRunActions.Pause);
        bool showResume = status == TrainingRunStatus.Paused && _actions.HasFlag(TrainingRunActions.Resume);
        bool showRetry = status == TrainingRunStatus.Failed && _actions.HasFlag(TrainingRunActions.Retry);
        bool showRestart = status is TrainingRunStatus.Completed or TrainingRunStatus.Failed or TrainingRunStatus.Cancelled
                           && _actions.HasFlag(TrainingRunActions.Restart);
        bool canDeploy = _actions.HasFlag(TrainingRunActions.Deploy) && (_deployHandler is not null || OnDeploy is not null || IsSimulated);
        bool showDeploy = status == TrainingRunStatus.Completed && canDeploy && _deployState != DeployState.Deployed;
        bool showCopyEndpoint = status == TrainingRunStatus.Completed && _deployState == DeployState.Deployed && !string.IsNullOrEmpty(_endpoint);

        // Left/top context info + optional copy endpoint button
        var infoSurface = new DrawingSurface(_paintFooterInfo)
        {
            Ref = _footerInfoSurfaceRef,
            Measure = _measureFooterInfo,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = _footerInfo.FooterKey,
            Class = "block min-w-0 flex-1 select-none",
        };

        var infoRowChildren = new NodeList(2) { infoSurface };
        if (showCopyEndpoint)
        {
            var copyIcon = new DrawingSurface(_paintCopyIcon)
            {
                Ref = _copyIconSurfaceRef,
                Measure = static _ => new Size(14f, 14f),
                ClipToBounds = false,
                Role = Role.Image,
                Class = "block size-3.5 pointer-events-none",
            };
            copyIcon.Attributes["aria-hidden"] = "true";

            var copyBtn = new UIButton
            {
                Key = "tr-copy-ep",
                AriaLabel = labels.CopyEndpoint,
                Class = Triage ? "inline-flex size-6 shrink-0 items-center justify-center rounded-control text-secondary cursor-pointer hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring"
                    : "inline-flex size-7 shrink-0 items-center justify-center rounded-control border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => TriggerCopyEndpoint(),
                Children = [copyIcon],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["data-slot"] = "arc-training-run-copy-endpoint";
            infoRowChildren.Add(copyBtn);
        }

        var infoRow = new Div
        {
            Class = Triage && _isNarrow ? "flex w-full min-w-0 shrink-0 items-center gap-1.5"
                : Triage && showCopyEndpoint ? "flex w-[340px] min-w-0 items-center gap-1.5" : "flex min-w-0 flex-1 items-center gap-1.5",
            Children = infoRowChildren,
        };

        // Action buttons
        var actionButtons = new NodeList(4);
        const string secondaryBtnClass = "inline-flex h-8 items-center justify-center gap-1.5 rounded-control border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
        const string primaryBtnClass = "inline-flex h-8 items-center justify-center gap-1.5 rounded-control border border-transparent bg-accent px-3 text-[13px] font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
        const string dangerBtnClass = "inline-flex h-8 items-center justify-center gap-1.5 rounded-control border border-transparent bg-danger px-3 text-[13px] font-medium text-white hover:opacity-90 cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";

        if (showCancel)
        {
            var cancelBtn = new UIButton
            {
                Key = "tr-cancel",
                Class = _confirmingCancel ? dangerBtnClass : secondaryBtnClass,
                Style = Triage && !_confirmingCancel ? "min-width:93px" : null,
                OnClick = _ => TriggerCancel(),
                Children = Triage && !_confirmingCancel
                    ? [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3.5"), new UIText(labels.Cancel)]
                    : [new UIText(_confirmingCancel ? labels.ConfirmCancel : labels.Cancel)],
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-training-run-cancel";
            cancelBtn.Attributes["data-confirming"] = _confirmingCancel ? "true" : "false";
            actionButtons.Add(cancelBtn);
        }

        if (showRestart)
        {
            var restartBtn = new UIButton
            {
                Key = "tr-restart",
                Class = secondaryBtnClass,
                OnClick = _ => TriggerRestart(),
                Children = [new UIText(labels.RunAgain)],
            };
            restartBtn.Attributes["type"] = "button";
            restartBtn.Attributes["data-slot"] = "arc-training-run-restart";
            actionButtons.Add(restartBtn);
        }

        if (showPause)
        {
            var pauseBtn = new UIButton
            {
                Key = "tr-pause",
                Class = secondaryBtnClass,
                Style = Triage ? "min-width:88px" : null,
                OnClick = _ => TriggerPause(),
                Children = Triage
                    ? [ArcSpecialAiParts.Glyph(ArcIcons.Pause, "size-3.5"), new UIText(labels.Pause)]
                    : [new UIText(labels.Pause)],
            };
            pauseBtn.Attributes["type"] = "button";
            pauseBtn.Attributes["data-slot"] = "arc-training-run-pause";
            actionButtons.Add(pauseBtn);
        }

        if (showResume)
        {
            var resumeBtn = new UIButton
            {
                Key = "tr-resume",
                Class = primaryBtnClass,
                OnClick = _ => TriggerResume(),
                Children = Triage
                    ? [ArcSpecialAiParts.Glyph(ArcIcons.Play, "size-3.5"), new UIText(labels.Resume)]
                    : [new UIText(labels.Resume)],
            };
            resumeBtn.Attributes["type"] = "button";
            resumeBtn.Attributes["data-slot"] = "arc-training-run-resume";
            actionButtons.Add(resumeBtn);
        }

        if (showRetry)
        {
            var retryBtn = new UIButton
            {
                Key = "tr-retry",
                Class = primaryBtnClass,
                OnClick = _ => TriggerRetry(),
                Children = Triage
                    ? [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText(labels.RetryFromCheckpoint)]
                    : [new UIText(labels.RetryFromCheckpoint)],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-training-run-retry";
            actionButtons.Add(retryBtn);
        }

        if (showDeploy)
        {
            bool deploying = _deployState == DeployState.Deploying;
            string label = _deployState == DeployState.Failed ? labels.RetryDeploy : labels.Deploy;
            var deployChildren = new NodeList(2);
            if (deploying)
            {
                var spinSurface = new DrawingSurface(_paintDeploySpinner)
                {
                    Ref = _deploySpinnerRef,
                    Measure = static _ => new Size(14f, 14f),
                    ClipToBounds = false,
                    Role = Role.Image,
                    Class = "block size-3.5 pointer-events-none",
                };
                spinSurface.Attributes["aria-hidden"] = "true";
                deployChildren.Add(spinSurface);
            }
            else if (Triage) deployChildren.Add(ArcSpecialAiParts.Glyph(TrainingRunIcons.Rocket, "size-3.5"));
            deployChildren.Add(new UIText(deploying ? labels.Deploying : label));

            var deployBtn = new UIButton
            {
                Key = "tr-deploy",
                AriaLabel = deploying ? labels.Deploying : label,
                Disabled = deploying,
                Class = ArcSpecialAiParts.Cn(primaryBtnClass, deploying ? "opacity-85 cursor-wait" : null),
                OnClick = _ => TriggerDeploy(),
                Children = deployChildren,
            };
            deployBtn.Attributes["type"] = "button";
            deployBtn.Attributes["data-slot"] = "arc-training-run-deploy";
            deployBtn.Attributes["data-deploy-state"] = _deployState.ToString().ToLowerInvariant();
            actionButtons.Add(deployBtn);
        }

        var footerChildren = new NodeList(2) { infoRow };
        if (actionButtons.Count > 0)
        {
            var actionsBar = new Div
            {
                Class = _isNarrow ? "flex items-center justify-end gap-2" : "flex shrink-0 items-center gap-2",
                Children = actionButtons,
            };
            actionsBar.Attributes["data-slot"] = "arc-training-run-actions";
            footerChildren.Add(actionsBar);
        }

        var footer = new Div
        {
            Class = Triage
                ? _isNarrow
                    ? _tight ? "flex flex-col gap-2 border-t border-border-subtle px-3 py-4"
                        : "flex flex-col gap-2 border-t border-border-subtle px-5 py-4"
                    : "flex items-center justify-between gap-3 border-t border-border-subtle px-5 py-4"
                : _isNarrow
                ? "flex flex-col gap-2.5 border-t border-border-subtle pt-3.5"
                : "flex items-center justify-between gap-3 border-t border-border-subtle pt-3.5",
            Children = footerChildren,
        };
        footer.Attributes["data-slot"] = "arc-training-run-footer";
        return footer;
    }

    // ------------------------------------------------------------------ Helpers

    private void EnsureMutableLoss()
    {
        if (_curveProp is not null)
        {
            _imperativeLoss.Clear();
            for (int i = 0; i < _curveProp.Count; i++)
            {
                _imperativeLoss.Add(_curveProp[i]);
            }
            _curveProp = null;
        }
    }

    private void EnsureMutableEvents()
    {
        if (_eventsProp is not null)
        {
            _imperativeEvents.Clear();
            for (int i = 0; i < _eventsProp.Count; i++)
            {
                _imperativeEvents.Add(_eventsProp[i]);
            }
            _eventsProp = null;
        }
    }

    private static string BuildSubtitle(TrainingRunModel? model, IReadOnlyList<string> details)
    {
        bool hasModel = model is { Name.Length: > 0 };
        if (!hasModel && details.Count == 0) return string.Empty;
        if (!hasModel) return string.Join(" · ", details);
        if (details.Count == 0) return model!.Name;

        string[] parts = new string[details.Count + 1];
        parts[0] = model!.Name;
        for (int i = 0; i < details.Count; i++)
        {
            parts[i + 1] = details[i];
        }
        return string.Join(" · ", parts);
    }
}
