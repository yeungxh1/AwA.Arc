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
/// Upstream AI provider status card (1:1 port of official <c>TKCode.Arc.ProviderStatus</c>) built on retained
/// <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Overall operational/degraded/outage pulsing beacon, title, crossfading summary/error header, draining countdown ring, ghost refresh button, and checking spinner + shimmer.</item>
///   <item>Responsive wide (single-line 7-column layout) and narrow (&lt; 560 px, two-line layout) provider rows with mark/monogram, health icon + label, tabular median latency, 30/90-day segmented vector uptime bar with 240 ms OKLab recoloring, uptime %, and animated chevron.</item>
///   <item>Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation.</item>
///   <item>Expandable incident &amp; region timeline drawer with bounce-free spring height animation, stage-colored rail dots, newest-first updates, and Status page link.</item>
///   <item>Built-in 11-step <see cref="ProviderStatusSimulation"/>, custom <see cref="RefreshHandler"/> with cancellation and 10 s max retry cap, loading skeleton rows, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class ProviderStatus : Component
{
    /// <summary>Below this card width rows take two lines (follows the card, not the window).</summary>
    public const double NarrowWidth = ProviderStatusTokens.NarrowWidth;

    /// <summary>The longest wait before a retry after a failed check.</summary>
    public static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class RowState
    {
        public required string Id { get; init; }
        public required ProviderStatusItem Item { get; set; }
        public required ProviderStatusDayCell[] Window { get; set; }
        public required ProviderStatusRowHeadEngine HeadEngine { get; init; }
        public required ProviderStatusUptimeBarEngine BarEngine { get; init; }
        public required ProviderStatusIncidentEngine IncidentEngine { get; init; }

        public readonly AiTabStop RowHeadRef = new();
        public readonly Ref<Element> HeadSurfaceRef = new();
        public readonly Ref<Element> BarSurfaceRef = new();
        public readonly Ref<Element> IncidentContainerRef = new();
        public readonly Ref<Element> IncidentSurfaceRef = new();
        public readonly Ref<Element> LinkRowRef = new();
        public readonly Ref<Element> LinkButtonRef = new();

        public float LastBarLeft = -1f;
        public float LastBarTop = -1f;
        public float LastBarWidth = -1f;
        public float LastBarHeight = -1f;

        public Func<DrawingSurfaceMeasureContext, Size>? MeasureHead;
        public Action<DrawingSurfacePaintContext>? PaintHead;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureBar;
        public Action<DrawingSurfacePaintContext>? PaintBar;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureIncident;
        public Action<DrawingSurfacePaintContext>? PaintIncident;
    }

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> HeaderSurfaceRef = new();
        public readonly Ref<Element> RefreshButtonRef = new();
        public readonly Ref<Element> RefreshIconSurfaceRef = new();
        public readonly Ref<Element> ColumnsSurfaceRef = new();
        public readonly Ref<Element> SkeletonSurfaceRef = new();
        public readonly Ref<Element> TooltipSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly ProviderStatusIconCache Icons = new();
        public readonly ProviderStatusHeaderEngine HeaderEngine = new();
        public readonly ProviderStatusRefreshIconEngine RefreshIconEngine = new();
        public readonly ProviderStatusColumnHeaderEngine ColumnsEngine = new();
        public readonly ProviderStatusSkeletonEngine SkeletonEngine = new();
        public readonly ProviderStatusTooltipEngine TooltipEngine = new();

        public readonly Dictionary<string, RowState> Rows = new(8, StringComparer.Ordinal);
        public readonly List<string> OrderedIds = new(8);
        public readonly List<string> Announcements = new(8);

        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureHeader = null!;
        public Action<DrawingSurfacePaintContext> PaintHeader = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureRefreshIcon = null!;
        public Action<DrawingSurfacePaintContext> PaintRefreshIcon = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureColumns = null!;
        public Action<DrawingSurfacePaintContext> PaintColumns = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureSkeleton = null!;
        public Action<DrawingSurfacePaintContext> PaintSkeleton = null!;
        public Action<DrawingSurfacePaintContext> PaintTooltip = null!;
    }

    private static readonly Func<DrawingSurfaceMeasureContext, Size> s_measureRefreshIcon = static _ => new Size(16f, 16f);

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = HandleThemeChanged;
        rt.MeasureHeader = ctx => rt.HeaderEngine.Measure(ctx.AvailableWidth);
        rt.PaintHeader = PaintHeaderSurface;
        rt.MeasureRefreshIcon = s_measureRefreshIcon;
        rt.PaintRefreshIcon = PaintRefreshIconSurface;
        rt.MeasureColumns = ctx => rt.ColumnsEngine.Measure(ctx.AvailableWidth);
        rt.PaintColumns = PaintColumnsSurface;
        rt.MeasureSkeleton = ctx => rt.SkeletonEngine.Measure(ctx.AvailableWidth);
        rt.PaintSkeleton = PaintSkeletonSurface;
        rt.PaintTooltip = PaintTooltipSurface;
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _headerSurfaceRef => Rt.HeaderSurfaceRef;
    private Ref<Element> _refreshButtonRef => Rt.RefreshButtonRef;
    private Ref<Element> _refreshIconSurfaceRef => Rt.RefreshIconSurfaceRef;
    private Ref<Element> _columnsSurfaceRef => Rt.ColumnsSurfaceRef;
    private Ref<Element> _skeletonSurfaceRef => Rt.SkeletonSurfaceRef;
    private Ref<Element> _tooltipSurfaceRef => Rt.TooltipSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private ProviderStatusIconCache _icons => Rt.Icons;
    private ProviderStatusHeaderEngine _headerEngine => Rt.HeaderEngine;
    private ProviderStatusRefreshIconEngine _refreshIconEngine => Rt.RefreshIconEngine;
    private ProviderStatusColumnHeaderEngine _columnsEngine => Rt.ColumnsEngine;
    private ProviderStatusSkeletonEngine _skeletonEngine => Rt.SkeletonEngine;
    private ProviderStatusTooltipEngine _tooltipEngine => Rt.TooltipEngine;

    private Dictionary<string, RowState> _rows => Rt.Rows;
    private List<string> _orderedIds => Rt.OrderedIds;
    private List<string> _announcements => Rt.Announcements;

    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Func<DrawingSurfaceMeasureContext, Size> _measureHeader => Rt.MeasureHeader;
    private Action<DrawingSurfacePaintContext> _paintHeader => Rt.PaintHeader;
    private Func<DrawingSurfaceMeasureContext, Size> _measureRefreshIcon => Rt.MeasureRefreshIcon;
    private Action<DrawingSurfacePaintContext> _paintRefreshIcon => Rt.PaintRefreshIcon;
    private Func<DrawingSurfaceMeasureContext, Size> _measureColumns => Rt.MeasureColumns;
    private Action<DrawingSurfacePaintContext> _paintColumns => Rt.PaintColumns;
    private Func<DrawingSurfaceMeasureContext, Size> _measureSkeleton => Rt.MeasureSkeleton;
    private Action<DrawingSurfacePaintContext> _paintSkeleton => Rt.PaintSkeleton;
    private Action<DrawingSurfacePaintContext> _paintTooltip => Rt.PaintTooltip;

    // Backing fields for public properties
    private string _title = "AI providers";
    private IReadOnlyList<ProviderStatusItem>? _providersProp;
    private Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>?>>? _refreshHandler;
    private TimeSpan? _refreshInterval = TimeSpan.FromSeconds(30);
    private bool _isLoading;
    private string? _errorText;
    private string? _expandedId;
    private object? _footnote;
    private string? _notice;
    private ProviderStatusSimulation? _simulation;
    private bool _simulationExplicit;
    private ProviderStatusSimulation? _defaultSimulation;
    private ProviderStatusLabels? _labels;
    private int _historyDays = ProviderStatusFormat.WindowDays;
    private bool _autoPlay = true;
    private ArcMotionLevel? _motionLevelOverride;
    private Action? _onRefresh;
    private Action<ProviderStatusItem, ProviderStatusIncident>? _onIncidentOpened;
    private int _incidentHandlerCount;

    // Runtime & clock state
    private CancellationTokenSource? _checkCts;
    private IDisposable? _checkDelayTimer;
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _isChecking;
    private string? _refreshError;
    private double _countdownLeft;
    private double _countdownTotal;
    private bool _countdownActive;
    private int _shownSeconds = -1;
    private bool _isNarrow;
    private float _lastCardWidth = 672f;
    private RowState? _tipRow;
    private int _buildCount;
    private string _lastAnnouncement = string.Empty;
    private bool _readyFired;
    private bool _initialSynced;

    // Structural snapshot to avoid unnecessary Build() calls
    private bool _builtCanRefresh;
    private bool _builtIsLoading;
    private object? _builtFootnote;

    public ProviderStatus()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not ProviderStatus o) return false;
        return string.Equals(_title, o._title, StringComparison.Ordinal)
            && ReferenceEquals(_providersProp, o._providersProp)
            && ReferenceEquals(_refreshHandler, o._refreshHandler)
            && _refreshInterval == o._refreshInterval
            && _isLoading == o._isLoading
            && string.Equals(_errorText, o._errorText, StringComparison.Ordinal)
            && string.Equals(_expandedId, o._expandedId, StringComparison.Ordinal)
            && Equals(_footnote, o._footnote)
            && string.Equals(_notice, o._notice, StringComparison.Ordinal)
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || ReferenceEquals(_simulation, o._simulation))
            && ReferenceEquals(_labels, o._labels)
            && _historyDays == o._historyDays
            && _autoPlay == o._autoPlay
            && _motionLevelOverride == o._motionLevelOverride
            && Equals(OnExpandedChanged, o.OnExpandedChanged)
            && Equals(_onRefresh, o._onRefresh)
            && Equals(_onIncidentOpened, o._onIncidentOpened)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (ProviderStatus)other;
        Title = o._title;
        Providers = o._providersProp;
        RefreshHandler = o._refreshHandler;
        RefreshInterval = o._refreshInterval;
        IsLoading = o._isLoading;
        ErrorText = o._errorText;
        ExpandedId = o._expandedId;
        Footnote = o._footnote;
        Notice = o._notice;
        if (o._simulationExplicit)
        {
            Simulation = o._simulation;
        }
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
            if (IsMounted)
            {
                CancelInFlightCheck();
                if (!_isChecking) RestartCountdown();
                SyncAll(instant: false);
                UpdateClock();
            }
        }
        if (!ReferenceEquals(_labels, o._labels))
        {
            _labels = o._labels;
            if (IsMounted) SyncAll(instant: false);
        }
        HistoryDays = o._historyDays;
        AutoPlay = o._autoPlay;
        MotionLevelOverride = o._motionLevelOverride;
        OnExpandedChanged = o.OnExpandedChanged;
        OnRefresh = o._onRefresh;
        OnIncidentOpened = o._onIncidentOpened;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Card heading (default "AI providers").</summary>
    public string Title
    {
        get => _title;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_title, next, StringComparison.Ordinal)) return;
            _title = next;
            if (IsMounted)
            {
                SyncHeader(instant: false);
                SyncRootAttributes();
            }
        }
    }

    /// <summary>Providers to show; leave null (with no <see cref="RefreshHandler"/>) to play <see cref="Simulation"/>.</summary>
    public IReadOnlyList<ProviderStatusItem>? Providers
    {
        get => _providersProp;
        set
        {
            bool wasNull = _providersProp is null;
            bool isNull = value is null;
            if (ReferenceEquals(_providersProp, value)) return;
            _providersProp = value;
            if (IsMounted)
            {
                if (_refreshHandler is null && wasNull != isNull)
                {
                    CancelInFlightCheck();
                    if (!_isChecking) RestartCountdown();
                }
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>
    /// Fetches fresh status on the countdown and on the refresh button. Return the new providers, or update
    /// <see cref="Providers"/> yourself and return null. Throw to show the error state while keeping last results.
    /// </summary>
    public Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>?>>? RefreshHandler
    {
        get => _refreshHandler;
        set
        {
            if (ReferenceEquals(_refreshHandler, value)) return;
            _refreshHandler = value;
            if (IsMounted)
            {
                CancelInFlightCheck();
                if (!_isChecking) RestartCountdown();
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>
    /// Time between automatic checks (30 seconds by default). Retries after an error wait at most 10 seconds.
    /// Null turns automatic checks off while keeping the manual refresh button.
    /// </summary>
    public TimeSpan? RefreshInterval
    {
        get => _refreshInterval;
        set
        {
            if (_refreshInterval == value) return;
            _refreshInterval = value;
            if (IsMounted)
            {
                if (!_isChecking) RestartCountdown();
                SyncHeader(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Shows pulsing skeleton rows with the exact same geometry, for initial load.</summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading == value) return;
            _isLoading = value;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>An explicit error message to show in the header (overrides transient refresh errors).</summary>
    public string? ErrorText
    {
        get => _errorText;
        set
        {
            if (string.Equals(_errorText, value, StringComparison.Ordinal)) return;
            _errorText = value;
            if (IsMounted)
            {
                SyncHeader(instant: false);
                SyncRootAttributes();
                UpdateClock();
            }
        }
    }

    /// <summary>Currently expanded incident provider id, or null.</summary>
    public string? ExpandedId
    {
        get => _expandedId;
        set
        {
            if (string.Equals(_expandedId, value, StringComparison.Ordinal)) return;
            _expandedId = value;
            if (IsMounted)
            {
                SyncRows(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Quiet line under the list (string or <see cref="Node"/>). A playing simulation shows a sample data note.</summary>
    public object? Footnote
    {
        get => _footnote;
        set
        {
            if (Equals(_footnote, value)) return;
            _footnote = value;
            if (IsMounted)
            {
                SyncAll(instant: false);
            }
        }
    }

    /// <summary>One-off screen-reader announcement; announced each time it changes.</summary>
    public string? Notice
    {
        get => _notice;
        set
        {
            if (string.Equals(_notice, value, StringComparison.Ordinal)) return;
            _notice = value;
            if (IsMounted && !string.IsNullOrEmpty(value))
            {
                Announce(value);
            }
        }
    }

    /// <summary>
    /// Simulated status feed played while <see cref="Providers"/> and <see cref="RefreshHandler"/> are null.
    /// Defaults to <see cref="ProviderStatusSimulation.CreateDefault"/>; set explicitly to <see langword="null"/>
    /// to show an empty card ("No providers").
    /// </summary>
    public ProviderStatusSimulation? Simulation
    {
        get => _simulationExplicit
            ? _simulation
            : (_providersProp is null && _refreshHandler is null
                ? (_defaultSimulation ??= ProviderStatusSimulation.CreateDefault(_historyDays))
                : null);
        set
        {
            _simulationExplicit = true;
            if (ReferenceEquals(_simulation, value)) return;
            _simulation = value;
            if (IsMounted)
            {
                CancelInFlightCheck();
                if (!_isChecking) RestartCountdown();
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>All localized/customizable strings and formatters.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ProviderStatusLabels Labels
    {
        get => _labels ?? ProviderStatusLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted)
            {
                SyncAll(instant: false);
            }
        }
    }

    /// <summary>Number of history days shown in the uptime bar (30 by default; supports 30 or 90, clamped 7..180).</summary>
    public int HistoryDays
    {
        get => _historyDays;
        set
        {
            int clamped = Math.Clamp(value, 7, 180);
            if (_historyDays == clamped) return;
            _historyDays = clamped;
            if (!_simulationExplicit && _defaultSimulation is not null)
            {
                _defaultSimulation = ProviderStatusSimulation.CreateDefault(clamped);
            }
            if (IsMounted)
            {
                HideTip();
                SyncAll(instant: true);
            }
        }
    }

    /// <summary>Whether the automatic refresh countdown advances automatically (default true).</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted)
            {
                UpdateClock();
            }
        }
    }

    /// <summary>Optional local override of <see cref="ArcMotionLevel"/> (defaults to global <see cref="ArcThemeManager.MotionLevel"/>).</summary>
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

    /// <summary>True while a check is in flight.</summary>
    public bool IsChecking => _isChecking;

    /// <summary>Invoked when a provider incident drawer opens or closes.</summary>
    public Action<string?>? OnExpandedChanged { get; set; }

    /// <summary>Invoked when the user triggers a refresh (clicking Refresh or via <see cref="CheckNow"/>).</summary>
    public Action? OnRefresh
    {
        get => _onRefresh;
        set
        {
            if (ReferenceEquals(_onRefresh, value)) return;
            _onRefresh = value;
            if (IsMounted)
            {
                SyncAll(instant: false);
                UpdateClock();
            }
        }
    }

    /// <summary>Invoked when the Status page link of an expanded incident is clicked.</summary>
    public Action<ProviderStatusItem, ProviderStatusIncident>? OnIncidentOpened
    {
        get => _onIncidentOpened;
        set
        {
            if (ReferenceEquals(_onIncidentOpened, value)) return;
            _onIncidentOpened = value;
            if (IsMounted) SyncRows(instant: false);
        }
    }

    /// <summary>Raised when an incident row is opened or closed by user interaction.</summary>
    public event EventHandler<ProviderStatusExpandedEventArgs>? ExpandedChanged;

    /// <summary>Raised when the Status page link of an open incident is pressed.</summary>
    public event EventHandler<ProviderStatusIncidentEventArgs>? IncidentOpened
    {
        add
        {
            _incidentOpened += value;
            _incidentHandlerCount++;
            if (IsMounted) SyncRows(instant: false);
        }
        remove
        {
            _incidentOpened -= value;
            _incidentHandlerCount = Math.Max(0, _incidentHandlerCount - 1);
            if (IsMounted) SyncRows(instant: false);
        }
    }
    private event EventHandler<ProviderStatusIncidentEventArgs>? _incidentOpened;

    /// <summary>Optional callback fired once after mount with this mounted component instance.</summary>
    public Action<ProviderStatus>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection surface (for Fidelity tests)

    internal bool UsesSample => _providersProp is null && _refreshHandler is null && Simulation is not null;
    internal IReadOnlyList<ProviderStatusItem> EffectiveProviders => _providersProp ?? (UsesSample ? Simulation!.Current : []);
    internal TimeSpan? EffectiveInterval => UsesSample ? Simulation!.Interval : _refreshInterval;
    internal bool CanRefresh => UsesSample || _refreshHandler is not null || _onRefresh is not null;
    internal string? DisplayedError => !string.IsNullOrEmpty(_errorText) ? _errorText : _refreshError;
    internal double SecondsLeft => _countdownActive ? Math.Max(0.0, _countdownLeft) : 0.0;
    internal double CountdownLength => _countdownTotal;
    internal bool IsCountingDown => _countdownActive;
    internal string SummaryKey => _headerEngine.SummaryKey;
    internal string CountdownText => _headerEngine.CountdownText;
    internal double RingValue => _headerEngine.RingValue;
    internal bool IsNarrow => _isNarrow;
    internal int BuildCount => _buildCount;
    internal bool HasActiveTimer => _timer is not null;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal bool IsTooltipOpen => _tooltipEngine.IsOpen;
    internal string TooltipDateText => _tooltipEngine.DateText;
    internal string TooltipHealthText => _tooltipEngine.HealthText;
    internal string? TooltipUptimeText => _tooltipEngine.UptimeText;
    internal string? TooltipIncidentText => _tooltipEngine.IncidentText;
    internal string? TooltipNoteText => _tooltipEngine.NoteText;
    internal bool IsSkeletonPulsing => _skeletonEngine.IsPulsing(EffectiveMotionLevel);
    internal int SkeletonRowCount => _skeletonEngine.RowCount;
    internal ProviderStatusRowCells ColumnHeaderCells => _columnsEngine.LastCells;

    internal ProviderStatusRowHeadEngine? HeadEngineOf(string id) => _rows.TryGetValue(id, out var r) ? r.HeadEngine : null;
    internal ProviderStatusUptimeBarEngine? BarEngineOf(string id) => _rows.TryGetValue(id, out var r) ? r.BarEngine : null;
    internal ProviderStatusIncidentEngine? IncidentEngineOf(string id) => _rows.TryGetValue(id, out var r) ? r.IncidentEngine : null;
    internal ProviderStatusItem? ItemOf(string id) => _rows.TryGetValue(id, out var r) ? r.Item : null;
    internal ProviderStatusDayCell[]? WindowOf(string id) => _rows.TryGetValue(id, out var r) ? r.Window : null;

    // ------------------------------------------------------------------ Public actions

    /// <summary>
    /// Checks now: aborts any check in flight, shows Checking, runs <see cref="RefreshHandler"/> (or the playing
    /// <see cref="Simulation"/>'s next step, or legacy <see cref="OnRefresh"/>), and restarts the countdown.
    /// </summary>
    public Task CheckNow()
    {
        var handler = _refreshHandler;
        var sim = handler is null && UsesSample ? Simulation : null;
        var legacyRefresh = handler is null && sim is null ? _onRefresh : null;

        if (handler is null && sim is null && legacyRefresh is null)
        {
            return Task.CompletedTask;
        }

        _onRefresh?.Invoke();

        CancelInFlightCheck();
        var cts = new CancellationTokenSource();
        _checkCts = cts;
        _isChecking = true;
        _countdownActive = false;
        _refreshIconEngine.SetChecking(true, EffectiveMotionLevel);
        SyncHeader(instant: false);
        SyncRootAttributes();
        InvalidateRefreshIconPaint();
        UpdateClock();

        if (handler is not null)
        {
            return RunHandlerCheckAsync(handler, cts);
        }

        if (sim is not null)
        {
            if (sim.CheckDelay <= TimeSpan.Zero || Root?.Clock is not { } clock)
            {
                CompleteSimulationCheck(sim, cts);
                return Task.CompletedTask;
            }

            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _checkDelayTimer = clock.Schedule(sim.CheckDelay, () =>
            {
                _checkDelayTimer = null;
                if (!ReferenceEquals(cts, _checkCts) || !IsMounted)
                {
                    tcs.TrySetCanceled();
                    return;
                }
                CompleteSimulationCheck(sim, cts);
                tcs.TrySetResult();
            });
            return tcs.Task;
        }

        // Legacy OnRefresh callback without RefreshHandler
        if (Root?.Clock is not { } legacyClock)
        {
            FinishCheck(cts, error: null, announceSummary: true);
            return Task.CompletedTask;
        }

        var legacyTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _checkDelayTimer = legacyClock.Schedule(TimeSpan.FromMilliseconds(550), () =>
        {
            _checkDelayTimer = null;
            if (!ReferenceEquals(cts, _checkCts) || !IsMounted)
            {
                legacyTcs.TrySetCanceled();
                return;
            }
            FinishCheck(cts, error: null, announceSummary: true);
            legacyTcs.TrySetResult();
        });
        return legacyTcs.Task;
    }

    private async Task RunHandlerCheckAsync(
        Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>?>> handler,
        CancellationTokenSource cts)
    {
        try
        {
            var result = await handler(cts.Token);
            if (!ReferenceEquals(cts, _checkCts) || !IsMounted)
            {
                return;
            }
            _refreshError = null;
            if (result is not null)
            {
                _providersProp = result;
            }
            FinishCheck(cts, error: null, announceSummary: true);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Superseded by a newer check or unmount
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(cts, _checkCts) || !IsMounted)
            {
                return;
            }
            string message = ex is ProviderStatusSimulationException || string.IsNullOrWhiteSpace(ex.Message)
                ? EffectiveLabels.RefreshFailed
                : ex.Message;
            FinishCheck(cts, error: message, announceSummary: false);
        }
        finally
        {
            cts.Dispose();
        }
    }

    private void CompleteSimulationCheck(ProviderStatusSimulation sim, CancellationTokenSource cts)
    {
        try
        {
            var next = sim.AdvanceStep();
            if (sim.IsCloudFeed && (_expandedId is not null || sim.Check % 12 == 0))
            {
                // Follow the active incident as incidents resolve and leave the feed.
                // Keep an explicit collapse until the next tour.
                string? fallback = null;
                foreach (var item in next)
                {
                    if (item.Incident is null) continue;
                    fallback ??= item.Id;
                    if (item.Id == _expandedId) { fallback = item.Id; break; }
                }
                _expandedId = fallback;
            }
            _refreshError = null;
            FinishCheck(cts, error: null, announceSummary: true);
        }
        catch (ProviderStatusSimulationException)
        {
            FinishCheck(cts, error: EffectiveLabels.RefreshFailed, announceSummary: false);
        }
        catch (Exception ex)
        {
            string message = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.RefreshFailed : ex.Message;
            FinishCheck(cts, error: message, announceSummary: false);
        }
        finally
        {
            cts.Dispose();
        }
    }

    private void FinishCheck(CancellationTokenSource cts, string? error, bool announceSummary)
    {
        if (!ReferenceEquals(cts, _checkCts))
        {
            return;
        }
        _checkCts = null;
        _isChecking = false;
        _refreshError = error;
        _refreshIconEngine.SetChecking(false, EffectiveMotionLevel);

        SyncAll(instant: false);
        RestartCountdown();
        SyncHeader(instant: false);
        SyncRootAttributes();
        InvalidateRefreshIconPaint();

        if (error is not null)
        {
            Announce(error);
        }
        else if (announceSummary)
        {
            Announce(EffectiveLabels.Checked(ComputeSummaryText()));
        }
        UpdateClock();
    }

    private void CancelInFlightCheck()
    {
        _checkDelayTimer?.Dispose();
        _checkDelayTimer = null;
        if (_checkCts is { } existing)
        {
            _checkCts = null;
            try
            {
                existing.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    /// <summary>Advances the countdown deterministically by <paramref name="seconds"/> (tests).</summary>
    internal void AdvanceCountdown(double seconds)
    {
        if (_isChecking || !_countdownActive || _countdownTotal <= 0.0)
        {
            return;
        }
        _countdownLeft = Math.Max(0.0, _countdownLeft - Math.Max(0.0, seconds));
        UpdateCountdownDisplay();
        if (_countdownLeft <= 0.0)
        {
            _ = CheckNow();
        }
    }

    /// <summary>Advances visual animation engines deterministically by <paramref name="seconds"/> (tests).</summary>
    internal void Advance(double seconds)
    {
        double dt = Math.Max(0.0, seconds);
        var motion = EffectiveMotionLevel;
        StepEngines(dt, motion, advanceCountdown: false);
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        if (!_initialSynced)
        {
            _initialSynced = true;
            SyncAll(instant: true);
            RestartCountdown();
            SyncHeader(instant: true);
        }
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
        StopClock();
        CancelInFlightCheck();
        HideTip();
        foreach (var row in _rows.Values)
        {
            row.BarEngine.Reset();
        }
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    // ------------------------------------------------------------------ Build (structural DOM only — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? ProviderStatusLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        if (!_initialSynced)
        {
            _initialSynced = true;
            SyncRowsDataOnly(instant: true);
            _columnsEngine.Sync(EffectiveLabels, _isNarrow, _historyDays);
            int skelCount = _providersProp is { Count: > 0 } known ? known.Count : 4;
            _skeletonEngine.Sync(skelCount, _isNarrow, _isLoading);
            RestartCountdown();
            SyncHeader(instant: true);
        }

        var labels = EffectiveLabels;
        bool canRefresh = CanRefresh;
        bool isLoading = _isLoading;
        object? effectiveFootnote = _footnote ?? (UsesSample ? labels.SampleFootnote : null);

        _builtCanRefresh = canRefresh;
        _builtIsLoading = isLoading;
        _builtFootnote = effectiveFootnote;

        // 1. Header bar: retained DrawingSurface + ghost Refresh button
        var headerSurface = new DrawingSurface(_paintHeader)
        {
            Ref = _headerSurfaceRef,
            Measure = _measureHeader,
            ClipToBounds = false,
            Class = "block min-w-0 flex-1 select-none",
            OnContentBoxChanged = (box, _) =>
            {
                float cardW = _rootRef.Current is { } r && r.BoundingRect.IsFinite && r.BoundingRect.Width > 0f
                    ? r.BoundingRect.Width
                    : box.Width + (canRefresh ? 74f : 34f);
                UpdateCardWidth(cardW);
            },
        };
        headerSurface.Attributes["data-slot"] = "arc-provider-status-header";

        var headerChildren = new NodeList(2) { headerSurface };
        if (canRefresh)
        {
            string refreshName = _refreshError is not null ? labels.Retry : labels.CheckNow;
            var refreshIconSurface = new DrawingSurface(_paintRefreshIcon)
            {
                Ref = _refreshIconSurfaceRef,
                Measure = _measureRefreshIcon,
                ClipToBounds = false,
                Class = "pointer-events-none block size-4 shrink-0",
            };

            var refreshBtn = new UIButton
            {
                Ref = _refreshButtonRef,
                AriaLabel = refreshName,
                Class = "inline-flex size-8 shrink-0 cursor-pointer items-center justify-center rounded-pill text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e => { _ = CheckNow(); },
                Children = [refreshIconSurface],
            };
            refreshBtn.Attributes["type"] = "button";
            refreshBtn.Attributes["title"] = refreshName;
            refreshBtn.Attributes["data-slot"] = "arc-provider-status-refresh";
            headerChildren.Add(refreshBtn);
        }

        var headerRow = new Div
        {
            Class = CloudDashboard ? "flex w-full items-center gap-1 pl-5 pr-3.5 py-4"
                : "flex w-full items-center gap-1.5 pl-5 pr-3.5 pt-4 pb-3.5",
            Children = headerChildren,
        };

        // 2. Column header surface (wide only; measures height 0 when narrow)
        var columnsSurface = new DrawingSurface(_paintColumns)
        {
            Ref = _columnsSurfaceRef,
            Measure = _measureColumns,
            ClipToBounds = true,
            Class = "block w-full select-none",
        };
        columnsSurface.Attributes["data-slot"] = "arc-provider-status-columns";

        // 3. Body: Skeleton surface when loading, otherwise keyed provider rows
        var bodyChildren = new NodeList(isLoading ? 1 : _orderedIds.Count);
        if (isLoading)
        {
            var skeletonSurface = new DrawingSurface(_paintSkeleton)
            {
                Ref = _skeletonSurfaceRef,
                Measure = _measureSkeleton,
                ClipToBounds = true,
                Role = Role.Status,
                AriaLabel = labels.Loading,
                Class = "block w-full select-none",
            };
            skeletonSurface.Attributes["data-slot"] = "arc-provider-status-skeleton";
            bodyChildren.Add(skeletonSurface);
        }
        else
        {
            var rowNodes = new NodeList(_orderedIds.Count);
            var previewCells = RowCells(_lastCardWidth);

            for (int i = 0; i < _orderedIds.Count; i++)
            {
                var row = _rows[_orderedIds[i]];
                rowNodes.Add(BuildRowNode(row, previewCells, labels));
            }

            var listDiv = new Div
            {
                Role = Role.List,
                AriaLabel = _title,
                Class = "flex w-full flex-col",
                Children = rowNodes,
            };
            listDiv.Attributes["data-slot"] = "arc-provider-status-list";
            bodyChildren.Add(listDiv);
        }

        // 4. Card vertical stack
        var cardChildren = new NodeList(5)
        {
            headerRow,
            columnsSurface,
        };
        for (int i = 0; i < bodyChildren.Count; i++)
        {
            cardChildren.Add(bodyChildren[i]);
        }

        if (effectiveFootnote is not null)
        {
            Node footnoteContent = effectiveFootnote switch
            {
                Node n => n,
                string text => new UIText(text) { Class = "text-xs leading-relaxed text-muted" },
                _ => new UIText(effectiveFootnote.ToString() ?? string.Empty) { Class = "text-xs leading-relaxed text-muted" },
            };
            var footnoteBox = new Div
            {
                Class = CloudDashboard ? "flex h-10 items-center px-5" : "border-t border-border-subtle pl-5 pr-3.5 pt-3 pb-3.5",
                Children = [footnoteContent],
            };
            footnoteBox.Attributes["data-slot"] = "arc-provider-status-footnote";
            cardChildren.Add(footnoteBox);
        }

        // 5. Polite screen-reader announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-provider-status-announcer";
        cardChildren.Add(announcer);

        // 6. Card-level pointer-events-none floating day tooltip surface (zero DOM rebuilds on scrub!)
        var tooltipSurface = new DrawingSurface(_paintTooltip)
        {
            Ref = _tooltipSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 z-30 block",
        };
        tooltipSurface.Attributes["aria-hidden"] = "true";
        tooltipSurface.Attributes["data-slot"] = "arc-provider-status-tooltip";
        cardChildren.Add(tooltipSurface);

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = _title,
            Children = cardChildren,
        };
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-checking"] = _isChecking ? "true" : "false";
        root.Attributes["data-error"] = DisplayedError is not null ? "true" : "false";
        root.Attributes["data-loading"] = isLoading ? "true" : "false";
        root.Attributes["data-simulated"] = UsesSample ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-provider-status",
            CloudDashboard ? "relative flex w-full max-w-[760px] flex-col rounded-[20px] border border-border bg-surface text-foreground"
                : "relative flex w-full max-w-[760px] flex-col rounded-[20px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    private Node BuildRowNode(RowState row, ProviderStatusRowCells previewCells, ProviderStatusLabels labels)
    {
        var item = row.Item;
        bool hasIncident = item.Incident is not null;
        bool isExpanded = hasIncident && string.Equals(_expandedId, row.Id, StringComparison.Ordinal);
        bool showsLink = ShouldShowIncidentLink(item.Incident);

        // Head surface (mark, name/detail, health, latency, uptime, chevron, hover bg, focus ring)
        var headSurface = new DrawingSurface(row.PaintHead!)
        {
            Ref = row.HeadSurfaceRef,
            Measure = row.MeasureHead!,
            ClipToBounds = false,
            Class = "pointer-events-none block w-full select-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 0f)
                {
                    UpdateCardWidth(box.Width);
                    PositionBarSurface(row, box.Width);
                }
            },
        };

        // Focusable 30/90-day uptime bar positioned over exact cells.Bar
        var (degradedDays, outageDays) = ProviderStatusFormat.Counts(row.Window);
        string uptimeText = ProviderStatusFormat.Uptime(ProviderStatusFormat.Average(row.Window), labels);
        string barName = labels.ResolveBarName(item.Name, uptimeText, degradedDays, outageDays, _historyDays);

        var barSurface = new DrawingSurface(row.PaintBar!)
        {
            Ref = row.BarSurfaceRef,
            Measure = row.MeasureBar!,
            ClipToBounds = false,
            Role = Role.Image,
            TabIndex = 0,
            AriaLabel = barName,
            Style = FormatBarRectStyle(previewCells.Bar),
            Class = "absolute z-10 block cursor-crosshair outline-none select-none",
            OnPointerMove = e => OnBarPointerMove(row, e),
            OnPointerDown = e => OnBarPointerDown(row, e),
            OnPointerUp = _ => row.BarEngine.OnPointerUp(),
            OnPointerLeave = _ => OnBarPointerLeave(row),
            OnClick = e => e.StopPropagation(),
            OnFocus = _ => OnBarFocus(row),
            OnBlur = _ => OnBarBlur(row),
            OnKeyDown = e => OnBarKeyDown(row, e),
        };
        barSurface.Attributes["data-slot"] = "arc-provider-status-uptime";
        barSurface.Attributes["data-provider-id"] = row.Id;

        row.LastBarLeft = previewCells.Bar.X;
        row.LastBarTop = previewCells.Bar.Y;
        row.LastBarWidth = previewCells.Bar.Width;
        row.LastBarHeight = previewCells.Bar.Height;

        string rowAria = hasIncident
            ? labels.IncidentRow(item.Name, labels.HealthText(item.Health), item.Incident!.Title)
            : item.Name + ", " + labels.HealthText(item.Health);

        var rowHead = row.RowHeadRef.Render("provider", hasIncident, enabled =>
        {
            var inner = new Div
            {
                Role = enabled ? Role.Button : Role.ListItem,
                AriaLabel = rowAria,
                Class = ArcSpecialAiParts.Cn(
                    "relative w-full outline-none",
                    enabled ? "cursor-pointer" : "cursor-default"),
                OnClick = _ => OnRowToggle(row),
                OnKeyDown = e =>
                {
                    if (row.Item.Incident is null) return;
                    if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        OnRowToggle(row);
                    }
                },
                OnPointerEnter = _ => OnRowPointerHover(row, true),
                OnPointerLeave = _ => OnRowPointerHover(row, false),
                OnFocus = e => OnRowFocusChanged(row, e.Origin == FocusOrigin.Keyboard),
                OnBlur = _ => OnRowFocusChanged(row, false),
                Children = [headSurface, barSurface],
            };
            inner.Attributes["data-slot"] = "arc-provider-status-row";
            inner.Attributes["data-provider-id"] = row.Id;
            inner.Attributes["data-incident"] = enabled ? "true" : "false";
            inner.Attributes["aria-expanded"] = enabled ? (isExpanded ? "true" : "false") : "false";
            return inner;
        });

        // Expandable incident & region drawer (always mounted for 0-DOM-rebuild spring animation; measures 0 when collapsed)
        var incidentSurface = new DrawingSurface(row.PaintIncident!)
        {
            Ref = row.IncidentSurfaceRef,
            Measure = row.MeasureIncident!,
            ClipToBounds = true,
            Class = "block w-full select-none",
        };

        var linkBtn = new UIButton
        {
            Ref = row.LinkButtonRef,
            AriaLabel = labels.StatusPage,
            Class = CloudDashboard ? "inline-flex h-8 cursor-pointer items-center gap-2 rounded-[13px] px-3 text-[13px] font-medium text-secondary transition-colors hover:bg-surface focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "inline-flex h-7 cursor-pointer items-center gap-1.5 rounded-pill px-2.5 -ml-2.5 text-xs font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                e.StopPropagation();
                OnRowLink(row);
            },
            Children =
            [
                new UIText(labels.StatusPage),
                ArcSpecialAiParts.Glyph(CloudDashboard ? ArcIcons.ArrowUpRight : ArcIcons.ExternalLink, "size-3.5 shrink-0 pointer-events-none"),
            ],
        };
        linkBtn.Attributes["type"] = "button";
        linkBtn.Attributes["data-slot"] = "arc-provider-status-link";

        string linkRowPad = _isNarrow ? "pl-4 pr-3 pb-3" : "pl-[46px] pr-5 pb-4";
        var linkRow = new Div
        {
            Ref = row.LinkRowRef,
            Style = isExpanded && showsLink ? "display:flex;" : "display:none;",
            Class = CloudDashboard ? "absolute right-4 top-0 items-center" : ArcSpecialAiParts.Cn("w-full items-center", linkRowPad),
            Children = [linkBtn],
        };

        var incidentContainer = new Div
        {
            Ref = row.IncidentContainerRef,
            Class = "relative flex w-full flex-col overflow-hidden",
            Children = [incidentSurface, linkRow],
        };
        incidentContainer.Attributes["data-slot"] = "arc-provider-status-incident";
        incidentContainer.Attributes["data-provider-id"] = row.Id;
        incidentContainer.Attributes["data-expanded"] = isExpanded ? "true" : "false";
        incidentContainer.Attributes["aria-hidden"] = isExpanded ? "false" : "true";

        return new Div
        {
            Key = "row-" + row.Id,
            Class = CloudDashboard ? "flex w-full flex-col" : "flex w-full flex-col border-t border-border-subtle",
            Children = [rowHead, incidentContainer],
        };
    }

    // ------------------------------------------------------------------ Data & visual synchronization (zero unnecessary DOM rebuilds)

    private ProviderStatusLabels EffectiveLabels =>
        _labels ?? ProviderStatusLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;

    private bool ShouldShowIncidentLink(ProviderStatusIncident? incident)
        => incident is not null && (incident.Url is not null || _onIncidentOpened is not null || _incidentHandlerCount > 0 || UsesSample);

    private string ComputeSummaryText()
    {
        var (op, deg, outg) = ProviderStatusFormat.Health(EffectiveProviders);
        return EffectiveLabels.Summary(op, deg, outg);
    }

    private void SyncAll(bool instant)
    {
        bool structureChanged = SyncRowsDataOnly(instant);
        SyncHeader(instant);
        _columnsEngine.Sync(EffectiveLabels, _isNarrow, _historyDays);
        int skelCount = _providersProp is { Count: > 0 } known ? known.Count : 4;
        _skeletonEngine.Sync(skelCount, _isNarrow, _isLoading);

        object? effectiveFootnote = _footnote ?? (UsesSample ? EffectiveLabels.SampleFootnote : null);
        if (CanRefresh != _builtCanRefresh
            || _isLoading != _builtIsLoading
            || !Equals(effectiveFootnote, _builtFootnote))
        {
            structureChanged = true;
        }

        SyncRootAttributes();

        if (structureChanged && IsMounted)
        {
            Invalidate();
        }
        else if (IsMounted)
        {
            InvalidateAllSurfaces(relayoutIncident: true);
        }
    }

    private void SyncRows(bool instant)
    {
        bool structureChanged = SyncRowsDataOnly(instant);
        SyncHeader(instant);
        SyncRootAttributes();
        if (structureChanged && IsMounted)
        {
            Invalidate();
        }
        else if (IsMounted)
        {
            InvalidateAllSurfaces(relayoutIncident: true);
        }
    }

    private bool SyncRowsDataOnly(bool instant)
    {
        var providers = EffectiveProviders;
        var labels = EffectiveLabels;
        var tokens = ArcThemeManager.PeekTokens();
        var motion = EffectiveMotionLevel;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        bool dashboard = CloudDashboard;
        _headerEngine.Dashboard = _columnsEngine.Dashboard = _tooltipEngine.Dashboard = dashboard;
        var nextOrder = new List<string>(providers.Count);
        var seen = new HashSet<string>(providers.Count, StringComparer.Ordinal);
        bool orderChanged = false;

        for (int i = 0; i < providers.Count; i++)
        {
            var item = providers[i];
            string id = string.IsNullOrEmpty(item.Id) ? item.Name : item.Id;
            if (!seen.Add(id)) continue;
            nextOrder.Add(id);

            var window = ProviderStatusFormat.Window(item.Days, today, _historyDays);
            double? avg = ProviderStatusFormat.Average(window);
            bool isExpanded = item.Incident is not null && string.Equals(_expandedId, id, StringComparison.Ordinal);

            if (!_rows.TryGetValue(id, out var row))
            {
                row = CreateRowState(id, item, window);
                _rows[id] = row;
                orderChanged = true;
            }
            else
            {
                row.Item = item;
                row.Window = window;
            }

            row.HeadEngine.Dashboard = row.BarEngine.Dashboard = row.IncidentEngine.Dashboard = dashboard;
            row.BarEngine.IsNarrow = _isNarrow;
            row.BarEngine.SetDays(window, tokens, motion, IsMounted);
            row.HeadEngine.Apply(item, avg, labels, _isNarrow, isExpanded, motion, instant);
            row.IncidentEngine.Sync(item, labels, isExpanded, _isNarrow, motion, instant);

            SyncRowElementAttributes(row, labels, avg, isExpanded);
        }

        // Remove stale rows
        if (_rows.Count > seen.Count)
        {
            var toRemove = new List<string>();
            foreach (var key in _rows.Keys)
            {
                if (!seen.Contains(key)) toRemove.Add(key);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                string id = toRemove[i];
                if (_tipRow is not null && string.Equals(_tipRow.Id, id, StringComparison.Ordinal))
                {
                    HideTip();
                }
                _rows.Remove(id);
                orderChanged = true;
            }
        }

        if (!orderChanged && nextOrder.Count != _orderedIds.Count)
        {
            orderChanged = true;
        }
        else if (!orderChanged)
        {
            for (int i = 0; i < nextOrder.Count; i++)
            {
                if (!string.Equals(nextOrder[i], _orderedIds[i], StringComparison.Ordinal))
                {
                    orderChanged = true;
                    break;
                }
            }
        }

        _orderedIds.Clear();
        _orderedIds.AddRange(nextOrder);

        // Refresh open tooltip in place if data updated underneath it
        if (_tipRow is { } tipRow && tipRow.BarEngine.ActiveIndex >= 0)
        {
            ShowTip(tipRow, tipRow.BarEngine.ActiveIndex, announce: false);
        }

        return orderChanged;
    }

    private RowState CreateRowState(string id, ProviderStatusItem item, ProviderStatusDayCell[] window)
    {
        var row = new RowState
        {
            Id = id,
            Item = item,
            Window = window,
            HeadEngine = new ProviderStatusRowHeadEngine(),
            BarEngine = new ProviderStatusUptimeBarEngine(_historyDays),
            IncidentEngine = new ProviderStatusIncidentEngine(),
        };

        row.BarEngine.ActiveChanged += (_, index, fromKeyboard) => OnBarActiveChanged(row, index, fromKeyboard);
        row.MeasureHead = ctx => row.HeadEngine.Measure(ctx.AvailableWidth);
        row.PaintHead = ctx => row.HeadEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons);
        row.MeasureBar = ctx => row.BarEngine.Measure(ctx.AvailableWidth);
        row.PaintBar = ctx => row.BarEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        row.MeasureIncident = ctx => row.IncidentEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, EffectiveMotionLevel);
        row.PaintIncident = ctx => row.IncidentEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        return row;
    }

    private void SyncRowElementAttributes(RowState row, ProviderStatusLabels labels, double? avg, bool isExpanded)
    {
        var item = row.Item;
        bool hasIncident = item.Incident is not null;
        bool showsLink = ShouldShowIncidentLink(item.Incident);

        if (row.RowHeadRef.Current is { } headEl)
        {
            string rowAria = hasIncident
                ? labels.IncidentRow(item.Name, labels.HealthText(item.Health), item.Incident!.Title)
                : item.Name + ", " + labels.HealthText(item.Health);
            headEl.SetAttributeOverride("aria-label", rowAria);
            headEl.SetAttributeOverride("aria-expanded", hasIncident && isExpanded ? "true" : "false");
            headEl.SetAttributeOverride("data-incident", hasIncident ? "true" : "false");
            headEl.SetAttributeOverride("role", hasIncident ? "button" : "listitem");
            headEl.SetStyleOverride("cursor", hasIncident ? "pointer" : "default");
            row.RowHeadRef.SetTabStop(hasIncident);
        }

        if (row.BarSurfaceRef.Current is { } barEl)
        {
            var (deg, outg) = ProviderStatusFormat.Counts(row.Window);
            string upText = ProviderStatusFormat.Uptime(avg, labels);
            barEl.SetAttributeOverride("aria-label", labels.ResolveBarName(item.Name, upText, deg, outg, _historyDays));
        }

        if (row.IncidentContainerRef.Current is { } incEl)
        {
            incEl.SetAttributeOverride("data-expanded", isExpanded ? "true" : "false");
            incEl.SetAttributeOverride("aria-hidden", isExpanded ? "false" : "true");
        }

        if (row.LinkRowRef.Current is { } linkRowEl)
        {
            PositionIncidentLink(linkRowEl);
            linkRowEl.SetStyleOverride("display", isExpanded && showsLink ? "flex" : "none");
        }

        if (row.LinkButtonRef.Current is { } linkBtnEl)
        {
            linkBtnEl.SetAttributeOverride("aria-label", labels.StatusPage);
        }
    }

    private void SyncHeader(bool instant)
    {
        var labels = EffectiveLabels;
        var providers = EffectiveProviders;
        var (op, deg, outg) = ProviderStatusFormat.Health(providers);
        string? error = DisplayedError;
        string summary = error
            ?? (_isLoading ? labels.Loading
                : providers.Count == 0 ? labels.NoProviders
                : labels.Summary(op, deg, outg));

        double ringFraction = _countdownTotal > 0.0 ? _countdownLeft / _countdownTotal : 0.0;
        string countdownText = FormatCountdownText();

        _headerEngine.Sync(
            _title,
            summary,
            hasError: error is not null,
            isLoading: _isLoading,
            isEmpty: providers.Count == 0,
            isChecking: _isChecking,
            canRefresh: CanRefresh,
            hasInterval: _countdownTotal > 0.0 && EffectiveInterval is not null,
            isNarrow: _isNarrow,
            operational: op,
            degraded: deg,
            outage: outg,
            ringFraction: ringFraction,
            countdownText: countdownText,
            checkingText: labels.Checking,
            motionLevel: EffectiveMotionLevel,
            instant: instant);

        if (_refreshButtonRef.Current is { } btnEl)
        {
            string name = _refreshError is not null ? labels.Retry : labels.CheckNow;
            btnEl.SetAttributeOverride("aria-label", name);
            btnEl.SetAttributeOverride("title", name);
        }

        InvalidateHeaderPaint();
    }

    private void SyncRootAttributes()
    {
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");
            rootEl.SetAttributeOverride("data-checking", _isChecking ? "true" : "false");
            rootEl.SetAttributeOverride("data-error", DisplayedError is not null ? "true" : "false");
            rootEl.SetAttributeOverride("data-loading", _isLoading ? "true" : "false");
            rootEl.SetAttributeOverride("data-simulated", UsesSample ? "true" : "false");
            rootEl.SetAttributeOverride("aria-label", _title);
        }
    }

    // ------------------------------------------------------------------ Countdown & clock

    private void RestartCountdown()
    {
        var interval = EffectiveInterval;
        if (!CanRefresh || interval is not { } wait || wait <= TimeSpan.Zero)
        {
            _countdownTotal = 0.0;
            _countdownLeft = 0.0;
            _countdownActive = false;
            _shownSeconds = -1;
            UpdateCountdownDisplay();
            return;
        }
        if (_refreshError is not null && wait > MaxRetryDelay)
        {
            wait = MaxRetryDelay;
        }
        _countdownTotal = wait.TotalSeconds;
        _countdownLeft = _countdownTotal;
        _countdownActive = true;
        _shownSeconds = -1;
        UpdateCountdownDisplay();
    }

    private string FormatCountdownText()
    {
        if (_countdownTotal <= 0.0)
        {
            return string.Empty;
        }
        int seconds = Math.Max(0, (int)Math.Ceiling(_countdownLeft - 1e-6));
        var labels = EffectiveLabels;
        return _refreshError is not null ? labels.RetryIn(seconds)
            : _isNarrow ? labels.NextCheckShort(seconds)
            : labels.NextCheck(seconds);
    }

    private void UpdateCountdownDisplay()
    {
        double fraction = _countdownTotal > 0.0 ? _countdownLeft / _countdownTotal : 0.0;
        int seconds = Math.Max(0, (int)Math.Ceiling(_countdownLeft - 1e-6));
        string text = seconds == _shownSeconds && _headerEngine.CountdownText.Length > 0
            ? _headerEngine.CountdownText
            : FormatCountdownText();
        _shownSeconds = seconds;
        _headerEngine.UpdateCountdown(fraction, text);
        InvalidateHeaderPaint();
    }

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        var motion = EffectiveMotionLevel;

        if (_countdownActive && !_isChecking && _autoPlay && _countdownTotal > 0.0)
        {
            return true;
        }
        if (_headerEngine.IsAnimating(motion)) return true;
        if (_refreshIconEngine.IsAnimating(motion)) return true;
        if (_skeletonEngine.IsPulsing(motion)) return true;
        if (_tooltipEngine.IsAnimating(motion)) return true;

        foreach (var row in _rows.Values)
        {
            if (row.HeadEngine.IsAnimating(motion)
                || row.BarEngine.IsRecoloring
                || row.IncidentEngine.IsAnimating)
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
        if (_timer is not null)
        {
            return;
        }
        if (Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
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
        if (!IsMounted)
        {
            _hasClock = false;
            return;
        }
        if (DemoViewport.Enabled && _onRefresh is null && (UsesSample || !_countdownActive) &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && UsesSample && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _timer))
        {
            _hasClock = false;
            return;
        }
        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        StepEngines(dt, EffectiveMotionLevel, advanceCountdown: _autoPlay);
        if (_timer is null && NeedsClock() && Root?.Clock is { } nextClock)
        {
            _timer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else if (_timer is null)
        {
            _hasClock = false;
        }
    }

    private void StepEngines(double dt, ArcMotionLevel motion, bool advanceCountdown)
    {
        if (advanceCountdown && _countdownActive && !_isChecking && _countdownTotal > 0.0)
        {
            _countdownLeft = Math.Max(0.0, _countdownLeft - dt);
            UpdateCountdownDisplay();
            if (_countdownLeft <= 0.0)
            {
                _ = CheckNow();
            }
        }

        if (_headerEngine.Step(dt, motion))
        {
            InvalidateHeaderPaint();
        }

        if (_refreshIconEngine.Step(dt, motion))
        {
            InvalidateRefreshIconPaint();
        }

        if (_skeletonEngine.Step(dt, motion))
        {
            (_skeletonSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_tooltipEngine.Step(dt, motion))
        {
            InvalidateTooltipPaint();
        }

        foreach (var row in _rows.Values)
        {
            if (row.HeadEngine.Step(dt, motion))
            {
                (row.HeadSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (row.BarEngine.IsRecoloring)
            {
                row.BarEngine.Step(dt);
                (row.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (row.IncidentEngine.IsAnimating)
            {
                row.IncidentEngine.Step(dt, motion, out bool heightChanged);
                if (row.IncidentSurfaceRef.Current is DrawingSurfaceElement incEl)
                {
                    if (heightChanged) incEl.InvalidateLayout();
                    incEl.InvalidatePaint();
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
            _refreshIconEngine.SetChecking(_isChecking, motion);
            foreach (var row in _rows.Values)
            {
                row.HeadEngine.Snap();
                row.BarEngine.SnapColors();
                row.IncidentEngine.Snap();
            }
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            _refreshIconEngine.SetChecking(_isChecking, motion);
            foreach (var row in _rows.Values)
            {
                row.HeadEngine.Snap();
                row.IncidentEngine.Snap();
            }
        }
        InvalidateAllSurfaces(relayoutIncident: true);
        UpdateClock();
    }

    // ------------------------------------------------------------------ Responsive narrow breakpoint & bar placement (0 DOM rebuilds)

    private void UpdateCardWidth(float width)
    {
        if (!(width > 0f)) return;
        _lastCardWidth = width;
        bool nextNarrow = width < NarrowWidth;
        if (nextNarrow == _isNarrow)
        {
            return;
        }
        _isNarrow = nextNarrow;
        if (CloudDashboard)
        {
            if (_refreshButtonRef.Current is { } refresh)
            {
                // Keep the larger touch target centered on the title without moving the summary.
                refresh.SetStyleOverride("width", _isNarrow ? "44px" : null);
                refresh.SetStyleOverride("height", _isNarrow ? "44px" : null);
                refresh.SetStyleOverride("margin-top", _isNarrow ? "-2px" : null);
                refresh.SetStyleOverride("margin-bottom", _isNarrow ? "12px" : null);
            }
            (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        HideTip();
        _shownSeconds = -1;
        _columnsEngine.Sync(EffectiveLabels, _isNarrow, _historyDays);
        _skeletonEngine.Sync(_providersProp is { Count: > 0 } k ? k.Count : 4, _isNarrow, _isLoading);

        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        foreach (var row in _rows.Values)
        {
            double? avg = ProviderStatusFormat.Average(row.Window);
            bool isExpanded = row.Item.Incident is not null && string.Equals(_expandedId, row.Id, StringComparison.Ordinal);
            row.BarEngine.IsNarrow = _isNarrow;
            row.HeadEngine.Apply(row.Item, avg, labels, _isNarrow, isExpanded, motion, instant: true);
            row.IncidentEngine.Sync(row.Item, labels, isExpanded, _isNarrow, motion, instant: true);
            if (row.LinkRowRef.Current is { } link) PositionIncidentLink(link);
            PositionBarSurface(row, width);
            (row.HeadSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            (row.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            (row.IncidentSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }

        (_columnsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_skeletonSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        SyncHeader(instant: true);
        SyncRootAttributes();
        InvalidateAllSurfaces(relayoutIncident: true);
    }

    private void PositionIncidentLink(Element link)
    {
        if (!CloudDashboard) return;
        link.SetStyleOverride("top", _isNarrow ? "auto" : "0px");
        link.SetStyleOverride("bottom", _isNarrow ? "18px" : "auto");
        link.SetStyleOverride("left", _isNarrow ? "40px" : "auto");
        link.SetStyleOverride("right", _isNarrow ? "auto" : "16px");
    }

    private ProviderStatusRowCells RowCells(float width)
        => CloudDashboard ? ProviderStatusRowLayout.Dashboard(width, _isNarrow) : ProviderStatusRowLayout.Compute(width, _isNarrow);

    private void PositionBarSurface(RowState row, float rowWidth)
    {
        if (row.BarSurfaceRef.Current is not { } barEl) return;
        var cells = RowCells(rowWidth);
        var b = cells.Bar;
        if (MathF.Abs(b.X - row.LastBarLeft) < 0.25f
            && MathF.Abs(b.Y - row.LastBarTop) < 0.25f
            && MathF.Abs(b.Width - row.LastBarWidth) < 0.25f
            && MathF.Abs(b.Height - row.LastBarHeight) < 0.25f)
        {
            return;
        }
        row.LastBarLeft = b.X;
        row.LastBarTop = b.Y;
        row.LastBarWidth = b.Width;
        row.LastBarHeight = b.Height;

        ReadOnlySpan<KeyValuePair<string, string>> overrides =
        [
            new("left", FormattableString.Invariant($"{b.X:0.##}px")),
            new("top", FormattableString.Invariant($"{b.Y:0.##}px")),
            new("width", FormattableString.Invariant($"{b.Width:0.##}px")),
            new("height", FormattableString.Invariant($"{b.Height:0.##}px")),
        ];
        barEl.SetStyleOverrides(overrides);
    }

    private static string FormatBarRectStyle(Rect b)
        => FormattableString.Invariant($"left:{b.X:0.##}px;top:{b.Y:0.##}px;width:{b.Width:0.##}px;height:{b.Height:0.##}px;");

    // ------------------------------------------------------------------ Interactions (zero DOM rebuilds!)

    private void OnRowToggle(RowState row)
    {
        if (row.Item.Incident is null)
        {
            return;
        }
        string? next = string.Equals(_expandedId, row.Id, StringComparison.Ordinal) ? null : row.Id;
        _expandedId = next;
        OnExpandedChanged?.Invoke(next);
        ExpandedChanged?.Invoke(this, new ProviderStatusExpandedEventArgs(next));

        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        foreach (var r in _rows.Values)
        {
            double? avg = ProviderStatusFormat.Average(r.Window);
            bool isExp = r.Item.Incident is not null && string.Equals(_expandedId, r.Id, StringComparison.Ordinal);
            r.HeadEngine.Apply(r.Item, avg, labels, _isNarrow, isExp, motion, instant: false);
            r.IncidentEngine.Sync(r.Item, labels, isExp, _isNarrow, motion, instant: false);
            SyncRowElementAttributes(r, labels, avg, isExp);
            (r.HeadSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (r.IncidentSurfaceRef.Current is DrawingSurfaceElement incEl)
            {
                incEl.InvalidateLayout();
                incEl.InvalidatePaint();
            }
        }
        UpdateClock();
    }

    private void OnRowLink(RowState row)
    {
        if (row.Item.Incident is not { } incident)
        {
            return;
        }
        _onIncidentOpened?.Invoke(row.Item, incident);
        var args = new ProviderStatusIncidentEventArgs(row.Item, incident)
        {
            Handled = _onIncidentOpened is not null,
        };
        _incidentOpened?.Invoke(this, args);
        if (args.Handled)
        {
            return;
        }
        if (UsesSample)
        {
            Announce(EffectiveLabels.Simulated);
        }
    }

    private void OnRowPointerHover(RowState row, bool hovered)
    {
        if (row.HeadEngine.SetHovered(hovered, EffectiveMotionLevel))
        {
            (row.HeadSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            UpdateClock();
        }
    }

    private void OnRowFocusChanged(RowState row, bool focused)
    {
        if (row.HeadEngine.SetFocused(focused))
        {
            (row.HeadSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnBarPointerMove(RowState row, PointerEvent e)
    {
        if (row.BarSurfaceRef.Current is not { } barEl) return;
        var rect = barEl.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        if (row.BarEngine.OnPointerMove(local, rect.Width, (e.Buttons & PointerButtons.Left) != 0))
        {
            (barEl as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnBarPointerDown(RowState row, PointerEvent e)
    {
        e.StopPropagation();
        if (row.BarSurfaceRef.Current is not { } barEl) return;
        var rect = barEl.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        if (row.BarEngine.OnPointerDown(local, rect.Width))
        {
            (barEl as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnBarPointerLeave(RowState row)
    {
        if (row.BarEngine.OnPointerLeave())
        {
            (row.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnBarFocus(RowState row)
    {
        row.BarEngine.OnFocus();
        (row.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void OnBarBlur(RowState row)
    {
        row.BarEngine.OnBlur();
        (row.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void OnBarKeyDown(RowState row, KeyEvent e)
    {
        if (row.BarEngine.OnKeyDown(e.Key))
        {
            e.PreventDefault();
            e.StopPropagation();
            (row.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnBarActiveChanged(RowState row, int index, bool fromKeyboard)
    {
        if (index < 0)
        {
            if (ReferenceEquals(row, _tipRow))
            {
                HideTip();
            }
            return;
        }
        if (_tipRow is { } other && !ReferenceEquals(other, row) && other.BarEngine.ActiveIndex >= 0)
        {
            other.BarEngine.SetActive(-1, fromKeyboard: false);
            (other.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        ShowTip(row, index, announce: fromKeyboard);
    }

    private void ShowTip(RowState row, int index, bool announce)
    {
        var cells = row.BarEngine.Cells;
        if (index < 0 || index >= cells.Length) return;

        var cell = cells[index];
        bool isToday = index == cells.Length - 1;
        Rect tickLocal = row.BarEngine.TickRect(index);
        Rect anchorInCard = tickLocal;

        if (_rootRef.Current is { } rootEl && row.BarSurfaceRef.Current is { } barEl)
        {
            var rootRect = rootEl.GetBoundingClientRect();
            var barRect = barEl.GetBoundingClientRect();
            if (rootRect.IsFinite && barRect.IsFinite)
            {
                anchorInCard = new Rect(
                    (barRect.X - rootRect.X) + tickLocal.X,
                    (barRect.Y - rootRect.Y) + tickLocal.Y,
                    tickLocal.Width,
                    tickLocal.Height);
            }
        }

        _tipRow = row;
        var labels = EffectiveLabels;
        _tooltipEngine.Show(cell, isToday, anchorInCard, labels, EffectiveMotionLevel);
        InvalidateTooltipPaint();
        UpdateClock();

        if (announce)
        {
            string dateText = cell.FormatDate(isToday, labels);
            string uptime = cell.Uptime is { } u ? labels.DayUptime(labels.Percent(u)) : labels.NoData;
            string health = cell.Health is { } h ? labels.HealthText(h) : labels.NoData;
            Announce(labels.Day(dateText, health, uptime, cell.Note));
        }
    }

    private void HideTip()
    {
        _tipRow = null;
        if (_tooltipEngine.Hide())
        {
            InvalidateTooltipPaint();
        }
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    // ------------------------------------------------------------------ Paint delegates & invalidation

    private void PaintHeaderSurface(DrawingSurfacePaintContext ctx)
    {
        _headerEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            EffectiveMotionLevel,
            _icons);
    }

    private void PaintRefreshIconSurface(DrawingSurfacePaintContext ctx)
    {
        _refreshIconEngine.Paint(
            ctx.DrawingContext,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            EffectiveMotionLevel,
            _icons);
    }

    private void PaintColumnsSurface(DrawingSurfacePaintContext ctx)
    {
        _columnsEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens());
    }

    private void PaintSkeletonSurface(DrawingSurfacePaintContext ctx)
    {
        _skeletonEngine.Paint(
            ctx.DrawingContext,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            EffectiveMotionLevel);
    }

    private void PaintTooltipSurface(DrawingSurfacePaintContext ctx)
    {
        _tooltipEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            _icons);
    }

    private void InvalidateHeaderPaint() => (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateRefreshIconPaint() => (_refreshIconSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateTooltipPaint() => (_tooltipSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces(bool relayoutIncident = false)
    {
        InvalidateHeaderPaint();
        InvalidateRefreshIconPaint();
        (_columnsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_skeletonSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        InvalidateTooltipPaint();
        foreach (var row in _rows.Values)
        {
            (row.HeadSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (row.BarSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (row.IncidentSurfaceRef.Current is DrawingSurfaceElement incEl)
            {
                if (relayoutIncident) incEl.InvalidateLayout();
                incEl.InvalidatePaint();
            }
        }
    }
}
