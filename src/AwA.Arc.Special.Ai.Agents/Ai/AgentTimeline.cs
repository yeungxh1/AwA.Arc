using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Multi-agent orchestrated execution timeline (1:1 port of official <c>TKCode.Arc.AgentTimeline</c>) built on
/// retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with zero per-frame
/// DOM rebuilds:
/// <list type="bullet">
///   <item>Synchronized Gantt plot (<see cref="AgentTimelinePlotEngine"/>) with per-agent rows (color dot, name,
///     model mark &amp; name), Thinking/Tool/Waiting/Failed/Retry span bars, active square leading edge &amp; 1.5 s
///     shine sweep, 7 px rounded elbow cross-agent handoff connectors with directional arrowheads &amp; 360 ms
///     reveal sweep, and 160 ms popping port dots.</item>
///   <item>Sweeping playhead with interactive drag-to-scrub axis knob, Play/Pause/Replay, Restart, configurable
///     playback speed (<c>1x</c>/<c>2x</c>/<c>4x</c>), and keyboard navigation across both spans and scrubber.</item>
///   <item>Crossfading <see cref="AgentTimelineStatusEngine"/> telemetry line (shimmering Running/Live word,
///     width-reserved tabular time, tokens, and cost settling into parallel speedup summary).</item>
///   <item>Retained floating 280 px span inspector card (<see cref="AgentTimelineCardEngine"/>) with spring glide,
///     handoff/failure/retry notes, and click/Enter pin-to-highlight handoff path dimming.</item>
///   <item>Live streaming mode (<see cref="IsLive"/> + <see cref="AgentTimelineLiveDriver"/>) with calm live axis
///     growth steps, Light/Dark OKLCH palette, responsive narrow layout (&lt;520 px), and
///     <see cref="ArcMotionLevel.Full"/>/<see cref="ArcMotionLevel.Reduced"/>/<see cref="ArcMotionLevel.Off"/> compliance.</item>
/// </list>
/// </summary>
public sealed partial class AgentTimeline : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly double[] s_defaultSpeeds = [1.0, 2.0, 4.0];

    // Element refs (zero per-frame DOM rebuilds via direct DrawingSurfaceElement.InvalidatePaint())
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerRef = new();
    private readonly Ref<Element> _footerRef = new();
    private readonly Ref<Element> _scrollerRef = new();
    private readonly Ref<Element> _plotContainerRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly Ref<Element> _labelsSurfaceRef = new();
    private readonly Ref<Element> _plotSurfaceRef = new();
    private readonly Ref<Element> _scrubberRef = new();
    private readonly Ref<Element> _playBtnRef = new();
    private readonly Ref<Element> _playIconSurfaceRef = new();
    private readonly Ref<Element> _restartBtnRef = new();
    private readonly Ref<Element> _legendSurfaceRef = new();
    private readonly Ref<Element> _cardSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained DrawingSurface engines
    private readonly AgentTimelinePlotEngine _plot = new();
    private readonly AgentTimelineStatusEngine _status = new();
    private readonly AgentTimelineLabelsEngine _labelsEngine = new();
    private readonly AgentTimelineLegendEngine _legend = new();
    private readonly AgentTimelineCardEngine _card = new();
    private readonly AgentTimelinePlayIconEngine _playIcon = new();

    // Cached delegates (zero per-build allocations)
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action _onRunChanged;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureStatus;
    private readonly Action<DrawingSurfacePaintContext> _paintStatus;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureLabels;
    private readonly Action<DrawingSurfacePaintContext> _paintLabels;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measurePlot;
    private readonly Action<DrawingSurfacePaintContext> _paintPlot;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureLegend;
    private readonly Action<DrawingSurfacePaintContext> _paintLegend;
    private readonly Action<DrawingSurfacePaintContext> _paintCard;
    private readonly Action<DrawingSurfacePaintContext> _paintPlayIcon;

    // Backing fields for public properties
    private AgentTimelineRun? _run;
    private bool _runExplicit;
    private AgentTimelineRun? _subscribedRun;
    private AgentTimelineRun? _defaultSampleRun;
    private IReadOnlyList<AgentTimelineAgent>? _agents;
    private bool _agentsExplicit;
    private IReadOnlyList<AgentTimelineSpan>? _spans;
    private bool _spansExplicit;
    private IReadOnlyList<AgentTimelineHandoff>? _handoffs;
    private bool _handoffsExplicit;
    private string? _title;
    private bool _autoPlay = true;
    private double _speed = 1.0;
    private IReadOnlyList<double>? _speeds;
    private bool _isLive;
    private bool _isPlayingExplicit;
    private bool _isPlayingProp;
    private AgentTimelineSpan? _pinnedSpan;
    private AgentTimelineLabels? _labels;
    private AgentTimelineLabels EffectiveLabels =>
        _labels ?? AgentTimelineLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;
    private bool _isPaused;
    private Func<DateTimeOffset>? _wallClock;

    private static readonly ArcDesignTokens s_defaultTokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private static readonly AgentTimelinePalette s_defaultPalette = new(s_defaultTokens);

    // Runtime state (plain fields -> 0 DOM rebuilds during playback/scrub/hover)
    private AgentTimelineModel _model = AgentTimelineModel.Empty;
    private ArcDesignTokens _tokens = s_defaultTokens;
    private AgentTimelinePalette _palette = s_defaultPalette;
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _unmounting;
    private bool _started;
    private bool _userDriven;
    private bool _isPlaying;
    private double _now;
    private double _wall;
    private double _duration;
    private double _liveAxis;
    private double _liveEnd;
    private DateTimeOffset _liveStartedAt;
    private TimelineSpring _axisSpring = new(1.0);
    private double _countsWall = double.NegativeInfinity;
    private double _containerWidth = AgentTimelineLayout.MaxCardWidth;
    private AgentTimelineColumns _columns = AgentTimelineColumns.Resolve(AgentTimelineLayout.MaxCardWidth, false);
    private bool _narrow => _columns.Narrow;
    private bool _scrollable;
    private int _hovered = -1;
    private int _pinnedIndex = -1;
    private AgentTimelinePhase _phase = AgentTimelinePhase.Finished;
    private AgentTimelineSummary _summary;
    private string _actualTitle = string.Empty;
    private string _lastAnnouncement = string.Empty;
    private readonly List<string> _announcements = [];

    private int _buildCount;
    private int _plotPaintVersion;
    private int _statusPaintVersion;
    private int _labelsPaintVersion;
    private int _legendPaintVersion;
    private int _cardPaintVersion;
    private int _playIconPaintVersion;
    private int _plotLayoutVersion;
    private int _labelsLayoutVersion;

    public AgentTimeline()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _onRunChanged = HandleRunChanged;

        _measureStatus = ctx => _status.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintStatus = ctx => _status.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _palette, _effectiveMotionLevel == ArcMotionLevel.Full);
        _measureLabels = _ => _labelsEngine.Measure();
        _paintLabels = ctx => _labelsEngine.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _palette, _plot);
        _measurePlot = _ => _plot.Measure();
        _paintPlot = ctx => _plot.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox);
        _measureLegend = ctx => _legend.Measure(ctx.TextEngine,
            (float)Math.Max(1, _containerWidth - 2 - 2 * _columns.Padding));
        _paintLegend = ctx => _legend.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _palette);
        _paintCard = ctx => _card.Paint(ctx.DrawingContext, ctx.TextEngine, _palette);
        _paintPlayIcon = ctx => _playIcon.Paint(ctx.DrawingContext, ctx.ContentBox, _palette.Foreground, outline: FitPlot);
    }

    protected override bool PropsEqual(Component other) => other is AgentTimeline o
        && _runExplicit == o._runExplicit
        && ReferenceEquals(_run, o._run)
        && string.Equals(_title, o._title, StringComparison.Ordinal)
        && _agentsExplicit == o._agentsExplicit
        && ReferenceEquals(_agents, o._agents)
        && _spansExplicit == o._spansExplicit
        && ReferenceEquals(_spans, o._spans)
        && _handoffsExplicit == o._handoffsExplicit
        && ReferenceEquals(_handoffs, o._handoffs)
        && _autoPlay == o._autoPlay
        && FitPlot == o.FitPlot
        && EqualityComparer<double>.Default.Equals(_speed, o._speed)
        && ReferenceEquals(_speeds, o._speeds)
        && _isLive == o._isLive
        && _isPlayingExplicit == o._isPlayingExplicit
        && (!_isPlayingExplicit || _isPlayingProp == o._isPlayingProp)
        && ReferenceEquals(_pinnedSpan, o._pinnedSpan)
        && ReferenceEquals(_labels, o._labels)
        && _motionLevelOverride == o._motionLevelOverride
        && EqualityComparer<double?>.Default.Equals(_containerWidthOverride, o._containerWidthOverride)
        && _isPaused == o._isPaused
        && _wallClock == o._wallClock
        && OnSpanSelected == o.OnSpanSelected
        && OnCompleted == o.OnCompleted
        && OnPlaybackChanged == o.OnPlaybackChanged
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (AgentTimeline)other;
        if (o._runExplicit) Run = o._run;
        else if (_runExplicit) { _runExplicit = false; _run = null; if (IsMounted) { ResubscribeRun(); RebuildModel(resetStart: false); Invalidate(); } }
        Title = o._title;
        if (o._agentsExplicit) Agents = o._agents;
        if (o._spansExplicit) Spans = o._spans;
        if (o._handoffsExplicit) Handoffs = o._handoffs;
        AutoPlay = o._autoPlay;
        FitPlot = o.FitPlot;
        Speed = o._speed;
        Speeds = o._speeds;
        IsLive = o._isLive;
        if (o._isPlayingExplicit) IsPlaying = o._isPlayingProp;
        else _isPlayingExplicit = false;
        PinnedSpan = o._pinnedSpan;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        MotionLevelOverride = o._motionLevelOverride;
        ContainerWidthOverride = o._containerWidthOverride;
        IsPaused = o._isPaused;
        Clock = o._wallClock;
        OnSpanSelected = o.OnSpanSelected;
        OnCompleted = o.OnCompleted;
        OnPlaybackChanged = o.OnPlaybackChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward-compatible + 1:1 TKCode.Arc)

    /// <summary>The orchestrated run to display. Set to <see cref="AgentTimelineRun.Empty"/> or <c>null</c> explicitly for the empty state.</summary>
    public AgentTimelineRun? Run
    {
        get => _run;
        set
        {
            _runExplicit = true;
            if (ReferenceEquals(_run, value)) return;
            _run = value;
            if (IsMounted)
            {
                ResubscribeRun();
                RebuildModel(resetStart: false);
                Invalidate();
            }
        }
    }

    /// <summary>Optional heading; falls back to <see cref="Run"/>'s title, then <see cref="AgentTimelineLabels.DefaultTitle"/>.</summary>
    public string? Title
    {
        get => _title;
        set
        {
            if (string.Equals(_title, value, StringComparison.Ordinal)) return;
            _title = value;
            if (IsMounted)
            {
                UpdateTexts();
                Invalidate();
            }
        }
    }

    /// <summary>Overrides the run's agents (backward-compatible property).</summary>
    public IReadOnlyList<AgentTimelineAgent>? Agents
    {
        get => _agents;
        set
        {
            _agentsExplicit = true;
            if (ReferenceEquals(_agents, value)) return;
            _agents = value;
            if (IsMounted)
            {
                RebuildModel(resetStart: false);
                Invalidate();
            }
        }
    }

    /// <summary>Overrides the run's spans (backward-compatible property).</summary>
    public IReadOnlyList<AgentTimelineSpan>? Spans
    {
        get => _spans;
        set
        {
            _spansExplicit = true;
            if (ReferenceEquals(_spans, value)) return;
            _spans = value;
            if (IsMounted)
            {
                RebuildModel(resetStart: false);
                Invalidate();
            }
        }
    }

    /// <summary>Overrides the run's handoffs (backward-compatible property).</summary>
    public IReadOnlyList<AgentTimelineHandoff>? Handoffs
    {
        get => _handoffs;
        set
        {
            _handoffsExplicit = true;
            if (ReferenceEquals(_handoffs, value)) return;
            _handoffs = value;
            if (IsMounted)
            {
                RebuildModel(resetStart: false);
                Invalidate();
            }
        }
    }

    /// <summary>Replays from zero on mount under Full motion when true (default true for backward compatibility). Reduced/Off motion opens finished.</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set => _autoPlay = value;
    }

    /// <summary>Fit the plot and time ticks to narrow cards before enabling horizontal scrolling.</summary>
    public bool FitPlot
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            if (IsMounted) ApplyWidth(_containerWidthOverride ?? ResolveMeasuredWidth());
        }
    }

    /// <summary>Playback speed multiplier (1 is real time; clamped to (0, 16]).</summary>
    public double Speed
    {
        get => _speed;
        set
        {
            double coerced = double.IsFinite(value) && value > 0.0 ? Math.Min(value, 16.0) : 1.0;
            if (Math.Abs(_speed - coerced) < 1e-9) return;
            _speed = coerced;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>Selectable playback speed presets (default <c>[1, 2, 4]</c>). With one option or fewer, the speed control hides.</summary>
    public IReadOnlyList<double>? Speeds
    {
        get => _speeds;
        set
        {
            if (ReferenceEquals(_speeds, value)) return;
            _speeds = value;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>Follows a run in progress: open spans grow to now, axis grows in calm steps, playback controls hide.</summary>
    public bool IsLive
    {
        get => _isLive;
        set
        {
            if (_isLive == value) return;
            _isLive = value;
            if (IsMounted)
            {
                if (value) StartLive();
                else StopLive();
                Invalidate();
            }
        }
    }

    /// <summary>True while the replay is actively playing; set to play or pause.</summary>
    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            _isPlayingExplicit = true;
            _isPlayingProp = value;
            if (_isPlaying == value) return;
            if (value) Play();
            else Pause();
        }
    }

    /// <summary>The currently pinned span (null when none is pinned).</summary>
    public AgentTimelineSpan? PinnedSpan
    {
        get => _pinnedSpan;
        set => SetPinnedSpanCore(value, notify: true);
    }

    /// <summary>Localization strings &amp; formatters.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AgentTimelineLabels Labels
    {
        get => _labels ?? AgentTimelineLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted)
            {
                UpdateTexts();
                UpdateCounters(force: true);
                UpdateSummary();
                InvalidateAllSurfaces();
                Invalidate();
            }
        }
    }

    /// <summary>Optional motion level override (defaults to theme <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                _effectiveMotionLevel = ResolveMotionLevel();
                SyncView(animate: false);
                UpdateLoop();
            }
        }
    }

    /// <summary>Optional container width override in px (for responsive previews &amp; deterministic breakpoint tests).</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            if (_containerWidthOverride == value) return;
            _containerWidthOverride = value;
            if (IsMounted)
            {
                ApplyWidth(value ?? ResolveMeasuredWidth());
                Invalidate();
            }
        }
    }

    /// <summary>Freezes the animation loop when true (stops timers completely).</summary>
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
            }
        }
    }

    /// <summary>Optional custom UTC wall clock (used in live mode &amp; deterministic tests).</summary>
    public Func<DateTimeOffset>? Clock
    {
        get => _wallClock;
        set => _wallClock = value;
    }

    /// <summary>Current replay time in seconds.</summary>
    public double CurrentTime => _now;

    /// <summary>Run duration in seconds (elapsed extent in live mode).</summary>
    public double Duration => _duration;

    /// <summary>Current playback phase (<see cref="AgentTimelinePhase"/>).</summary>
    public AgentTimelinePhase Phase => _phase;

    /// <summary>Run totals (agents, duration, speedup, tokens, cost).</summary>
    public AgentTimelineSummary Summary => _summary;

    /// <summary>Resolved heading text shown in the header.</summary>
    public string ActualTitle => _actualTitle;

    /// <summary>True when explicit data is empty (no agents and no spans).</summary>
    public bool IsEmpty => (_runExplicit || _agentsExplicit || _spansExplicit) && _model.Rows.Length == 0 && _model.Spans.Length == 0;

    /// <summary>Raised when a span is pinned or unpinned (backward-compatible callback).</summary>
    public Action<AgentTimelineSpan?>? OnSpanSelected { get; set; }

    /// <summary>Raised once each time a replay reaches the end or a live run ends (backward-compatible callback).</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Raised when a user plays, pauses, restarts, scrubs, or changes speed.</summary>
    public Action<AgentTimelinePlaybackEvent>? OnPlaybackChanged { get; set; }

    /// <summary>Invoked once on mount with this component instance (for imperative control &amp; tests).</summary>
    public Action<AgentTimeline>? OnReady { get; set; }

    /// <summary>Additional CSS classes for the root card.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched HTML/ARIA attributes forwarded to the root card.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection & test hooks

    internal int BuildCount => _buildCount;
    internal bool IsTimerActive => _timer is not null;
    internal double Now => _now;
    internal double WallTime => _wall;
    internal double LiveAxis => _liveAxis;
    internal bool IsNarrow => _narrow;
    internal bool IsScrollable => _scrollable;
    internal double PlotWidth => _plot.PlotWidth;
    internal double LabelColumnWidth => _labelsEngine.Width;
    internal AgentTimelineModel Model => _model;
    internal AgentTimelinePlotEngine PlotEngine => _plot;
    internal AgentTimelineStatusEngine StatusEngine => _status;
    internal AgentTimelineCardEngine CardEngine => _card;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> Announcements => _announcements;

    // ------------------------------------------------------------------ Public imperative actions

    /// <summary>Plays from the current time (restarts from zero if finished). Does nothing in live mode.</summary>
    public void Play() => PlayCore(announce: false, raise: false);

    /// <summary>Pauses the replay at the current time.</summary>
    public void Pause() => PauseCore(announce: false, raise: false);

    /// <summary>Restarts from zero and plays, preserving <see cref="Speed"/>.</summary>
    public void Restart() => RestartCore(announce: false, raise: false);

    /// <summary>Seeks to <paramref name="seconds"/> (clamped to [0, Duration]) and pauses there.</summary>
    public void Seek(double seconds)
    {
        if (_isLive) return;
        _started = true;
        _isPlaying = false;
        _now = Math.Clamp(double.IsFinite(seconds) ? seconds : 0.0, 0.0, _duration);
        AfterJump();
    }

    /// <summary>Pins <paramref name="span"/> (or unpins when null).</summary>
    public void Pin(AgentTimelineSpan? span) => SetPinnedSpanCore(span, notify: true);

    /// <summary>Unpins the currently pinned span.</summary>
    public void Unpin() => SetPinnedSpanCore(null, notify: true);

    /// <summary>Deterministically advances the timeline by <paramref name="dtSeconds"/> (for manual clock &amp; tests).</summary>
    internal void Step(double dtSeconds)
    {
        AdvanceClock(dtSeconds);
    }

    // ------------------------------------------------------------------ Component lifecycle

    protected override void OnMount()
    {
        _unmounting = false;
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        RefreshPalette();
        _effectiveMotionLevel = ResolveMotionLevel();
        ResubscribeRun();
        RebuildModel(resetStart: true);
        ApplyWidth(_containerWidthOverride ?? ResolveMeasuredWidth());

        if (_isLive)
        {
            StartLive();
        }
        else if (_autoPlay && _effectiveMotionLevel == ArcMotionLevel.Full && _model.Duration > 0.0)
        {
            _started = true;
            _now = 0.0;
            _isPlaying = true;
            AfterJump();
        }
        else
        {
            _started = true;
            _now = _model.Duration;
            _isPlaying = false;
            AfterJump();
        }

        OnReady?.Invoke(this);
        UpdateLoop();
    }

    protected override void OnUnmount()
    {
        _unmounting = true;
        StopLoop();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        UnsubscribeRun();
    }

    // ------------------------------------------------------------------ Theme & data management

    private void HandleThemeChanged(ArcThemeState state)
    {
        if (!IsMounted || _unmounting) return;
        RefreshPalette();
        _effectiveMotionLevel = ResolveMotionLevel();
        InvalidateAllSurfaces();
        UpdateLoop();
    }

    private void RefreshPalette()
    {
        _tokens = ArcThemeManager.PeekTokens();
        _palette = new AgentTimelinePalette(_tokens);
        _plot.SetPalette(_palette);
    }

    private ArcMotionLevel ResolveMotionLevel()
        => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private DateTimeOffset UtcNow() => _wallClock?.Invoke() ?? DateTimeOffset.UtcNow;

    private AgentTimelineRun? EffectiveRun()
    {
        if (_runExplicit) return _run;
        if (_agentsExplicit || _spansExplicit) return null;
        return _defaultSampleRun ??= AgentTimelineRun.CreateIncidentRun();
    }

    private void ResubscribeRun()
    {
        var next = EffectiveRun();
        if (ReferenceEquals(_subscribedRun, next)) return;
        if (_subscribedRun is not null)
        {
            _subscribedRun.Changed -= _onRunChanged;
        }
        _subscribedRun = next;
        if (_subscribedRun is not null)
        {
            _subscribedRun.Changed += _onRunChanged;
        }
    }

    private void UnsubscribeRun()
    {
        if (_subscribedRun is not null)
        {
            _subscribedRun.Changed -= _onRunChanged;
            _subscribedRun = null;
        }
    }

    private void HandleRunChanged()
    {
        if (!IsMounted || _unmounting) return;
        int oldRows = _model.Rows.Length;
        RebuildModel(resetStart: false);
        if (_model.Rows.Length != oldRows)
        {
            InvalidateLayoutForSurfaces();
        }
        InvalidateAllSurfaces();
        UpdateLoop();
    }

    private void RebuildModel(bool resetStart)
    {
        var run = EffectiveRun();
        IReadOnlyList<AgentTimelineAgent> agents = _agentsExplicit ? (_agents ?? []) : (IReadOnlyList<AgentTimelineAgent>?)run?.Agents ?? [];
        IReadOnlyList<AgentTimelineSpan> spans = _spansExplicit ? (_spans ?? []) : (IReadOnlyList<AgentTimelineSpan>?)run?.Spans ?? [];
        IReadOnlyList<AgentTimelineHandoff> handoffs = _handoffsExplicit ? (_handoffs ?? []) : (IReadOnlyList<AgentTimelineHandoff>?)run?.Handoffs ?? [];

        bool wasAtEnd = !_started || (_duration > 0.0 && _now >= _duration - 1e-9) || _duration <= 0.0;
        _model = AgentTimelineModel.Build(agents, spans, handoffs, run?.Duration);

        if (!_isLive)
        {
            _duration = _model.Duration;
            if (resetStart || wasAtEnd)
            {
                _now = _model.Duration;
            }
            else
            {
                _now = Math.Clamp(_now, 0.0, _model.Duration);
            }
            if (_model.Rows.Length == 0)
            {
                _isPlaying = false;
                _now = 0.0;
            }
            double axis = Math.Max(_model.Duration, 1e-3);
            _axisSpring.Jump(axis);
            _plot.SetAxis(axis, _duration);
        }
        else
        {
            _duration = Math.Max(_now, _model.DataEnd);
            UpdateLiveAxis(animate: !resetStart);
        }

        _pinnedIndex = _model.IndexOf(_pinnedSpan);
        if (_pinnedIndex < 0)
        {
            _pinnedSpan = null;
        }
        if (_hovered >= _model.Spans.Length)
        {
            _hovered = -1;
        }

        _plot.SetModel(_model);
        _plot.SetAxis(_axisSpring.Value, _duration);
        _plot.SetPinned(_pinnedIndex, animate: false);
        _plot.SetHovered(_hovered, animate: false);
        _labelsEngine.SetState(_model, _columns, scrolled: false);

        UpdateTexts();
        UpdateSummary();
        SyncView(animate: false);
        InvalidateLayoutForSurfaces();
        InvalidateAllSurfaces();
    }

    private double OpenEnd => _isLive ? _now : Math.Max(_duration, _model.DataEnd);

    private void UpdateTexts()
    {
        var run = EffectiveRun();
        _actualTitle = !string.IsNullOrEmpty(_title)
            ? _title!
            : (!string.IsNullOrEmpty(run?.Title) ? run!.Title! : EffectiveLabels.DefaultTitle);
        _status.SetWords(EffectiveLabels);
        _legend.SetLabels(EffectiveLabels);
        SyncButtonAttributes();
    }

    private void UpdateSummary()
    {
        double length = _isLive ? Math.Max(_now, _model.DataEnd) : _model.Duration;
        _summary = _model.Summary(length, OpenEnd);
        string agents = EffectiveLabels.Agents(_summary.AgentCount);
        string time = EffectiveLabels.Time(_summary.Duration);
        string speedup = EffectiveLabels.Speedup(_summary.Speedup);
        string cost = EffectiveLabels.Cost(_summary.Cost);
        _status.SetSummary(agents, time, speedup, cost, $"{EffectiveLabels.FinishedPrefix} {agents}, {time}, {speedup}, {cost}");
        if (_isLive)
        {
            _status.SetFinals(string.Empty, string.Empty, string.Empty);
        }
        else
        {
            _status.SetFinals(EffectiveLabels.Time(_model.Duration), AgentTimelineMath.Tokens(_summary.Tokens), EffectiveLabels.Cost(_summary.Cost));
        }
    }

    private void UpdateCounters(bool force)
    {
        _countsWall = _wall;
        if (_isLive)
        {
            _duration = Math.Max(_now, _model.DataEnd);
        }

        var counts = _model.CountsAt(_now, OpenEnd);
        string time = EffectiveLabels.Time(_now);
        string tokens = AgentTimelineMath.Tokens(counts.Tokens);
        string cost = EffectiveLabels.Cost(counts.Cost);
        string word = _phase switch
        {
            AgentTimelinePhase.Running => EffectiveLabels.Running,
            AgentTimelinePhase.Paused => EffectiveLabels.Paused,
            AgentTimelinePhase.Live => EffectiveLabels.Live,
            _ => EffectiveLabels.Ready,
        };
        string name = $"{word}, {time}, {tokens} {EffectiveLabels.TokensUnit}, {cost}"
            + (counts.Working > 0 ? EffectiveLabels.AgentsWorking(counts.Working) : string.Empty);
        _status.SetCounters(time, tokens, cost, name);

        if (_scrubberRef.Current is { } scrubber)
        {
            scrubber.SetAttributeOverride("aria-valuemin", "0");
            scrubber.SetAttributeOverride("aria-valuemax", _duration.ToString("0.#", CultureInfo.InvariantCulture));
            scrubber.SetAttributeOverride("aria-valuenow", _now.ToString("0.#", CultureInfo.InvariantCulture));
            scrubber.SetAttributeOverride("aria-valuetext", EffectiveLabels.ScrubberValue(_now, _duration));
        }
        if (_statusSurfaceRef.Current is { } statusEl)
        {
            statusEl.SetAttributeOverride("aria-label", _status.AccessibleName);
        }
        _ = force;
    }

    private void UpdatePhase(bool animate)
    {
        bool atEnd = _duration <= 1e-9 || _now >= _duration - 1e-9;
        var next = _isLive ? AgentTimelinePhase.Live
            : atEnd ? AgentTimelinePhase.Finished
            : _isPlaying ? AgentTimelinePhase.Running
            : _now <= 1e-9 ? AgentTimelinePhase.Ready
            : AgentTimelinePhase.Paused;

        bool changed = next != _phase;
        _phase = next;

        bool full = _effectiveMotionLevel == ArcMotionLevel.Full;
        _status.SetPhase(next, _wall, animate && changed && _effectiveMotionLevel != ArcMotionLevel.Off);
        _plot.SetPlayheadVisible(next != AgentTimelinePhase.Finished, animate && changed && full);
        _plot.SetKnobVisible(next != AgentTimelinePhase.Live);
        _playIcon.SetPause(next == AgentTimelinePhase.Running, _wall, animate && changed && full);

        if (changed)
        {
            SyncButtonAttributes();
            InvalidatePlayIconPaint();
            if (next == AgentTimelinePhase.Finished)
            {
                UpdateSummary();
                UpdateCounters(force: true);
            }
            if (_rootRef.Current is { } root)
            {
                root.SetAttributeOverride("data-phase", next.ToString().ToLowerInvariant());
            }
        }
    }

    private void SyncButtonAttributes()
    {
        string playLabel = _phase == AgentTimelinePhase.Running
            ? EffectiveLabels.Pause
            : _phase == AgentTimelinePhase.Finished ? EffectiveLabels.Replay : EffectiveLabels.Play;
        bool playable = _model.Rows.Length > 0 || _isLive;

        if (_playBtnRef.Current is { } playBtn)
        {
            playBtn.SetAttributeOverride("aria-label", playLabel);
            playBtn.SetAttributeOverride("title", playLabel);
            playBtn.SetAttributeOverride("disabled", playable ? null : "true");
        }
        if (_restartBtnRef.Current is { } restartBtn)
        {
            restartBtn.SetAttributeOverride("aria-label", EffectiveLabels.Restart);
            restartBtn.SetAttributeOverride("title", EffectiveLabels.Restart);
            restartBtn.SetAttributeOverride("disabled", playable ? null : "true");
        }
        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("aria-label", _actualTitle);
            root.SetAttributeOverride("data-pinned", _pinnedIndex >= 0 ? "true" : "false");
            root.SetAttributeOverride("data-narrow", _narrow ? "true" : "false");
            root.SetAttributeOverride("data-scrollable", _scrollable ? "true" : "false");
            root.SetAttributeOverride("data-live", _isLive ? "true" : "false");
        }
    }

    private void Announce(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        _lastAnnouncement = message;
        _announcements.Add(message);
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("data-announcement", message);
        }
    }

    // ------------------------------------------------------------------ Responsive width & layout

    private double ResolveMeasuredWidth()
    {
        if (_rootRef.Current is { } root)
        {
            var rect = root.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 40f)
            {
                return Math.Min(rect.Width, AgentTimelineLayout.MaxCardWidth);
            }
        }
        return _containerWidth;
    }

    private void ApplyWidth(double width)
    {
        if (!double.IsFinite(width) || width <= 0.0) return;
        bool widthChanged = Math.Abs(_containerWidth - width) > .25;
        _containerWidth = width;
        var columns = AgentTimelineColumns.Resolve(width, FitPlot);
        double available = width - 2 - columns.LabelWidth - AgentTimelineLayout.TrackLeftPadding - columns.TrackRight;
        bool scrollable = available < columns.MinimumPlot - 0.5;
        bool layoutChanged = widthChanged || _columns != columns || scrollable != _scrollable;
        _columns = columns;
        _scrollable = scrollable;
        bool geomChanged = _plot.SetGeometry(Math.Max(columns.MinimumPlot, available), columns, drawArrowheads: !FitPlot);
        _labelsEngine.SetState(_model, columns, scrolled: false);

        // Measurement can change after the retained elements have already mounted.
        string pad = FormattableString.Invariant($"0 {_columns.Padding}px");
        _headerRef.Current?.SetStyleOverride("padding", pad);
        _footerRef.Current?.SetStyleOverride("padding", pad);
        _scrollerRef.Current?.SetStyleOverride("overflow-x", scrollable ? "auto" : "hidden");
        _plotContainerRef.Current?.SetStyleOverride("width", scrollable
            ? FormattableString.Invariant($"{_plot.Measure().Width}px") : "100%");

        if (layoutChanged || geomChanged)
        {
            InvalidateLayoutForSurfaces();
            (_legendSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            InvalidateAllSurfaces();
            SyncButtonAttributes();
        }
    }

    // ------------------------------------------------------------------ Single UIClock loop (0 per-frame DOM rebuilds, 0 idle timers)

    private bool NeedsFrames()
    {
        if (!IsMounted || _unmounting || _isPaused)
        {
            return false;
        }
        bool full = _effectiveMotionLevel == ArcMotionLevel.Full;
        if (_isPlaying || _isLive) return true;
        if (_axisSpring.IsMoving) return true;
        if (_plot.IsAnimating() || _plot.HasShine) return true;
        if (_status.IsAnimating(full)) return true;
        if (_card.IsAnimating) return true;
        if (_playIcon.IsAnimating(_wall)) return true;
        return false;
    }

    private void UpdateLoop()
    {
        if (NeedsFrames())
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || _unmounting || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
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
        if (!IsMounted || _unmounting || _isPaused || Root?.Clock is not { } clock)
        {
            return;
        }

        // A simulated stream keeps its own event clock. It can skip painting
        // while offscreen and recover its position from UTC on the next frame.
        if (DemoViewport.Enabled && (!_isLive || _run?.IsSimulatedStream == true) &&
            !_isPlayingExplicit && !_plot.IsScrubberDragging &&
            (_viewport ??= new(_rootRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (!double.IsFinite(dt) || dt < 0.0) dt = s_frameInterval.TotalSeconds;

        AdvanceClock(dt);

        if (NeedsFrames() && Root?.Clock is { } nextClock)
        {
            if (_timer is null)
            {
                _timer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopLoop();
        }
    }

    private void AdvanceClock(double dt)
    {
        if (dt < 0.0 || !double.IsFinite(dt)) dt = 0.0;
        _wall += dt;

        // Check responsive width lazily without rebuilding DOM
        if (_containerWidthOverride is null && _rootRef.Current is { } root)
        {
            var r = root.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 40f && Math.Abs(r.Width - _containerWidth) > 1.0)
            {
                ApplyWidth(Math.Min(r.Width, AgentTimelineLayout.MaxCardWidth));
            }
        }

        bool full = _effectiveMotionLevel == ArcMotionLevel.Full;
        bool reachedEnd = false;

        if (_isLive)
        {
            _now = Math.Max(0.0, (UtcNow() - _liveStartedAt).TotalSeconds);
            _duration = Math.Max(_now, _model.DataEnd);
            UpdateLiveAxis(animate: true);
        }
        else if (_isPlaying)
        {
            // Cap stalled frame step at 0.1 s (1:1 with TKCode.Arc AiPlaybackClock)
            double storyDt = Math.Min(dt, 0.1) * _speed;
            double next = _now + storyDt;
            if (next >= _duration)
            {
                _now = _duration;
                _isPlaying = false;
                reachedEnd = true;
            }
            else
            {
                _now = next;
            }
        }

        bool axisMoved = _axisSpring.Step(dt, AgentTimelineLayout.SmoothSpring, 0.001, 0.01);
        if (axisMoved)
        {
            _plot.SetAxis(_axisSpring.Value, _duration);
        }

        bool plotDirty = _plot.Advance(_now, _wall, OpenEnd, _isLive, full, animate: _isPlaying || _isLive) || axisMoved;

        if (_wall - _countsWall >= 0.05 || reachedEnd)
        {
            UpdateCounters(force: reachedEnd);
        }

        bool statusDirty = _status.Advance(_wall, dt, full) || (_wall - _countsWall < 1e-9);
        bool cardDirty = _card.Step(_wall, dt, _effectiveMotionLevel);
        bool playIconWasMoving = _playIcon.IsAnimating(_wall);
        _playIcon.Advance(_wall);

        UpdatePhase(animate: full);

        if (_card.IsShown && _card.Span >= 0 && !_model.IsMounted(_card.Span, _now))
        {
            UpdateCard();
            cardDirty = true;
        }

        if (plotDirty) InvalidatePlotPaint();
        if (statusDirty || reachedEnd) InvalidateStatusPaint();
        if (cardDirty) InvalidateCardPaint();
        if (playIconWasMoving) InvalidatePlayIconPaint();

        if (reachedEnd)
        {
            SyncView(animate: full);
            OnCompleted?.Invoke();
            if (_userDriven)
            {
                Announce(EffectiveLabels.RunComplete(_summary));
            }
        }
    }

    private void AfterJump()
    {
        bool full = _effectiveMotionLevel == ArcMotionLevel.Full;
        _plot.Advance(_now, _wall, OpenEnd, _isLive, full, animate: false);
        SyncView(animate: full);
        UpdateLoop();
    }

    private void SyncView(bool animate)
    {
        UpdateCounters(force: true);
        UpdatePhase(animate);
        UpdateCard();
        InvalidatePlotPaint();
        InvalidateStatusPaint();
        InvalidateCardPaint();
        InvalidatePlayIconPaint();
    }

    // ------------------------------------------------------------------ Playback actions

    private void PlayCore(bool announce, bool raise)
    {
        if (_isLive || _model.Rows.Length == 0) return;
        _started = true;
        if (_duration <= 1e-9 || _now >= _duration - 1e-9)
        {
            RestartCore(announce, raise);
            return;
        }
        _isPlaying = true;
        AfterJump();
        if (announce) Announce(EffectiveLabels.PlayingAt(_speed));
        if (raise) OnPlaybackChanged?.Invoke(new AgentTimelinePlaybackEvent(AgentTimelinePlaybackAction.Play, _now, _speed));
    }

    private void PauseCore(bool announce, bool raise)
    {
        if (_isLive) return;
        _started = true;
        _isPlaying = false;
        SyncView(animate: _effectiveMotionLevel == ArcMotionLevel.Full);
        UpdateLoop();
        if (announce) Announce(EffectiveLabels.PausedAt(_now));
        if (raise) OnPlaybackChanged?.Invoke(new AgentTimelinePlaybackEvent(AgentTimelinePlaybackAction.Pause, _now, _speed));
    }

    private void RestartCore(bool announce, bool raise)
    {
        if (_isLive || _model.Rows.Length == 0) return;
        _started = true;
        _now = 0.0;
        _isPlaying = true;
        AfterJump();
        if (announce) Announce(EffectiveLabels.PlayingAt(_speed));
        if (raise) OnPlaybackChanged?.Invoke(new AgentTimelinePlaybackEvent(AgentTimelinePlaybackAction.Restart, _now, _speed));
    }

    internal void ScrubTo(double seconds, AgentTimelinePlaybackAction action, bool announce)
    {
        if (_isLive) return;
        _started = true;
        _userDriven = true;
        _isPlaying = false;
        _now = Math.Clamp(double.IsFinite(seconds) ? seconds : 0.0, 0.0, _duration);
        AfterJump();
        if (announce) AnnouncePosition();
        OnPlaybackChanged?.Invoke(new AgentTimelinePlaybackEvent(action, _now, _speed));
    }

    private void AnnouncePosition()
    {
        bool atEnd = _duration <= 1e-9 || _now >= _duration - 1e-9;
        Announce(atEnd ? EffectiveLabels.RunComplete(_summary) : EffectiveLabels.PausedAt(_now));
    }

    private void SelectSpeed(double value, bool userInitiated)
    {
        double coerced = double.IsFinite(value) && value > 0.0 ? Math.Min(value, 16.0) : 1.0;
        if (Math.Abs(coerced - _speed) < 1e-9) return;
        _speed = coerced;
        if (userInitiated)
        {
            _userDriven = true;
            if (_isPlaying) Announce(EffectiveLabels.PlayingAt(_speed));
            OnPlaybackChanged?.Invoke(new AgentTimelinePlaybackEvent(AgentTimelinePlaybackAction.Speed, _now, _speed));
        }
        Invalidate();
    }

    private IReadOnlyList<double> EffectiveSpeeds => _speeds is { Count: > 0 } list ? list : s_defaultSpeeds;

    // ------------------------------------------------------------------ Live mode

    private void StartLive()
    {
        _started = true;
        _isPlaying = false;
        var run = EffectiveRun();
        _liveStartedAt = run?.StartedAt ?? UtcNow();
        _liveAxis = 0.0;
        _now = Math.Max(0.0, (UtcNow() - _liveStartedAt).TotalSeconds);
        _duration = Math.Max(_now, _model.DataEnd);
        UpdateLiveAxis(animate: false);
        UpdateSummary();
        AfterJump();
    }

    private void StopLive()
    {
        _liveEnd = _now;
        double length = _model.HasOpenSpans ? Math.Max(_model.Duration, _liveEnd) : _model.Duration;
        _duration = length;
        _now = length;
        _isPlaying = false;
        _plot.SetAxis(_axisSpring.Value, length);
        double targetAxis = Math.Max(length, 1e-3);
        _axisSpring.SetTarget(targetAxis, _effectiveMotionLevel == ArcMotionLevel.Full);
        if (!_axisSpring.IsMoving)
        {
            _plot.SetAxis(targetAxis, length);
        }
        UpdateSummary();
        AfterJump();
        OnCompleted?.Invoke();
        Announce(EffectiveLabels.RunComplete(_summary));
    }

    private void UpdateLiveAxis(bool animate)
    {
        double extent = Math.Max(_now, _model.DataEnd);
        double target = AgentTimelineMath.LiveAxis(extent, _liveAxis);
        if (Math.Abs(target - _liveAxis) < 1e-9) return;
        bool first = _liveAxis <= 0.0;
        _liveAxis = target;
        if (!first && animate && _effectiveMotionLevel == ArcMotionLevel.Full)
        {
            _axisSpring.SetTarget(target, animate: true);
        }
        else
        {
            _axisSpring.Jump(target);
            _plot.SetAxis(target, extent);
        }
    }

    // ------------------------------------------------------------------ Hover, Focus, Pin & Inspector Card

    private void SetPinnedSpanCore(AgentTimelineSpan? span, bool notify)
    {
        var old = _pinnedSpan;
        int idx = _model.IndexOf(span);
        _pinnedSpan = idx >= 0 ? _model.Spans[idx].Span : null;
        _pinnedIndex = idx;

        _plot.SetPinned(idx, _effectiveMotionLevel == ArcMotionLevel.Full);
        if (idx >= 0 && _plot.HasSpanFocus)
        {
            _plot.SetRoving(idx, focused: true, focusVisible: _plot.HasVisibleSpanFocus);
        }
        SyncButtonAttributes();
        UpdateCard();
        InvalidatePlotPaint();
        InvalidateCardPaint();
        UpdateLoop();

        if (notify && !ReferenceEquals(old, _pinnedSpan))
        {
            OnSpanSelected?.Invoke(_pinnedSpan);
        }
    }

    internal void TogglePin(int spanIndex)
    {
        if (spanIndex < 0 || spanIndex >= _model.Spans.Length) return;
        SetPinnedSpanCore(_pinnedIndex == spanIndex ? null : _model.Spans[spanIndex].Span, notify: true);
    }

    internal void SetHoverSpan(int spanIndex)
    {
        if (spanIndex == _hovered) return;
        _hovered = spanIndex;
        _plot.SetHovered(spanIndex, _effectiveMotionLevel == ArcMotionLevel.Full);
        UpdateCard();
        InvalidatePlotPaint();
        InvalidateCardPaint();
        UpdateLoop();
    }

    internal void MoveRoving(AgentTimelineKeyMove move)
    {
        int from = _plot.EnsureRoving();
        int to = _model.Navigate(from, move, _now, OpenEnd);
        if (to >= 0)
        {
            _plot.SetRoving(to, focused: true, focusVisible: true);
            UpdateSpanAriaName(to);
            UpdateCard();
            InvalidatePlotPaint();
            InvalidateCardPaint();
            UpdateLoop();
        }
    }

    private void UpdateSpanAriaName(int spanIndex)
    {
        if (_plotSurfaceRef.Current is not { } plotEl) return;
        if (spanIndex >= 0 && spanIndex < _model.Spans.Length)
        {
            var info = _model.Spans[spanIndex];
            var agent = _model.Rows[info.Row].Agent;
            plotEl.SetAttributeOverride("aria-label", EffectiveLabels.DescribeSpan(agent, info.Span));
        }
        else
        {
            plotEl.SetAttributeOverride("aria-label", EffectiveLabels.Spans);
        }
    }

    private void UpdateCard()
    {
        int span = _hovered >= 0 ? _hovered : _plot.HasSpanFocus ? _plot.Roving : _pinnedIndex;
        if (span < 0 || span >= _model.Spans.Length || !_model.IsMounted(span, _now))
        {
            _card.Hide(_wall, _effectiveMotionLevel);
            InvalidateCardPaint();
            UpdateLoop();
            return;
        }
        _card.Show(BuildCardInfo(span), h => PlaceCard(span, h), _wall, _effectiveMotionLevel);
        InvalidateCardPaint();
        UpdateLoop();
    }

    private Point PlaceCard(int span, double cardHeight)
    {
        var rect = _plot.FullRect(span);
        double originX;
        double originY;
        double layerW = _containerWidth;

        if (_rootRef.Current is { } rootEl && _plotSurfaceRef.Current is { } plotEl)
        {
            var rr = rootEl.GetBoundingClientRect();
            var pr = plotEl.GetBoundingClientRect();
            if (rr.IsFinite && pr.IsFinite && rr.Width > 0f)
            {
                layerW = rr.Width;
                originX = (pr.X - rr.X) + _plot.TrackLeft + rect.X;
                originY = (pr.Y - rr.Y) + rect.Y;
            }
            else
            {
                originX = _columns.LabelWidth + _plot.TrackLeft + rect.X;
                originY = 82.0 + rect.Y;
            }
        }
        else
        {
            originX = _columns.LabelWidth + _plot.TrackLeft + rect.X;
            originY = 82.0 + rect.Y;
        }

        double x = originX - AgentTimelineLayout.CardOffset;
        x = Math.Max(AgentTimelineLayout.CardMargin, Math.Min(x, layerW - AgentTimelineLayout.HoverCardWidth - AgentTimelineLayout.CardMargin));
        double above = originY - AgentTimelineLayout.CardGap - cardHeight;
        double y = above >= 0.0 ? above : originY + AgentTimelineLayout.BarHeight + AgentTimelineLayout.CardGap;
        return new Point((float)Math.Round(x, 2), (float)Math.Round(y, 2));
    }

    private AgentTimelineCardInfo BuildCardInfo(int index)
    {
        var info = _model.Spans[index];
        var span = info.Span;
        var agent = _model.Rows[info.Row].Agent;
        double end = info.EndAt(OpenEnd);

        var notes = new List<AgentTimelineCardNote>(2);
        if (info.IsFailed)
        {
            notes.Add(new AgentTimelineCardNote(ArcIcons.CircleX, EffectiveLabels.FailedNote(span.Detail), IsDanger: true));
        }
        else if (info.IsRetry)
        {
            notes.Add(new AgentTimelineCardNote(ArcIcons.RotateCw, span.Detail ?? EffectiveLabels.RetryNote, IsDanger: false));
        }

        if (info.Handoffs.Count >= 2)
        {
            notes.Add(new AgentTimelineCardNote(ArcIcons.CornerDownRight, EffectiveLabels.HandoffsDuring(info.Handoffs.Count), IsDanger: false));
        }
        else if (info.Handoffs.Count == 1)
        {
            var handoff = _model.Handoffs[info.Handoffs[0]];
            if (handoff.FromRow == info.Row)
            {
                string to = _model.Rows[handoff.ToRow].Agent.Name;
                notes.Add(new AgentTimelineCardNote(AgentTimelineIcons.CornerUpLeft, EffectiveLabels.HandoffTo(to, handoff.Handoff.Label), IsDanger: false));
            }
            else
            {
                string from = _model.Rows[handoff.FromRow].Agent.Name;
                notes.Add(new AgentTimelineCardNote(ArcIcons.CornerDownRight, EffectiveLabels.HandoffFrom(from, handoff.Handoff.Label), IsDanger: false));
            }
        }
        else if (!info.IsFailed && !info.IsRetry && !string.IsNullOrEmpty(span.Detail))
        {
            notes.Add(new AgentTimelineCardNote(ArcIcons.Sparkles, span.Detail!, IsDanger: false));
        }

        bool isTool = info.Kind == AgentTimelineSpanKind.Tool;
        string duration = EffectiveLabels.Time(Math.Max(0.0, end - info.Start));
        string? tokens = info.Kind == AgentTimelineSpanKind.Waiting || info.Tokens <= 0 ? null : EffectiveLabels.Tokens(info.Tokens);
        string notesKey = notes.Count == 0 ? string.Empty : string.Join("/", notes.Select(n => n.Text));
        string key = string.Join("|", agent.Name, span.Label, duration, tokens, span.Tool, notesKey);

        return new AgentTimelineCardInfo
        {
            Span = index,
            Key = key,
            Dot = _plot.RowPalette(info.Row)?.Solid ?? _palette.DefaultColor(info.Row),
            Agent = agent.Name,
            Model = string.IsNullOrEmpty(agent.Model) ? null : agent.Model,
            Label = span.Label,
            Tool = isTool ? (span.Tool ?? EffectiveLabels.ToolCall) : null,
            ToolMark = span.ToolMark,
            Kind = EffectiveLabels.KindOf(info.Kind),
            Duration = duration,
            Tokens = tokens,
            Notes = notes,
        };
    }

    // ------------------------------------------------------------------ Pointer & Keyboard event handlers

    private static Point ToLocal(Element el, Point viewportPos)
    {
        var rect = el.GetBoundingClientRect();
        return new Point(viewportPos.X - rect.X, viewportPos.Y - rect.Y);
    }

    private void OnPlotPointerMove(PointerEvent e)
    {
        if (_plotSurfaceRef.Current is not { } el) return;
        var local = ToLocal(el, e.Position);
        if (_plot.IsScrubberDragging)
        {
            ScrubTo(_plot.TimeAtSurfaceX(local.X), AgentTimelinePlaybackAction.Seek, announce: false);
            return;
        }
        if (_plot.IsInAxisBand(local))
        {
            SetHoverSpan(-1);
            return;
        }
        SetHoverSpan(_plot.SpanAtSurfacePoint(local));
    }

    private void OnPlotPointerLeave(PointerEvent _)
    {
        if (!_plot.IsScrubberDragging)
        {
            SetHoverSpan(-1);
        }
    }

    private void OnPlotPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && e.Button != PointerButtons.None) return;
        if (_plotSurfaceRef.Current is not { } el) return;
        var local = ToLocal(el, e.Position);

        if (_plot.IsInAxisBand(local))
        {
            if (_isLive) return;
            _plot.SetScrubberState(focused: true, dragging: true);
            ScrubTo(_plot.TimeAtSurfaceX(local.X), AgentTimelinePlaybackAction.Seek, announce: false);
            InvalidatePlotPaint();
            UpdateLoop();
            return;
        }

        int span = _plot.SpanAtSurfacePoint(local);
        if (span >= 0)
        {
            _plot.SetRoving(span, focused: false, focusVisible: false);
            TogglePin(span);
        }
    }

    private void OnPlotPointerUp(PointerEvent e)
    {
        if (!_plot.IsScrubberDragging) return;
        if (_plotSurfaceRef.Current is { } el)
        {
            var local = ToLocal(el, e.Position);
            ScrubTo(_plot.TimeAtSurfaceX(local.X), AgentTimelinePlaybackAction.Seek, announce: false);
        }
        _plot.SetScrubberState(focused: _plot.IsScrubberFocused, dragging: false);
        AnnouncePosition();
        InvalidatePlotPaint();
        UpdateLoop();
    }

    private void OnPlotKeyDown(KeyEvent e)
    {
        AgentTimelineKeyMove? move = e.PhysicalKey switch
        {
            PhysicalKey.ArrowLeft => AgentTimelineKeyMove.Previous,
            PhysicalKey.ArrowRight => AgentTimelineKeyMove.Next,
            PhysicalKey.ArrowUp => AgentTimelineKeyMove.Up,
            PhysicalKey.ArrowDown => AgentTimelineKeyMove.Down,
            PhysicalKey.Home => AgentTimelineKeyMove.First,
            PhysicalKey.End => AgentTimelineKeyMove.Last,
            _ => null,
        };
        if (move is { } m)
        {
            MoveRoving(m);
            e.PreventDefault();
            e.StopPropagation();
            return;
        }
        if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space && e.Modifiers == KeyModifiers.None)
        {
            int idx = _plot.EnsureRoving();
            TogglePin(idx);
            e.PreventDefault();
            e.StopPropagation();
            return;
        }
        if (e.PhysicalKey == PhysicalKey.Escape && _pinnedIndex >= 0)
        {
            Unpin();
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void OnScrubberPointerDown(PointerEvent e)
    {
        if ((e.Button != PointerButtons.Left && e.Button != PointerButtons.None) || _isLive) return;
        if (_plotSurfaceRef.Current is not { } el) return;
        var local = ToLocal(el, e.Position);
        _plot.SetScrubberState(focused: true, dragging: true);
        ScrubTo(_plot.TimeAtSurfaceX(local.X), AgentTimelinePlaybackAction.Seek, announce: false);
        InvalidatePlotPaint();
        UpdateLoop();
    }

    private void OnScrubberPointerMove(PointerEvent e)
    {
        if (!_plot.IsScrubberDragging || _isLive || _plotSurfaceRef.Current is not { } el) return;
        var local = ToLocal(el, e.Position);
        ScrubTo(_plot.TimeAtSurfaceX(local.X), AgentTimelinePlaybackAction.Seek, announce: false);
    }

    private void OnScrubberPointerUp(PointerEvent e)
    {
        if (!_plot.IsScrubberDragging) return;
        if (_plotSurfaceRef.Current is { } el)
        {
            var local = ToLocal(el, e.Position);
            ScrubTo(_plot.TimeAtSurfaceX(local.X), AgentTimelinePlaybackAction.Seek, announce: false);
        }
        _plot.SetScrubberState(focused: _plot.IsScrubberFocused, dragging: false);
        AnnouncePosition();
        InvalidatePlotPaint();
        UpdateLoop();
    }

    private void OnScrubberKeyDown(KeyEvent e)
    {
        if (_isLive) return;
        bool big = (e.Modifiers & KeyModifiers.Shift) != 0;
        double? target = e.PhysicalKey switch
        {
            PhysicalKey.ArrowLeft or PhysicalKey.ArrowDown => _now - (big ? 5.0 : 0.5),
            PhysicalKey.ArrowRight or PhysicalKey.ArrowUp => _now + (big ? 5.0 : 0.5),
            PhysicalKey.PageDown => _now - 5.0,
            PhysicalKey.PageUp => _now + 5.0,
            PhysicalKey.Home => 0.0,
            PhysicalKey.End => _duration,
            _ => null,
        };
        if (target is { } t)
        {
            ScrubTo(t, AgentTimelinePlaybackAction.Seek, announce: true);
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    // ------------------------------------------------------------------ Surface invalidation helpers

    private void InvalidatePlotPaint()
    {
        _plotPaintVersion++;
        (_plotSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateStatusPaint()
    {
        _statusPaintVersion++;
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateLabelsPaint()
    {
        _labelsPaintVersion++;
        (_labelsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateLegendPaint()
    {
        _legendPaintVersion++;
        (_legendSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateCardPaint()
    {
        _cardPaintVersion++;
        (_cardSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidatePlayIconPaint()
    {
        _playIconPaintVersion++;
        (_playIconSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateAllSurfaces()
    {
        InvalidatePlotPaint();
        InvalidateStatusPaint();
        InvalidateLabelsPaint();
        InvalidateLegendPaint();
        InvalidateCardPaint();
        InvalidatePlayIconPaint();
    }

    private void InvalidateLayoutForSurfaces()
    {
        _plotLayoutVersion++;
        _labelsLayoutVersion++;
        (_plotSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_labelsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
    }

    // ------------------------------------------------------------------ Build (0 calls during playback/scrub/hover!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? AgentTimelineLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        RefreshPalette();
        _effectiveMotionLevel = ResolveMotionLevel();

        // Build can run with IsMounted set before OnMount has prepared the rows.
        // Derive the initial title and control availability from the same run as the plot.
        if (_buildCount == 1)
        {
            RebuildModel(resetStart: true);
            ApplyWidth(_containerWidthOverride ?? _containerWidth);
        }

        string edgePad = FormattableString.Invariant($"padding:0 {_columns.Padding}px;");
        bool playable = _model.Rows.Length > 0 || _isLive;

        // 1. Header: Title + retained StatusLine DrawingSurface
        var titleNode = new UIText(_actualTitle)
        {
            Style = "font-size: 14px; line-height: 15.4px; letter-spacing: -0.14px;",
            Class = "font-medium text-foreground",
        };
        titleNode.Attributes["data-slot"] = "arc-agent-timeline-title";

        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            Measure = _measureStatus,
            PaintVersion = _statusPaintVersion,
            Role = Role.Status,
            AriaLabel = _status.AccessibleName,
            Class = "block w-full select-none",
        };
        statusSurface.Attributes["data-slot"] = "arc-agent-timeline-status";

        var header = new Div
        {
            Ref = _headerRef,
            Style = edgePad + " gap: 2px;",
            Class = "flex flex-col",
            Children = [titleNode, statusSurface],
        };
        header.Attributes["data-slot"] = "arc-agent-timeline-header";

        // 2. Body: retained LabelColumn + scrollable Plot DrawingSurface + focusable Scrubber band
        var labelsSurface = new DrawingSurface(_paintLabels)
        {
            Ref = _labelsSurfaceRef,
            Measure = _measureLabels,
            PaintVersion = _labelsPaintVersion,
            LayoutVersion = _labelsLayoutVersion,
            Role = Role.Presentation,
            Class = "block shrink-0 select-none",
        };
        labelsSurface.Attributes["data-slot"] = "arc-agent-timeline-labels";

        var plotSurface = new DrawingSurface(_paintPlot)
        {
            Ref = _plotSurfaceRef,
            Measure = _measurePlot,
            PaintVersion = _plotPaintVersion,
            LayoutVersion = _plotLayoutVersion,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = labels.Spans,
            TabIndex = 0,
            Class = "block shrink-0 select-none outline-none cursor-pointer",
            OnPointerMove = OnPlotPointerMove,
            OnPointerLeave = OnPlotPointerLeave,
            OnPointerDown = OnPlotPointerDown,
            OnPointerUp = OnPlotPointerUp,
            OnKeyDown = OnPlotKeyDown,
            OnFocus = _ =>
            {
                _plot.SetSpanFocus(true, true);
                UpdateSpanAriaName(_plot.Roving);
                UpdateCard();
                InvalidatePlotPaint();
            },
            OnBlur = _ =>
            {
                _plot.SetSpanFocus(false, false);
                if (_plot.IsScrubberDragging)
                {
                    _plot.SetScrubberState(false, false);
                }
                UpdateCard();
                InvalidatePlotPaint();
            },
        };
        plotSurface.Attributes["data-slot"] = "arc-agent-timeline-plot";

        var plotChildren = new NodeList { plotSurface };
        if (!_isLive)
        {
            var scrubberBand = new Div
            {
                Ref = _scrubberRef,
                Role = Role.Slider,
                AriaLabel = labels.RunTime,
                TabIndex = 0,
                Style = FormattableString.Invariant(
                    $"position: absolute; left: 0px; right: 0px; bottom: 0px; height: {AgentTimelineLayout.AxisHeight:0}px;"),
                Class = "cursor-ew-resize outline-none",
                OnPointerDown = OnScrubberPointerDown,
                OnPointerMove = OnScrubberPointerMove,
                OnPointerUp = OnScrubberPointerUp,
                OnKeyDown = OnScrubberKeyDown,
                OnFocus = _ =>
                {
                    _plot.SetScrubberState(true, _plot.IsScrubberDragging);
                    InvalidatePlotPaint();
                    UpdateLoop();
                },
                OnBlur = _ =>
                {
                    _plot.SetScrubberState(false, false);
                    InvalidatePlotPaint();
                    UpdateLoop();
                },
            };
            scrubberBand.Attributes["data-slot"] = "arc-agent-timeline-scrubber";
            scrubberBand.Attributes["aria-valuemin"] = "0";
            scrubberBand.Attributes["aria-valuemax"] = _duration.ToString("0.#", CultureInfo.InvariantCulture);
            scrubberBand.Attributes["aria-valuenow"] = _now.ToString("0.#", CultureInfo.InvariantCulture);
            scrubberBand.Attributes["aria-valuetext"] = labels.ScrubberValue(_now, _duration);
            plotChildren.Add(scrubberBand);
        }

        var plotContainer = new Div
        {
            Ref = _plotContainerRef,
            Class = "relative block shrink-0",
            Children = plotChildren,
        };

        var scroller = new Div
        {
            Ref = _scrollerRef,
            Class = _scrollable ? "flex-1 min-w-0 overflow-x-auto" : "flex-1 min-w-0 overflow-hidden",
            Children = [plotContainer],
        };
        scroller.Attributes["data-slot"] = "arc-agent-timeline-scroller";

        var body = new Div
        {
            Class = "flex w-full items-start",
            Children = [labelsSurface, scroller],
        };
        body.Attributes["data-slot"] = "arc-agent-timeline-body";

        // 3. Footer: Playback controls (hidden in live mode) + Legend DrawingSurface
        var footerChildren = new NodeList();
        if (!_isLive)
        {
            string playAria = _phase == AgentTimelinePhase.Running
                ? labels.Pause
                : _phase == AgentTimelinePhase.Finished ? labels.Replay : labels.Play;

            var playIconSurface = new DrawingSurface(_paintPlayIcon)
            {
                Ref = _playIconSurfaceRef,
                Measure = static _ => new Size(16f, 16f),
                PaintVersion = _playIconPaintVersion,
                Class = "block size-4 shrink-0 pointer-events-none",
            };

            var playBtn = new UIButton
            {
                Ref = _playBtnRef,
                AriaLabel = playAria,
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex size-8 shrink-0 items-center justify-center rounded-[13px] border border-border bg-surface text-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    playable ? "hover:bg-surface-muted cursor-pointer" : "opacity-40 cursor-not-allowed"),
                OnClick = _ =>
                {
                    if (_model.Rows.Length == 0 && !_isLive) return;
                    _userDriven = true;
                    if (_phase == AgentTimelinePhase.Running) PauseCore(announce: true, raise: true);
                    else PlayCore(announce: true, raise: true);
                },
                Children = [playIconSurface],
            };
            playBtn.Attributes["type"] = "button";
            playBtn.Attributes["title"] = playAria;
            playBtn.Attributes["data-slot"] = "arc-agent-timeline-play";
            if (!playable) playBtn.Attributes["disabled"] = "true";

            var restartBtn = new UIButton
            {
                Ref = _restartBtnRef,
                AriaLabel = labels.Restart,
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex size-8 shrink-0 items-center justify-center rounded-[13px] border-0 bg-transparent text-secondary transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    playable ? "hover:bg-surface-muted hover:text-foreground cursor-pointer" : "opacity-40 cursor-not-allowed"),
                OnClick = _ =>
                {
                    if (_model.Rows.Length == 0 && !_isLive) return;
                    _userDriven = true;
                    RestartCore(announce: true, raise: true);
                },
                Children = [ArcSpecialAiParts.Glyph(FitPlot ? AiMarks.Regenerate : ArcIcons.RotateCcw, "size-4 shrink-0 pointer-events-none")],
            };
            restartBtn.Attributes["type"] = "button";
            restartBtn.Attributes["title"] = labels.Restart;
            restartBtn.Attributes["data-slot"] = "arc-agent-timeline-restart";
            if (!playable) restartBtn.Attributes["disabled"] = "true";

            var controlsChildren = new NodeList { playBtn, restartBtn };

            var speeds = EffectiveSpeeds;
            if (speeds.Count > 1)
            {
                var speedButtons = new NodeList(speeds.Count);
                var speedRefs = new Ref<Element>[speeds.Count];
                bool hasPreset = false;
                foreach (double speed in speeds) hasPreset |= Math.Abs(speed - _speed) < 1e-9;
                for (int i = 0; i < speeds.Count; i++)
                {
                    int index = i;
                    double sp = speeds[i];
                    bool active = Math.Abs(sp - _speed) < 1e-9;
                    string label = labels.SpeedOption(sp);
                    var spBtn = new UIButton(label)
                    {
                        Key = FormattableString.Invariant($"spd-{i}-{sp:0.##}"),
                        Ref = speedRefs[i] = new Ref<Element>(),
                        TabIndex = active || (!hasPreset && i == 0) ? 0 : -1,
                        OnKeyDown = e =>
                        {
                            int target = AiTabStop.Move(e, index, speeds.Count);
                            if (target < 0) return;
                            SelectSpeed(speeds[target], userInitiated: true);
                            speedRefs[target].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                        },
                        Style = "height: 30px; min-width: 38px;",
                        Class = ArcSpecialAiParts.Cn(
                            "inline-flex items-center justify-center rounded-[10px] px-2.5 text-[13px] font-medium tabular-nums transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            active
                                ? "bg-surface text-foreground shadow-resting"
                                : "bg-transparent text-secondary hover:text-foreground"),
                        OnClick = _ => SelectSpeed(sp, userInitiated: true),
                    };
                    spBtn.Attributes["type"] = "button";
                    spBtn.Attributes["aria-pressed"] = active ? "true" : "false";
                    spBtn.Attributes["data-speed"] = sp.ToString("0.##", CultureInfo.InvariantCulture);
                    speedButtons.Add(spBtn);
                }

                var speedGroup = new Div
                {
                    Role = Role.Group,
                    AriaLabel = labels.PlaybackSpeed,
                    Style = "height: 38px; padding: 3px;",
                    Class = "inline-flex items-center gap-0.5 rounded-[14px] border border-border-subtle bg-surface-muted/70",
                    Children = speedButtons,
                };
                speedGroup.Attributes["data-slot"] = "arc-agent-timeline-speed";
                controlsChildren.Add(speedGroup);
            }

            var controls = new Div
            {
                Style = "gap: 6px;",
                Class = "flex shrink-0 items-center",
                Children = controlsChildren,
            };
            controls.Attributes["data-slot"] = "arc-agent-timeline-controls";
            footerChildren.Add(controls);
        }

        var legendSurface = new DrawingSurface(_paintLegend)
        {
            Ref = _legendSurfaceRef,
            Measure = _measureLegend,
            PaintVersion = _legendPaintVersion,
            Role = Role.Group,
            AriaLabel = labels.Legend,
            Class = "block select-none",
        };
        legendSurface.Attributes["data-slot"] = "arc-agent-timeline-legend";
        footerChildren.Add(legendSurface);

        var footer = new Div
        {
            Ref = _footerRef,
            Style = edgePad + " gap: 12px 16px;",
            Class = "flex flex-wrap items-center justify-between",
            Children = footerChildren,
        };
        footer.Attributes["data-slot"] = "arc-agent-timeline-footer";

        // 4. Floating span inspector card overlay (retained DrawingSurface, 0 DOM rebuilds on hover/glide!)
        var cardOverlay = new DrawingSurface(_paintCard)
        {
            Ref = _cardSurfaceRef,
            OnContentBoxChanged = (box, _) =>
            {
                if (_containerWidthOverride is null && box.Width > 0 && Math.Abs(box.Width + 2 - _containerWidth) > 0.25)
                    ApplyWidth(box.Width + 2);
            },
            PaintVersion = _cardPaintVersion,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 z-30 block",
        };
        cardOverlay.Attributes["data-slot"] = "arc-agent-timeline-card";
        cardOverlay.Attributes["aria-hidden"] = "true";

        // 5. Polite screen-reader announcer
        var announcer = new Div
        {
            Ref = _announcerRef,
            Role = Role.Status,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-agent-timeline-announcer";

        string widthStyle = _containerWidthOverride is { } cw
            ? FormattableString.Invariant($"width: {cw:0}px; max-width: {AgentTimelineLayout.MaxCardWidth:0}px; padding-top: 18px; padding-bottom: 18px; gap: 16px;")
            : FormattableString.Invariant($"max-width: {AgentTimelineLayout.MaxCardWidth:0}px; padding-top: 18px; padding-bottom: 18px; gap: 16px;");

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = _actualTitle,
            Style = widthStyle,
            Children = [header, body, footer, cardOverlay, announcer],
        };
        root.Attributes["data-phase"] = _phase.ToString().ToLowerInvariant();
        root.Attributes["data-pinned"] = _pinnedIndex >= 0 ? "true" : "false";
        root.Attributes["data-narrow"] = _narrow ? "true" : "false";
        root.Attributes["data-scrollable"] = _scrollable ? "true" : "false";
        root.Attributes["data-live"] = _isLive ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-agent-timeline",
            "relative flex w-full flex-col rounded-[24px] border border-border bg-surface text-foreground",
            Class,
            Rest);
    }
}
