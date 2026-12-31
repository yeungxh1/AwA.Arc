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
/// Realtime visitors analytics card (1:1 port of official <c>TKCode.Arc.LiveVisitors</c>) built on retained
/// <see cref="DrawingSurface"/> layers and a pre-baked static world-map <see cref="DisplayList"/> driven by a single
/// <see cref="UIClock"/> loop with zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Pulsing live status dot (1.6 s ring up to 2.6×) with 160 ms reserved-width crossfading status word and accessible pause toggle (<c>aria-pressed</c>).</item>
///   <item>Place-value-keyed rolling odometer visitor counter (36 px display medium, 280 ms CSS <c>ease-out</c>) with pluralized trailing label or connecting placeholder.</item>
///   <item>Pre-baked 90×34 Natural Earth dotted world map (<see cref="DisplayList"/> cached across frames; rebuilt only on resize/theme change) with arrival pings, 900 ms expanding rings, 2 s conversion city pill label, and hover highlight.</item>
///   <item>Responsive side-by-side / stacked (below 520 px) <c>Top pages</c> (280 ms eased width bars + 0.28 s bounce-free slide spring + hover highlight) and <c>Signups and upgrades</c> (country code chip, city, live-aging relative times).</item>
/// </list>
/// </summary>
public sealed partial class LiveVisitors : Component
{
    /// <summary>How long a pushed arrival stays on the map (seconds).</summary>
    internal const double PushedVisitorLifetime = 6.0;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> HeaderSurfaceRef = new();
        public readonly Ref<Element> PauseButtonRef = new();
        public readonly Ref<Element> CountSurfaceRef = new();
        public readonly Ref<Element> MapSurfaceRef = new();
        public readonly Ref<Element> PagesSurfaceRef = new();
        public readonly Ref<Element> EventsSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly LiveVisitorsHeaderEngine Header = new();
        public readonly LiveVisitorsCountEngine Count = new();
        public readonly LiveVisitorsMapEngine Map = new();
        public readonly LiveVisitorsPageListEngine Pages = new();
        public readonly LiveVisitorsEventListEngine Events = new();

