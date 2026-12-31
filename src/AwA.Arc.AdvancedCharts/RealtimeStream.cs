using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so
/// points slide smoothly in at 60fps via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/>
/// with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers &amp;
/// non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect
/// exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.
/// </summary>
public sealed partial class RealtimeStream : Component
{
    /// <summary>How fast the view closes its distance to the live edge (per second); also the glide after a pause.</summary>
    private const double GlideRate = 5.0;

    /// <summary>How fast the value axis closes its distance to its target (per second).</summary>
    private const double AxisRate = 7.0;

    /// <summary>How long an anomaly marker takes to pop in, in seconds.</summary>
    private const double PopSeconds = 0.42;

    /// <summary>The most readings kept while the view holds still and the feed keeps coming.</summary>
    internal const int MaxRetained = 200_000;

    private const double MaxFrameDt = 0.05;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly double s_ticksPerStamp = (double)TimeSpan.TicksPerSecond / Stopwatch.Frequency;
    private static readonly string[] s_simCauses = ["Cache flush", "Retry burst", "Slow replica", "Cold start"];

    // Discrete button-toggle state (mutates ONLY on explicit user pause/resume click or key)
    private State<bool> _pausedButtonState = new(false);

    // Surface refs for zero-DOM-rebuild repainting
    private readonly Ref<Element> _plotSurfaceRef = new();
    private readonly Ref<Element> _headerValueSurfaceRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly Ref<Element> _statsSurfaceRef = new();

    private readonly RealtimeStreamBuffer _buffer = new();
    private readonly List<RealtimeStreamMarker> _markers = new();
    private readonly List<ExtraSeriesState> _extraSeries = new();
    private readonly List<ExtraSeriesRenderData> _extraRenderScratch = new();
    private readonly List<RealtimeStreamTooltipRow> _tooltipRows = new(5);
    private readonly List<DigitReelSlot> _digitReels = new(12);
    private readonly RealtimeStreamRenderer _renderer = new();

    private INotifyCollectionChanged? _subscribed;
    private IEnumerable<RealtimeStreamPoint>? _lastPointsRef;
    private IReadOnlyList<RealtimeStreamSeries>? _lastExtraSeriesRef;

    // View & axis state (plain fields — NEVER State<T>!)
    private TimeSpan _offset = DateTimeOffset.Now.Offset;
    private long _headTicks;
    private long _arrivalTicks;
    private int _decimals;
    private bool _explicitPaused;
    private bool _lastPropIsPaused;
    private bool _pauseInitialized;
    private bool _isHeld;
    private RealtimeStreamPausedChangedEventArgs? _pendingPausedEvent;
    private int _pendingPausedVersion;
    private bool _hoverHold;
    private bool _touchHold;
    private bool _keyHold;
    private bool _gliding;
    private long _cursorSequence = -1;
    private double? _pointerX;
    private bool _isPointerCaptured;
    private bool _isPlotFocused;
    private bool _keyboardFocusVisible;

    private int _rangeFirst = -1;
    private int _rangeLast = -1;
    private long _rangeDropped = -1;
    private double _rangeLow;
    private double _rangeHigh;
    private string _trimmedUnit = string.Empty;
    private double _axisLow;
    private double _axisHigh = 1.0;
    private double _targetLow;
    private double _targetHigh = 1.0;
    private bool _hasAxis;
    private string? _spoken;

    // Tooltip animation state
    private StreamPointSpring _tooltipPosition;
    private StreamEaseTween _tooltipPresence = new(0.0);
    private bool _tooltipOpen;
    private Size _tooltipSize;
    private long _tipSequence = -2;
    private int _tipStamp = -1;
    private int _textStamp;

    // Header rolling-digit odometer & pulse state
    private string _lastDigitString = string.Empty;
    private double _pulsePhase;
    private bool _hasLastDigitInit;

    // Cached stats
    private double _statCurrent;
    private double _statAvg;
    private double _statPeak;
    private bool _statsDirty = true;

    // Surface box & text engine tracking
    private Rect _plotBox;
    private TextEngine? _lastTextEngine;

    // Built-in simulated feed state (active only when no external Points/Append is provided)
    private bool _externalFeed;
    private bool _simSeeded;
    private int _simStep;
    private double _simPhase;
    private double _simAccumSec;
    private DateTimeOffset _simLastTime;
    private readonly Random _simRandom = new(4817);

    // Prop change tracking
    private TimeSpan _lastWindowDuration;
    private TimeSpan _lastInterval;
    private double? _lastMinimum;
    private double? _lastMaximum;
    private string? _lastUnit;
    private string? _lastEmptyLabel;
    private Func<double, string>? _lastValueFormatter;
    private Func<DateTimeOffset, string>? _lastTimeFormatter;
    private double _lastPlotHeight;
    private bool _lastSmoothCurve;
    private bool _propsSyncedOnce;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    // UIClock animation loop & cached delegates
    private Ref<Element>? _demoRoot;
    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastLoopTick;
    private bool _hasLastLoopTick;
    private bool _inTick;
    private bool _tickKeepRequested;
    private Action? _onTickDelegate;
    private Action<DrawingSurfacePaintContext>? _plotPaintDelegate;
    private Action<Rect, float>? _plotBoxChangedDelegate;
    private Action<DrawingSurfacePaintContext>? _headerPaintDelegate;
    private Action<DrawingSurfacePaintContext>? _statusPaintDelegate;
    private Action<DrawingSurfacePaintContext>? _statsPaintDelegate;
    private Func<double, string>? _formatValueDelegate;
    private Func<long, string>? _formatTimeDelegate;
    private double _cachedStatCurrentVal = double.NaN;
    private double _cachedStatAvgVal = double.NaN;
    private double _cachedStatPeakVal = double.NaN;
    private string _cachedStatCurrentStr = string.Empty;
    private string _cachedStatAvgStr = string.Empty;
    private string _cachedStatPeakStr = string.Empty;
    private int _cachedStatsTextStamp = -1;
    private int _buildCount;

    // ---- Official TKCode.Arc public API -------------------------------------------------------------------------

    /// <summary>Readings in ascending time. An <see cref="INotifyCollectionChanged"/> source is watched and new items are appended.</summary>
    public IEnumerable<RealtimeStreamPoint>? Points { get; set; }

    /// <summary>What is measured, such as "Checkout latency"; shown above the value and names the chart for assistive technology.</summary>
    public string? Label { get; set; }

