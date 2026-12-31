using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// 1:1 fidelity rebuild of official <c>TKCode.Arc.TicketRouter</c> engineered for extreme performance
/// (0 per-frame DOM rebuilds, 0 idle timers when paused/settled/unmounted, NativeAOT-safe):
/// <list type="bullet">
///   <item>Header with tinted 28×28 sparkle mark tile, title, classifier model name, animated live status dot + text, Pause/Resume toggle, and Route next step control.</item>
///   <item>Stage with fixed 88 px incoming ticket card (24×24 channel tile, customer, company, channel label, timestamp, subject, preview) or centered Empty/CaughtUp notice with smooth 100 ms/160 ms + 4 px rise crossfade.</item>
///   <item>Classifier strip with 1.6 s shimmering reading state, 4 staggered 50 ms chips/meter (Intent, Sentiment, Confidence bar + tabular %, Route target), and Failed state with Retry &amp; Send to review actions.</item>
///   <item>Retained 24 px connector tree with 240 ms cubic-standard Accent pulse tracing stem → bus → target lane (Full motion only, hidden in Narrow/Compact).</item>
///   <item>Team &amp; review lanes with rolling tabular counts, bounce-free entering rows, 240 ms hold + 900 ms fade landing highlight, assignee initials avatars, clickable review confirmation, and manual lane override.</item>
/// </list>
/// </summary>
public sealed partial class TicketRouter : Component
{
    public const string BillingLaneId = "billing";
    public const string EngineeringLaneId = "engineering";
    public const string SuccessLaneId = "success";
    public const string ReviewLaneId = "review";

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class RowSlotController
    {
        public required int Index { get; init; }
        public required TicketRouterRowEngine Engine { get; init; }
        public required Ref<Element> ContainerRef { get; init; }
        public required Ref<Element> SurfaceRef { get; init; }
    }

    private sealed class LaneController
    {
        public required TicketLane Lane { get; init; }
        public required TicketRouterLaneHeaderEngine HeaderEngine { get; init; }
        public required Ref<Element> LaneRef { get; init; }
        public required Ref<Element> HeaderSurfaceRef { get; init; }
        public required List<RowSlotController> RowSlots { get; init; }
    }

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> PauseBtnRef = new();
        public readonly Ref<Element> PauseSurfaceRef = new();
        public readonly Ref<Element> StepBtnRef = new();
        public readonly Ref<Element> StageSurfaceRef = new();
        public readonly Ref<Element> StripSurfaceRef = new();
        public readonly Ref<Element> ErrorOverlayRef = new();
        public readonly Ref<Element> ConnectorSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly TicketRouterIconCache IconCache = new();
        public readonly TicketRouterStatusEngine StatusEngine = new();
        public readonly TicketRouterPauseButtonEngine PauseBtnEngine = new();
        public readonly TicketRouterStageCardEngine StageEngine = new();
        public readonly TicketRouterStripEngine StripEngine = new();
        public readonly TicketRouterConnectorEngine ConnectorEngine = new();

        public readonly List<LaneController> LaneControllers = [];
        public readonly List<RoutedTicket> History = [];
        public readonly Dictionary<string, int> Turns = new(StringComparer.Ordinal);
        public readonly List<string> AnnouncementHistory = [];

        public readonly State<int> StructuralRevision = new(0);

        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = OnThemeChanged;
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _pauseBtnRef => Rt.PauseBtnRef;
    private Ref<Element> _pauseSurfaceRef => Rt.PauseSurfaceRef;
    private Ref<Element> _stepBtnRef => Rt.StepBtnRef;
    private Ref<Element> _stageSurfaceRef => Rt.StageSurfaceRef;
    private Ref<Element> _stripSurfaceRef => Rt.StripSurfaceRef;
    private Ref<Element> _errorOverlayRef => Rt.ErrorOverlayRef;
    private Ref<Element> _connectorSurfaceRef => Rt.ConnectorSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private TicketRouterIconCache _iconCache => Rt.IconCache;
    private TicketRouterStatusEngine _statusEngine => Rt.StatusEngine;
    private TicketRouterPauseButtonEngine _pauseBtnEngine => Rt.PauseBtnEngine;
    private TicketRouterStageCardEngine _stageEngine => Rt.StageEngine;
    private TicketRouterStripEngine _stripEngine => Rt.StripEngine;
    private TicketRouterConnectorEngine _connectorEngine => Rt.ConnectorEngine;

    private List<LaneController> _laneControllers => Rt.LaneControllers;
    private List<RoutedTicket> _history => Rt.History;
    private Dictionary<string, int> _turns => Rt.Turns;
    private List<string> _announcementHistory => Rt.AnnouncementHistory;

    // ---- Backing fields for backward compat + simulation fallback ----
    private string _title = "Ticket routing";
    private string? _model;
    private bool _modelExplicit;
    private TicketRouterSimulation? _simulation;
    private bool _simulationExplicit;
    private TicketRouterSimulation? _cachedDefaultSim;
    private bool _autoPlay = true;
    private bool _isPaused;
    private bool _pausedExplicit;
    private int _maxVisible = 3;
    private double _speed = 1.0;
    private double _reviewThreshold = 0.70;

    // ---- Flow state (never stored in per-frame State<T>!) ----
    private State<int> _structuralRevision => Rt.StructuralRevision;
    private TicketRouterPhase _phase = TicketRouterPhase.Empty;
    private double _phaseTime;
    private int _nextIndex;
    private TicketMessage? _current;
    private TicketClassification? _classification;
    private TicketLane? _target;
    private TicketLane? _suggested;
    private CancellationTokenSource? _cancel;
    private int _classifyRun;
    private bool _classifyPending;
    private bool _reclassifyOnResume;
    private bool _initialized;
    private int _buildCount;

    // ---- Unified UIClock animation loop ----
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private IDisposable? _animLoop;
    private DemoViewport? _viewport;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private bool _themeSubscribed;
    private bool _unmounted;