        public readonly List<(LiveVisitorsPing Ping, double Born)> PushedVisitors = [];
        public readonly List<LiveVisitorsEvent> PushedEvents = [];
        public readonly List<string> Announcements = [];

        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureHeader = null!;
        public Action<DrawingSurfacePaintContext> PaintHeader = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureCount = null!;
        public Action<DrawingSurfacePaintContext> PaintCount = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureMap = null!;
        public Action<DrawingSurfacePaintContext> PaintMap = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasurePages = null!;
        public Action<DrawingSurfacePaintContext> PaintPages = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureEvents = null!;
        public Action<DrawingSurfacePaintContext> PaintEvents = null!;
    }

    private static readonly Func<DrawingSurfaceMeasureContext, Size> s_measureCount =
        static ctx => LiveVisitorsCountEngine.Measure(new Size(ctx.AvailableWidth, ctx.AvailableHeight));
    private static readonly Func<DrawingSurfaceMeasureContext, Size> s_measureMap =
        static ctx => LiveVisitorsMapEngine.Measure(new Size(ctx.AvailableWidth, ctx.AvailableHeight));

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.Pages.Capacity = _maxPages;
        rt.Events.Capacity = _maxEvents;
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = HandleThemeChanged;
        rt.MeasureHeader = ctx => rt.Header.Measure(ctx.TextEngine, EffectiveLabels);
        rt.PaintHeader = PaintHeaderSurface;
        rt.MeasureCount = s_measureCount;
        rt.PaintCount = PaintCountSurface;
        rt.MeasureMap = s_measureMap;
        rt.PaintMap = PaintMapSurface;
        rt.MeasurePages = ctx => rt.Pages.Measure(new Size(ctx.AvailableWidth, ctx.AvailableHeight));
        rt.PaintPages = PaintPagesSurface;
        rt.MeasureEvents = ctx => rt.Events.Measure(new Size(ctx.AvailableWidth, ctx.AvailableHeight));
        rt.PaintEvents = PaintEventsSurface;
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _headerSurfaceRef => Rt.HeaderSurfaceRef;
    private Ref<Element> _pauseButtonRef => Rt.PauseButtonRef;
    private Ref<Element> _countSurfaceRef => Rt.CountSurfaceRef;
    private Ref<Element> _mapSurfaceRef => Rt.MapSurfaceRef;
    private Ref<Element> _pagesSurfaceRef => Rt.PagesSurfaceRef;
    private Ref<Element> _eventsSurfaceRef => Rt.EventsSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private LiveVisitorsHeaderEngine _header => Rt.Header;
    private LiveVisitorsCountEngine _count => Rt.Count;
    private LiveVisitorsMapEngine _map => Rt.Map;
    private LiveVisitorsPageListEngine _pages => Rt.Pages;
    private LiveVisitorsEventListEngine _events => Rt.Events;

    private List<(LiveVisitorsPing Ping, double Born)> _pushedVisitors => Rt.PushedVisitors;
    private List<LiveVisitorsEvent> _pushedEvents => Rt.PushedEvents;
    private List<string> _announcements => Rt.Announcements;

    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Func<DrawingSurfaceMeasureContext, Size> _measureHeader => Rt.MeasureHeader;
    private Action<DrawingSurfacePaintContext> _paintHeader => Rt.PaintHeader;
    private Func<DrawingSurfaceMeasureContext, Size> _measureCount => Rt.MeasureCount;
    private Action<DrawingSurfacePaintContext> _paintCount => Rt.PaintCount;
    private Func<DrawingSurfaceMeasureContext, Size> _measureMap => Rt.MeasureMap;
    private Action<DrawingSurfacePaintContext> _paintMap => Rt.PaintMap;
    private Func<DrawingSurfaceMeasureContext, Size> _measurePages => Rt.MeasurePages;
    private Action<DrawingSurfacePaintContext> _paintPages => Rt.PaintPages;
    private Func<DrawingSurfaceMeasureContext, Size> _measureEvents => Rt.MeasureEvents;
    private Action<DrawingSurfacePaintContext> _paintEvents => Rt.PaintEvents;

    // Backing fields for live/controlled properties
    private int? _countProp;
    private IReadOnlyList<LiveVisitorsPage>? _pagesProp;
    private IReadOnlyList<LiveVisitorsPing>? _visitorsProp;
    private IReadOnlyList<LiveVisitorsEvent>? _eventsProp;
    private LiveVisitorsConnection _connection = LiveVisitorsConnection.Live;
    private bool _isPaused;
    private bool _isPauseVisible = true;
    private bool _autoPlay = true;
    private int _maxPages = 4;
    private int _maxEvents = 4;
    private LiveVisitorsSimulation? _simulation;
    private bool _simulationExplicit;
    private LiveVisitorsSimulation? _defaultSimulation;
    private LiveVisitorsLabels? _labels;
    private ArcMotionLevel? _motionLevelOverride;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _shown;
    private bool _announcedSimulation;
    private bool _isNarrow;
    private double _time;
    private double _sinceTimes;
    private int _serial;
    private int _buildCount;
    private string _lastAnnouncement = string.Empty;

    public LiveVisitors()
    {
    }

    private int? _analyticsSeed;
    private bool Analytics { get; set; }
    private ArcDesignTokens Palette => Analytics ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    private static readonly LiveVisitorsLabels s_analyticsLabels = new()
    {
        People = static count => count == 1 ? "person online" : "people online",
        EventsHeading = "Just now",
    };

    /// <summary>A self-playing dashboard with a live status badge, flagged arrivals and ranked page traffic.
    /// Pass a seed to play the same arrivals again.</summary>
    public static LiveVisitors CreateAnalytics(int? seed = null) => new()
    {
        Analytics = true,
        _analyticsSeed = seed,
        Labels = s_analyticsLabels,
    };

    private LiveVisitorsSimulation CreateStream()
    {
        if (!Analytics) return LiveVisitorsSimulation.CreateDefault(7, () => Now());
        // Use the same clock for the stream and relative labels. A paused card must not age.
        DateTimeOffset start = DateTimeOffset.UtcNow;
        Now = () => start.AddSeconds(_time);
        return LiveVisitorsSimulation.CreateAnalytics(_analyticsSeed ?? Random.Shared.Next(), () => Now());
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not LiveVisitors o) return false;
        return Analytics == o.Analytics && _analyticsSeed == o._analyticsSeed
            && _countProp == o._countProp
            && ReferenceEquals(_pagesProp, o._pagesProp)
            && ReferenceEquals(_visitorsProp, o._visitorsProp)
            && ReferenceEquals(_eventsProp, o._eventsProp)
            && _connection == o._connection
            && _isPaused == o._isPaused
            && _isPauseVisible == o._isPauseVisible
            && _autoPlay == o._autoPlay
            && _maxPages == o._maxPages
            && _maxEvents == o._maxEvents
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || ReferenceEquals(_simulation, o._simulation))
            && ReferenceEquals(_labels, o._labels)
            && _motionLevelOverride == o._motionLevelOverride
            && Equals(OnPausedChanged, o.OnPausedChanged)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (LiveVisitors)other;
        if (Analytics != o.Analytics || _analyticsSeed != o._analyticsSeed)
        {
            Analytics = o.Analytics;
            _analyticsSeed = o._analyticsSeed;
            _defaultSimulation = null;
            _time = 0;
            Now = static () => DateTimeOffset.UtcNow;
            _shown = false;
            _rt?.Map.Clear();
        }
        Count = o._countProp;
        Pages = o._pagesProp;
        Visitors = o._visitorsProp;
        Events = o._eventsProp;
        Connection = o._connection;
        IsPaused = o._isPaused;
        IsPauseVisible = o._isPauseVisible;
        AutoPlay = o._autoPlay;
        MaxPages = o._maxPages;
        MaxEvents = o._maxEvents;
        if (o._simulationExplicit)
        {
            Simulation = o._simulation;
        }
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
            if (IsMounted) OnDataPropertyChanged();
        }
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels;
        MotionLevelOverride = o._motionLevelOverride;
        OnPausedChanged = o.OnPausedChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API

    /// <summary>Explicit live visitor count; leave null to play <see cref="Simulation"/>. Once set, app data wins over simulation.</summary>
    public int? Count
    {
        get => _countProp;
        set
        {
            if (_countProp == value) return;
            _countProp = value;
            if (IsMounted) OnDataPropertyChanged();
        }
    }

    /// <summary>Explicit top active pages (sorted busiest first, ties by path).</summary>
    public IReadOnlyList<LiveVisitorsPage>? Pages
    {
        get => _pagesProp;
        set
        {
            if (ReferenceEquals(_pagesProp, value)) return;
            _pagesProp = value;
            if (IsMounted) OnDataPropertyChanged();
        }
    }

    /// <summary>Explicit map visitor pings (rolling window of recent arrivals).</summary>
    public IReadOnlyList<LiveVisitorsPing>? Visitors
    {
        get => _visitorsProp;
        set
        {
            if (ReferenceEquals(_visitorsProp, value)) return;
            _visitorsProp = value;
            if (IsMounted) OnDataPropertyChanged();
        }
    }

    /// <summary>Explicit conversion ticker events (newest first).</summary>
    public IReadOnlyList<LiveVisitorsEvent>? Events
    {
        get => _eventsProp;
        set
        {
            if (ReferenceEquals(_eventsProp, value)) return;
            _eventsProp = value;
            if (IsMounted) OnDataPropertyChanged();
        }
    }

    /// <summary>Feed connection health state (<see cref="LiveVisitorsConnection.Live"/> / <see cref="LiveVisitorsConnection.Connected"/>, Connecting, Reconnecting, Offline).</summary>
    public LiveVisitorsConnection Connection
    {
        get => _connection;
        set
        {
            if (_connection == value) return;
            _connection = value;
            if (IsMounted) OnDataPropertyChanged();
        }
    }

    /// <summary>Whether updates are paused. While paused the card holds its last snapshot and stops its clock.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value) return;
            SetPausedInternal(value, fromUser: false);
        }
    }

    /// <summary>Shows the Pause/Resume toggle button.</summary>
    public bool IsPauseVisible
    {
        get => _isPauseVisible;
        set
        {
            if (_isPauseVisible == value) return;
            _isPauseVisible = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Automatically plays the simulation/loop when mounted (default true).</summary>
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

    /// <summary>How many pages to list (1..12, default 4).</summary>
    public int MaxPages
    {
        get => _maxPages;
        set
        {
            int clamped = Math.Clamp(value, 1, 12);
            if (_maxPages == clamped) return;
            _maxPages = clamped;
            if (_rt is not null) _rt.Pages.Capacity = clamped;
            if (IsMounted)
            {
                Refresh(instant: false);
                (_pagesSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            }
        }
    }

    /// <summary>How many conversions to list (1..12, default 4).</summary>
    public int MaxEvents
    {
        get => _maxEvents;
        set
        {
            int clamped = Math.Clamp(value, 1, 12);
            if (_maxEvents == clamped) return;
            _maxEvents = clamped;
            if (_rt is not null) _rt.Events.Capacity = clamped;
            if (IsMounted)
            {
                Refresh(instant: false);
                (_eventsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            }
        }
    }

    /// <summary>
    /// Simulated visitors stream played while <see cref="Count"/> is <see langword="null"/>. Defaults to
    /// <see cref="LiveVisitorsSimulation.CreateDefault"/>; set explicitly to <see langword="null"/> for an empty
    /// card ("No data" + placeholders).
    /// </summary>
    public LiveVisitorsSimulation? Simulation
    {
        get => _simulationExplicit ? _simulation : (_defaultSimulation ??= CreateStream());
        set
        {
            if (_simulationExplicit && ReferenceEquals(_simulation, value)) return;
            _simulationExplicit = true;
            _simulation = value;
            if (IsMounted) OnDataPropertyChanged();
        }
    }

    /// <summary>Every word the card shows or says; null uses the active localization catalogs.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public LiveVisitorsLabels Labels
    {
        get => _labels ?? LiveVisitorsLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted)
            {
                Refresh(instant: false);
                (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
                Invalidate();
            }
        }
    }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                HandleMotionChanged();
            }
        }
    }

    /// <summary>Invoked when the user toggles pause via the Pause/Resume button.</summary>
    public Action<bool>? OnPausedChanged { get; set; }

    /// <summary>Raised when the user toggles pause via the Pause/Resume button.</summary>
    public event EventHandler<LiveVisitorsPausedChangedEventArgs>? PausedChanged;

    /// <summary>Invoked when the component mounts so callers can inspect or drive it programmatically.</summary>
    public Action<LiveVisitors>? OnReady { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Read-only state & inspection

    /// <summary>Whether the card plays its <see cref="Simulation"/> (no <see cref="Count"/> was set, and a simulation is active).</summary>
    public bool IsSimulated => _countProp is null && EffectiveSimulation is not null;

    /// <summary>Whether the card has nothing to show (no <see cref="Count"/> and no simulation).</summary>
    public bool IsEmpty => _countProp is null && EffectiveSimulation is null;

    /// <summary>The status word currently displayed.</summary>
    public string DisplayedStatus => _isPaused
        ? EffectiveLabels.Paused
        : IsEmpty
            ? EffectiveLabels.NoData
            : _connection switch
            {
                LiveVisitorsConnection.Connecting => EffectiveLabels.Connecting,
                LiveVisitorsConnection.Reconnecting => EffectiveLabels.Reconnecting,
                LiveVisitorsConnection.Offline => EffectiveLabels.Offline,
                _ => EffectiveLabels.Live,
            };

    /// <summary>The visitor count currently represented by the data source.</summary>
    public int DisplayedCount => Math.Max(0, IsSimulated ? EffectiveSimulation!.Count : _countProp ?? 0);

    /// <summary>Whether the card is currently in its narrow stacked layout (&lt; 520 px).</summary>
    public bool IsNarrow => _isNarrow;

    /// <summary>Polite live-region announcement history.</summary>
    public IReadOnlyList<string> AnnouncementHistory => _announcements;

    /// <summary>Most recent polite live-region announcement text.</summary>
    public string LastAnnouncement => _lastAnnouncement;

    /// <summary>Number of times <see cref="Build"/> has executed (strictly constant across animation frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>True when the internal <see cref="UIClock"/> loop has an active scheduled timer.</summary>
    public bool IsLoopActive => _timer is not null;

    // Internal test inspection hooks (1:1 with TKCode.Arc.LiveVisitors)
    internal Func<DateTimeOffset> Now { get; set; } = static () => DateTimeOffset.UtcNow;
    internal LiveVisitorsHeaderEngine HeaderEngine => _header;
    internal LiveVisitorsCountEngine CountEngine => _count;
    internal LiveVisitorsMapEngine MapEngine => _map;
    internal LiveVisitorsPageListEngine PagesEngine => _pages;
    internal LiveVisitorsEventListEngine EventsEngine => _events;
    internal bool IsClockActive => WantsDataClock();

    // ------------------------------------------------------------------ Public imperative push API

    /// <summary>
    /// Adds one arrival to the map. It pings in now and fades out after six seconds, alongside the arrivals in
    /// <see cref="Visitors"/>. An empty id gets one of its own.
    /// </summary>
    public void PushVisitor(LiveVisitorsPing ping)
    {
        ArgumentNullException.ThrowIfNull(ping);
        if (string.IsNullOrEmpty(ping.Id))
        {
            ping.Id = "pushed-" + (++_serial).ToString(CultureInfo.InvariantCulture);
        }
        for (int i = _pushedVisitors.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_pushedVisitors[i].Ping.Id, ping.Id, StringComparison.Ordinal))
            {
                _pushedVisitors.RemoveAt(i);
            }
        }
        _pushedVisitors.Add((ping, _time));
        Refresh(instant: false);
        UpdateClock();
    }

    /// <summary>Adds one arrival at a latitude and longitude to the map; it fades out after six seconds.</summary>
    public void PushVisitor(double latitude, double longitude, LiveVisitorsPingKind kind = LiveVisitorsPingKind.Visit)
        => PushVisitor(new LiveVisitorsPing(string.Empty, latitude, longitude, kind));

    /// <summary>
    /// Adds one conversion to the ticker, alongside those in <see cref="Events"/>. With coordinates it also pings
    /// on the map with a stronger ring and labels its city for 2 s.
    /// </summary>
    public void PushEvent(LiveVisitorsEvent conversion)
    {
        ArgumentNullException.ThrowIfNull(conversion);
        if (string.IsNullOrEmpty(conversion.Id))
        {
            conversion.Id = "pushed-" + (++_serial).ToString(CultureInfo.InvariantCulture);
        }
        for (int i = _pushedEvents.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_pushedEvents[i].Id, conversion.Id, StringComparison.Ordinal))
            {
                _pushedEvents.RemoveAt(i);
            }
        }
        _pushedEvents.Insert(0, conversion);
        if (_pushedEvents.Count > 24)
        {
            _pushedEvents.RemoveAt(_pushedEvents.Count - 1);
        }
        if (conversion.Latitude is { } lat && conversion.Longitude is { } lon)
        {
            var ping = new LiveVisitorsPing(conversion.Id, lat, lon, LiveVisitorsPingKind.Event)
            {
                City = conversion.City,
            };
            _pushedVisitors.Add((ping, _time));
        }
        Refresh(instant: false);
        UpdateClock();
    }

    /// <summary>Toggles paused state as if the user clicked the Pause/Resume button.</summary>
    public void TogglePaused() => SetPausedInternal(!_isPaused, fromUser: true);

    /// <summary>Deterministically advances the card's clock by <paramref name="seconds"/> (tests and previews).</summary>
    internal void Advance(double seconds)
    {
        if (seconds <= 0.0) return;
        const double maxStep = 0.125; // Exact in both IEEE 754 binary64 (2^-3) and TimeSpan ticks (125 ms)
        double left = seconds;
        while (left > 1e-9)
        {
            double step = Math.Min(maxStep, left);
            StepSimulationAndAnimations(step);
            left -= step;
        }
    }

    /// <summary>The pages the card lists: busiest first (ties by path), at most <see cref="MaxPages"/>.</summary>
    internal IReadOnlyList<LiveVisitorsPage> DisplayedPages()
    {
        var source = IsSimulated ? EffectiveSimulation!.Pages : _pagesProp;
        if (source is null || source.Count == 0)
        {
            return [];
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pages = new List<LiveVisitorsPage>(source.Count);
        for (int i = 0; i < source.Count; i++)
        {
            var page = source[i];
            if (page is not null && page.Visitors > 0 && seen.Add(page.Path ?? string.Empty))
            {
                pages.Add(page);
            }
        }
        pages.Sort(static (a, b) =>
            b.Visitors != a.Visitors ? b.Visitors.CompareTo(a.Visitors) : string.CompareOrdinal(a.Path, b.Path));
        return pages.Count > _maxPages ? pages.GetRange(0, _maxPages) : pages;
    }

    /// <summary>The conversions the card lists: newest first, each id once, at most <see cref="MaxEvents"/>.</summary>
    internal IReadOnlyList<LiveVisitorsEvent> DisplayedEvents()
    {
        var source = IsSimulated ? EffectiveSimulation!.Events : _eventsProp;
        int cap = _pushedEvents.Count + (source?.Count ?? 0);
        if (cap == 0)
        {
            return [];
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ordered = new List<(LiveVisitorsEvent Ev, int Order)>(cap);
        int order = 0;

        for (int i = 0; i < _pushedEvents.Count; i++)
        {
            var ev = _pushedEvents[i];
            if (ev is not null && seen.Add(ev.Id ?? string.Empty))
            {
                ordered.Add((ev, order++));
            }
        }
        if (source is not null)
        {
            for (int i = 0; i < source.Count; i++)
            {
                var ev = source[i];
                if (ev is not null && seen.Add(ev.Id ?? string.Empty))
                {
                    ordered.Add((ev, order++));
                }
            }
        }

        ordered.Sort(static (a, b) =>
        {
            int cmp = b.Ev.At.CompareTo(a.Ev.At);
            return cmp != 0 ? cmp : a.Order.CompareTo(b.Order);
        });

        int take = Math.Min(_maxEvents, ordered.Count);
        var result = new LiveVisitorsEvent[take];
        for (int i = 0; i < take; i++)
        {
            result[i] = ordered[i].Ev;
        }
        return result;
    }

    /// <summary>The arrivals on the map: passed or simulated plus pushed arrivals from the last six seconds.</summary>
    internal IReadOnlyList<LiveVisitorsPing> DisplayedVisitors()
    {
        var source = IsSimulated ? EffectiveSimulation!.Visitors : _visitorsProp;
        int count = (source?.Count ?? 0) + _pushedVisitors.Count;
        if (count == 0)
        {
            return [];
        }
        var pings = new List<LiveVisitorsPing>(count);
        if (source is not null)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] is { } p) pings.Add(p);
            }
        }
        for (int i = 0; i < _pushedVisitors.Count; i++)
        {
            pings.Add(_pushedVisitors[i].Ping);
        }
        return pings;
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        _pages.Capacity = _maxPages;
        _events.Capacity = _maxEvents;
        Refresh(instant: true);

        if (IsSimulated && !_announcedSimulation)
        {
            _announcedSimulation = true;
            Announce(EffectiveLabels.SimulatedAnnouncement);
        }

        SyncRootAttributes();
        UpdateClock();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopClock();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? LiveVisitorsLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var labels = EffectiveLabels;
        _header.Analytics = _count.Analytics = _map.Analytics = _pages.Analytics = _events.Analytics = Analytics;
        _pages.Capacity = _maxPages;
        _events.Capacity = _maxEvents;
        if (!_shown)
        {
            Refresh(instant: true);
        }
        else
        {
            Refresh(instant: false);
        }

        // 1. Header: retained pulsing dot + crossfading status word on left; Pause/Resume toggle on right
        var headerStatusSurface = new DrawingSurface(_paintHeader)
        {
            Ref = _headerSurfaceRef,
            Measure = _measureHeader,
            ClipToBounds = false,
            Role = Role.Status,
            AriaLabel = DisplayedStatus,
            Class = "block shrink-0 select-none",
        };
        headerStatusSurface.Attributes["data-slot"] = "arc-live-visitors-status";
        headerStatusSurface.Attributes["data-status"] = DisplayedStatus;

        string pauseLabel = _isPaused ? labels.Resume : labels.Pause;
        var pauseBtn = new UIButton
        {
            Ref = _pauseButtonRef,
            AriaLabel = pauseLabel,
            Class = (Analytics ? "h-8 w-8 rounded-[12px]" : "h-7 w-7 rounded-[8px]") +
                " inline-flex items-center justify-center bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground active:bg-control-track transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => TogglePaused(),
            Children =
            [
                ArcSpecialAiParts.Glyph(_isPaused ? ArcIcons.Play : ArcIcons.Pause, "size-3.5 shrink-0 pointer-events-none"),
            ],
        };
        pauseBtn.Attributes["type"] = "button";
        pauseBtn.Attributes["title"] = pauseLabel;
        pauseBtn.Attributes["aria-pressed"] = _isPaused ? "true" : "false";
        pauseBtn.Attributes["data-slot"] = "arc-live-visitors-pause";

        var headerChildren = new NodeList(2) { headerStatusSurface };
        if (Analytics)
        {
            headerChildren.Add(new Div { Class = "flex-1" });
            if (IsSimulated) headerChildren.Add(new UIText("Sample data") { Class = "truncate text-xs text-muted" });
        }
        if (_isPauseVisible)
        {
            headerChildren.Add(pauseBtn);
        }

        var headerRow = new Div
        {
            Class = Analytics ? "flex h-5 items-center gap-2" : "flex h-7 items-center justify-between gap-2",
            Children = headerChildren,
        };
        headerRow.Attributes["data-slot"] = "arc-live-visitors-header";

        // 2. Count row: retained 36px rolling odometer + trailing people label (or Connecting placeholder)
        var countSurface = new DrawingSurface(_paintCount)
        {
            Ref = _countSurfaceRef,
            Measure = Analytics ? static ctx => new Size(ctx.AvailableWidth, 25f) : _measureCount,
            ClipToBounds = false,
            Role = Role.Status,
            AriaLabel = ComposeCountAccessibleName(),
            Class = "block w-full select-none",
        };
        countSurface.Attributes["data-slot"] = "arc-live-visitors-count";

        // 3. World map: retained pre-baked Natural Earth DisplayList + live pulsing pings & 2s city pill
        var mapSurface = new DrawingSurface(_paintMap)
        {
            Ref = _mapSurfaceRef,
            Measure = Analytics ? LiveVisitorsMapEngine.MeasureAnalytics : _measureMap,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = labels.Title,
            Class = "block w-full select-none",
            OnPointerMove = OnMapPointerMove,
            OnPointerLeave = OnMapPointerLeave,
            OnContentBoxChanged = (box, _) =>
            {
                float cardW = _rootRef.Current is { } r && r.BoundingRect.IsFinite && r.BoundingRect.Width > 0f
                    ? r.BoundingRect.Width
                    : box.Width + (_isNarrow ? 32f : 40f);
                UpdateNarrow(cardW);
            },
        };
        mapSurface.Attributes["data-slot"] = "arc-live-visitors-map";

        // 4. Bottom two lists (Top pages + Signups and upgrades): side-by-side >= 520px, stacked < 520px
        var pagesSurface = new DrawingSurface(_paintPages)
        {
            Ref = _pagesSurfaceRef,
            Measure = _measurePages,
            ClipToBounds = true,
            Role = Role.List,
            AriaLabel = labels.PagesHeading,
            Class = "block w-full select-none",
            OnPointerMove = OnPagesPointerMove,
            OnPointerLeave = OnPagesPointerLeave,
        };
        pagesSurface.Attributes["data-slot"] = "arc-live-visitors-pages";

        Node ColumnTitle(string label, string caption) => Analytics
            ? new Div
            {
                Class = "flex h-5 items-center justify-between gap-2 px-2.5",
                Children =
                [
                    new UIText(label) { Class = "truncate text-[13px] font-medium" },
                    new UIText(caption) { Class = "truncate text-xs text-muted" },
                ],
            }
            : new UIText(label) { Class = "truncate text-xs font-medium text-muted" };

        var pagesCol = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col gap-2",
            Children =
            [
                ColumnTitle(labels.PagesHeading, "Visitors"),
                pagesSurface,
            ],
        };

        var eventsSurface = new DrawingSurface(_paintEvents)
        {
            Ref = _eventsSurfaceRef,
            Measure = _measureEvents,
            ClipToBounds = true,
            Role = Role.List,
            AriaLabel = labels.EventsHeading,
            Class = "block w-full select-none",
            OnPointerMove = OnEventsPointerMove,
            OnPointerLeave = OnEventsPointerLeave,
        };
        eventsSurface.Attributes["data-slot"] = "arc-live-visitors-events";

        var eventsCol = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col gap-2",
            Children =
            [
                ColumnTitle(labels.EventsHeading, "Activity"),
                eventsSurface,
            ],
        };

        var columnsHost = new Div
        {
            Class = _isNarrow
                ? "flex w-full flex-col gap-4"
                : "grid w-full grid-cols-2 gap-6",
            Children = [pagesCol, eventsCol],
        };
        columnsHost.Attributes["data-slot"] = "arc-live-visitors-columns";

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
        announcer.Attributes["data-slot"] = "arc-live-visitors-announcer";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = labels.Title,
            Children =
            [
                headerRow,
                countSurface,
                mapSurface,
                columnsHost,
                announcer,
            ],
        };
        root.Attributes["data-connection"] = ConnectionKey(_connection);
        root.Attributes["data-paused"] = _isPaused ? "true" : "false";
        root.Attributes["data-simulated"] = IsSimulated ? "true" : "false";
        root.Attributes["data-empty"] = IsEmpty ? "true" : "false";
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";

        if (Analytics)
        {
            mapSurface.Attributes["aria-hidden"] = "true";
            countSurface.Attributes["aria-live"] = "off";
            columnsHost.Class += _isNarrow
                ? " border-t border-border-subtle px-1.5 py-3"
                : " border-t border-border-subtle px-2.5 py-4";
            root.Children =
            [
                new Div
                {
                    Class = _isNarrow ? "flex flex-col gap-3 px-4 pt-4 pb-3" : "flex flex-col gap-4 px-5 pt-5 pb-4",
                    Children = [new Div { Class = "flex flex-col gap-1", Children = [headerRow, countSurface] }, mapSurface],
                },
                columnsHost,
                announcer,
            ];
            return ArcSpecialAiParts.Style(root, "arc-live-visitors",
                "flex w-full max-w-[640px] flex-col rounded-[20px] border border-border bg-surface text-foreground", Class, Rest);
        }

        string cardPadding = _isNarrow ? "p-4" : "p-5";
        return ArcSpecialAiParts.Style(
            root,
            "arc-live-visitors",
            ArcSpecialAiParts.Cn(
                "flex w-full max-w-[640px] flex-col gap-4 rounded-[20px] border border-border bg-surface text-foreground shadow-resting",
                cardPadding),
            Class,
            Rest);
    }

    // ------------------------------------------------------------------ State & sync

    private LiveVisitorsSimulation? EffectiveSimulation => Simulation;

    private LiveVisitorsLabels EffectiveLabels =>
        _labels ?? LiveVisitorsLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;

    private void OnDataPropertyChanged()
    {
        SyncRootAttributes();
        Refresh(instant: false);
        UpdateClock();
    }

    private void SetPausedInternal(bool paused, bool fromUser)
    {
        if (_isPaused == paused)
        {
            return;
        }
        _isPaused = paused;
        Announce(paused ? EffectiveLabels.PausedAnnouncement : EffectiveLabels.ResumedAnnouncement);

        var motion = EffectiveMotionLevel;
        _header.SetPulsing(ShouldPulse(), motion);
        _header.SetStatusWord(DisplayedStatus, motion, instant: false);
        InvalidateHeaderPaint();
        SyncRootAttributes();

        if (!paused)
        {
            Refresh(instant: false);
        }

        UpdateClock();

        if (IsMounted)
        {
            Invalidate();
        }

        if (fromUser)
        {
            OnPausedChanged?.Invoke(paused);
            PausedChanged?.Invoke(this, new LiveVisitorsPausedChangedEventArgs(paused));
        }
    }

    private void Refresh(bool instant)
    {
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;

        _header.SetPulsing(ShouldPulse(), motion);
        _header.SetStatusWord(DisplayedStatus, motion, instant: instant || !_shown);
        InvalidateHeaderPaint();

        if (_isPaused && _shown)
        {
            return;
        }

        bool first = !_shown;
        _shown = true;
        instant |= first;

        bool connecting = _connection == LiveVisitorsConnection.Connecting || IsEmpty;
        int count = DisplayedCount;
        string people = labels.People(count);

        _count.SetState(count, people, connecting, motion, instant);
        InvalidateCountPaint();

        _pages.Capacity = _maxPages;
        _pages.EmptyText = labels.NoPages;
        _pages.IsPlaceholder = connecting;

        _events.Capacity = _maxEvents;
        _events.EmptyText = labels.NoEvents;
        _events.IsPlaceholder = connecting;

        if (connecting)
        {
            _map.Clear();
            InvalidateMapPaint();
            InvalidatePagesPaint();
            InvalidateEventsPaint();
            SyncAccessibleAttributes();
            return;
        }

        var pages = DisplayedPages();
        _pages.Sync(pages, motion, instant);
        InvalidatePagesPaint();

        var events = DisplayedEvents();
        _events.Sync(events, Now(), labels, motion, instant);
        if (Analytics && _pagesSurfaceRef.Current is { } pageList)
        {
            var sentences = new string[pages.Count];
            for (int i = 0; i < pages.Count; i++)
                sentences[i] = labels.PageSentence(pages[i].Path, pages[i].Visitors);
            pageList.SetAttributeOverride("aria-label", labels.PagesHeading + ". " + string.Join(". ", sentences));
            DescribeEvents(labels);
        }
        InvalidateEventsPaint();

        (string Id, string City, double Lat, double Lon)? mapLabel = null;
        if (events.Count > 0 && events[0].Latitude is { } lat && events[0].Longitude is { } lon)
        {
            mapLabel = (events[0].Id ?? string.Empty, events[0].City ?? string.Empty, lat, lon);
        }
        _map.Sync(DisplayedVisitors(), mapLabel, motion, IsMounted, events.Count > 0 ? events[0].Country : null);
        InvalidateMapPaint();

        SyncAccessibleAttributes();
    }

    private void DescribeEvents(LiveVisitorsLabels labels)
    {
        if (_eventsSurfaceRef.Current is not { } list) return;
        var keys = _events.Keys;
        var sentences = new string[keys.Count];
        for (int i = 0; i < keys.Count; i++) sentences[i] = _events.SentenceOf(keys[i]) ?? string.Empty;
        list.SetAttributeOverride("aria-label", labels.EventsHeading + ". " + string.Join(". ", sentences));
    }

    private bool ShouldPulse()
        => !Analytics && _connection == LiveVisitorsConnection.Live && !_isPaused && !IsEmpty;

    private bool WantsDataClock()
    {
        if (!IsMounted || _isPaused || IsEmpty
            || _connection == LiveVisitorsConnection.Connecting
            || _connection == LiveVisitorsConnection.Offline)
        {
            return false;
        }
        if (IsSimulated && _autoPlay)
        {
            return true;
        }
        if (_pushedVisitors.Count > 0 || _pushedEvents.Count > 0)
        {
            return true;
        }
        if (_events.HasLiveTimestamps)
        {
            return true;
        }
        return false;
    }

    private bool WantsFrameLoop()
    {
        if (!IsMounted)
        {
            return false;
        }
        var motion = EffectiveMotionLevel;
        if (_header.IsAnimating(motion) || _count.IsAnimating || _map.IsBusy || _pages.IsAnimating || _events.IsAnimating)
        {
            return true;
        }
        return WantsDataClock();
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
        if (!DemoViewport.Enabled && Analytics && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _timer))
        {
            _hasClock = false;
            return;
        }

        // Pings expire on our elapsed clock. Ordinary event ages come from
        // Now(), so refresh those on the first visible tick instead of polling.
        if (DemoViewport.Enabled && _pushedVisitors.Count == 0 &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
        {
            _sinceTimes = 1.0;
            return;
        }

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (dt <= 0.0001 || dt > 0.25)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        _hasClock = true;
        StepSimulationAndAnimations(dt);

        if (_timer is null && WantsFrameLoop())
        {
            _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else if (_timer is null)
        {
            _hasClock = false;
        }
    }

    private void StepSimulationAndAnimations(double dt)
    {
        var motion = EffectiveMotionLevel;

        // 1. Advance data stream (simulation, pushed arrival expiry, 1s timestamp aging)
        if (!_isPaused && _connection != LiveVisitorsConnection.Connecting && _connection != LiveVisitorsConnection.Offline)
        {
            _time += dt;
            _sinceTimes += dt;

            bool dataChanged = false;
            if (IsSimulated && _autoPlay && _connection == LiveVisitorsConnection.Live)
            {
                dataChanged |= EffectiveSimulation!.Advance(TimeSpan.FromSeconds(dt));
            }

            int beforePushed = _pushedVisitors.Count;
            for (int i = _pushedVisitors.Count - 1; i >= 0; i--)
            {
                if (_time - _pushedVisitors[i].Born > PushedVisitorLifetime)
                {
                    _pushedVisitors.RemoveAt(i);
                }
            }
            dataChanged |= beforePushed != _pushedVisitors.Count;

            if (dataChanged)
            {
                Refresh(instant: false);
            }

            if (_sinceTimes >= 1.0)
            {
                _sinceTimes = 0.0;
                if (_events.RefreshTimes(Now(), EffectiveLabels))
                {
                    if (Analytics) DescribeEvents(EffectiveLabels);
                    InvalidateEventsPaint();
                }
            }
        }

        // 2. Step retained visual engines (zero DOM rebuilds!)
        bool headerWasAnimating = _header.IsAnimating(motion);
        if (_header.Step(dt, motion) || headerWasAnimating)
        {
            InvalidateHeaderPaint();
        }

        bool countWasAnimating = _count.IsAnimating;
        if (_count.Step(dt, motion) || countWasAnimating)
        {
            InvalidateCountPaint();
        }

        bool mapWasBusy = _map.IsBusy;
        if (_map.Step(dt) || mapWasBusy)
        {
            InvalidateMapPaint();
        }

        bool pagesWasAnimating = _pages.IsAnimating;
        if (_pages.Step(dt, motion) || pagesWasAnimating)
        {
            InvalidatePagesPaint();
        }

        bool eventsWasAnimating = _events.IsAnimating;
        if (_events.Step(dt, motion) || eventsWasAnimating)
        {
            InvalidateEventsPaint();
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted)
        {
            return;
        }
        HandleMotionChanged();
        InvalidateAllSurfaces();
    }

    private void HandleMotionChanged()
    {
        var motion = EffectiveMotionLevel;
        _header.SetPulsing(ShouldPulse(), motion);
        if (motion == ArcMotionLevel.Off)
        {
            _count.Snap();
            _pages.Snap();
            _events.Snap();
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            _count.Snap();
        }
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void UpdateNarrow(float width)
    {
        if (width <= 0f) return;
        bool next = width < LiveVisitorsTokens.NarrowWidth;
        if (next == _isNarrow) return;
        _isNarrow = next;
        SyncRootAttributes();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        _lastAnnouncement = text;
        _announcements.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private string ComposeCountAccessibleName()
    {
        bool connecting = _connection == LiveVisitorsConnection.Connecting || IsEmpty;
        if (connecting)
        {
            return DisplayedStatus;
        }
        int count = DisplayedCount;
        return count.ToString("N0", CultureInfo.InvariantCulture) + " " + EffectiveLabels.People(count);
    }

    private void SyncRootAttributes()
    {
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-connection", ConnectionKey(_connection));
            rootEl.SetAttributeOverride("data-paused", _isPaused ? "true" : "false");
            rootEl.SetAttributeOverride("data-simulated", IsSimulated ? "true" : "false");
            rootEl.SetAttributeOverride("data-empty", IsEmpty ? "true" : "false");
            rootEl.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");
            rootEl.SetAttributeOverride("aria-label", EffectiveLabels.Title);
        }
        SyncAccessibleAttributes();
    }

    private void SyncAccessibleAttributes()
    {
        if (_headerSurfaceRef.Current is { } statusEl)
        {
            string status = DisplayedStatus;
            statusEl.SetAttributeOverride("aria-label", status);
            statusEl.SetAttributeOverride("data-status", status);
        }
        if (_countSurfaceRef.Current is { } countEl)
        {
            countEl.SetAttributeOverride("aria-label", ComposeCountAccessibleName());
        }
        if (_pauseButtonRef.Current is { } pauseEl)
        {
            string label = _isPaused ? EffectiveLabels.Resume : EffectiveLabels.Pause;
            pauseEl.SetAttributeOverride("aria-label", label);
            pauseEl.SetAttributeOverride("title", label);
            pauseEl.SetAttributeOverride("aria-pressed", _isPaused ? "true" : "false");
        }
    }

    private static string ConnectionKey(LiveVisitorsConnection conn) => conn switch
    {
        LiveVisitorsConnection.Connecting => "connecting",
        LiveVisitorsConnection.Reconnecting => "reconnecting",
        LiveVisitorsConnection.Offline => "offline",
        _ => "live",
    };

    // ------------------------------------------------------------------ Pointer hover handlers (zero DOM rebuilds)

    private void OnMapPointerMove(PointerEvent e)
    {
        if (_mapSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        if (_map.UpdateHover(local))
        {
            InvalidateMapPaint();
        }
    }

    private void OnMapPointerLeave(PointerEvent _)
    {
        if (_map.UpdateHover(null))
        {
            InvalidateMapPaint();
        }
    }

    private void OnPagesPointerMove(PointerEvent e)
    {
        if (_pagesSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        if (_pages.UpdateHover(local))
        {
            InvalidatePagesPaint();
        }
    }

    private void OnPagesPointerLeave(PointerEvent _)
    {
        if (_pages.UpdateHover(null))
        {
            InvalidatePagesPaint();
        }
    }

    private void OnEventsPointerMove(PointerEvent e)
    {
        if (_eventsSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        if (_events.UpdateHover(local))
        {
            InvalidateEventsPaint();
            var (lat, lon, city) = _events.HoveredLocation;
            if (_map.SetHighlightedLocation(lat, lon, city))
            {
                InvalidateMapPaint();
            }
        }
    }

    private void OnEventsPointerLeave(PointerEvent _)
    {
        if (_events.UpdateHover(null))
        {
            InvalidateEventsPaint();
            if (_map.SetHighlightedLocation(null, null, null))
            {
                InvalidateMapPaint();
            }
        }
    }

    // ------------------------------------------------------------------ Surface paint delegates

    private void PaintHeaderSurface(DrawingSurfacePaintContext ctx)
    {
        _header.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            Palette,
            _connection,
            _isPaused,
            IsEmpty,
            EffectiveLabels,
            EffectiveMotionLevel);
    }

    private void PaintCountSurface(DrawingSurfacePaintContext ctx)
    {
        _count.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), Palette);
    }

    private void PaintMapSurface(DrawingSurfacePaintContext ctx)
    {
        _map.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), Palette, EffectiveMotionLevel);
    }

    private void PaintPagesSurface(DrawingSurfacePaintContext ctx)
    {
        _pages.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), Palette);
    }

    private void PaintEventsSurface(DrawingSurfacePaintContext ctx)
    {
        _events.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), Palette);
    }

    private void InvalidateHeaderPaint() => (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCountPaint() => (_countSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateMapPaint() => (_mapSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidatePagesPaint() => (_pagesSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateEventsPaint() => (_eventsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateHeaderPaint();
        InvalidateCountPaint();
        InvalidateMapPaint();
        InvalidatePagesPaint();
        InvalidateEventsPaint();
    }
}