    /// <summary>Unit after each value, such as " ms" or "%".</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>How much time the plot shows (default 30 seconds).</summary>
    public TimeSpan WindowDuration { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>The usual time between readings (default 1 second). The view trails the newest reading by this.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Height of the plot in pixels, without the time labels (default 200).</summary>
    public double PlotHeight { get; set; } = 200.0;

    /// <summary>Formats values (default: grouped, one decimal at most, true minus sign, then <see cref="Unit"/>).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Formats times (default: HH:mm:ss, in the offset the readings carry).</summary>
    public Func<DateTimeOffset, string>? TimeFormatter { get; set; }

    /// <summary>Holds the view still; readings that arrive meanwhile are kept (controllable two-way with <see cref="IsPausedChanged"/>).</summary>
    public bool IsPaused { get; set; }

    /// <summary>Callback invoked when <see cref="IsPaused"/> changes via the status button or keyboard.</summary>
    public Action<bool>? IsPausedChanged { get; set; }

    /// <summary>Holds the view still while the pointer is over the plot (default true).</summary>
    public bool IsPauseOnHover { get; set; } = true;

    /// <summary>Fixed lower end of the value axis (null: follow the data in view).</summary>
    public double? Minimum { get; set; }

    /// <summary>Fixed upper end of the value axis (null: follow the data in view).</summary>
    public double? Maximum { get; set; }

    /// <summary>Message shown before the first reading.</summary>
    public string EmptyLabel { get; set; } = "Waiting for data";

    /// <summary>Text of the status button while the view follows the feed.</summary>
    public string LiveLabel { get; set; } = "Live";

    /// <summary>Text of the status button while the view holds still.</summary>
    public string PausedLabel { get; set; } = "Paused";

    /// <summary>True while the view holds still for any reason: <see cref="IsPaused"/>, the pointer, or the keyboard.</summary>
    public bool IsHeld => _isHeld;

    /// <summary>Raised when the view starts or stops holding still, for any reason.</summary>
    public event EventHandler<RealtimeStreamPausedChangedEventArgs>? PausedChanged;

    /// <summary>Optional delegate alias for <see cref="PausedChanged"/> for declarative object-initializer usage.</summary>
    public Action<RealtimeStreamPausedChangedEventArgs>? OnPausedChanged { get; set; }

    // ---- Enhanced telemetry & visual options --------------------------------------------------------------------

    /// <summary>Optional secondary series overlaid on the same time and value axes.</summary>
    public IReadOnlyList<RealtimeStreamSeries>? ExtraSeries { get; set; }

    /// <summary>Uses Fritsch-Carlson monotone cubic spline interpolation when true (default true), or straight polyline when false.</summary>
    public bool SmoothCurve { get; set; } = true;

    /// <summary>Optional horizontal alert threshold line; breaches tint the leading head dot in danger hue.</summary>
    public double? Threshold { get; set; }

    /// <summary>Optional pill label shown next to <see cref="Threshold"/> (e.g. "SLA 250 ms").</summary>
    public string? ThresholdLabel { get; set; }

    /// <summary>Optional lower bound of a translucent target/healthy reference band.</summary>
    public double? ThresholdBandMin { get; set; }

    /// <summary>Optional upper bound of a translucent target/healthy reference band.</summary>
    public double? ThresholdBandMax { get; set; }

    /// <summary>Shows the compact live Current / Average / Peak tabular readout strip beneath the plot (default true).</summary>
    public bool ShowStats { get; set; } = true;

    /// <summary>Removes the outer card frame/padding for seamless embedding inside custom layouts (default false).</summary>
    public bool Frameless { get; set; }

    /// <summary>
    /// Controls the built-in simulated telemetry generator. Null (default) auto-enables simulation only when
    /// <see cref="Points"/> is null and no readings have been pushed via <see cref="Append(DateTimeOffset, double, string?)"/>.
    /// Set to <c>false</c> to start empty ("Waiting for data") until readings arrive.
    /// </summary>
    public bool? UseBuiltInFeed { get; set; }

    // ---- Token tuning properties (matching TKCode.Arc RealtimeStreamToken defaults) -----------------------------

    public double Gutter { get; set; } = 44.0;
    public double NarrowGutter { get; set; } = 32.0;
    public double TimeAxisHeight { get; set; } = 26.0;
    public double TimeLabelGap { get; set; } = 28.0;
    public double LineThickness { get; set; } = 2.0;
    public double MarkerRadius { get; set; } = 6.0;

    // ---- Backwards-compatible legacy AwA.Arc API ----------------------------------------------------------------

    /// <summary>Legacy title alias (used when <see cref="Label"/> is not set).</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle shown below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Legacy initial sample count for built-in simulation.</summary>
    public int Capacity { get; set; } = 36;

    /// <summary>Legacy interval in milliseconds; overrides <see cref="Interval"/> when explicitly set (&gt; 0).</summary>
    public int? IntervalMs { get; set; }

    /// <summary>Legacy window duration in milliseconds; overrides <see cref="WindowDuration"/> when explicitly set (&gt; 0).</summary>
    public int? WindowMs { get; set; }

    /// <summary>Legacy auto-start flag (default true). Setting false starts paused.</summary>
    public bool AutoStart { get; set; } = true;

    /// <summary>Legacy alias for <see cref="IsPauseOnHover"/>.</summary>
    public bool PauseOnHover { get; set; } = true;

    /// <summary>Legacy initial sample list for built-in simulation.</summary>
    public IReadOnlyList<double>? InitialSamples { get; set; }

    /// <summary>Legacy custom sample generator for built-in simulation.</summary>
    public Func<int, double>? SampleGenerator { get; set; }

    /// <summary>Legacy plot height in logical pixels; overrides <see cref="PlotHeight"/> when explicitly set (&gt; 0).</summary>
    public float? Height { get; set; }

    /// <summary>Optional explicit primary line color (defaults to <c>tokens.Series1</c>).</summary>
    public Color? StrokeColor { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Internal & test inspection hooks -----------------------------------------------------------------------

    /// <summary>Optional deterministic clock override (in ticks) for unit tests.</summary>
    public Func<long>? Clock { get; set; }

    /// <summary>Sink for assistive technology announcements.</summary>
    public Action<string>? SpokenSink { get; set; }

    internal RealtimeStreamBuffer Buffer => _buffer;
    internal IReadOnlyList<RealtimeStreamMarker> Markers => _markers;
    public int PointCount => _buffer.Count;
    public long DroppedCount => _buffer.Dropped;
    public long LastTicks => _buffer.Count > 0 ? _buffer.LastTicks : 0L;
    public int MarkerCount => _markers.Count;
    public double MarkerProgressAt(int index) => _markers[index].Progress;
    public long HeadTicks => _headTicks;
    public long WindowTicks => Math.Max(TimeSpan.TicksPerMillisecond * 100, EffectiveWindowDuration.Ticks);
    public long OffsetTicks => _offset.Ticks;
    public double AxisLow => _axisLow;
    public double AxisHigh => _axisHigh;
    public double TargetLow => _targetLow;
    public double TargetHigh => _targetHigh;
    public bool IsEmpty => _buffer.Count == 0;
    public string? Spoken => _spoken;
    public int BuildCount => _buildCount;
    public int GeometryBuilds => _renderer.GeometryBuilds;
    public double TimeStepSeconds => _renderer.TimeStepSeconds;
    public double TooltipOpacity => _tooltipPresence.Value;
    public bool IsLoopRunning => _loopTimer is not null;
    public bool IsGliding => _gliding;

    internal TimeSpan EffectiveWindowDuration =>
        WindowMs is { } wms && wms > 0 ? TimeSpan.FromMilliseconds(wms) : WindowDuration;

    internal TimeSpan EffectiveInterval =>
        IntervalMs is { } ims && ims > 0 ? TimeSpan.FromMilliseconds(ims) : Interval;

    internal double EffectivePlotHeight =>
        Height is { } h && h > 0f ? Math.Max(80.0, h) : Math.Max(80.0, PlotHeight);

    internal string EffectiveLabel =>
        !string.IsNullOrEmpty(Label) ? Label! : (!string.IsNullOrEmpty(Title) ? Title! : string.Empty);

    private bool EffectivePauseOnHover => IsPauseOnHover && PauseOnHover;

    private bool IsBuiltInFeedActive =>
        UseBuiltInFeed ?? (Points is null && !_externalFeed);

    private bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    /// <summary>Index of the reading currently under the crosshair/keyboard cursor, or -1.</summary>
    public int CursorIndex
    {
        get
        {
            if (_cursorSequence < 0) return -1;
            long idx = _cursorSequence - _buffer.Dropped;
            return idx >= 0 && idx < _buffer.Count ? (int)idx : -1;
        }
    }

    /// <summary>The first and last readings in view, found by binary search (first &gt; last when none).</summary>
    public (int First, int Last) VisibleRange
    {
        get
        {
            if (IsEmpty) return (0, -1);
            return (_buffer.LowerBound(_headTicks - WindowTicks), _buffer.UpperBound(_headTicks) - 1);
        }
    }

    /// <summary>The interpolated value of the line at the right edge of the plot.</summary>
    public double LeadingValue
    {
        get
        {
            if (IsEmpty) return 0.0;
            int after = _buffer.UpperBound(_headTicks);
            if (after == 0) return _buffer.ValueAt(0);
            if (after >= _buffer.Count) return _buffer.ValueAt(_buffer.Count - 1);
            long fromTicks = _buffer.TicksAt(after - 1);
            long toTicks = _buffer.TicksAt(after);
            double t = toTicks == fromTicks ? 1.0 : (double)(_headTicks - fromTicks) / (toTicks - fromTicks);
            return RealtimeStreamMath.Mix(_buffer.ValueAt(after - 1), _buffer.ValueAt(after), t);
        }
    }

    /// <summary>The whole chart in words for assistive technology.</summary>
    public string Summary
    {
        get
        {
            string name = string.IsNullOrEmpty(EffectiveLabel) ? "Realtime stream" : EffectiveLabel;
            if (IsEmpty)
            {
                return $"{name}. {EmptyLabel}.";
            }
            var (first, last) = VisibleRange;
            int count = Math.Max(0, last - first + 1);
            return $"{name}. Latest {FormatValue(_buffer.ValueAt(_buffer.Count - 1))} at {FormatTime(_buffer.LastTicks)}. {count} readings in view.";
        }
    }

    // ---- Public imperative feed API (exact TKCode.Arc signatures) -----------------------------------------------

    /// <summary>Adds a reading; ignores non-finite values and timestamps older than the newest reading.</summary>
    public void Append(RealtimeStreamPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        Append(point.Time, point.Value, point.Anomaly);
    }

    /// <summary>Adds a reading without allocating a point; a non-null <paramref name="anomaly"/> becomes its marker text.</summary>
    public void Append(DateTimeOffset time, double value, string? anomaly = null)
    {
        _externalFeed = true;
        if (AddReading(time, value, anomaly, live: true))
        {
            AfterData(live: true);
        }
    }

    /// <summary>Forgets every reading.</summary>
    public void Clear()
    {
        ClearData();
        AfterData(live: false);
    }

    // ---- Lifecycle ----------------------------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
        UnsubscribePrimary();
        UnsubscribeExtraSeries();
        _buffer.Clear();
        _markers.Clear();
        _extraSeries.Clear();
        _tooltipRows.Clear();
        _digitReels.Clear();
        _lastTextEngine = null;
    }

    // ---- Data ingestion & buffer management ---------------------------------------------------------------------

    private long NowClockTicks()
    {
        if (Clock is { } customClock)
        {
            return customClock();
        }
        if (Root?.Clock is { } uiClock)
        {
            return uiClock.Now.Ticks;
        }
        return (long)(Stopwatch.GetTimestamp() * s_ticksPerStamp);
    }

    private void ClearData()
    {
        _buffer.Clear();
        _markers.Clear();
        _decimals = 0;
        _cursorSequence = -1;
        _spoken = null;
        _hasAxis = false;
        _rangeFirst = _rangeLast = -1;
        _rangeDropped = -1;
        _statsDirty = true;
        _lastDigitString = string.Empty;
        _digitReels.Clear();
        _hasLastDigitInit = false;
        HideTooltip();
    }

    private bool AddReading(DateTimeOffset time, double value, string? anomaly, bool live)
    {
        long ticks = time.UtcTicks;
        if (!_buffer.Add(ticks, value, anomaly))
        {
            return false;
        }
        _offset = time.Offset;
        if (_decimals == 0 && Math.Round(value) != value)
        {
            _decimals = 1;
        }
        if (anomaly is not null)
        {
            long sequence = _buffer.Dropped + _buffer.Count - 1;
            _markers.Add(new RealtimeStreamMarker(sequence, live && IsFullMotion ? 0.0 : 1.0));
            if (live)
            {
                Say($"Anomaly at {FormatTime(ticks)}: {FormatValue(value)}, {anomaly}");
            }
        }
        return true;
    }

    private void AfterData(bool live)
    {
        long now = NowClockTicks();
        _arrivalTicks = now;
        if (IsEmpty)
        {
            _headTicks = 0;
            ClearReading();
        }
        else if (!_isHeld)
        {
            if (!IsFullMotion)
            {
                _headTicks = _buffer.LastTicks;
            }
            else if (!live || _buffer.Count == 1)
            {
                _headTicks = LiveEdge(now);
            }
        }
        else
        {
            _headTicks = Math.Clamp(_headTicks, _buffer.FirstTicks, _buffer.LastTicks);
        }

        Trim();
        _statsDirty = true;
        UpdateHeaderDigits(jump: !live || !IsFullMotion);

        if (!_isHeld || !live)
        {
            UpdateRange(force: !live);
            _renderer.MarkGeometryDirty();
            if (IsMounted)
            {
                if (IsFullMotion && !IsEmpty)
                {
                    EnsureLoop();
                }
                InvalidateAllSurfaces();
            }
        }
        else if (IsMounted)
        {
            // Even when held, update header readout if latest reading arrived
            InvalidateHeaderAndStats();
        }
    }

    private void Trim()
    {
        if (_buffer.Count == 0) return;
        int keep = _buffer.LowerBound(_headTicks - WindowTicks * 2);
        int drop = Math.Max(0, keep - 1);
        if (_buffer.Count - drop > MaxRetained)
        {
            drop = _buffer.Count - MaxRetained;
        }
        if (drop < 32 && _buffer.Count < MaxRetained)
        {
            return;
        }
        _buffer.DropFirst(drop);
        int gone = 0;
        while (gone < _markers.Count && _markers[gone].Sequence < _buffer.Dropped)
        {
            gone++;
        }
        if (gone > 0)
        {
            _markers.RemoveRange(0, gone);
        }
        _headTicks = Math.Max(_headTicks, _buffer.FirstTicks);
    }

    private void ReloadFromPoints()
    {
        ClearData();
        if (Points is { } points)
        {
            foreach (var point in points)
            {
                if (point is not null)
                {
                    AddReading(point.Time, point.Value, point.Anomaly, live: false);
                }
            }
        }
        AfterData(live: false);
    }

    private void SubscribePrimary()
    {
        if (_subscribed is null && Points is INotifyCollectionChanged source)
        {
            _subscribed = source;
            source.CollectionChanged += OnPointsChanged;
        }
    }

    private void UnsubscribePrimary()
    {
        if (_subscribed is not null)
        {
            _subscribed.CollectionChanged -= OnPointsChanged;
            _subscribed = null;
        }
    }

    private void OnPointsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewItems is { } items:
                bool added = false;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] is RealtimeStreamPoint pt)
                    {
                        added |= AddReading(pt.Time, pt.Value, pt.Anomaly, live: true);
                    }
                }
                if (added)
                {
                    AfterData(live: true);
                }
                break;
            case NotifyCollectionChangedAction.Remove when e.OldStartingIndex == 0:
                // A feed that trims its own history: the chart keeps what it needs and trims on its own.
                break;
            default:
                ReloadFromPoints();
                break;
        }
    }

    private void SyncExtraSeries()
    {
        if (ReferenceEquals(_lastExtraSeriesRef, ExtraSeries))
        {
            return;
        }
        UnsubscribeExtraSeries();
        _extraSeries.Clear();
        _lastExtraSeriesRef = ExtraSeries;

        if (ExtraSeries is not { Count: > 0 } list)
        {
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            var s = list[i];
            if (s is null) continue;
            var state = new ExtraSeriesState(s, i + 1);
            state.Reload();
            state.Subscribe(OnExtraSeriesChanged);
            _extraSeries.Add(state);
        }
        _rangeFirst = -1;
        UpdateRange(force: true);
        _renderer.MarkGeometryDirty();
    }

    private void UnsubscribeExtraSeries()
    {
        for (int i = 0; i < _extraSeries.Count; i++)
        {
            _extraSeries[i].Unsubscribe();
        }
    }

    private void OnExtraSeriesChanged()
    {
        UpdateRange(force: true);
        _renderer.MarkGeometryDirty();
        InvalidateAllSurfaces();
    }

    // ---- Built-in simulated feed (for legacy/zero-config callers) -----------------------------------------------

    private void EnsureSimSeeded()
    {
        if (_simSeeded || !IsBuiltInFeedActive || _buffer.Count > 0)
        {
            return;
        }
        _simSeeded = true;

        var interval = EffectiveInterval;
        long intervalMs = Math.Max(60L, (long)interval.TotalMilliseconds);
        long windowMs = Math.Max(intervalMs * 6, (long)EffectiveWindowDuration.TotalMilliseconds);
        int needed = (int)(windowMs / intervalMs) + 4;
        int count = Math.Max(12, Math.Max(Capacity, needed));

        // Deterministic base timestamp rounded to whole seconds
        var now = DateTimeOffset.Now;
        var baseEnd = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, now.Offset);
        var start = baseEnd.AddMilliseconds(-(count - 1) * intervalMs);

        for (int i = 0; i < count; i++)
        {
            var t = start.AddMilliseconds(i * intervalMs);
            double v = GenerateSimSample(i, out string? anomaly);
            AddReading(t, v, anomaly, live: false);
        }
        _simStep = count;
        _simLastTime = start.AddMilliseconds((count - 1) * intervalMs);
        AfterData(live: false);
    }

    private double GenerateSimSample(int step, out string? anomaly)
    {
        anomaly = null;
        if (InitialSamples is { Count: > 0 } init && step < init.Count)
        {
            return Math.Max(0.0, init[step]);
        }
        if (SampleGenerator is { } gen)
        {
            double gv = Math.Max(0.0, gen(step));
            if (Threshold is { } thr && gv >= thr) anomaly = "Spike";
            else if (gv > 260.0) anomaly = "Spike";
            return gv;
        }

        _simPhase += 0.18;
        double latency = 142.0 + 26.0 * Math.Sin(_simPhase) + _simRandom.NextDouble() * 18.0;
        if (step > 4 && (step % 16 == 11 || _simRandom.Next(18) == 0))
        {
            latency += 90.0 + _simRandom.NextDouble() * 70.0;
            anomaly = s_simCauses[_simRandom.Next(s_simCauses.Length)];
        }
        return Math.Round(Math.Max(20.0, latency));
    }

    private void StepBuiltInSim(double dt)
    {
        if (!IsBuiltInFeedActive || _explicitPaused)
        {
            return;
        }
        double intervalSec = Math.Max(0.06, EffectiveInterval.TotalSeconds);
        _simAccumSec += dt;
        int safety = 0;
        bool added = false;
        while (_simAccumSec >= intervalSec && safety++ < 6)
        {
            _simAccumSec -= intervalSec;
            _simLastTime = _simLastTime.AddSeconds(intervalSec);
            double v = GenerateSimSample(_simStep++, out string? anomaly);
            added |= AddReading(_simLastTime, v, anomaly, live: true);
        }
        if (added)
        {
            AfterData(live: true);
        }
    }

    // ---- View motion, easing & 60fps loop -----------------------------------------------------------------------

    /// <summary>
    /// Where the right edge of the plot belongs at <paramref name="now"/>: the newest reading's time, plus what has passed
    /// since it arrived, minus <see cref="Interval"/>, and never past the newest reading.
    /// </summary>
    internal long LiveEdge(long now)
    {
        if (IsEmpty) return 0;
        long last = _buffer.LastTicks;
        long edge = last + Math.Max(0L, now - _arrivalTicks) - Math.Max(0L, EffectiveInterval.Ticks);
        return Math.Clamp(edge, _buffer.FirstTicks, last);
    }

    /// <summary>One frame of motion: scrolls the view, eases the axis, pops markers, and animates digits/tooltip.</summary>
    internal bool AdvanceFrame(double dt)
    {
        bool full = IsFullMotion;
        bool anyPlotChange = false;
        bool anyHeaderChange = false;
        bool anyStatusChange = false;
        bool keepRunning = false;

        // If built-in simulation is running, keep ticking even in Reduced motion so readings still arrive on cadence
        if (IsBuiltInFeedActive && !_explicitPaused)
        {
            StepBuiltInSim(dt);
            keepRunning = true;
        }

        if (!IsEmpty)
        {
            if (!_isHeld)
            {
                if (full)
                {
                    long target = LiveEdge(NowClockTicks());
                    long head = _headTicks + (long)(dt * TimeSpan.TicksPerSecond);
                    long error = target - head;
                    head += (long)(error * (1.0 - Math.Exp(-dt * GlideRate)));
                    // The view never runs backward.
                    head = Math.Clamp(head, _headTicks, _buffer.LastTicks);
                    if (head != _headTicks)
                    {
                        _headTicks = head;
                        anyPlotChange = true;
                        _statsDirty = true;
                    }
                    if (_headTicks < _buffer.LastTicks)
                    {
                        keepRunning = true;
                    }
                    if (Math.Abs(target - _headTicks) < TimeSpan.TicksPerMillisecond)
                    {
                        _gliding = false;
                    }
                    if (UpdateRange())
                    {
                        anyPlotChange = true;
                    }
                    if (_pointerX is { } px)
                    {
                        PickAt(px);
                    }

                    // Smooth live pulse beacon (0.55 Hz radar pulse)
                    _pulsePhase = (_pulsePhase + dt * 0.55) % 1.0;
                    anyPlotChange = true;
                    anyStatusChange = true;
                    keepRunning = true;
                }
                else
                {
                    // Reduced / Off motion: rest at newest reading with no continuous scroll loop
                    if (_headTicks != _buffer.LastTicks)
                    {
                        _headTicks = _buffer.LastTicks;
                        UpdateRange();
                        SnapMotion();
                        _renderer.MarkGeometryDirty();
                        anyPlotChange = true;
                        _statsDirty = true;
                    }
                }
            }

            if (full && EaseAxis(dt))
            {
                anyPlotChange = true;
                keepRunning = true;
                _renderer.MarkGeometryDirty();
            }

            if (full && PopMarkers(dt))
            {
                anyPlotChange = true;
                keepRunning = true;
            }
        }

        // Step floating tooltip springs
        if (_tooltipPosition.IsAnimating && _tooltipPosition.Step(RealtimeStreamMath.SnappySpring, dt))
        {
            anyPlotChange = true;
            keepRunning = true;
        }
        if (_tooltipPresence.IsAnimating && _tooltipPresence.Step(dt))
        {
            anyPlotChange = true;
            keepRunning = true;
        }
        else if (_tooltipPresence.IsAnimating)
        {
            anyPlotChange = true;
        }

        // Step rolling header digit springs
        for (int i = 0; i < _digitReels.Count; i++)
        {
            var slot = _digitReels[i];
            if (slot.IsDigit && slot.Spring.IsAnimating)
            {
                bool still = slot.Spring.Step(RealtimeStreamMath.DigitSpring, dt, posEps: 0.002, velEps: 0.01);
                anyHeaderChange = true;
                if (still) keepRunning = true;
            }
        }

        if (anyPlotChange)
        {
            (_plotSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (anyHeaderChange)
        {
            (_headerValueSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_statsDirty)
        {
            RefreshStats();
            double curKey = ValueFormatter is null ? Math.Round(_statCurrent, 1, MidpointRounding.AwayFromZero) : _statCurrent;
            double avgKey = ValueFormatter is null ? Math.Round(_statAvg, 1, MidpointRounding.AwayFromZero) : _statAvg;
            double peakKey = ValueFormatter is null ? Math.Round(_statPeak, 1, MidpointRounding.AwayFromZero) : _statPeak;
            if (_cachedStatsTextStamp != _textStamp
                || curKey != _cachedStatCurrentVal
                || avgKey != _cachedStatAvgVal
                || peakKey != _cachedStatPeakVal)
            {
                (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }
        if (anyStatusChange)
        {
            (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        return keepRunning;
    }

    private void SnapMotion()
    {
        _axisLow = _targetLow;
        _axisHigh = _targetHigh;
        for (int i = 0; i < _markers.Count; i++)
        {
            _markers[i].Progress = 1.0;
        }
        for (int i = 0; i < _digitReels.Count; i++)
        {
            if (_digitReels[i].IsDigit)
            {
                _digitReels[i].Spring.Jump(_digitReels[i].Spring.Target);
            }
        }
        if (_tooltipOpen)
        {
            _tooltipPosition.Jump(_tooltipPosition.Target);
            _tooltipPresence.Jump(1.0);
        }
        else
        {
            _tooltipPresence.Jump(0.0);
        }
    }

    private bool PopMarkers(double dt)
    {
        bool popping = false;
        for (int i = _markers.Count - 1; i >= 0; i--)
        {
            var marker = _markers[i];
            if (marker.Progress >= 1.0)
            {
                break;
            }
            long index = marker.Sequence - _buffer.Dropped;
            if (index >= 0 && index < _buffer.Count && _buffer.TicksAt((int)index) <= _headTicks)
            {
                marker.Progress = Math.Min(1.0, marker.Progress + dt / PopSeconds);
                popping = true;
            }
            else if (!_isHeld)
            {
                popping = true;
            }
        }
        return popping;
    }

    private bool EaseAxis(double dt)
    {
        double span = Math.Max(1e-9, _targetHigh - _targetLow);
        if (Math.Abs(_axisLow - _targetLow) < span * 0.001 && Math.Abs(_axisHigh - _targetHigh) < span * 0.001)
        {
            if (_axisLow == _targetLow && _axisHigh == _targetHigh)
            {
                return false;
            }
            _axisLow = _targetLow;
            _axisHigh = _targetHigh;
            return true;
        }
        double k = 1.0 - Math.Exp(-dt * AxisRate);
        _axisLow += (_targetLow - _axisLow) * k;
        _axisHigh += (_targetHigh - _axisHigh) * k;
        return true;
    }

    private bool UpdateRange(bool force = false)
    {
        if (IsEmpty)
        {
            _targetLow = _axisLow = Minimum ?? 0.0;
            _targetHigh = _axisHigh = Maximum ?? 1.0;
            _hasAxis = false;
            _renderer.MarkAxisTargetChanged();
            return true;
        }

        var (first, last) = VisibleRange;
        first = Math.Max(0, first - 1);
        last = Math.Min(_buffer.Count - 1, last + 1);
        if (!force && _extraSeries.Count == 0 && first == _rangeFirst && last == _rangeLast && _buffer.Dropped == _rangeDropped)
        {
            return false;
        }

        int oldFirst = _rangeFirst;
        int oldLast = _rangeLast;
        long oldDropped = _rangeDropped;
        _rangeFirst = first;
        _rangeLast = last;
        _rangeDropped = _buffer.Dropped;

        double low;
        double high;
        if (Minimum.HasValue && Maximum.HasValue)
        {
            low = Minimum.Value;
            high = Maximum.Value;
        }
        else if (!force && _extraSeries.Count == 0 && _hasAxis && oldFirst >= 0 && oldDropped == _buffer.Dropped
            && first >= oldFirst && first <= oldLast + 1 && last >= oldLast)
        {
            bool needRescan = false;
            for (int i = oldFirst; i < first; i++)
            {
                double droppedVal = _buffer.ValueAt(i);
                if (droppedVal <= _rangeLow || droppedVal >= _rangeHigh)
                {
                    needRescan = true;
                    break;
                }
            }
            if (needRescan)
            {
                low = double.PositiveInfinity;
                high = double.NegativeInfinity;
                for (int i = first; i <= last; i++)
                {
                    double v = _buffer.ValueAt(i);
                    low = Math.Min(low, v);
                    high = Math.Max(high, v);
                }
            }
            else
            {
                low = _rangeLow;
                high = _rangeHigh;
                for (int i = oldLast + 1; i <= last; i++)
                {
                    double v = _buffer.ValueAt(i);
                    low = Math.Min(low, v);
                    high = Math.Max(high, v);
                }
            }
        }
        else
        {
            low = double.PositiveInfinity;
            high = double.NegativeInfinity;
            for (int i = first; i <= last; i++)
            {
                double v = _buffer.ValueAt(i);
                low = Math.Min(low, v);
                high = Math.Max(high, v);
            }
            // Include extra comparison series in visible domain
            long winStart = _headTicks - WindowTicks;
            for (int s = 0; s < _extraSeries.Count; s++)
            {
                var eb = _extraSeries[s].Buffer;
                if (eb.Count == 0) continue;
                int ef = Math.Max(0, eb.LowerBound(winStart) - 1);
                int el = Math.Min(eb.Count - 1, eb.UpperBound(_headTicks));
                for (int i = ef; i <= el; i++)
                {
                    double v = eb.ValueAt(i);
                    low = Math.Min(low, v);
                    high = Math.Max(high, v);
                }
            }
        }

        _rangeLow = low;
        _rangeHigh = high;
        var (targetLow, targetHigh) = RealtimeStreamMath.AxisFor(low, high, Minimum, Maximum);
        if (targetLow != _targetLow || targetHigh != _targetHigh || !_hasAxis)
        {
            _targetLow = targetLow;
            _targetHigh = targetHigh;
            if (!_hasAxis || !IsFullMotion)
            {
                _axisLow = targetLow;
                _axisHigh = targetHigh;
                _hasAxis = true;
            }
            _renderer.MarkAxisTargetChanged();
        }
        return true;
    }

    private void EnsureLoop()
    {
        if (_inTick)
        {
            _tickKeepRequested = true;
            return;
        }
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!IsFullMotion && !(IsBuiltInFeedActive && !_explicitPaused))
        {
            return;
        }

        _lastLoopTick = clock.Now;
        _hasLastLoopTick = true;
        _onTickDelegate ??= OnLoopTick;
        _loopTimer = clock.Schedule(FrameInterval, _onTickDelegate);
    }

    private void OnLoopTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clk)
        {
            return;
        }

        if (DemoViewport.Enabled && _demoRoot is not null && IsBuiltInFeedActive && !_externalFeed &&
            (_viewport ??= new(_demoRoot, EnsureLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastLoopTick ? (clk.Now - _lastLoopTick).TotalSeconds : 1.0 / 60.0;
        _lastLoopTick = clk.Now;
        _hasLastLoopTick = true;
        if (dt <= 0.0) dt = 1.0 / 60.0;
        if (dt > MaxFrameDt) dt = MaxFrameDt;

        _inTick = true;
        _tickKeepRequested = false;
        bool keep;
        try
        {
            keep = AdvanceFrame(dt);
        }
        finally
        {
            _inTick = false;
        }

        if ((keep || _tickKeepRequested) && _loopTimer is null && IsMounted && Root?.Clock is { } nextClock)
        {
            _onTickDelegate ??= OnLoopTick;
            _loopTimer = nextClock.Schedule(FrameInterval, _onTickDelegate);
        }
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastLoopTick = false;
    }

    // ---- Hold, scrub, pointer & keyboard interaction ------------------------------------------------------------

    private void SetExplicitPaused(bool paused, bool fromUserAction, bool fromBuild = false)
    {
        if (_explicitPaused == paused)
        {
            return;
        }
        _explicitPaused = paused;
        if (fromUserAction)
        {
            _pausedButtonState.Value = paused;
            IsPausedChanged?.Invoke(paused);
        }
        SyncHold(RealtimeStreamHoldReason.Request, fromBuild);
    }

    private void SyncHold(RealtimeStreamHoldReason reason, bool fromBuild = false)
    {
        bool held = _explicitPaused || _hoverHold || _touchHold || _keyHold;
        if (held == _isHeld)
        {
            return;
        }
        _isHeld = held;

        if (!held)
        {
            if (IsFullMotion)
            {
                _gliding = true;
            }
            else if (!IsEmpty)
            {
                _headTicks = _buffer.LastTicks;
                UpdateRange();
                SnapMotion();
            }
            _renderer.MarkGeometryDirty();
        }

        if (IsMounted)
        {
            EnsureLoop();
            InvalidateAllSurfaces();
        }

        var args = new RealtimeStreamPausedChangedEventArgs(held, reason);
        if (fromBuild)
        {
            _pendingPausedEvent = args;
            _pendingPausedVersion++;
        }
        else
        {
            PausedChanged?.Invoke(this, args);
            OnPausedChanged?.Invoke(args);
        }
    }

    private long TicksAtLocalX(double localX)
    {
        var rect = _renderer.ComputePlotRect(_plotBox, EffectivePlotHeight, Gutter, NarrowGutter);
        return _headTicks - (long)((rect.Right - localX) / Math.Max(1.0, rect.Width) * WindowTicks);
    }

    internal int NearestVisible(long ticks)
    {
        var (first, last) = VisibleRange;
        if (first > last) return -1;
        int after = Math.Clamp(_buffer.LowerBound(ticks), first, last);
        if (after > first && ticks - _buffer.TicksAt(after - 1) <= _buffer.TicksAt(after) - ticks)
        {
            return after - 1;
        }
        return after;
    }

    private void PointerAt(double localX, bool touch)
    {
        if (IsEmpty) return;
        _pointerX = localX;
        if (touch)
        {
            _touchHold = true;
        }
        else if (EffectivePauseOnHover)
        {
            _hoverHold = true;
        }
        SyncHold(RealtimeStreamHoldReason.Pointer);
        PickAt(localX);
    }

    private void PointerGone(bool touch)
    {
        if (touch)
        {
            _touchHold = false;
        }
        else
        {
            _hoverHold = false;
        }
        _pointerX = null;
        if (!_keyHold)
        {
            ClearReading();
        }
        SyncHold(RealtimeStreamHoldReason.Pointer);
    }

    private void PickAt(double localX)
    {
        int index = NearestVisible(TicksAtLocalX(localX));
        long seq = index < 0 ? -1 : _buffer.Dropped + index;
        if (seq != _cursorSequence)
        {
            _cursorSequence = seq;
            SyncReading();
        }
        else
        {
            // Keep tooltip placement updated if cursor stays on same point while scrolling
            if (index >= 0)
            {
                SyncReading();
            }
        }
    }

    private void ClearReading()
    {
        if (_cursorSequence < 0 && _spoken is null && !_tooltipOpen)
        {
            return;
        }
        _cursorSequence = -1;
        _spoken = null;
        SyncReading();
    }

    private void SetCursor(int index)
    {
        _cursorSequence = _buffer.Dropped + index;
        SyncReading();
        Say(Describe(index));
    }

    internal string Describe(int index)
    {
        string text = $"{FormatTime(_buffer.TicksAt(index))}: {FormatValue(_buffer.ValueAt(index))}";
        return _buffer.TagAt(index) is { } tag ? $"{text}, anomaly: {tag}" : text;
    }

    private void Say(string text)
    {
        _spoken = text;
        SpokenSink?.Invoke(text);
    }

    private void SyncReading()
    {
        int index = CursorIndex;
        _statsDirty = true;
        if (index < 0 || _plotBox.Width <= 1f)
        {
            HideTooltip();
            InvalidatePlotAndHeader();
            return;
        }

        long sequence = _buffer.Dropped + index;
        var tokens = ArcThemeManager.Tokens;
        if (sequence != _tipSequence || _tipStamp != _textStamp)
        {
            _tipSequence = sequence;
            _tipStamp = _textStamp;
            RebuildTooltipRows(tokens, index);
            _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows);
        }

        var rect = _renderer.ComputePlotRect(_plotBox, EffectivePlotHeight, Gutter, NarrowGutter);
        double x = RealtimeStreamRenderer.XOf(_buffer.TicksAt(index), rect, _headTicks, WindowTicks);
        double y = RealtimeStreamRenderer.YOf(_buffer.ValueAt(index), rect, _axisLow, _axisHigh);
        const double gap = 12.0;
        double left = x + gap;
        if (left + _tooltipSize.Width > _plotBox.Right)
        {
            left = x - gap - _tooltipSize.Width;
        }
        double top = y - _tooltipSize.Height - gap;
        if (top < _plotBox.Top)
        {
            top = y + gap;
        }
        var target = new Point(
            (float)RealtimeStreamMath.Clamp(left, _plotBox.Left, Math.Max(_plotBox.Left, _plotBox.Right - _tooltipSize.Width)),
            (float)RealtimeStreamMath.Clamp(top, _plotBox.Top, Math.Max(_plotBox.Top, _plotBox.Bottom - _tooltipSize.Height)));

        ShowTooltip(target);
        UpdateHeaderDigits(jump: !IsFullMotion);
        InvalidatePlotAndHeader();
    }

    private void RebuildTooltipRows(ArcDesignTokens tokens, int index)
    {
        float xs = (float)tokens.TypeXS;
        float sm = (float)tokens.TypeSM;
        long ticks = _buffer.TicksAt(index);

        _tooltipRows.Clear();
        _tooltipRows.Add(new RealtimeStreamTooltipRow
        {
            LeftText = FormatTime(ticks),
            LeftSize = xs,
            LeftWeight = FontWeight.Normal,
            LeftColor = tokens.TextSecondary,
            MinHeight = xs * 1.5,
        });
        _tooltipRows.Add(new RealtimeStreamTooltipRow
        {
            MarginTop = 2.0,
            MinHeight = sm * 1.4,
            SwatchColor = _extraSeries.Count > 0 ? (StrokeColor ?? tokens.Series1) : null,
            SwatchRound = true,
            LeftText = string.IsNullOrEmpty(EffectiveLabel) ? "Value" : EffectiveLabel,
            LeftSize = xs,
            LeftWeight = FontWeight.Normal,
            LeftColor = tokens.TextMuted,
            RightText = FormatValue(_buffer.ValueAt(index)),
            RightSize = sm,
            RightWeight = FontWeight.Medium,
            RightColor = tokens.Foreground,
            RightTabular = true,
        });

        for (int s = 0; s < _extraSeries.Count; s++)
        {
            var extra = _extraSeries[s];
            if (RealtimeStreamRenderer.TrySampleBufferAt(extra.Buffer, ticks, out double ev))
            {
                var col = AdvChartParts.SeriesColor(tokens, extra.ColorIndex, extra.Series.Color);
                _tooltipRows.Add(new RealtimeStreamTooltipRow
                {
                    MarginTop = 2.0,
                    MinHeight = sm * 1.35,
                    SwatchColor = col,
                    SwatchRound = true,
                    LeftText = extra.Series.Label,
                    LeftSize = xs,
                    LeftWeight = FontWeight.Normal,
                    LeftColor = tokens.TextMuted,
                    RightText = FormatValue(ev),
                    RightSize = xs,
                    RightWeight = FontWeight.Medium,
                    RightColor = tokens.Foreground,
                    RightTabular = true,
                });
            }
        }

        if (_buffer.TagAt(index) is { } tag)
        {
            _tooltipRows.Add(new RealtimeStreamTooltipRow
            {
                MarginTop = 4.0,
                MinHeight = xs * 1.5,
                SwatchColor = tokens.Danger,
                SwatchRound = true,
                LeftText = tag,
                LeftSize = xs,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.Foreground,
            });
        }
    }

    private void ShowTooltip(Point target)
    {
        bool full = IsFullMotion;
        bool opening = !_tooltipOpen;
        _tooltipOpen = true;
        if ((opening && _tooltipPresence.Value <= 0.001) || !full)
        {
            _tooltipPosition.Jump(target);
        }
        else if (_tooltipPosition.Target != target)
        {
            _tooltipPosition.AnimateTo(target);
        }

        if (full)
        {
            _tooltipPresence.AnimateTo(1.0);
            if (_tooltipPosition.IsAnimating || _tooltipPresence.IsAnimating)
            {
                EnsureLoop();
            }
        }
        else
        {
            _tooltipPresence.Jump(1.0);
        }
    }

    private void HideTooltip()
    {
        _tipSequence = -2;
        if (!_tooltipOpen) return;
        _tooltipOpen = false;
        if (IsFullMotion)
        {
            _tooltipPresence.AnimateTo(0.0);
            if (_tooltipPresence.IsAnimating)
            {
                EnsureLoop();
            }
        }
        else
        {
            _tooltipPresence.Jump(0.0);
        }
    }

    // ---- Surface pointer & keyboard handlers --------------------------------------------------------------------

    private void OnPlotPointerMove(PointerEvent e)
    {
        bool touch = e.PointerType == PointerType.Touch;
        if (touch && !_isPointerCaptured) return;
        double localX = ToLocalX(e.Position.X);
        PointerAt(localX, touch);
    }

    private void OnPlotPointerDown(PointerEvent e)
    {
        bool touch = e.PointerType == PointerType.Touch;
        if (touch)
        {
            _isPointerCaptured = true;
        }
        double localX = ToLocalX(e.Position.X);
        PointerAt(localX, touch);
    }

    private void OnPlotPointerUp(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            _isPointerCaptured = false;
            PointerGone(touch: true);
        }
    }

    private void OnPlotPointerCancel(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            _isPointerCaptured = false;
            PointerGone(touch: true);
        }
    }

    private void OnPlotPointerLeave(PointerEvent e)
    {
        if (e.PointerType != PointerType.Touch)
        {
            PointerGone(touch: false);
        }
    }

    private void OnPlotFocus(FocusEvent e)
    {
        _isPlotFocused = true;
        _keyboardFocusVisible = true;
        if (!IsEmpty)
        {
            _keyHold = true;
            SyncHold(RealtimeStreamHoldReason.Keyboard);
            ReadNewestVisible();
        }
        InvalidatePlotAndHeader();
    }

    private void OnPlotBlur(FocusEvent e)
    {
        _isPlotFocused = false;
        _keyboardFocusVisible = false;
        if (_keyHold)
        {
            _keyHold = false;
            if (_pointerX is null)
            {
                ClearReading();
            }
            SyncHold(RealtimeStreamHoldReason.Keyboard);
        }
        InvalidatePlotAndHeader();
    }

    private void OnPlotKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        if (HandleKey(e.Key))
        {
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    internal bool HandleKey(string? key)
    {
        if (IsEmpty || string.IsNullOrEmpty(key)) return false;
        switch (key)
        {
            case "ArrowLeft":
                MoveCursor(-1);
                return true;
            case "ArrowRight":
                MoveCursor(1);
                return true;
            case "PageUp":
                MoveCursor(-10);
                return true;
            case "PageDown":
                MoveCursor(10);
                return true;
            case "Home":
                JumpCursor(oldest: true);
                return true;
            case "End":
                JumpCursor(oldest: false);
                return true;
            case " ":
            case "Space":
            case "Spacebar":
            case "Enter":
                if (_isHeld)
                {
                    ResumeFromKeyboard();
                }
                else
                {
                    SetExplicitPaused(true, fromUserAction: true);
                    ReadNewestVisible();
                }
                return true;
            case "Escape" when _isHeld || CursorIndex >= 0:
                ResumeFromKeyboard();
                return true;
            default:
                return false;
        }
    }

    private void ReadNewestVisible()
    {
        var (first, last) = VisibleRange;
        if (first <= last)
        {
            SetCursor(last);
        }
    }

    private void ResumeFromKeyboard()
    {
        ClearReading();
        _keyHold = false;
        SyncHold(RealtimeStreamHoldReason.Keyboard);
        SetExplicitPaused(false, fromUserAction: true);
    }

    private void HoldFromKeyboard()
    {
        if (!_keyHold)
        {
            _keyHold = true;
            SyncHold(RealtimeStreamHoldReason.Keyboard);
        }
    }

    private void MoveCursor(int delta)
    {
        HoldFromKeyboard();
        var (first, last) = VisibleRange;
        if (first > last) return;
        int at = CursorIndex;
        SetCursor(at < 0 ? last : Math.Clamp(at + delta, first, last));
    }

    private void JumpCursor(bool oldest)
    {
        HoldFromKeyboard();
        var (first, last) = VisibleRange;
        if (first <= last)
        {
            SetCursor(oldest ? first : last);
        }
    }

    private double ToLocalX(float clientX)
    {
        if (_plotSurfaceRef.Current is { } el)
        {
            var r = el.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f) r = el.GetBoundingClientRect();
            return clientX - r.Left;
        }
        return clientX;
    }

    // ---- Formatting & odometer header digits --------------------------------------------------------------------

    internal string FormatValue(double value)
    {
        if (ValueFormatter is { } formatter)
        {
            return formatter(value);
        }
        string grouped = RealtimeStreamMath.Grouped(value);
        return string.IsNullOrEmpty(Unit) ? grouped : grouped + Unit;
    }

    internal string FormatTime(long ticks)
    {
        var time = new DateTimeOffset(ticks, TimeSpan.Zero).ToOffset(_offset);
        return TimeFormatter is { } formatter
            ? formatter(time)
            : time.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private string FormatHeadlineNumber(double value)
    {
        string fmt = _decimals > 0 ? "#,0.0" : "#,0";
        string text = value.ToString(fmt, RealtimeStreamMath.EnUs);
        return value < 0 ? text.Replace("-", "−") : text;
    }

    private void UpdateHeaderDigits(bool jump)
    {
        if (IsEmpty || ValueFormatter is not null)
        {
            return;
        }
        int cursor = CursorIndex;
        double value = cursor >= 0 ? _buffer.ValueAt(cursor) : _buffer.ValueAt(_buffer.Count - 1);
        string targetStr = FormatHeadlineNumber(value);
        if (string.Equals(targetStr, _lastDigitString, StringComparison.Ordinal) && _hasLastDigitInit)
        {
            return;
        }

        bool full = IsFullMotion && !jump && _hasLastDigitInit;
        _lastDigitString = targetStr;
        _hasLastDigitInit = true;

        // Align right-to-left so existing digit springs transition smoothly when string length stays or changes
        var prevDigits = new List<double>();
        for (int i = _digitReels.Count - 1; i >= 0; i--)
        {
            if (_digitReels[i].IsDigit) prevDigits.Add(_digitReels[i].Spring.Value);
        }

        _digitReels.Clear();
        int totalDigits = 0;
        for (int i = 0; i < targetStr.Length; i++)
        {
            if (targetStr[i] is >= '0' and <= '9') totalDigits++;
        }

        int digitFromRight = totalDigits - 1;
        bool anyAnimating = false;
        for (int i = 0; i < targetStr.Length; i++)
        {
            char c = targetStr[i];
            if (c is >= '0' and <= '9')
            {
                int targetDigit = c - '0';
                var slot = new DigitReelSlot { IsDigit = true };
                if (full && digitFromRight < prevDigits.Count)
                {
                    double startVal = prevDigits[digitFromRight];
                    // Pick shortest modular path on 0..9 wheel
                    double curMod = ((startVal % 10.0) + 10.0) % 10.0;
                    double delta = targetDigit - curMod;
                    if (delta > 5.0) delta -= 10.0;
                    else if (delta < -5.0) delta += 10.0;
                    slot.Spring.Jump(startVal);
                    slot.Spring.AnimateTo(startVal + delta);
                    if (slot.Spring.IsAnimating) anyAnimating = true;
                }
                else
                {
                    slot.Spring.Jump(targetDigit);
                }
                _digitReels.Add(slot);
                digitFromRight--;
            }
            else
            {
                _digitReels.Add(new DigitReelSlot { IsDigit = false, Literal = c.ToString() });
            }
        }

        if (anyAnimating && IsMounted)
        {
            EnsureLoop();
        }
    }

    private void RefreshStats()
    {
        if (!_statsDirty) return;
        _statsDirty = false;
        if (IsEmpty)
        {
            _statCurrent = _statAvg = _statPeak = 0.0;
            return;
        }
        int cursor = CursorIndex;
        _statCurrent = cursor >= 0 ? _buffer.ValueAt(cursor) : LeadingValue;
        var (first, last) = VisibleRange;
        if (first > last)
        {
            _statAvg = _statCurrent;
            _statPeak = _statCurrent;
            return;
        }
        double sum = 0.0;
        double peak = double.NegativeInfinity;
        int count = 0;
        for (int i = first; i <= last; i++)
        {
            double v = _buffer.ValueAt(i);
            sum += v;
            if (v > peak) peak = v;
            count++;
        }
        _statAvg = count > 0 ? sum / count : _statCurrent;
        _statPeak = count > 0 ? peak : _statCurrent;
    }

    // ---- Surface invalidation & paint callbacks -----------------------------------------------------------------

    private void InvalidateAllSurfaces()
    {
        (_plotSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_headerValueSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidatePlotAndHeader()
    {
        (_plotSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_headerValueSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateHeaderAndStats()
    {
        (_headerValueSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void OnPlotBoxChanged(Rect box, float scale)
    {
        double oldW = _plotBox.Width;
        _plotBox = box;
        _renderer.NotifyWidthChanged(oldW, box.Width);
        if (CursorIndex >= 0)
        {
            SyncReading();
        }
    }

    private void PaintPlotSurface(DrawingSurfacePaintContext ctx)
    {
        _lastTextEngine = ctx.TextEngine;
        var box = ctx.ContentBox;
        if (box.Width > 1f && MathF.Abs(box.Width - _plotBox.Width) > 0.5f)
        {
            double oldW = _plotBox.Width;
            _plotBox = box;
            _renderer.NotifyWidthChanged(oldW, box.Width);
        }
        else if (_plotBox.Width <= 1f)
        {
            _plotBox = box;
        }

        // Re-measure tooltip with actual TextEngine if open
        if (_tooltipOpen && _tooltipRows.Count > 0)
        {
            var measured = _renderer.MeasureTooltip(ctx.TextEngine, _tooltipRows);
            if (MathF.Abs(measured.Width - _tooltipSize.Width) > 0.5f || MathF.Abs(measured.Height - _tooltipSize.Height) > 0.5f)
            {
                _tooltipSize = measured;
            }
        }

        var tokens = ArcThemeManager.Tokens;
        var lineColor = StrokeColor ?? tokens.Series1;

        _extraRenderScratch.Clear();
        for (int i = 0; i < _extraSeries.Count; i++)
        {
            var es = _extraSeries[i];
            var col = AdvChartParts.SeriesColor(tokens, es.ColorIndex, es.Series.Color);
            _extraRenderScratch.Add(new ExtraSeriesRenderData(es.Series.Key, es.Series.Label, col, es.Buffer, dashed: i % 2 == 1));
        }

        _formatValueDelegate ??= FormatValue;
        _formatTimeDelegate ??= FormatTime;

        var paintState = new RealtimeStreamRenderer.PlotPaintState
        {
            Tokens = tokens,
            Buffer = _buffer,
            Markers = _markers,
            ExtraSeries = _extraRenderScratch,
            FormatValue = _formatValueDelegate,
            FormatTime = _formatTimeDelegate,
            HeadTicks = _headTicks,
            WindowTicks = WindowTicks,
            OffsetTicks = _offset.Ticks,
            AxisLow = _axisLow,
            AxisHigh = _axisHigh,
            TargetLow = _targetLow,
            TargetHigh = _targetHigh,
            LeadingValue = LeadingValue,
            CursorIndex = CursorIndex,
            IsHeld = _isHeld,
            FullMotion = IsFullMotion,
            PulsePhase = _pulsePhase,
            SmoothCurve = SmoothCurve,
            PlotHeight = EffectivePlotHeight,
            GutterToken = Gutter,
            NarrowGutterToken = NarrowGutter,
            TimeLabelGap = TimeLabelGap,
            LineThickness = LineThickness,
            MarkerRadius = MarkerRadius,
            EmptyLabel = EmptyLabel,
            LineColor = lineColor,
            Threshold = Threshold,
            ThresholdLabel = ThresholdLabel,
            ThresholdBandMin = ThresholdBandMin,
            ThresholdBandMax = ThresholdBandMax,
            KeyboardFocusVisible = _isPlotFocused && _keyboardFocusVisible,
            TextStamp = _textStamp,
            TooltipRows = _tooltipRows,
            TooltipOrigin = _tooltipPosition.Value,
            TooltipSize = _tooltipSize,
            TooltipPresence = _tooltipPresence.Value,
        };

        _renderer.PaintPlot(ctx.DrawingContext, ctx.TextEngine, box, in paintState);
    }

    private void PaintHeaderValueSurface(DrawingSurfacePaintContext ctx)
    {
        _lastTextEngine = ctx.TextEngine;
        var tokens = ArcThemeManager.Tokens;
        bool empty = IsEmpty;
        bool custom = ValueFormatter is not null;
        int cursor = CursorIndex;
        double val = empty ? 0.0 : (cursor >= 0 ? _buffer.ValueAt(cursor) : _buffer.ValueAt(_buffer.Count - 1));
        bool alertTint = Threshold is { } thr && val >= thr;
        string displayText = empty ? "–" : (custom ? FormatValue(val) : (_digitReels.Count == 0 ? FormatHeadlineNumber(val) : string.Empty));
        string trimmedUnit = _trimmedUnit;

        _renderer.PaintHeaderValue(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            tokens,
            empty,
            custom,
            displayText,
            trimmedUnit,
            _digitReels,
            alertTint);
    }

    private void PaintStatusSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        _renderer.PaintStatusFace(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            tokens,
            _isHeld,
            _explicitPaused,
            IsFullMotion,
            _pulsePhase,
            LiveLabel,
            PausedLabel);
    }

    private string FormatCachedStat(double value, ref double cachedVal, ref string cachedStr)
    {
        double key = ValueFormatter is null ? Math.Round(value, 1, MidpointRounding.AwayFromZero) : value;
        if (cachedVal == key && cachedStr.Length > 0)
        {
            return cachedStr;
        }
        cachedVal = key;
        cachedStr = FormatValue(value);
        return cachedStr;
    }

    private void PaintStatsSurface(DrawingSurfacePaintContext ctx)
    {
        RefreshStats();
        var tokens = ArcThemeManager.Tokens;
        if (_cachedStatsTextStamp != _textStamp)
        {
            _cachedStatsTextStamp = _textStamp;
            _cachedStatCurrentVal = double.NaN;
            _cachedStatAvgVal = double.NaN;
            _cachedStatPeakVal = double.NaN;
        }
        string hint = _isHeld
            ? (_explicitPaused ? "Paused — click status or press Space to resume" : "Holding view — move away to glide live")
            : (EffectivePauseOnHover ? "Hover or focus plot to hold and inspect" : "Focus plot or click status to hold");

        bool empty = IsEmpty;
        _renderer.PaintStatsStrip(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            tokens,
            empty,
            _isHeld,
            empty ? string.Empty : FormatCachedStat(_statCurrent, ref _cachedStatCurrentVal, ref _cachedStatCurrentStr),
            empty ? string.Empty : FormatCachedStat(_statAvg, ref _cachedStatAvgVal, ref _cachedStatAvgStr),
            empty ? string.Empty : FormatCachedStat(_statPeak, ref _cachedStatPeakVal, ref _cachedStatPeakStr),
            hint);
    }

    // ---- Build --------------------------------------------------------------------------------------------------

    private void SyncPropsOnBuild()
    {
        var motionLevel = ArcThemeManager.MotionLevel;
        if (motionLevel != _lastMotionLevel)
        {
            _lastMotionLevel = motionLevel;
            if (motionLevel != ArcMotionLevel.Full)
            {
                if (!IsEmpty && !_isHeld)
                {
                    _headTicks = _buffer.LastTicks;
                    UpdateRange();
                }
                SnapMotion();
                _renderer.MarkGeometryDirty();
                if (!IsBuiltInFeedActive || _explicitPaused)
                {
                    StopLoop();
                }
            }
            else if (IsMounted && !IsEmpty)
            {
                EnsureLoop();
            }
        }

        if (!_pauseInitialized)
        {
            _pauseInitialized = true;
            _explicitPaused = IsPaused || !AutoStart;
            _lastPropIsPaused = IsPaused;
            _pausedButtonState = new(_explicitPaused);
            _isHeld = _explicitPaused;
        }
        else if (IsPaused != _lastPropIsPaused)
        {
            _lastPropIsPaused = IsPaused;
            SetExplicitPaused(IsPaused, fromUserAction: false, fromBuild: true);
            if (_pausedButtonState.Peek() != _explicitPaused)
            {
                _pausedButtonState = new(_explicitPaused);
            }
        }

        if (!EffectivePauseOnHover && _hoverHold)
        {
            _hoverHold = false;
            SyncHold(RealtimeStreamHoldReason.Pointer, fromBuild: true);
        }

        if (!ReferenceEquals(Points, _lastPointsRef))
        {
            UnsubscribePrimary();
            _lastPointsRef = Points;
            if (Points is not null)
            {
                _externalFeed = true;
                SubscribePrimary();
                ReloadFromPoints();
            }
            else if (!_externalFeed)
            {
                EnsureSimSeeded();
            }
        }
        else if (IsBuiltInFeedActive && !_simSeeded)
        {
            EnsureSimSeeded();
        }

        SyncExtraSeries();

        var effWindow = EffectiveWindowDuration;
        var effInterval = EffectiveInterval;
        double effPlotH = EffectivePlotHeight;
        if (!_propsSyncedOnce)
        {
            _propsSyncedOnce = true;
            _lastWindowDuration = effWindow;
            _lastInterval = effInterval;
            _lastMinimum = Minimum;
            _lastMaximum = Maximum;
            _lastUnit = Unit;
            _trimmedUnit = (Unit ?? string.Empty).Trim();
            _lastEmptyLabel = EmptyLabel;
            _lastValueFormatter = ValueFormatter;
            _lastTimeFormatter = TimeFormatter;
            _lastPlotHeight = effPlotH;
            _lastSmoothCurve = SmoothCurve;
            if (!IsEmpty && !_hasAxis)
            {
                UpdateRange(force: true);
            }
            UpdateHeaderDigits(jump: true);
        }
        else
        {
            if (effWindow != _lastWindowDuration)
            {
                _lastWindowDuration = effWindow;
                if (Points is not null) ReloadFromPoints();
                else UpdateRange(force: true);
                _renderer.MarkScaleChanged();
            }
            if (effInterval != _lastInterval || Minimum != _lastMinimum || Maximum != _lastMaximum)
            {
                _lastInterval = effInterval;
                _lastMinimum = Minimum;
                _lastMaximum = Maximum;
                if (!IsEmpty)
                {
                    _hasAxis = _hasAxis && IsFullMotion;
                    UpdateRange(force: true);
                }
                else
                {
                    UpdateRange();
                }
                _renderer.MarkScaleChanged();
            }
            if (!string.Equals(Unit, _lastUnit, StringComparison.Ordinal)
                || !string.Equals(EmptyLabel, _lastEmptyLabel, StringComparison.Ordinal)
                || !ReferenceEquals(ValueFormatter, _lastValueFormatter)
                || !ReferenceEquals(TimeFormatter, _lastTimeFormatter))
            {
                _lastUnit = Unit;
                _trimmedUnit = (Unit ?? string.Empty).Trim();
                _lastEmptyLabel = EmptyLabel;
                _lastValueFormatter = ValueFormatter;
                _lastTimeFormatter = TimeFormatter;
                _textStamp++;
                _renderer.ResetText();
                UpdateHeaderDigits(jump: true);
                SyncReading();
            }
            if (Math.Abs(effPlotH - _lastPlotHeight) > 0.5 || SmoothCurve != _lastSmoothCurve)
            {
                _lastPlotHeight = effPlotH;
                _lastSmoothCurve = SmoothCurve;
                _renderer.MarkScaleChanged();
            }
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        SyncPropsOnBuild();
        _ = _pausedButtonState.Value;

        UseEffect(() =>
        {
            if (IsFullMotion && !IsEmpty)
            {
                EnsureLoop();
            }
            else if (IsBuiltInFeedActive && !_explicitPaused)
            {
                EnsureLoop();
            }
            return null;
        });

        UseEffect(() =>
        {
            if (_pendingPausedEvent is { } args)
            {
                _pendingPausedEvent = null;
                PausedChanged?.Invoke(this, args);
                OnPausedChanged?.Invoke(args);
            }
            return null;
        }, _pendingPausedVersion);

        _plotPaintDelegate ??= PaintPlotSurface;
        _plotBoxChangedDelegate ??= OnPlotBoxChanged;
        _headerPaintDelegate ??= PaintHeaderValueSurface;
        _statusPaintDelegate ??= PaintStatusSurface;
        _statsPaintDelegate ??= PaintStatsSurface;

        bool running = !_explicitPaused;
        double plotH = EffectivePlotHeight;
        float totalPlotH = (float)(plotH + TimeAxisHeight);
        if (_plotBox.Width <= 1f)
        {
            _plotBox = new Rect(0f, 0f, 560f, totalPlotH);
        }

        // 1. Header left: Label (+ optional Description) + rolling odometer value DrawingSurface
        var headerLeftChildren = new NodeList(3);
        string effLabel = EffectiveLabel;
        if (!string.IsNullOrEmpty(effLabel))
        {
            headerLeftChildren.Add(new UIText(effLabel)
            {
                Class = "text-sm font-medium text-secondary truncate",
            });
        }
        if (!string.IsNullOrEmpty(Description))
        {
            headerLeftChildren.Add(new UIText(Description)
            {
                Class = "text-xs text-muted truncate",
            });
        }

        var valueSurface = new DrawingSurface(_headerPaintDelegate)
        {
            Ref = _headerValueSurfaceRef,
            Height = 32f,
            ClipToBounds = false,
            Class = "block w-full select-none pointer-events-none",
            Style = "width: 100%; height: 32px;",
            PaintVersion = _textStamp + (tokens.IsDark ? 1000 : 0),
        };
        valueSurface.Attributes["data-slot"] = "arc-realtime-value";
        headerLeftChildren.Add(valueSurface);

        // 2. Header right: Ghost small status toggle button (Live green dot vs Paused glyph)
        float statusW = MathF.Max(74f, Math.Max(LiveLabel.Length, PausedLabel.Length) * 7.5f + 30f);
        var statusFace = new DrawingSurface(_statusPaintDelegate)
        {
            Ref = _statusSurfaceRef,
            Width = statusW,
            Height = 22f,
            ClipToBounds = false,
            Class = "block shrink-0 pointer-events-none select-none",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: 22px;", statusW),
            PaintVersion = (_explicitPaused ? 1 : 0) + (tokens.IsDark ? 1000 : 0),
        };

        var toggleBtn = new UIButton
        {
            Class = "inline-flex h-8 shrink-0 items-center justify-center rounded-pill border border-border-subtle bg-transparent px-2 text-xs font-medium text-foreground transition-colors cursor-pointer outline-none hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SetExplicitPaused(!_explicitPaused, fromUserAction: true),
            Children = [statusFace],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["data-slot"] = "arc-realtime-toggle";
        toggleBtn.Attributes["data-running"] = running ? "true" : "false";
        toggleBtn.Attributes["aria-pressed"] = _explicitPaused ? "true" : "false";
        toggleBtn.Attributes["aria-label"] = _isHeld
            ? $"{PausedLabel}. Resume updates"
            : $"{LiveLabel}. Pause updates";

        var headerRow = new Div
        {
            Class = "flex items-start justify-between gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                    Children = headerLeftChildren,
                },
                toggleBtn,
            ],
        };

        // 3. Plot DrawingSurface (ClipToBounds = false so tooltips & focus ring never clip)
        var plotSurface = new DrawingSurface(_plotPaintDelegate)
        {
            Ref = _plotSurfaceRef,
            Height = totalPlotH,
            ClipToBounds = false,
            TabIndex = IsEmpty ? null : 0,
            OnContentBoxChanged = _plotBoxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", totalPlotH),
            Class = "block w-full select-none outline-none cursor-crosshair",
            OnPointerMove = OnPlotPointerMove,
            OnPointerDown = OnPlotPointerDown,
            OnPointerUp = OnPlotPointerUp,
            OnPointerCancel = OnPlotPointerCancel,
            OnPointerLeave = OnPlotPointerLeave,
            OnFocus = OnPlotFocus,
            OnBlur = OnPlotBlur,
            OnKeyDown = OnPlotKeyDown,
            PaintVersion = _textStamp + (tokens.IsDark ? 1000 : 0),
        };
        plotSurface.Attributes["data-slot"] = "arc-realtime-plot";
        plotSurface.Attributes["role"] = "group";
        plotSurface.Attributes["aria-label"] = IsEmpty
            ? $"{(string.IsNullOrEmpty(effLabel) ? "Realtime stream" : effLabel)}. {EmptyLabel}."
            : $"{(string.IsNullOrEmpty(effLabel) ? "Realtime stream" : effLabel)}. Left and right arrows read the points in view, space pauses or resumes, escape returns to live.";

        var rootChildren = new NodeList(3) { headerRow, plotSurface };

        // 4. Optional compact tabular stats footer (Current / Average / Peak, zero DOM rebuilds)
        if (ShowStats)
        {
            var statsSurface = new DrawingSurface(_statsPaintDelegate)
            {
                Ref = _statsSurfaceRef,
                Height = 22f,
                ClipToBounds = false,
                Class = "block w-full select-none pointer-events-none",
                Style = "width: 100%; height: 22px;",
                PaintVersion = _textStamp + (tokens.IsDark ? 1000 : 0),
            };
            statsSurface.Attributes["data-slot"] = "arc-realtime-stats";

            rootChildren.Add(new Div
            {
                Class = "border-t border-border-subtle pt-2.5",
                Children = [statsSurface],
            });
        }

        var rootDiv = new Div { Ref = DemoViewport.Enabled ? _demoRoot ??= new() : null, Children = rootChildren };
        rootDiv.Attributes["data-empty"] = IsEmpty ? "true" : "false";
        rootDiv.Attributes["data-paused"] = _isHeld ? "true" : "false";

        string defaultClasses = Frameless
            ? "flex w-full flex-col gap-3 text-foreground"
            : "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground";

        return AdvChartParts.Style(rootDiv, "arc-realtime-stream", defaultClasses, Class, Rest);
    }

    private sealed class ExtraSeriesState
    {
        private INotifyCollectionChanged? _subscribed;
        private Action? _onChanged;

        public ExtraSeriesState(RealtimeStreamSeries series, int colorIndex)
        {
            Series = series;
            ColorIndex = colorIndex;
        }

        public RealtimeStreamSeries Series { get; }
        public int ColorIndex { get; }
        public RealtimeStreamBuffer Buffer { get; } = new();

        public void Reload()
        {
            Buffer.Clear();
            if (Series.Points is { } pts)
            {
                foreach (var p in pts)
                {
                    if (p is not null)
                    {
                        Buffer.Add(p.Time.UtcTicks, p.Value, p.Anomaly);
                    }
                }
            }
        }

        public void Subscribe(Action onChanged)
        {
            _onChanged = onChanged;
            if (Series.Points is INotifyCollectionChanged ncc)
            {
                _subscribed = ncc;
                ncc.CollectionChanged += OnCollectionChanged;
            }
        }

        public void Unsubscribe()
        {
            if (_subscribed is not null)
            {
                _subscribed.CollectionChanged -= OnCollectionChanged;
                _subscribed = null;
            }
            _onChanged = null;
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is { } items)
            {
                bool added = false;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] is RealtimeStreamPoint p)
                    {
                        added |= Buffer.Add(p.Time.UtcTicks, p.Value, p.Anomaly);
                    }
                }
                if (added) _onChanged?.Invoke();
            }
            else if (e.Action == NotifyCollectionChangedAction.Remove && e.OldStartingIndex == 0)
            {
                // Ignore head trims; chart keeps what it needs.
            }
            else
            {
                Reload();
                _onChanged?.Invoke();
            }
        }
    }
}