    public TicketRouter()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not TicketRouter o) return false;
        return string.Equals(_title, o._title, StringComparison.Ordinal)
            && _modelExplicit == o._modelExplicit
            && string.Equals(_model, o._model, StringComparison.Ordinal)
            && ReferenceEquals(ModelMark, o.ModelMark)
            && ReferenceEquals(Lanes, o.Lanes)
            && ReferenceEquals(Tickets, o.Tickets)
            && ReferenceEquals(InitialRouted, o.InitialRouted)
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || TicketRouterSimulation.ContentEquals(_simulation, o._simulation))
            && _reviewThreshold == o._reviewThreshold
            && _autoPlay == o._autoPlay
            && (!_pausedExplicit && !o._pausedExplicit ? true : (_pausedExplicit == o._pausedExplicit && _isPaused == o._isPaused))
            && Loop == o.Loop
            && _maxVisible == o._maxVisible
            && _speed == o._speed
            && ReferenceEquals(_labelsOverride, o._labelsOverride)
            && ReferenceEquals(Classifier, o.Classifier)
            && ReferenceEquals(Route, o.Route)
            && LayoutModeOverride == o.LayoutModeOverride
            && MotionLevelOverride == o.MotionLevelOverride
            && Equals(OnTicketRouted, o.OnTicketRouted)
            && Equals(OnReviewApproved, o.OnReviewApproved)
            && Equals(OnReviewConfirmed, o.OnReviewConfirmed)
            && Equals(OnClassificationFailed, o.OnClassificationFailed)
            && Equals(OnPausedChanged, o.OnPausedChanged)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (TicketRouter)other;
        _title = o._title;
        _model = o._model;
        _modelExplicit = o._modelExplicit;
        ModelMark = o.ModelMark;
        Lanes = o.Lanes;
        Tickets = o.Tickets;
        InitialRouted = o.InitialRouted;
        _simulation = o._simulation;
        _simulationExplicit = o._simulationExplicit;
        _reviewThreshold = o._reviewThreshold;
        AutoPlay = o._autoPlay;
        if (o._pausedExplicit)
        {
            IsPaused = o._isPaused;
        }
        Loop = o.Loop;
        _maxVisible = o._maxVisible;
        _speed = o._speed;
        _labelsOverride = o._labelsOverride;
        Classifier = o.Classifier;
        Route = o.Route;
        LayoutModeOverride = o.LayoutModeOverride;
        MotionLevelOverride = o.MotionLevelOverride;
        OnTicketRouted = o.OnTicketRouted;
        OnReviewApproved = o.OnReviewApproved;
        OnReviewConfirmed = o.OnReviewConfirmed;
        OnClassificationFailed = o.OnClassificationFailed;
        OnPausedChanged = o.OnPausedChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>The card title displayed in the header.</summary>
    public string Title
    {
        get => _title;
        set => _title = value ?? string.Empty;
    }

    /// <summary>Classifier model name in the header and classifying strip (alias for <see cref="Model"/>).</summary>
    public string ModelName
    {
        get => EffectiveModel ?? string.Empty;
        set { _model = value; _modelExplicit = true; }
    }

    /// <summary>Classifier model name; null uses the simulation's model while it plays.</summary>
    public string? Model
    {
        get => _model;
        set { _model = value; _modelExplicit = true; }
    }

    /// <summary>Optional 24×24 stroked SVG mark before the title; defaults to <see cref="ArcIcons.Sparkles"/>.</summary>
    public SvgDocument? ModelMark { get; set; }

    /// <summary>Lanes left to right. Null uses the simulation's lanes or the 4 default lanes.</summary>
    public IReadOnlyList<TicketLane>? Lanes { get; set; }

    /// <summary>Incoming support messages processed in order. Null plays <see cref="Simulation"/>.</summary>
    public IReadOnlyList<TicketMessage>? Tickets { get; set; }

    /// <summary>Tickets already in the lanes when the router opens, newest first.</summary>
    public IReadOnlyList<RoutedTicket>? InitialRouted { get; set; }

    /// <summary>Built-in inbox simulation played when <see cref="Tickets"/> is null.</summary>
    public TicketRouterSimulation? Simulation
    {
        get => _simulation;
        set { _simulation = value; _simulationExplicit = true; }
    }

    /// <summary>Confidence below this sends a ticket to the review lane with the classifier's pick as a suggestion.</summary>
    public double ReviewThreshold
    {
        get => _reviewThreshold;
        set => _reviewThreshold = Math.Clamp(value, 0.0, 1.0);
    }

    /// <summary>Whether the router starts running automatically on mount (default <see langword="true"/>).</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            _autoPlay = value;
            if (!_pausedExplicit && !_initialized)
            {
                _isPaused = !value;
            }
        }
    }

    /// <summary>Whether the routing flow is currently paused.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            _pausedExplicit = true;
            if (_isPaused != value)
            {
                _isPaused = value;
                if (_initialized)
                {
                    ApplyPausedChange();
                }
            }
        }
    }

    /// <summary>Starts over when the queue runs out. Null loops a simulation and stops on CaughtUp for custom tickets.</summary>
    public bool? Loop { get; set; }

    /// <summary>Maximum rows shown per lane (narrow/compact caps at 2).</summary>
    public int MaxVisible
    {
        get => _maxVisible;
        set => _maxVisible = Math.Max(1, value);
    }

    /// <summary>Playback speed multiplier (1.0 ≈ two seconds per ticket).</summary>
    public double Speed
    {
        get => _speed;
        set => _speed = double.IsFinite(value) && value > 0.0 ? value : 1.0;
    }

    /// <summary>Localizable labels and accessibility announcements.</summary>
    private TicketRouterLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public TicketRouterLabels Labels
    {
        get => _labelsOverride ?? TicketRouterLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private TicketRouterLabels EffectiveLabels =>
        _labelsOverride ?? TicketRouterLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>
    /// Optional async classifier delegate. Return <see cref="TicketClassification"/> or throw to enter
    /// the Failed state with Retry and Send to review actions. Token cancels on pause, restart, or unmount.
    /// </summary>
    public Func<TicketMessage, CancellationToken, Task<TicketClassification>>? Classifier { get; set; }

    /// <summary>Optional routing function mapping a classified message to a lane id; defaults to <see cref="DefaultRoute"/>.</summary>
    public Func<TicketMessage, TicketClassification, string>? Route { get; set; }

    /// <summary>Optional layout mode override (Wide / Narrow / Compact) for responsive previews and tests.</summary>
    public TicketRouterLayoutMode? LayoutModeOverride { get; set; }

    /// <summary>Optional motion level override (Full / Reduced / Off) for previews and tests.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked whenever a ticket lands in a lane.</summary>
    public Action<RoutedTicket>? OnTicketRouted { get; set; }

    /// <summary>Invoked when a review ticket is approved/confirmed (backward-compatible callback).</summary>
    public Action<RoutedTicket>? OnReviewApproved { get; set; }

    /// <summary>Invoked when a review ticket is confirmed with the destination lane id.</summary>
    public Action<RoutedTicket, string>? OnReviewConfirmed { get; set; }

    /// <summary>Invoked when <see cref="Classifier"/> throws an exception.</summary>
    public Action<TicketMessage, Exception>? OnClassificationFailed { get; set; }

    /// <summary>Invoked when <see cref="IsPaused"/> changes.</summary>
    public Action<bool>? OnPausedChanged { get; set; }

    /// <summary>Invoked once on initial mount with the live <see cref="TicketRouter"/> instance.</summary>
    public Action<TicketRouter>? OnReady { get; set; }

    /// <summary>The tickets currently in the lanes, newest first (capped at 80).</summary>
    public IReadOnlyList<RoutedTicket> RoutedTickets => _history;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>
    /// Default routing rule matching official <c>TKCode.Arc.TicketRouter.DefaultRoute</c>:
    /// Billing &amp; Refund → <c>billing</c>, Bug → <c>engineering</c>, Feature &amp; Question → <c>success</c>.
    /// </summary>
    public static string DefaultRoute(TicketMessage message, TicketClassification classification) => classification.Intent switch
    {
        TicketIntent.Billing or TicketIntent.Refund => BillingLaneId,
        TicketIntent.Bug => EngineeringLaneId,
        _ => SuccessLaneId,
    };

    // ---- Internal diagnostics & test hooks ----
    internal int BuildCount => _buildCount;
    internal bool HasActiveAnimationLoop => _animLoop is not null;
    internal bool HasActiveTimers => _animLoop is not null || _classifyPending;
    internal TicketRouterPhase Phase => _phase;
    internal TicketMessage? CurrentMessage => _current;
    internal TicketClassification? CurrentClassification => _classification;
    internal TicketLane? TargetLane => _target;
    internal TicketLane? SuggestedLane => _suggested;
    internal bool IsClassifying => _classifyPending;
    internal bool ShowsSimulation => Tickets is null && EffectiveSimulation is not null;
    internal TicketRouterLayoutMode LayoutMode => EffectiveLayoutMode;
    internal int ConnectorPulseTarget => _connectorEngine.PulseTarget;
    internal double ConnectorPulseProgress => _connectorEngine.PulseProgress;
    internal IReadOnlyList<string> AnnouncementHistory => _announcementHistory;
    internal string? LastAnnouncement => _announcementHistory.Count > 0 ? _announcementHistory[^1] : null;

    private TicketRouterSimulation? EffectiveSimulation =>
        _simulationExplicit ? _simulation : (_cachedDefaultSim ??= TicketRouterSimulation.CreateDefault());

    private IReadOnlyList<TicketLane> EffectiveLanes
    {
        get
        {
            if (Lanes is { Count: > 0 } custom) return custom;
            if (ShowsSimulation && EffectiveSimulation!.Lanes is { Count: > 0 } simLanes) return simLanes;
            return
            [
                new(BillingLaneId, EffectiveLabels.BillingLane),
                new(EngineeringLaneId, EffectiveLabels.EngineeringLane),
                new(SuccessLaneId, EffectiveLabels.SuccessLane),
                new(ReviewLaneId, EffectiveLabels.NeedsReview, "", IsReview: true),
            ];
        }
    }

    private IReadOnlyList<TicketMessage> EffectiveTickets =>
        Tickets ?? (ShowsSimulation ? EffectiveSimulation!.Tickets : null) ?? [];

    private IReadOnlyList<RoutedTicket>? EffectiveInitialRouted =>
        InitialRouted ?? (ShowsSimulation ? EffectiveSimulation!.Routed : null);

    private string? EffectiveModel =>
        _modelExplicit ? _model : (ShowsSimulation ? EffectiveSimulation!.Model : null);

    private bool EffectiveLoop => Loop ?? ShowsSimulation;

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private bool IsInbox => ShowsSimulation && EffectiveSimulation!.Inbox;
    private bool _repeated;
    private bool _wrapRoute;
    private bool _hideCompany;
    private TicketRouterLayoutMode _measuredLayout = TicketRouterLayoutMode.Wide;
    private TicketRouterLayoutMode EffectiveLayoutMode => LayoutModeOverride ?? _measuredLayout;

    private DrawingSurface LayoutProbe() => new()
    {
        Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
        OnContentBoxChanged = (box, _) =>
        {
            if (box.Width <= 0 || LayoutModeOverride.HasValue) return;
            float content = box.Width - 16;
            var next = !IsInbox ? TicketRouterTokens.LayoutModeFor(box.Width + 2)
                : content <= TicketRouterTokens.CompactWidth ? TicketRouterLayoutMode.Compact
                : content <= TicketRouterTokens.NarrowWidth ? TicketRouterLayoutMode.Narrow
                : TicketRouterLayoutMode.Wide;
            bool wrap = IsInbox && content < 470;
            bool hideCompany = IsInbox && content <= 320;
            if (next == _measuredLayout && _wrapRoute == wrap && _hideCompany == hideCompany) return;
            _wrapRoute = wrap;
            _hideCompany = hideCompany;
            _measuredLayout = next;
            if (IsInbox) _inbox?.Refresh();
            else _structuralRevision.Value = _structuralRevision.Peek() + 1;
        },
    };

    private int VisibleRowsPerLane =>
        EffectiveLayoutMode == TicketRouterLayoutMode.Wide ? _maxVisible : Math.Min(_maxVisible, 2);

    // ---- Public interactive controls (0 DOM rebuilds) ----

    /// <summary>Pauses the live routing flow and cancels any in-flight classifier call.</summary>
    public void Pause()
    {
        if (!_isPaused)
        {
            _isPaused = true;
            _pausedExplicit = true;
            ApplyPausedChange();
        }
    }

    /// <summary>Resumes the live routing flow.</summary>
    public void Resume()
    {
        if (_isPaused)
        {
            _isPaused = false;
            _pausedExplicit = true;
            ApplyPausedChange();
        }
    }

    /// <summary>Toggles between paused and running.</summary>
    public void TogglePause()
    {
        if (_isPaused) Resume();
        else Pause();
    }

    /// <summary>
    /// Immediately classifies (if needed) and routes the current ticket to its resolved lane,
    /// firing <see cref="OnTicketRouted"/> and advancing to the next ticket.
    /// </summary>
    public void RouteNext()
    {
        var tickets = EffectiveTickets;
        var lanes = EffectiveLanes;
        if (tickets.Count == 0 || lanes.Count == 0)
        {
            return;
        }
        if (_current is null)
        {
            AdvanceToNextTicket(instant: false);
            if (_current is null) return;
        }
        if (_phase == TicketRouterPhase.Failed)
        {
            SendToReview();
            return;
        }
        if (_classification is null)
        {
            var sample = _current.EffectiveSample ?? new TicketClassification(TicketIntent.Question, TicketSentiment.Neutral, 0.0);
            ApplyClassification(sample, showLabels: true);
        }
        int targetIdx = _target is null ? -1 : IndexOfLane(lanes, _target.Id);
        _connectorEngine.Pulse(targetIdx, EffectiveMotionLevel);
        LandCurrentTicket();
        AdvanceToNextTicket(instant: false);
        SyncAnimationLoop();
    }

    /// <summary>
    /// Manually overrides the destination lane for the current ticket on stage and routes it there immediately.
    /// </summary>
    public bool RouteToLane(string laneId)
    {
        if (_current is null)
        {
            return false;
        }
        var lanes = EffectiveLanes;
        TicketLane? lane = FindLane(lanes, laneId);
        if (lane is null)
        {
            return false;
        }
        CancelClassifier(restart: false);
        _target = lane;
        _suggested = lane.IsReview ? FirstTeamLane(lanes) : null;
        if (_classification is null)
        {
            _classification = _current.EffectiveSample ?? new TicketClassification(TicketIntent.Question, TicketSentiment.Neutral, 1.0);
        }
        ShowErrorOverlay(false);
        _stripEngine.ShowLabels(_classification.Confidence, EffectiveMotionLevel);
        int idx = IndexOfLane(lanes, lane.Id);
        _connectorEngine.Pulse(idx, EffectiveMotionLevel);
        LandCurrentTicket();
        AdvanceToNextTicket(instant: false);
        SyncAnimationLoop();
        return true;
    }

    /// <summary>Retries classification after a classifier failure.</summary>
    public void Retry()
    {
        if (_phase != TicketRouterPhase.Failed || _current is null)
        {
            return;
        }
        StartClassify();
        SyncAnimationLoop();
    }

    /// <summary>Sends a ticket whose classification failed to the review lane, unclassified.</summary>
    public void SendToReview()
    {
        if (_phase != TicketRouterPhase.Failed || _current is null)
        {
            return;
        }
        var lanes = EffectiveLanes;
        _classification = null;
        _target = ReviewLane(lanes) ?? FirstTeamLane(lanes);
        _suggested = null;
        ShowErrorOverlay(false);
        StartRouting();
        SyncAnimationLoop();
    }

    /// <summary>
    /// Routes a ticket waiting in the review lane to its suggested lane (or <paramref name="overrideLaneId"/>)
    /// with the next round-robin assignee. Returns <see langword="false"/> if the ticket is not in a review lane.
    /// </summary>
    public bool ConfirmReview(RoutedTicket ticket, string? overrideLaneId = null)
    {
        var lanes = EffectiveLanes;
        var from = FindLane(lanes, ticket.LaneId);
        int existingIdx = _history.IndexOf(ticket);
        if (existingIdx < 0 || from is not { IsReview: true })
        {
            return false;
        }

        string? destId = !string.IsNullOrEmpty(overrideLaneId) ? overrideLaneId : ticket.SuggestedLaneId;
        var dest = (!string.IsNullOrEmpty(destId) ? FindTeamLane(lanes, destId) : null) ?? FirstTeamLane(lanes);
        if (dest is null)
        {
            return false;
        }

        string? assignee = NextAssignee(dest);
        var routed = new RoutedTicket(ticket.Ticket, dest.Id, false)
        {
            Classification = ticket.Classification,
            Assignee = assignee,
            SuggestedLaneId = null,
        };

        _history.RemoveAt(existingIdx);
        _history.Insert(0, routed);
        SyncAllLanes(animateNewTicket: routed);
        OnReviewApproved?.Invoke(routed);
        OnReviewConfirmed?.Invoke(routed, dest.Id);
        Announce(EffectiveLabels.AnnounceConfirmed(ticket.Ticket.Subject, dest.Label, assignee));
        SyncAnimationLoop();
        return true;
    }

    /// <summary>Resets lanes to <see cref="InitialRouted"/> (or simulation's initial routed) and restarts from ticket 0.</summary>
    public void Restart()
    {
        CancelClassifier(restart: false);
        _history.Clear();
        _turns.Clear();
        _nextIndex = 0;
        _repeated = false;
        _current = null;
        _classification = null;
        _target = null;
        _suggested = null;
        _connectorEngine.Clear();

        var initial = EffectiveInitialRouted;
        if (initial is not null)
        {
            int take = Math.Min(initial.Count, TicketRouterTokens.HistoryCap);
            for (int i = 0; i < take; i++)
            {
                _history.Add(initial[i]);
            }
        }

        SyncAllLanes(animateNewTicket: null, instantCounts: true);
        AdvanceToNextTicket(instant: true);
        SyncHeaderAndStatus(instant: true);
        InvalidateAllSurfaces();
        SyncAnimationLoop();
    }

    /// <summary>Deterministic manual time step used by both the 16 ms UIClock loop and unit tests.</summary>
    internal void StepFlow(double dtSeconds)
    {
        if (dtSeconds <= 0.0)
        {
            return;
        }
        var motion = EffectiveMotionLevel;

        // 1. Advance flow state machine if not paused
        if (!_isPaused)
        {
            _phaseTime += dtSeconds * _speed;
            switch (_phase)
            {
                case TicketRouterPhase.Arriving when _phaseTime >= TicketRouterTokens.ArriveSeconds:
                    StartClassify();
                    break;

                case TicketRouterPhase.Classifying when Classifier is null && _phaseTime >= TicketRouterTokens.ClassifySeconds:
                    OnClassified(_current?.EffectiveSample);
                    break;

                case TicketRouterPhase.Labeled when _phaseTime >= (IsInbox ? .4 : TicketRouterTokens.LabeledSeconds):
                    StartRouting();
                    break;

                case TicketRouterPhase.Routing when _phaseTime >= (IsInbox ? .56 : TicketRouterTokens.PulseSeconds):
                    LandCurrentTicket();
                    break;

                case TicketRouterPhase.Landing when _phaseTime >= (IsInbox ? .025 : TicketRouterTokens.LandingSeconds):
                    AdvanceToNextTicket(instant: false);
                    break;
            }
        }

        if (IsInbox) return;

        // 2. Advance all retained visual engines
        bool statusDirty = _statusEngine.Step(dtSeconds, motion);
        bool stageDirty = _stageEngine.Step(dtSeconds, motion);
        bool stripDirty = _stripEngine.Step(dtSeconds, motion);
        bool connDirty = _connectorEngine.Step(dtSeconds, motion);

        if (statusDirty) InvalidateSurface(_statusSurfaceRef);
        if (stageDirty) InvalidateSurface(_stageSurfaceRef);
        if (stripDirty) InvalidateSurface(_stripSurfaceRef);
        if (connDirty) InvalidateSurface(_connectorSurfaceRef);

        for (int i = 0; i < _laneControllers.Count; i++)
        {
            var lc = _laneControllers[i];
            if (lc.HeaderEngine.Step(dtSeconds, motion))
            {
                InvalidateSurface(lc.HeaderSurfaceRef);
            }
            for (int r = 0; r < lc.RowSlots.Count; r++)
            {
                var slot = lc.RowSlots[r];
                if (slot.Engine.Step(dtSeconds, motion))
                {
                    InvalidateSurface(slot.SurfaceRef);
                }
            }
        }
    }

    internal int LaneDisplayedCount(string laneId)
    {
        for (int i = 0; i < _laneControllers.Count; i++)
        {
            if (string.Equals(_laneControllers[i].Lane.Id, laneId, StringComparison.Ordinal))
            {
                return _laneControllers[i].HeaderEngine.DisplayedCount;
            }
        }
        return 0;
    }

    // ---- Lifecycle ----

    protected override void OnUnmount()
    {
        _unmounted = true;
        StopAnimationLoop();
        CancelClassifier(restart: false);
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        if (_unmounted) return;
        _iconCache.Clear();
        InvalidateAllSurfaces();
        SyncAnimationLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? TicketRouterLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _ = _structuralRevision.Value;

        if (!_pausedExplicit && !_initialized)
        {
            _isPaused = !_autoPlay;
        }

        var lanes = EffectiveLanes;
        var layout = EffectiveLayoutMode;
        int visibleRows = VisibleRowsPerLane;
        bool narrow = layout != TicketRouterLayoutMode.Wide;
        bool compact = layout == TicketRouterLayoutMode.Compact;

        RebuildLaneControllers(lanes, visibleRows);

        if (!_initialized)
        {
            _initialized = true;
            _history.Clear();
            _turns.Clear();
            var initial = EffectiveInitialRouted;
            if (initial is not null)
            {
                int take = Math.Min(initial.Count, TicketRouterTokens.HistoryCap);
                for (int i = 0; i < take; i++)
                {
                    _history.Add(initial[i]);
                }
            }
            SyncAllLanes(animateNewTicket: null, instantCounts: true);
            AdvanceToNextTicket(instant: true);
            SyncHeaderAndStatus(instant: true);
        }

        UseEffect(() =>
        {
            if (!_themeSubscribed)
            {
                ArcThemeManager.Changed += _onThemeChanged;
                _themeSubscribed = true;
            }
            SyncAllLanes(animateNewTicket: null, instantCounts: true);
            SyncHeaderAndStatus(instant: true);
            ShowErrorOverlay(_phase == TicketRouterPhase.Failed);
            OnReady?.Invoke(this);
            SyncAnimationLoop();
            return () =>
            {
                StopAnimationLoop();
            };
        }, lanes.Count, (int)layout, visibleRows);

        if (IsInbox) return new InboxView { Owner = this };

        // ---- 1. Header ----
        var markSurface = new DrawingSurface(ctx =>
        {
            var tokens = ArcThemeManager.PeekTokens();
            var rect = new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height);
            ctx.DrawingContext.FillRoundRect(new RoundRect(rect, 8f), tokens.AccentSubtle);
            float gs = TicketRouterTokens.MarkGlyphSize;
            _iconCache.Draw(
                ctx.DrawingContext,
                ModelMark ?? ArcIcons.Sparkles,
                new Rect((rect.Width - gs) * 0.5f, (rect.Height - gs) * 0.5f, gs, gs),
                tokens.Accent);
        })
        {
            Class = "block shrink-0",
            Style = "width:28px;height:28px;",
            Role = Role.Image,
        };
        markSurface.Attributes["aria-hidden"] = "true";

        var titleGroup = new Div
        {
            Class = "flex min-w-0 flex-1 items-center gap-2",
            Children = [new UIText(Title) { Class = "truncate text-sm font-medium text-foreground" }],
        };
        string? model = EffectiveModel;
        if (!compact && !string.IsNullOrEmpty(model))
        {
            titleGroup.Children.Add(new UIText(model) { Class = "truncate text-xs text-muted" });
        }

        var statusSurface = new DrawingSurface(ctx =>
        {
            _statusEngine.Paint(
                ctx.DrawingContext, ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        })
        {
            Ref = _statusSurfaceRef,
            Class = "block shrink-0",
            Measure = ctx => _statusEngine.Measure(ctx.TextEngine, CurrentStatusLabel()),
            Role = Role.Image,
        };
        statusSurface.Attributes["aria-hidden"] = "true";

        var pauseSurface = new DrawingSurface(ctx =>
        {
            _pauseBtnEngine.Paint(
                ctx.DrawingContext, ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                _isPaused, EffectiveLabels, ArcThemeManager.PeekTokens(), _iconCache);
        })
        {
            Ref = _pauseSurfaceRef,
            Class = "block shrink-0 pointer-events-none",
            Measure = ctx => _pauseBtnEngine.Measure(ctx.TextEngine, _isPaused, EffectiveLabels),
        };
        pauseSurface.Attributes["aria-hidden"] = "true";

        var pauseBtn = new UIButton
        {
            Ref = _pauseBtnRef,
            Class = "inline-flex h-[28px] items-center justify-center rounded-pill border border-border-subtle bg-transparent px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer transition-colors",
            OnClick = _ => TogglePause(),
            Children = [pauseSurface],
        };
        pauseBtn.Attributes["type"] = "button";
        pauseBtn.Attributes["data-slot"] = "arc-ticket-router-toggle";
        pauseBtn.Attributes["aria-label"] = _isPaused ? EffectiveLabels.Resume : EffectiveLabels.Pause;

        var stepBtn = new UIButton
        {
            Ref = _stepBtnRef,
            Class = "inline-flex h-[28px] items-center gap-1 rounded-pill bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer transition-colors",
            OnClick = _ => RouteNext(),
            Children = [new UIText(EffectiveLabels.RouteNext)],
        };
        stepBtn.Attributes["type"] = "button";
        stepBtn.Attributes["data-slot"] = "arc-ticket-router-step";

        var header = new Div
        {
            Class = "flex min-h-[32px] flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div { Class = "flex min-w-0 flex-1 items-center gap-2.5", Children = [markSurface, titleGroup] },
                new Div { Class = "flex shrink-0 items-center gap-2", Children = [statusSurface, pauseBtn, stepBtn] },
            ],
        };

        // ---- 2. Stage (88 px ticket/notice card + classifier strip + error overlay) ----
        var stageSurface = new DrawingSurface(ctx =>
        {
            _stageEngine.Paint(
                ctx.DrawingContext, ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                EffectiveLabels, ArcThemeManager.PeekTokens(), _iconCache);
        })
        {
            Ref = _stageSurfaceRef,
            Class = "block w-full",
            Style = "height:88px;",
            Role = Role.Image,
        };
        stageSurface.Attributes["data-slot"] = "arc-ticket-router-incoming";
        stageSurface.Attributes["aria-label"] = _current?.Subject ?? EffectiveLabels.Empty;

        float stripH = narrow ? TicketRouterTokens.StripStackedHeight : TicketRouterTokens.StripHeight;
        var stripSurface = new DrawingSurface(ctx =>
        {
            _stripEngine.Paint(
                ctx.DrawingContext, ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                _phase, _classification, _target, _suggested,
                _reviewThreshold, EffectiveModel, _isPaused, layout,
                EffectiveLabels, ArcThemeManager.PeekTokens(), _iconCache, EffectiveMotionLevel);
        })
        {
            Ref = _stripSurfaceRef,
            Class = "block w-full",
            Style = FormattableString.Invariant($"height:{stripH:0}px;"),
            Role = Role.Image,
        };
        stripSurface.Attributes["data-slot"] = "arc-ticket-router-strip";

        var retryBtn = new UIButton
        {
            Class = "inline-flex h-[28px] items-center rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => Retry(),
            Children = [new UIText(EffectiveLabels.Retry)],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-ticket-router-retry";

        var sendReviewBtn = new UIButton
        {
            Class = "inline-flex h-[28px] items-center rounded-pill border border-transparent bg-transparent px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => SendToReview(),
            Children = [new UIText(EffectiveLabels.SendToReview)],
        };
        sendReviewBtn.Attributes["type"] = "button";
        sendReviewBtn.Attributes["data-slot"] = "arc-ticket-router-send-review";

        var errorOverlay = new Div
        {
            Ref = _errorOverlayRef,
            Class = "flex flex-wrap items-center gap-2",
            Style = _phase == TicketRouterPhase.Failed ? "display:flex;" : "display:none;",
            Children =
            [
                new UIText(EffectiveLabels.Failed) { Class = "text-xs font-medium text-danger" },
                retryBtn,
                sendReviewBtn,
            ],
        };
        errorOverlay.Attributes["data-slot"] = "arc-ticket-router-error";

        var stage = new Div
        {
            Class = "flex flex-col gap-2",
            Children = [stageSurface, stripSurface, errorOverlay],
        };

        // ---- 3. Connector Tree (24 px, hidden in Narrow/Compact) ----
        var connectorSurface = new DrawingSurface(ctx =>
        {
            _connectorEngine.Paint(
                ctx.DrawingContext,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                lanes.Count,
                ArcThemeManager.PeekTokens());
        })
        {
            Ref = _connectorSurfaceRef,
            Class = "block w-full",
            Style = narrow ? "display:none;height:24px;" : "display:block;height:24px;",
            Role = Role.Image,
        };
        connectorSurface.Attributes["data-slot"] = "arc-ticket-router-connectors";
        connectorSurface.Attributes["aria-hidden"] = "true";

        // ---- 4. Lanes Grid (4 cols Wide, 2×2 Narrow/Compact) ----
        var lanesGrid = new Div
        {
            Class = narrow ? "grid grid-cols-2 gap-2" : "grid grid-cols-4 gap-2",
        };
        lanesGrid.Attributes["data-slot"] = "arc-ticket-router-lanes";

        float rowsBoxHeight = visibleRows * TicketRouterTokens.RowExtent;
        for (int i = 0; i < _laneControllers.Count; i++)
        {
            var lc = _laneControllers[i];
            var lane = lc.Lane;
            string laneId = lane.Id;

            var headerSurface = new DrawingSurface(ctx =>
            {
                lc.HeaderEngine.Paint(
                    ctx.DrawingContext, ctx.TextEngine,
                    new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                    lane.Label, lane.IsReview,
                    ArcThemeManager.PeekTokens(), _iconCache, EffectiveMotionLevel);
            })
            {
                Ref = lc.HeaderSurfaceRef,
                Class = "block w-full",
                Style = "height:24px;",
                Role = Role.Image,
            };
            headerSurface.Attributes["aria-hidden"] = "true";

            var rowsContainer = new Div
            {
                Class = "flex flex-col gap-1.5",
                Style = FormattableString.Invariant($"min-height:{rowsBoxHeight:0}px;"),
            };

            for (int r = 0; r < lc.RowSlots.Count; r++)
            {
                var slot = lc.RowSlots[r];
                var rowSurface = new DrawingSurface(ctx =>
                {
                    slot.Engine.Paint(
                        ctx.DrawingContext, ctx.TextEngine,
                        new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                        ArcThemeManager.PeekTokens(), _iconCache, EffectiveMotionLevel);
                })
                {
                    Ref = slot.SurfaceRef,
                    Class = "block w-full pointer-events-none",
                    Style = "height:40px;",
                };
                rowSurface.Attributes["aria-hidden"] = "true";

                bool visible = slot.Engine.Ticket is not null;
                if (lane.IsReview)
                {
                    var capturedSlot = slot;
                    var reviewRowBtn = new UIButton
                    {
                        Key = FormattableString.Invariant($"lane-{laneId}-row-{r}"),
                        Ref = slot.ContainerRef,
                        Class = "block w-full p-0 border-0 bg-transparent text-left cursor-pointer rounded-[10px]",
                        Style = visible ? "display:block;height:40px;" : "display:none;height:40px;",
                        OnClick = _ =>
                        {
                            if (capturedSlot.Engine.Ticket is { } t)
                            {
                                ConfirmReview(t);
                            }
                        },
                        Children = [rowSurface],
                    };
                    reviewRowBtn.Attributes["type"] = "button";
                    reviewRowBtn.Attributes["data-slot"] = "arc-ticket-router-approve";
                    rowsContainer.Children.Add(reviewRowBtn);
                }
                else
                {
                    var teamRow = new Div
                    {
                        Key = FormattableString.Invariant($"lane-{laneId}-row-{r}"),
                        Ref = slot.ContainerRef,
                        Class = "block w-full",
                        Style = visible ? "display:block;height:40px;" : "display:none;height:40px;",
                        Children = [rowSurface],
                    };
                    rowsContainer.Children.Add(teamRow);
                }
            }

            var laneCard = new Div
            {
                Key = FormattableString.Invariant($"lane-{laneId}"),
                Ref = lc.LaneRef,
                Class = "flex flex-col gap-1.5 rounded-[14px] bg-surface-muted p-2",
                Children = [headerSurface, rowsContainer],
            };
            laneCard.Attributes["data-slot"] = "arc-ticket-router-lane";
            laneCard.Attributes["data-lane"] = laneId;
            lanesGrid.Children.Add(laneCard);
        }

        // ---- 5. Live region announcer ----
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["data-slot"] = "arc-ticket-router-announcer";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = ArcSpecialAiParts.Style(
            new Div
            {
                Ref = _rootRef,
                Children = [LayoutProbe(), header, stage, connectorSurface, lanesGrid, announcer],
            },
            "arc-ticket-router",
            "relative flex w-full max-w-[840px] flex-col gap-3 rounded-[20px] border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
        root.Attributes["data-layout"] = layout.ToString().ToLowerInvariant();
        return root;
    }

    // ---- Internal State Machine ----

    private void RebuildLaneControllers(IReadOnlyList<TicketLane> lanes, int visibleRows)
    {
        bool matches = _laneControllers.Count == lanes.Count;
        if (matches)
        {
            for (int i = 0; i < lanes.Count; i++)
            {
                if (!string.Equals(_laneControllers[i].Lane.Id, lanes[i].Id, StringComparison.Ordinal)
                    || _laneControllers[i].Lane.IsReview != lanes[i].IsReview
                    || _laneControllers[i].RowSlots.Count != visibleRows)
                {
                    matches = false;
                    break;
                }
            }
        }
        if (matches) return;

        _laneControllers.Clear();
        for (int i = 0; i < lanes.Count; i++)
        {
            var slots = new List<RowSlotController>(visibleRows);
            for (int r = 0; r < visibleRows; r++)
            {
                slots.Add(new RowSlotController
                {
                    Index = r,
                    Engine = new TicketRouterRowEngine(),
                    ContainerRef = new Ref<Element>(),
                    SurfaceRef = new Ref<Element>(),
                });
            }
            _laneControllers.Add(new LaneController
            {
                Lane = lanes[i],
                HeaderEngine = new TicketRouterLaneHeaderEngine(),
                LaneRef = new Ref<Element>(),
                HeaderSurfaceRef = new Ref<Element>(),
                RowSlots = slots,
            });
        }
    }

    private void EnterPhase(TicketRouterPhase phase)
    {
        _phase = phase;
        _phaseTime = 0.0;
        SyncHeaderAndStatus();
    }

    private void AdvanceToNextTicket(bool instant)
    {
        var tickets = EffectiveTickets;
        if (_nextIndex >= tickets.Count && EffectiveLoop && tickets.Count > 0)
        {
            _nextIndex = 0;
            _repeated = true;
        }
        if (_nextIndex >= tickets.Count)
        {
            _current = null;
            _classification = null;
            _target = null;
            _suggested = null;
            bool caughtUp = tickets.Count > 0;
            EnterPhase(caughtUp ? TicketRouterPhase.CaughtUp : TicketRouterPhase.Empty);
            _stripEngine.HideAll();
            ShowErrorOverlay(false);
            _stageEngine.ShowNotice(caughtUp, instant, EffectiveMotionLevel);
            InvalidateSurface(_stageSurfaceRef);
            InvalidateSurface(_stripSurfaceRef);
            if (caughtUp && !instant)
            {
                Announce(EffectiveLabels.CaughtUp);
            }
            SyncAnimationLoop();
            return;
        }

        _current = tickets[_nextIndex++];
        _classification = null;
        _target = null;
        _suggested = null;
        EnterPhase(TicketRouterPhase.Arriving);
        _stripEngine.HideAll();
        ShowErrorOverlay(false);
        _stageEngine.ShowTicket(_current, instant, EffectiveMotionLevel);
        if (_stageSurfaceRef.Current is { } stageEl)
        {
            stageEl.SetAttributeOverride("aria-label", _current.Subject);
        }
        InvalidateSurface(_stageSurfaceRef);
        InvalidateSurface(_stripSurfaceRef);
    }

    private void StartClassify()
    {
        if (_current is null)
        {
            return;
        }
        EnterPhase(TicketRouterPhase.Classifying);
        ShowErrorOverlay(false);
        _stripEngine.StartClassifying(EffectiveMotionLevel);
        InvalidateSurface(_stripSurfaceRef);

        if (Classifier is { } classifier)
        {
            if (_isPaused)
            {
                _reclassifyOnResume = true;
            }
            else
            {
                _ = ClassifyAsync(classifier, _current);
            }
        }
    }

    private async Task ClassifyAsync(Func<TicketMessage, CancellationToken, Task<TicketClassification>> classifier, TicketMessage message)
    {
        CancelClassifier(restart: false);
        var cts = new CancellationTokenSource();
        _cancel = cts;
        int run = ++_classifyRun;
        _classifyPending = true;
        _reclassifyOnResume = false;

        TicketClassification? result = null;
        Exception? error = null;
        try
        {
            result = await classifier(message, cts.Token);
            if (result is null)
            {
                error = new InvalidOperationException("The classifier returned no classification.");
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            error = ex;
        }

        if (_unmounted || run != _classifyRun || cts.IsCancellationRequested || !ReferenceEquals(_current, message))
        {
            return;
        }

        _classifyPending = false;
        _cancel = null;
        cts.Dispose();

        if (error is not null)
        {
            OnFailed(message, error);
        }
        else
        {
            OnClassified(result);
        }
        SyncAnimationLoop();
    }

    private void CancelClassifier(bool restart)
    {
        if (_cancel is { } cts)
        {
            _cancel = null;
            _classifyRun++;
            cts.Cancel();
            cts.Dispose();
        }
        if (_classifyPending)
        {
            _classifyPending = false;
            _reclassifyOnResume = restart;
        }
    }

    private void OnClassified(TicketClassification? classification)
    {
        if (_current is null)
        {
            return;
        }
        classification ??= new TicketClassification(TicketIntent.Question, TicketSentiment.Neutral, 0.0);
        ApplyClassification(classification, showLabels: true);
        EnterPhase(TicketRouterPhase.Labeled);
        InvalidateSurface(_stripSurfaceRef);
    }

    private void ApplyClassification(TicketClassification classification, bool showLabels)
    {
        _classification = classification;
        var lanes = EffectiveLanes;
        var resolved = ResolveTeamLane(_current!, classification, lanes);
        var review = ReviewLane(lanes);
        if (classification.Confidence < _reviewThreshold && review is not null)
        {
            _target = review;
            _suggested = resolved;
        }
        else
        {
            _target = resolved;
            _suggested = null;
        }
        if (showLabels)
        {
            _stripEngine.ShowLabels(classification.Confidence, EffectiveMotionLevel);
        }
    }

    private void OnFailed(TicketMessage message, Exception error)
    {
        EnterPhase(TicketRouterPhase.Failed);
        _stripEngine.HideAll();
        ShowErrorOverlay(true);
        InvalidateSurface(_stripSurfaceRef);
        OnClassificationFailed?.Invoke(message, error);
        Announce(EffectiveLabels.AnnounceFailed(message.Subject));
        SyncAnimationLoop();
    }

    private void StartRouting()
    {
        EnterPhase(TicketRouterPhase.Routing);
        var lanes = EffectiveLanes;
        int idx = _target is null ? -1 : IndexOfLane(lanes, _target.Id);
        _connectorEngine.Pulse(idx, EffectiveMotionLevel);
        InvalidateSurface(_connectorSurfaceRef);
    }

    private void LandCurrentTicket()
    {
        if (_current is not { } message || _target is not { } lane)
        {
            AdvanceToNextTicket(instant: false);
            return;
        }

        string? assignee = lane.IsReview ? null : NextAssignee(lane);
        var routed = new RoutedTicket(message, lane.Id, lane.IsReview)
        {
            Classification = _classification,
            Assignee = assignee,
            SuggestedLaneId = lane.IsReview ? _suggested?.Id : null,
        };

        _history.Insert(0, routed);
        if (_history.Count > TicketRouterTokens.HistoryCap)
        {
            _history.RemoveRange(TicketRouterTokens.HistoryCap, _history.Count - TicketRouterTokens.HistoryCap);
        }

        EnterPhase(TicketRouterPhase.Landing);
        SyncAllLanes(animateNewTicket: routed);
        OnTicketRouted?.Invoke(routed);

        if (lane.IsReview)
        {
            string pct = _classification is null ? EffectiveLabels.Unclassified : EffectiveLabels.Percent(_classification.Confidence);
            Announce(EffectiveLabels.AnnounceReview(message.Subject, pct, _suggested?.Label ?? lane.Label));
        }
        else
        {
            Announce(EffectiveLabels.AnnounceRouted(message.Subject, lane.Label, assignee));
        }
    }

    private void ApplyPausedChange()
    {
        if (_isPaused)
        {
            CancelClassifier(restart: true);
            _stripEngine.SetPaused(true);
            Announce(EffectiveLabels.AnnouncePaused);
        }
        else
        {
            if (_phase == TicketRouterPhase.Classifying)
            {
                _stripEngine.StartClassifying(EffectiveMotionLevel);
                if (_reclassifyOnResume && Classifier is { } classifier && _current is not null)
                {
                    _ = ClassifyAsync(classifier, _current);
                }
            }
            Announce(EffectiveLabels.AnnounceResumed);
        }
        SyncHeaderAndStatus();
        InvalidateSurface(_stripSurfaceRef);
        OnPausedChanged?.Invoke(_isPaused);
        SyncAnimationLoop();
    }

    // ---- Imperative UI sync (0 DOM rebuilds) ----

    private string CurrentStatusLabel() =>
        _isPaused ? EffectiveLabels.Paused
        : _phase == TicketRouterPhase.Empty ? EffectiveLabels.Empty
        : _phase == TicketRouterPhase.CaughtUp ? EffectiveLabels.CaughtUp
        : EffectiveLabels.Routing;

    private void SyncHeaderAndStatus(bool instant = false)
    {
        bool active = !_isPaused && _phase is not (TicketRouterPhase.Empty or TicketRouterPhase.CaughtUp or TicketRouterPhase.Failed);
        _inbox?.Refresh();
        _statusEngine.Update(active, CurrentStatusLabel(), EffectiveMotionLevel, instant);
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_pauseSurfaceRef);
        if (_pauseBtnRef.Current is { } pauseEl)
        {
            pauseEl.SetAttributeOverride("aria-label", _isPaused ? EffectiveLabels.Resume : EffectiveLabels.Pause);
        }
    }

    private void ShowErrorOverlay(bool shown)
    {
        if (_errorOverlayRef.Current is { } errEl)
        {
            errEl.SetStyleOverride("display", shown ? "flex" : "none");
        }
    }

    private void SyncAllLanes(RoutedTicket? animateNewTicket, bool instantCounts = false)
    {
        var lanes = EffectiveLanes;
        var motion = EffectiveMotionLevel;

        for (int i = 0; i < _laneControllers.Count; i++)
        {
            var lc = _laneControllers[i];
            var lane = lc.Lane;
            int totalInLane = 0;
            int slotIdx = 0;

            for (int h = 0; h < _history.Count; h++)
            {
                var rt = _history[h];
                if (!string.Equals(rt.LaneId, lane.Id, StringComparison.Ordinal))
                {
                    continue;
                }
                totalInLane++;
                if (slotIdx < lc.RowSlots.Count)
                {
                    var slot = lc.RowSlots[slotIdx++];
                    string meta = FormatRowMeta(rt, lane, lanes);
                    bool triggerAnim = animateNewTicket is not null && ReferenceEquals(rt, animateNewTicket);
                    slot.Engine.Bind(rt, meta, lane.IsReview, triggerAnim, motion);

                    if (slot.ContainerRef.Current is { } container)
                    {
                        container.SetStyleOverride("display", "block");
                        if (lane.IsReview)
                        {
                            string pct = rt.Classification is { } c ? EffectiveLabels.Percent(c.Confidence) : EffectiveLabels.Unclassified;
                            var suggested = (!string.IsNullOrEmpty(rt.SuggestedLaneId) ? FindTeamLane(lanes, rt.SuggestedLaneId) : null) ?? FirstTeamLane(lanes);
                            container.SetAttributeOverride("aria-label", EffectiveLabels.ReviewButton(rt.Ticket.Subject, pct, suggested?.Label ?? string.Empty));
                        }
                    }
                    InvalidateSurface(slot.SurfaceRef);
                }
            }

            // Hide remaining unused slots
            for (int r = slotIdx; r < lc.RowSlots.Count; r++)
            {
                var slot = lc.RowSlots[r];
                slot.Engine.Bind(null, string.Empty, lane.IsReview, false, motion);
                if (slot.ContainerRef.Current is { } container)
                {
                    container.SetStyleOverride("display", "none");
                }
            }

            int displayCount = lane.Count + totalInLane;
            lc.HeaderEngine.SetCount(displayCount, motion, instantCounts || IsInbox);
            if (lc.LaneRef.Current is { } laneEl)
            {
                laneEl.SetAttributeOverride("aria-label", EffectiveLabels.LaneName(lane.Label, displayCount));
            }
            InvalidateSurface(lc.HeaderSurfaceRef);
        }
        _inbox?.Refresh();
    }

    private string FormatRowMeta(RoutedTicket rt, TicketLane lane, IReadOnlyList<TicketLane> lanes)
    {
        if (lane.IsReview)
        {
            var suggested = (!string.IsNullOrEmpty(rt.SuggestedLaneId) ? FindTeamLane(lanes, rt.SuggestedLaneId) : null) ?? FirstTeamLane(lanes);
            string to = suggested?.Label ?? string.Empty;
            string pct = rt.Classification is { } c ? EffectiveLabels.Percent(c.Confidence) : EffectiveLabels.Unclassified;
            return pct + " → " + to;
        }
        string intent = rt.Classification is { } cls ? EffectiveLabels.Intent(cls.Intent) : EffectiveLabels.Unclassified;
        return intent + " · " + rt.Ticket.Customer;
    }

    private void Announce(string text)
    {
        string said = Classifier is null ? text + ". " + EffectiveLabels.Simulated : text;
        if (_announcementHistory.Count > 0 && string.Equals(_announcementHistory[^1], said, StringComparison.Ordinal))
        {
            return;
        }
        _announcementHistory.Add(said);
        if (_announcementHistory.Count > 32)
        {
            _announcementHistory.RemoveAt(0);
        }
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", said);
        }
    }

    // ---- Unified UIClock Frame Loop (0 idle timers when settled/paused/unmounted) ----

    private bool NeedsAnimationLoop()
    {
        if (_unmounted) return false;

        // Flow needs clock when actively progressing through timed phases
        bool flowActive = !_isPaused && _phase is
            TicketRouterPhase.Arriving or
            TicketRouterPhase.Classifying or
            TicketRouterPhase.Labeled or
            TicketRouterPhase.Routing or
            TicketRouterPhase.Landing;
        if (flowActive)
        {
            // When an external async Classifier is pending in Classifying phase and motion is Off, no frame loop needed
            if (_phase == TicketRouterPhase.Classifying && Classifier is not null && EffectiveMotionLevel == ArcMotionLevel.Off)
            {
                return false;
            }
            return true;
        }

        if (IsInbox) return false;

        // Visual transitions that must finish cleanly even after pausing/settling
        var motion = EffectiveMotionLevel;
        if (_statusEngine.IsAnimating(motion)
            || _stageEngine.IsAnimating
            || _stripEngine.IsAnimating(motion)
            || _connectorEngine.IsAnimating)
        {
            return true;
        }

        for (int i = 0; i < _laneControllers.Count; i++)
        {
            var lc = _laneControllers[i];
            if (lc.HeaderEngine.IsAnimating) return true;
            for (int r = 0; r < lc.RowSlots.Count; r++)
            {
                if (lc.RowSlots[r].Engine.IsAnimating) return true;
            }
        }
        return false;
    }

    private void SyncAnimationLoop()
    {
        if (!NeedsAnimationLoop())
        {
            StopAnimationLoop();
            return;
        }
        if (_animLoop is not null)
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }
        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopAnimationLoop()
    {
        _viewport?.Cancel();
        _animLoop?.Dispose();
        _animLoop = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _animLoop = null;
        if (_unmounted)
        {
            return;
        }
        if (DemoViewport.Enabled && ShowsSimulation && Classifier is null &&
            (_viewport ??= new(_rootRef, SyncAnimationLoop)).WaitIfHidden(Root))
        {
            _hasLastFrameTime = false;
            return;
        }
        if (!DemoViewport.Enabled && ShowsSimulation && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _animLoop))
        {
            _hasLastFrameTime = false;
            return;
        }
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }
        var now = clock.Now;
        double dt = _hasLastFrameTime ? Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.001, 0.1) : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;

        StepFlow(dt);

        if (_animLoop is null && NeedsAnimationLoop())
        {
            _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else if (_animLoop is null)
        {
            _hasLastFrameTime = false;
        }
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_pauseSurfaceRef);
        InvalidateSurface(_stageSurfaceRef);
        InvalidateSurface(_stripSurfaceRef);
        InvalidateSurface(_connectorSurfaceRef);
        for (int i = 0; i < _laneControllers.Count; i++)
        {
            var lc = _laneControllers[i];
            InvalidateSurface(lc.HeaderSurfaceRef);
            for (int r = 0; r < lc.RowSlots.Count; r++)
            {
                InvalidateSurface(lc.RowSlots[r].SurfaceRef);
            }
        }
    }

    private static void InvalidateSurface(Ref<Element> r)
    {
        if (r.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- Pure lane resolution helpers ----

    private TicketLane ResolveTeamLane(TicketMessage message, TicketClassification classification, IReadOnlyList<TicketLane> lanes)
    {
        string id = (Route ?? DefaultRoute)(message, classification);
        return FindTeamLane(lanes, id) ?? FirstTeamLane(lanes) ?? lanes[0];
    }

    private static TicketLane? FindLane(IReadOnlyList<TicketLane> lanes, string id)
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            if (string.Equals(lanes[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return lanes[i];
            }
        }
        return null;
    }

    private static TicketLane? FindTeamLane(IReadOnlyList<TicketLane> lanes, string id)
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            if (!lanes[i].IsReview && string.Equals(lanes[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return lanes[i];
            }
        }
        return null;
    }

    private static TicketLane? FirstTeamLane(IReadOnlyList<TicketLane> lanes)
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            if (!lanes[i].IsReview) return lanes[i];
        }
        return null;
    }

    private static TicketLane? ReviewLane(IReadOnlyList<TicketLane> lanes)
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            if (lanes[i].IsReview) return lanes[i];
        }
        return null;
    }

    private static int IndexOfLane(IReadOnlyList<TicketLane> lanes, string laneId)
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            if (string.Equals(lanes[i].Id, laneId, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    private string? NextAssignee(TicketLane lane)
    {
        var assignees = lane.EffectiveAssignees;
        if (assignees.Count == 0)
        {
            return null;
        }
        int turn = _turns.TryGetValue(lane.Id, out int t) ? t : 0;
        _turns[lane.Id] = (turn + 1) % assignees.Count;
        return assignees[turn % assignees.Count];
    }
}
