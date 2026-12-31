using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>Labeled tick marker along the <see cref="WindowRange"/> horizontal axis.</summary>
public sealed record WindowRangeTick(double Value, string Label);

/// <summary>
/// A movable, resizable time window over a live monotone area chart. Drag either edge handle to resize,
/// drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there,
/// scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end).
/// Mirrors <c>TKCode.Arc.Special/Sliders/WindowRange</c> 1:1 with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class WindowRange : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly FocusOptions s_pointerFocusOptions = new() { Origin = FocusOrigin.Pointer, PreventScroll = true };

    private static readonly double[] s_defaultData =
    [
        1420, 1480, 1510, 1465, 1380, 1020, 980,
        1560, 1590, 1615, 1575, 1490, 1080, 1015,
        1640, 1680, 1720, 1690, 1605, 1140, 1090,
        1710, 1760, 1810, 1890, 2380, 2060, 1880,
        2240, 2190, 2140, 2090, 2010, 1480, 1420,
        2180, 2210, 2260, 2230, 2150, 1560, 1490,
        2290, 2340, 2380, 2350, 2280, 820,
    ];

    private sealed class DragState
    {
        public long PointerId = -1;
        public bool Active;
        public WindowRangePart Part;
        public double Grab;
        public double Raw;
        public double SpanUnits;
        public double SpanValue;
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _startHandleRef = new();
    private readonly Ref<Element> _windowHandleRef = new();
    private readonly Ref<Element> _endHandleRef = new();

    private WindowRangePainter? _painter;
    private WindowRangeVelocityTracker? _tracker;
    private WindowRangeReadoutEngine? _startReadout;
    private WindowRangeReadoutEngine? _spanReadout;
    private WindowRangeReadoutEngine? _endReadout;
    private readonly DragState _drag = new();

    private WindowRangePainter Painter => _painter ??= new();
    private WindowRangeVelocityTracker Tracker => _tracker ??= new();
    private WindowRangeReadoutEngine StartReadout => _startReadout ??= new(FontWeight.Medium, WindowRangeTextAlign.Left);
    private WindowRangeReadoutEngine SpanReadout => _spanReadout ??= new(FontWeight.Normal, WindowRangeTextAlign.Center);
    private WindowRangeReadoutEngine EndReadout => _endReadout ??= new(FontWeight.Medium, WindowRangeTextAlign.Right);

    // Spring-driven visual states (never mutate State<T> per frame)
    private WindowRangeSpring _shownStart = new(0.0);
    private WindowRangeSpring _shownEnd = new(WindowRangeTokens.Units);
    private WindowRangeSpring _panPress = new(0.0);
    private WindowRangeSpring _startPress = new(0.0);
    private WindowRangeSpring _endPress = new(0.0);
    private WindowRangeSpring _morph = new(1.0);

    // Chart data & morph state
    private double[] _shownData = [];
    private double[] _fromData = [];
    private double[] _toData = [];
    private double _fromTop = 1.0;
    private double _toTop = 1.0;
    private double _shownTop = 1.0;
    private int _shapeVersion;

    // Domain & committed values
    private double _min;
    private double _max = 1.0;
    private double _grid = 1.0;
    private int _decimals;
    private double _minSpan = 1.0;
    private double _maxSpan = 1.0;
    private double _start;
    private double _end;

    // Interaction & lifecycle state
    private WindowRangeMode _mode = WindowRangeMode.Idle;
    private WindowRangePart _hover = WindowRangePart.None;
    private WindowRangePart _focusedPart = WindowRangePart.None;
    private bool _showFocusRing;
    private bool _commitOnSettle;
    private double _coastLandingStart;
    private double _coastLandingSpan;
    private bool _hasCoastLanding;
    private double _lastReleaseSpeed;
    private double _pulseTime;
    private WindowRangeTick[] _ticks = [];

    // Animation loop state
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private Action? _frameCallback;
    private Action<DrawingSurfacePaintContext>? _paintSurfaceCallback;
    private Func<double, double>? _unitsOfCallback;

    // Last synced DOM attribute state (avoid redundant formatting & SetAttributeOverride every frame)
    private bool _hasSyncedDom;
    private WindowRangeMode _domMode;
    private bool _domDragging;
    private double _domStart;
    private double _domEnd;
    private double _domMin;
    private double _domMax;
    private double _domMinSpan;
    private double _domMaxSpan;
    private Func<double, string>? _domFormatter;

    // Prop sync tracking so Build() only reacts to external changes
    private bool _initialized;
    private IReadOnlyList<double>? _imperativeData;
    private IReadOnlyList<double>? _lastDataProp;
    private bool _lastDataWasDefault;
    private double _lastMinProp = double.NaN;
    private double? _lastMaxProp;
    private double _lastStepProp = double.NaN;
    private double? _lastMinSpanProp;
    private double? _lastMaxSpanProp;
    private double? _lastStartProp;
    private double? _lastEndProp;
    private Func<double, string>? _lastValueFormatter;
    private Func<double, string>? _lastSpanFormatter;
    private IEnumerable<WindowRangeTick>? _lastTicksProp;
    private bool _lastIsLiveProp;

    #region Public Properties & API

    /// <summary>Names the group and prefixes the names of the start, window, and end sliders.</summary>
    public string Label { get; set; } = "Date range";

    /// <summary>Series values spread evenly from <see cref="Minimum"/> to <see cref="Maximum"/>.</summary>
    public IReadOnlyList<double>? Data { get; set; }

    /// <summary>Start of the domain (default 0).</summary>
    public double Minimum { get; set; } = 0.0;

    /// <summary>End of the domain; null defaults to <c>Minimum + Math.Max(count - 1, 0)</c>.</summary>
    public double? Maximum { get; set; }

    /// <summary>Start of the window in domain units; null defaults to the start of the last quarter.</summary>
    public double? Start { get; set; }

    /// <summary>End of the window in domain units; null defaults to the end of the domain.</summary>
    public double? End { get; set; }

    /// <summary>Both ends snap to multiples of this counted from <see cref="Minimum"/>.</summary>
    public double Step { get; set; } = 1.0;

    /// <summary>Distance moved by PageUp/PageDown and Shift+Arrow; null defaults to a tenth of the domain.</summary>
    public double? LargeStep { get; set; }

    /// <summary>Narrowest allowed window (<c>end - start</c>); null defaults to one <see cref="Step"/>.</summary>
    public double? MinSpan { get; set; }

    /// <summary>Widest allowed window (<c>end - start</c>); null defaults to the whole domain.</summary>
    public double? MaxSpan { get; set; }

    /// <summary>Formats the start and end readouts and assistive descriptions.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Formats the middle span readout from <c>end - start</c>.</summary>
    public Func<double, string>? SpanFormatter { get; set; }

    /// <summary>Shows the middle length readout between start and end.</summary>
    public bool ShowSpan { get; set; } = true;

    /// <summary>Axis tick labels under the chart.</summary>
    public IEnumerable<WindowRangeTick>? Ticks { get; set; }

    /// <summary>Pulses a dot on the latest data point to indicate live updates.</summary>
    public bool IsLive { get; set; }

    /// <summary>Optional single override color for both frame and chart line.</summary>
    public Color? Accent { get; set; }

    /// <summary>Height of the chart plot in pixels, clamped to [64, 240] (default 112).</summary>
    public float ChartHeight { get; set; } = WindowRangeTokens.DefaultChartHeight;

    /// <summary>Disables pointer and keyboard interaction and dims the control.</summary>
    public bool Disabled { get; set; }

    /// <summary>Optional motion level override (defaults to active <see cref="ArcThemeManager"/> setting).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Raised on every change of the window (during drag, coast, keys, wheel, or code).</summary>
    public Action<double, double>? OnValueChanged { get; set; }

    /// <summary>Raised once the window settles after a drag, flick coast, wheel zoom, or key press.</summary>
    public Action<double, double>? OnValueCommitted { get; set; }

    /// <summary>Called on mount with this component instance so hosts can invoke <see cref="SetRange"/> or <see cref="SetData"/>.</summary>
    public Action<WindowRange>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The committed start of the window after defaults, snapping, and span limits.</summary>
    public double WindowStart => _start;

    /// <summary>The committed end of the window after defaults, snapping, and span limits.</summary>
    public double WindowEnd => _end;

    /// <summary>
    /// Sets both ends at once, gliding the frame on <see cref="WindowRangeTokens.GlideSpring"/> and rolling the readouts.
    /// </summary>
    public void SetRange(double start, double end)
    {
        if (!_initialized)
        {
            SyncProps(fromMount: false);
        }

        var (s, e) = Normalize(start, end, WindowRangePart.None);
        if (SetValues(s, e, roll: true, raise: true))
        {
            Glide(WindowRangeTokens.GlideSpring);
            SyncDomAttributes();
            InvalidateSurface();
            EnsureAnimationLoop();
        }
    }

    /// <summary>
    /// Replaces the series data imperatively, morphing the chart in place when the point count matches
    /// without triggering a DOM rebuild.
    /// </summary>
    public void SetData(IReadOnlyList<double> data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _imperativeData = data;
        _lastDataWasDefault = false;

        int oldCount = _toData.Length;
        Recalculate(data.Count);
        ResolveValues(WindowRangePart.None, roll: false, raise: true);
        SetShape(data, animate: oldCount == data.Count);
        if (oldCount != data.Count)
        {
            JumpShown();
        }

        SyncDomAttributes();
        InvalidateSurface();
        EnsureAnimationLoop();
    }

    #endregion

    #region Internal Inspection (for Fidelity Tests)

    internal double ShownStart => _shownStart.Value;
    internal double ShownEnd => _shownEnd.Value;
    internal double PanPress => Math.Max(0.0, _panPress.Value);
    internal double StartGripScale => GripScaleOf(WindowRangePart.Start);
    internal double EndGripScale => GripScaleOf(WindowRangePart.End);
    internal WindowRangePart HoverPart => _hover;
    internal WindowRangePart ActivePart => _drag.Active ? _drag.Part : WindowRangePart.None;
    internal WindowRangeMode Mode => _mode;
    internal double LastReleaseSpeed => _lastReleaseSpeed;
    internal double EffectiveStep => _grid;
    internal double EffectiveLargeStep => LargeStep is { } large && large > 0.0 && double.IsFinite(large) ? large : DefaultLargeStep();
    internal double EffectiveMinSpan => _minSpan;
    internal double EffectiveMaxSpan => _maxSpan;
    internal double DomainMinimum => _min;
    internal double DomainMaximum => _max;
    internal string StartReadoutText => _startReadout?.Text ?? "";
    internal string SpanReadoutText => _spanReadout?.Text ?? "";
    internal string EndReadoutText => _endReadout?.Text ?? "";
    internal double StartReadoutRollProgress => _startReadout?.RollProgress ?? 1.0;
    internal double[] ShownData => _shownData;
    internal double ShownScaleTop => _shownTop;

    #endregion

    #region Lifecycle

    protected override void OnMount()
    {
        SyncProps(fromMount: true);
        SyncDomAttributes();
        OnReady?.Invoke(this);
        EnsureAnimationLoop();
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _hasSyncedDom = false;
        _drag.Active = false;
        _drag.PointerId = -1;
        _drag.Part = WindowRangePart.None;
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool CanAnimate => IsMounted && EffectiveMotionLevel == ArcMotionLevel.Full;
    private float ClampedChartHeight => float.IsFinite(ChartHeight)
        ? Math.Clamp(ChartHeight, WindowRangeTokens.MinChartHeight, WindowRangeTokens.MaxChartHeight)
        : WindowRangeTokens.DefaultChartHeight;

    private IReadOnlyList<double> ActiveDataSource => _imperativeData ?? Data ?? s_defaultData;

    private void SyncProps(bool fromMount)
    {
        bool propDataChanged = _initialized && !ReferenceEquals(Data, _lastDataProp);
        if (propDataChanged)
        {
            _imperativeData = null;
        }
        var dataSource = ActiveDataSource;
        bool usingDefault = _imperativeData is null && Data is null;
        bool dataChanged = !_initialized
            || _lastDataWasDefault != usingDefault
            || propDataChanged;

        bool domainPropChanged = !_initialized
            || !Minimum.Equals(_lastMinProp)
            || Maximum != _lastMaxProp
            || !Step.Equals(_lastStepProp)
            || MinSpan != _lastMinSpanProp
            || MaxSpan != _lastMaxSpanProp;

        bool startChanged = !_initialized || Start != _lastStartProp;
        bool endChanged = !_initialized || End != _lastEndProp;
        bool formatterChanged = !_initialized
            || !ReferenceEquals(ValueFormatter, _lastValueFormatter)
            || !ReferenceEquals(SpanFormatter, _lastSpanFormatter);
        bool ticksChanged = !_initialized || !ReferenceEquals(Ticks, _lastTicksProp);
        bool liveChanged = !_initialized || IsLive != _lastIsLiveProp;

        _lastDataProp = Data;
        _lastDataWasDefault = usingDefault;
        _lastMinProp = Minimum;
        _lastMaxProp = Maximum;
        _lastStepProp = Step;
        _lastMinSpanProp = MinSpan;
        _lastMaxSpanProp = MaxSpan;
        _lastStartProp = Start;
        _lastEndProp = End;
        _lastValueFormatter = ValueFormatter;
        _lastSpanFormatter = SpanFormatter;
        _lastTicksProp = Ticks;
        _lastIsLiveProp = IsLive;

        if (!_initialized)
        {
            _initialized = true;
            Recalculate(dataSource.Count);
            SetShape(dataSource, animate: false);
            ResolveValues(WindowRangePart.None, roll: false, raise: false);
            JumpShown();
            UpdateTicks();
            UpdateTexts(_start, _end, roll: false);
            return;
        }

        if (dataChanged)
        {
            int oldCount = _toData.Length;
            Recalculate(dataSource.Count);
            bool countSame = oldCount == dataSource.Count;
            if (domainPropChanged || !countSame)
            {
                ResolveValues(WindowRangePart.None, roll: false, raise: false);
            }
            SetShape(dataSource, animate: countSame && !fromMount);
            if (!countSame || domainPropChanged)
            {
                JumpShown();
            }
        }
        else if (domainPropChanged)
        {
            Recalculate(dataSource.Count);
            ResolveValues(WindowRangePart.None, roll: false, raise: false);
            JumpShown();
        }

        if (startChanged || endChanged)
        {
            var anchor = startChanged && !endChanged ? WindowRangePart.Start
                : endChanged && !startChanged ? WindowRangePart.End
                : WindowRangePart.None;
            var before = (_start, _end);
            ResolveValues(anchor, roll: !fromMount, raise: false);
            if (before != (_start, _end))
            {
                Glide(WindowRangeTokens.GlideSpring);
            }
        }

        if (formatterChanged)
        {
            UpdateTexts(_start, _end, roll: false);
        }

        if (ticksChanged)
        {
            UpdateTicks();
        }

        if (liveChanged)
        {
            EnsureAnimationLoop();
        }

        if (dataChanged || domainPropChanged || startChanged || endChanged || formatterChanged || ticksChanged || liveChanged)
        {
            SyncDomAttributes();
            InvalidateSurface();
            EnsureAnimationLoop();
        }
    }

    private void UpdateTicks()
    {
        if (Ticks is null)
        {
            _ticks = [];
            return;
        }

        if (Ticks is WindowRangeTick[] arr)
        {
            _ticks = arr;
            return;
        }

        var list = new List<WindowRangeTick>();
        foreach (var tick in Ticks)
        {
            list.Add(tick);
        }
        _ticks = list.ToArray();
    }

    #endregion

    #region Domain, Snapping, and Morph

    private double DomainLength => _max - _min is var length && length > 0.0 ? length : 1.0;
    private double UnitsOf(double value) => (value - _min) / DomainLength * WindowRangeTokens.Units;
    private double ValueOfUnits(double units) => _min + units / WindowRangeTokens.Units * DomainLength;

    private double Snap(double value)
    {
        double snapped = _min + Math.Floor((value - _min) / _grid + 0.5) * _grid;
        return Math.Round(Math.Clamp(snapped, _min, _max), Math.Clamp(_decimals, 0, 15));
    }

    private double DefaultLargeStep()
    {
        double tenth = Math.Floor(DomainLength / 10.0 / _grid + 0.5) * _grid;
        return Math.Max(_grid, tenth);
    }

    private void Recalculate(int dataCount)
    {
        _grid = Step > 0.0 && double.IsFinite(Step) ? Step : 1.0;
        _min = double.IsFinite(Minimum) ? Minimum : 0.0;
        _max = Maximum is { } max && double.IsFinite(max) ? max : _min + Math.Max(dataCount - 1, 0);
        if (_max <= _min)
        {
            _max = _min + _grid;
        }

        _decimals = Math.Max(DecimalsOf(_grid), DecimalsOf(_min));
        double length = _max - _min;
        _minSpan = Math.Clamp(MinSpan is { } minSpan && double.IsFinite(minSpan) ? minSpan : _grid, 0.0, length);
        _maxSpan = Math.Clamp(MaxSpan is { } maxSpan && double.IsFinite(maxSpan) ? maxSpan : length, _minSpan, length);
    }

    private static int DecimalsOf(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int dot = text.IndexOf('.');
        return text.Contains('E', StringComparison.OrdinalIgnoreCase) || dot < 0
            ? 0
            : Math.Min(15, text.Length - dot - 1);
    }

    private (double Start, double End) Normalize(double start, double end, WindowRangePart anchor)
    {
        start = Snap(start);
        end = Snap(end);
        if (end < start)
        {
            if (anchor == WindowRangePart.End) start = end;
            else end = start;
        }

        double span = Math.Clamp(end - start, _minSpan, _maxSpan);
        if (anchor == WindowRangePart.End)
        {
            start = end - span;
            if (start < _min)
            {
                start = _min;
                end = Math.Min(_max, start + span);
            }
        }
        else
        {
            end = start + span;
            if (end > _max)
            {
                end = _max;
                start = Math.Max(_min, end - span);
            }
        }

        return (Snap(start), Snap(end));
    }

    internal double MinimumOf(WindowRangePart part) => part switch
    {
        WindowRangePart.Start => Math.Max(_min, _end - _maxSpan),
        WindowRangePart.End => _start + _minSpan,
        _ => _min,
    };

    internal double MaximumOf(WindowRangePart part) => part switch
    {
        WindowRangePart.Start => _end - _minSpan,
        WindowRangePart.End => Math.Min(_max, _start + _maxSpan),
        _ => _max - (_end - _start),
    };

    internal double ValueOf(WindowRangePart part) => part == WindowRangePart.End ? _end : _start;

    internal string FormatValue(double value) =>
        ValueFormatter?.Invoke(value) ?? value.ToString("N" + Math.Clamp(_decimals, 0, 15), s_culture);

    internal string FormatSpan(double span) =>
        SpanFormatter?.Invoke(span) ?? span.ToString("N" + Math.Clamp(_decimals, 0, 15), s_culture);

    private void ResolveValues(WindowRangePart anchor, bool roll, bool raise)
    {
        double quarter = Snap(_max - DomainLength / 4.0);
        var (s, e) = Normalize(Start ?? quarter, End ?? _max, anchor);
        SetValues(s, e, roll, raise);
    }

    private bool SetValues(double start, double end, bool roll, bool raise = true)
    {
        double oldStart = _start;
        double oldEnd = _end;
        bool changed = oldStart != start || oldEnd != end;
        _start = start;
        _end = end;
        UpdateTexts(oldStart, oldEnd, roll && changed);
        if (changed && raise)
        {
            OnValueChanged?.Invoke(start, end);
        }
        return changed;
    }

    private void UpdateTexts(double oldStart, double oldEnd, bool roll)
    {
        string startText = FormatValue(_start);
        string endText = FormatValue(_end);
        string spanText = FormatSpan(_end - _start);
        bool anim = CanAnimate;

        bool startedRoll = false;
        startedRoll |= StartReadout.SetText(startText, Math.Sign(_start - oldStart), roll, anim);
        startedRoll |= EndReadout.SetText(endText, Math.Sign(_end - oldEnd), roll, anim);
        startedRoll |= SpanReadout.SetText(spanText, Math.Sign((_end - _start) - (oldEnd - oldStart)), roll, anim);

        if (startedRoll)
        {
            EnsureAnimationLoop();
        }
    }

    private void SetShape(IReadOnlyList<double>? data, bool animate)
    {
        int count = data?.Count ?? 0;
        var next = new double[count];
        for (int i = 0; i < count; i++)
        {
            next[i] = data![i];
        }

        double top = WindowRangeChart.TopOf(next);
        if (animate && count == _shownData.Length && count > 0 && CanAnimate)
        {
            _fromData = (double[])_shownData.Clone();
            _toData = next;
            _fromTop = _shownTop;
            _toTop = top;
            _morph.Jump(0.0);
            _morph.AnimateTo(1.0, WindowRangeTokens.MorphSpring, canAnimate: true);
            EnsureAnimationLoop();
            return;
        }

        _morph.Jump(1.0);
        _toData = next;
        _fromData = next;
        _shownData = (double[])next.Clone();
        _toTop = _fromTop = _shownTop = top;
        _shapeVersion++;
        InvalidateSurface();
    }

    private void ApplyMorphProgress(double progress)
    {
        if (_toData.Length != _shownData.Length || _fromData.Length != _toData.Length)
        {
            return;
        }

        for (int i = 0; i < _shownData.Length; i++)
        {
            _shownData[i] = _fromData[i] + (_toData[i] - _fromData[i]) * progress;
        }

        _shownTop = _fromTop + (_toTop - _fromTop) * progress;
        _shapeVersion++;
    }

    #endregion

    #region Frame Motion & Animation Clock (Zero DOM Rebuilds)

    private void JumpShown()
    {
        _shownStart.Jump(UnitsOf(_start));
        _shownEnd.Jump(UnitsOf(_end));
    }

    private void Glide(in SpringSpec spring, bool commitWhenSettled = false)
    {
        _mode = WindowRangeMode.Idle;
        _hasCoastLanding = false;
        _commitOnSettle = commitWhenSettled;

        if (!CanAnimate)
        {
            JumpShown();
            if (commitWhenSettled)
            {
                _commitOnSettle = false;
                OnValueCommitted?.Invoke(_start, _end);
            }
            return;
        }

        _shownStart.AnimateTo(UnitsOf(_start), spring, canAnimate: true);
        _shownEnd.AnimateTo(UnitsOf(_end), spring, canAnimate: true);
        if (!_shownStart.IsRunning && !_shownEnd.IsRunning && commitWhenSettled)
        {
            _commitOnSettle = false;
            OnValueCommitted?.Invoke(_start, _end);
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    private void Nudge(WindowRangePart part, int direction)
    {
        if (direction == 0 || !CanAnimate)
        {
            return;
        }

        double ppu = Math.Max(1e-6, GetPixelsPerUnit());
        double speed = direction * WindowRangeTokens.NudgeSpeed / ppu;
        if (part != WindowRangePart.End)
        {
            _shownStart.AnimateTo(UnitsOf(_start), WindowRangeTokens.SnapSpring, canAnimate: true, initialVelocity: speed);
        }
        if (part != WindowRangePart.Start)
        {
            _shownEnd.AnimateTo(UnitsOf(_end), WindowRangeTokens.SnapSpring, canAnimate: true, initialVelocity: speed);
        }

        EnsureAnimationLoop();
    }

    private void SetPress(WindowRangePart part, bool on)
    {
        double target = on ? 1.0 : 0.0;
        bool anim = CanAnimate;
        switch (part)
        {
            case WindowRangePart.Start:
                _startPress.AnimateTo(target, WindowRangeTokens.PressSpring, anim);
                break;
            case WindowRangePart.End:
                _endPress.AnimateTo(target, WindowRangeTokens.PressSpring, anim);
                break;
            default:
                _panPress.AnimateTo(target, WindowRangeTokens.PressSpring, anim);
                break;
        }
        InvalidateSurface();
        EnsureAnimationLoop();
    }

    private double GripScaleOf(WindowRangePart part)
    {
        double pan = Math.Max(0.0, _panPress.Value) * (WindowRangeTokens.PanGripScale - 1.0);
        double edge = Math.Max(0.0, part == WindowRangePart.Start ? _startPress.Value : _endPress.Value)
                      * (WindowRangeTokens.EdgeGripScale - 1.0);
        return 1.0 + pan + edge;
    }

    private (double Scale, double Opacity) ComputePulse()
    {
        if (!IsLive || !CanAnimate)
        {
            return (1.0, 0.0);
        }

        double phase = (_pulseTime % WindowRangeTokens.PulsePeriod) / WindowRangeTokens.PulsePeriod;
        if (phase >= WindowRangeTokens.PulseGrow)
        {
            return (WindowRangeTokens.PulseScale, 0.0);
        }

        double eased = WindowRangeChart.EaseStandard(phase / WindowRangeTokens.PulseGrow);
        return (1.0 + (WindowRangeTokens.PulseScale - 1.0) * eased, WindowRangeTokens.PulseStartOpacity * (1.0 - eased));
    }

    private bool HasActiveAnimation()
    {
        return (IsLive && CanAnimate) || IsChanging();
    }

    private bool IsChanging()
    {
        return _shownStart.IsRunning
            || _shownEnd.IsRunning
            || _panPress.IsRunning
            || _startPress.IsRunning
            || _endPress.IsRunning
            || _morph.IsRunning
            || (_startReadout is { IsAnimating: true })
            || (_spanReadout is { IsAnimating: true })
            || (_endReadout is { IsAnimating: true });
    }

    private void EnsureAnimationLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        if (!HasActiveAnimation())
        {
            return;
        }

        _lastClock = clock.Now;
        _hasLastClock = true;
        _frameCallback ??= OnAnimationFrame;
        _timer = clock.Schedule(s_frameInterval, _frameCallback);
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void OnAnimationFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        if (DemoViewport.Enabled && _mode == WindowRangeMode.Idle && !IsChanging() &&
            (_viewport ??= new(_rootRef, EnsureAnimationLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastClock ? (clock.Now - _lastClock).TotalSeconds : FrameDtSec;
        _lastClock = clock.Now;
        _hasLastClock = true;
        if (dt <= 0.0001 || dt > 0.1)
        {
            dt = FrameDtSec;
        }

        bool stillRunning = false;

        if (IsLive && CanAnimate)
        {
            _pulseTime = (_pulseTime + dt) % (WindowRangeTokens.PulsePeriod * 1000.0);
            stillRunning = true;
        }

        bool startWasRunning = _shownStart.IsRunning;
        bool endWasRunning = _shownEnd.IsRunning;
        bool startNow = _shownStart.Step(dt, restDelta: 0.05, restSpeed: 0.5);
        bool endNow = _shownEnd.Step(dt, restDelta: 0.05, restSpeed: 0.5);
        stillRunning |= startNow | endNow;

        // While coasting, committed values track the frame so readouts never trail it
        if (_mode == WindowRangeMode.Coast && _hasCoastLanding)
        {
            double start = Math.Clamp(Snap(ValueOfUnits(_shownStart.Value)), _min, _max - _coastLandingSpan);
            SetValues(start, start + _coastLandingSpan, roll: false, raise: true);
        }

        // Check settle transition for coast / edge release / keyboard glide
        if ((startWasRunning || endWasRunning) && !startNow && !endNow)
        {
            if (_mode == WindowRangeMode.Coast && _hasCoastLanding)
            {
                _mode = WindowRangeMode.Idle;
                double landStart = _coastLandingStart;
                double landSpan = _coastLandingSpan;
                _hasCoastLanding = false;
                SetValues(landStart, landStart + landSpan, roll: false, raise: true);
            }

            if (_commitOnSettle)
            {
                _commitOnSettle = false;
                OnValueCommitted?.Invoke(_start, _end);
            }
        }

        stillRunning |= _panPress.Step(dt, restDelta: 0.001, restSpeed: 0.005);
        stillRunning |= _startPress.Step(dt, restDelta: 0.001, restSpeed: 0.005);
        stillRunning |= _endPress.Step(dt, restDelta: 0.001, restSpeed: 0.005);

        if (_morph.IsRunning)
        {
            bool morphNow = _morph.Step(dt, restDelta: 0.001, restSpeed: 0.005);
            ApplyMorphProgress(morphNow ? _morph.Value : 1.0);
            stillRunning |= morphNow;
        }

        if (_startReadout is not null) stillRunning |= _startReadout.Step(dt);
        if (_spanReadout is not null) stillRunning |= _spanReadout.Step(dt);
        if (_endReadout is not null) stillRunning |= _endReadout.Step(dt);

        SyncDomAttributes();
        InvalidateSurface();

        if (stillRunning && IsMounted)
        {
            _timer = clock.Schedule(s_frameInterval, _frameCallback!);
        }
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    #endregion

    #region Geometry & Hit Testing

    private Rect GetSurfaceBounds()
    {
        if (_surfaceRef.Current is not { } el)
        {
            return new Rect(0f, 0f, 520f, WindowRangePainter.ComputeTotalHeight(ClampedChartHeight, _ticks.Length > 0));
        }

        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            rect = el.GetBoundingClientRect();
        }
        return rect;
    }

    private double GetChartWidth(Rect bounds) => Math.Max(1.0, bounds.Width - 2.0 * WindowRangeTokens.EdgeWidth);
    private double GetPixelsPerUnit() => GetChartWidth(GetSurfaceBounds()) / WindowRangeTokens.Units;
    private double XOf(double units, Rect bounds) => WindowRangeTokens.EdgeWidth + (units / WindowRangeTokens.Units) * GetChartWidth(bounds);
    private double UnitsOfX(double localX, Rect bounds) => (localX - WindowRangeTokens.EdgeWidth) / GetChartWidth(bounds) * WindowRangeTokens.Units;

    private WindowRangePart PartAt(double localX, Rect bounds)
    {
        double startX = XOf(_shownStart.Value, bounds);
        double endX = XOf(_shownEnd.Value, bounds);
        double edge = WindowRangeTokens.EdgeWidth;
        bool onStart = localX >= startX - edge - WindowRangeTokens.EdgeReachOutside && localX <= startX + WindowRangeTokens.EdgeReachInside;
        bool onEnd = localX >= endX - WindowRangeTokens.EdgeReachInside && localX <= endX + edge + WindowRangeTokens.EdgeReachOutside;

        if (onStart && onEnd)
        {
            return Math.Abs(localX - (startX - edge * 0.5)) <= Math.Abs(localX - (endX + edge * 0.5))
                ? WindowRangePart.Start
                : WindowRangePart.End;
        }
        if (onStart) return WindowRangePart.Start;
        if (onEnd) return WindowRangePart.End;
        return localX > startX && localX < endX ? WindowRangePart.Window : WindowRangePart.None;
    }

    private double Stretch(double overUnits, double limitPx, double ppu)
    {
        if (overUnits == 0.0 || !CanAnimate)
        {
            return 0.0;
        }
        double safePpu = Math.Max(1e-6, ppu);
        return RubberBand.Apply(overUnits * safePpu, limitPx) / safePpu;
    }

    #endregion

    #region Pointer & Wheel Input

    private TimeSpan Now() => Root?.Clock?.Now ?? TimeSpan.Zero;

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (Disabled || !e.IsPrimary)
        {
            return;
        }
        if (e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }

        var bounds = GetSurfaceBounds();
        if (bounds.Width <= 1f)
        {
            return;
        }

        double localX = e.Position.X - bounds.Left;
        double localY = e.Position.Y - bounds.Top;
        double plotTop = WindowRangeTokens.ReadoutLineHeight + WindowRangeTokens.RowGap;
        double plotBottom = plotTop + ClampedChartHeight;
        if (localY < plotTop - 8.0 || localY > plotBottom + 8.0)
        {
            return;
        }

        var part = PartAt(localX, bounds);
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
        e.PreventDefault();

        _commitOnSettle = false;
        _hasCoastLanding = false;
        _drag.Active = true;
        _drag.PointerId = e.PointerId;
        _drag.Part = part;
        _drag.SpanValue = _end - _start;
        _drag.SpanUnits = UnitsOf(_end) - UnitsOf(_start);

        var tracker = Tracker;
        tracker.Reset();
        tracker.AddSample(localX, Now());

        // Grabbing a moving frame freezes it right where it is
        double shownStart = _shownStart.Value;
        double shownEnd = _shownEnd.Value;
        _shownStart.Jump(shownStart);
        _shownEnd.Jump(part is WindowRangePart.Window or WindowRangePart.None ? shownStart + _drag.SpanUnits : shownEnd);

        switch (part)
        {
            case WindowRangePart.Start:
                _drag.Grab = localX - XOf(shownStart, bounds);
                _drag.Raw = shownStart;
                _mode = WindowRangeMode.Start;
                break;
            case WindowRangePart.End:
                _drag.Grab = localX - XOf(shownEnd, bounds);
                _drag.Raw = shownEnd;
                _mode = WindowRangeMode.End;
                break;
            case WindowRangePart.Window:
                _drag.Grab = localX - XOf(shownStart, bounds);
                _drag.Raw = shownStart;
                _mode = WindowRangeMode.Pan;
                break;
            default:
                _mode = WindowRangeMode.Glide;
                GlideToward(localX, bounds);
                break;
        }

        SetPress(part == WindowRangePart.None ? WindowRangePart.Window : part, true);
        FocusHandleForPointer(part);
        SetHover(part is WindowRangePart.Start or WindowRangePart.End ? part : WindowRangePart.None);
        UpdateCursor(localX, bounds);
        SyncDomAttributes();
        InvalidateSurface();
        EnsureAnimationLoop();
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        var bounds = GetSurfaceBounds();
        if (bounds.Width <= 1f)
        {
            return;
        }

        double localX = e.Position.X - bounds.Left;
        if (!_drag.Active || e.PointerId != _drag.PointerId)
        {
            if (!Disabled && e.PointerType != PointerType.Touch)
            {
                double localY = e.Position.Y - bounds.Top;
                double plotTop = WindowRangeTokens.ReadoutLineHeight + WindowRangeTokens.RowGap;
                double plotBottom = plotTop + ClampedChartHeight;
                if (localY >= plotTop - 4.0 && localY <= plotBottom + 4.0)
                {
                    var part = PartAt(localX, bounds);
                    SetHover(part is WindowRangePart.Start or WindowRangePart.End ? part : WindowRangePart.None);
                    UpdateCursor(localX, bounds);
                }
                else
                {
                    SetHover(WindowRangePart.None);
                    _surfaceRef.Current?.SetStyleOverride("cursor", "default");
                }
            }
            return;
        }

        Tracker.AddSample(localX, Now());
        switch (_mode)
        {
            case WindowRangeMode.Pan:
                FollowPan(localX, bounds);
                break;
            case WindowRangeMode.Glide:
                GlideToward(localX, bounds);
                break;
            case WindowRangeMode.Start:
            case WindowRangeMode.End:
                FollowEdge(localX, bounds);
                break;
        }

        UpdateCursor(localX, bounds);
        SyncDomAttributes();
        InvalidateSurface();
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (!_drag.Active || e.PointerId != _drag.PointerId)
        {
            return;
        }

        var bounds = GetSurfaceBounds();
        ReleaseDrag(bounds, Now(), release: true);
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        UpdateCursor(e.Position.X - bounds.Left, bounds);
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (!_drag.Active || e.PointerId != _drag.PointerId)
        {
            return;
        }

        var bounds = GetSurfaceBounds();
        ReleaseDrag(bounds, TimeSpan.Zero, release: false);
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
    }

    private void OnSurfacePointerLeave(PointerEvent _)
    {
        if (!_drag.Active)
        {
            SetHover(WindowRangePart.None);
        }
    }

    private void OnSurfaceWheel(WheelEvent e)
    {
        if (Disabled || _drag.Active)
        {
            return;
        }

        var bounds = GetSurfaceBounds();
        if (bounds.Width <= 1f)
        {
            return;
        }

        double localX = e.Position.X - bounds.Left;
        double localY = e.Position.Y - bounds.Top;
        double plotTop = WindowRangeTokens.ReadoutLineHeight + WindowRangeTokens.RowGap;
        double plotBottom = plotTop + ClampedChartHeight;
        if (localY < plotTop - 4.0 || localY > plotBottom + 4.0)
        {
            return;
        }

        e.PreventDefault();

        // Horizontal wheel (or Shift+wheel) pans; vertical wheel zooms around pointer anchor
        if (Math.Abs(e.DeltaX) > Math.Abs(e.DeltaY))
        {
            int dir = Math.Sign(e.DeltaX);
            if (dir == 0) return;
            double delta = dir * EffectiveLargeStep * 0.5;
            double stepDelta = Math.CopySign(Math.Max(_grid, Math.Round(Math.Abs(delta) / _grid) * _grid), dir);
            double span = _end - _start;
            double nextStart = Math.Clamp(Snap(_start + stepDelta), _min, _max - span);
            if (SetValues(nextStart, nextStart + span, roll: true, raise: true))
            {
                Glide(WindowRangeTokens.GlideSpring, commitWhenSettled: true);
                SyncDomAttributes();
                InvalidateSurface();
            }
            else
            {
                Nudge(WindowRangePart.Window, dir);
            }
            return;
        }

        int zoomDir = Math.Sign(e.DeltaY); // positive = scroll down = zoom out (widen), negative = zoom in (narrow)
        if (zoomDir == 0)
        {
            return;
        }

        double currentSpan = _end - _start;
        double zoomStep = Math.Max(_grid * 2.0, Snap(currentSpan * 0.18 + _min) - _min);
        if (zoomStep < _grid) zoomStep = _grid;
        double targetSpan = Math.Clamp(currentSpan + zoomDir * zoomStep, _minSpan, _maxSpan);
        double anchorUnits = Math.Clamp(UnitsOfX(localX, bounds), 0.0, WindowRangeTokens.Units);
        double anchorVal = ValueOfUnits(anchorUnits);
        double frac = currentSpan > 1e-6 ? Math.Clamp((anchorVal - _start) / currentSpan, 0.0, 1.0) : 0.5;

        double rawStart = anchorVal - frac * targetSpan;
        double rawEnd = rawStart + targetSpan;
        if (rawStart < _min)
        {
            rawStart = _min;
            rawEnd = Math.Min(_max, _min + targetSpan);
        }
        else if (rawEnd > _max)
        {
            rawEnd = _max;
            rawStart = Math.Max(_min, _max - targetSpan);
        }

        var (ns, ne) = Normalize(rawStart, rawEnd, WindowRangePart.None);
        if (SetValues(ns, ne, roll: true, raise: true))
        {
            Glide(WindowRangeTokens.GlideSpring, commitWhenSettled: true);
            SyncDomAttributes();
            InvalidateSurface();
        }
    }

    private void GlideToward(double localX, Rect bounds)
    {
        double span = _drag.SpanUnits;
        double target = Math.Clamp(UnitsOfX(localX, bounds) - span * 0.5, 0.0, Math.Max(0.0, WindowRangeTokens.Units - span));
        _drag.Raw = target;

        if (CanAnimate)
        {
            _shownStart.AnimateTo(target, WindowRangeTokens.SnapSpring, canAnimate: true);
            _shownEnd.AnimateTo(target + span, WindowRangeTokens.SnapSpring, canAnimate: true);
            EnsureAnimationLoop();
        }
        else
        {
            _shownStart.Jump(target);
            _shownEnd.Jump(target + span);
        }

        double start = Math.Clamp(Snap(ValueOfUnits(target)), _min, _max - _drag.SpanValue);
        SetValues(start, start + _drag.SpanValue, roll: false, raise: true);
    }

    private void FollowPan(double localX, Rect bounds)
    {
        double span = _drag.SpanUnits;
        double raw = UnitsOfX(localX - _drag.Grab, bounds);
        double clamped = Math.Clamp(raw, 0.0, Math.Max(0.0, WindowRangeTokens.Units - span));
        double ppu = GetChartWidth(bounds) / WindowRangeTokens.Units;
        double shown = clamped + Stretch(raw - clamped, WindowRangeTokens.PanStretch, ppu);
        _drag.Raw = raw;
        _shownStart.Jump(shown);
        _shownEnd.Jump(shown + span);

        double start = Math.Clamp(Snap(ValueOfUnits(clamped)), _min, _max - _drag.SpanValue);
        SetValues(start, start + _drag.SpanValue, roll: false, raise: true);
    }

    private void FollowEdge(double localX, Rect bounds)
    {
        var part = _drag.Part;
        double raw = UnitsOfX(localX - _drag.Grab, bounds);
        double low = UnitsOf(MinimumOf(part));
        double high = UnitsOf(MaximumOf(part));
        double clamped = Math.Clamp(raw, Math.Min(low, high), Math.Max(low, high));
        double ppu = GetChartWidth(bounds) / WindowRangeTokens.Units;
        double shown = clamped + Stretch(raw - clamped, WindowRangeTokens.EdgeStretch, ppu);
        _drag.Raw = raw;

        double value = Math.Clamp(Snap(ValueOfUnits(clamped)), MinimumOf(part), MaximumOf(part));
        if (part == WindowRangePart.Start)
        {
            _shownStart.Jump(shown);
            SetValues(value, _end, roll: false, raise: true);
        }
        else
        {
            _shownEnd.Jump(shown);
            SetValues(_start, value, roll: false, raise: true);
        }
    }

    private void ReleaseDrag(Rect bounds, TimeSpan time, bool release)
    {
        var part = _drag.Part;
        var mode = _mode;
        _drag.Active = false;
        _drag.PointerId = -1;
        _drag.Part = WindowRangePart.None;

        SetPress(WindowRangePart.Window, false);
        SetPress(WindowRangePart.Start, false);
        SetPress(WindowRangePart.End, false);

        double ppu = Math.Max(1e-6, GetChartWidth(bounds) / WindowRangeTokens.Units);
        switch (mode)
        {
            case WindowRangeMode.Pan:
            {
                double velocityUnits = release && CanAnimate ? Tracker.GetVelocity(time) / ppu : 0.0;
                _lastReleaseSpeed = velocityUnits * ppu;
                double landing = _drag.Raw + velocityUnits * WindowRangeTokens.FlickHorizon;
                double start = Math.Clamp(Snap(ValueOfUnits(landing)), _min, _max - _drag.SpanValue);
                Coast(start, _drag.SpanValue, velocityUnits);
                break;
            }
            case WindowRangeMode.Glide:
            {
                double start = Math.Clamp(Snap(ValueOfUnits(_shownStart.Target)), _min, _max - _drag.SpanValue);
                Coast(start, _drag.SpanValue, velocityUnits: null);
                break;
            }
            case WindowRangeMode.Start:
            case WindowRangeMode.End:
            {
                _mode = WindowRangeMode.Idle;
                _hasCoastLanding = false;
                if (CanAnimate)
                {
                    _commitOnSettle = true;
                    if (part == WindowRangePart.Start)
                    {
                        _shownStart.AnimateTo(UnitsOf(_start), WindowRangeTokens.SnapSpring, canAnimate: true, initialVelocity: 0.0);
                    }
                    else
                    {
                        _shownEnd.AnimateTo(UnitsOf(_end), WindowRangeTokens.SnapSpring, canAnimate: true, initialVelocity: 0.0);
                    }
                    if (!_shownStart.IsRunning && !_shownEnd.IsRunning)
                    {
                        _commitOnSettle = false;
                        OnValueCommitted?.Invoke(_start, _end);
                    }
                    else
                    {
                        EnsureAnimationLoop();
                    }
                }
                else
                {
                    JumpShown();
                    OnValueCommitted?.Invoke(_start, _end);
                }
                break;
            }
        }

        SyncDomAttributes();
        InvalidateSurface();
    }

    private void Coast(double start, double span, double? velocityUnits)
    {
        if (!CanAnimate)
        {
            _mode = WindowRangeMode.Idle;
            _hasCoastLanding = false;
            SetValues(start, start + span, roll: false, raise: true);
            JumpShown();
            OnValueCommitted?.Invoke(_start, _end);
            return;
        }

        _mode = WindowRangeMode.Coast;
        _coastLandingStart = start;
        _coastLandingSpan = span;
        _hasCoastLanding = true;
        _commitOnSettle = true;

        double target = UnitsOf(start);
        double spanUnits = UnitsOf(_min + span);
        _shownStart.AnimateTo(target, WindowRangeTokens.GlideSpring, canAnimate: true, initialVelocity: velocityUnits);
        _shownEnd.AnimateTo(target + spanUnits, WindowRangeTokens.GlideSpring, canAnimate: true, initialVelocity: velocityUnits);

        if (!_shownStart.IsRunning && !_shownEnd.IsRunning)
        {
            _mode = WindowRangeMode.Idle;
            _hasCoastLanding = false;
            _commitOnSettle = false;
            SetValues(start, start + span, roll: false, raise: true);
            OnValueCommitted?.Invoke(_start, _end);
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    private void SetHover(WindowRangePart part)
    {
        if (_hover != part)
        {
            _hover = part;
            InvalidateSurface();
        }
    }

    private void UpdateCursor(double localX, Rect bounds)
    {
        if (_surfaceRef.Current is not { } el)
        {
            return;
        }

        if (Disabled)
        {
            el.SetStyleOverride("cursor", "not-allowed");
            return;
        }

        var part = _drag.Active ? _drag.Part : PartAt(localX, bounds);
        string cursor = part is WindowRangePart.Start or WindowRangePart.End
            ? "ew-resize"
            : _drag.Active
                ? "grabbing"
                : "pointer";
        el.SetStyleOverride("cursor", cursor);
    }

    #endregion

    #region Focus & Keyboard

    private Element? HandleElementOf(WindowRangePart part) => part switch
    {
        WindowRangePart.Start => _startHandleRef.Current,
        WindowRangePart.End => _endHandleRef.Current,
        _ => _windowHandleRef.Current,
    };

    private void FocusHandleForPointer(WindowRangePart part)
    {
        var el = HandleElementOf(part);
        if (el is not null)
        {
            _focusedPart = part == WindowRangePart.None ? WindowRangePart.Window : part;
            _showFocusRing = false;
            el.Focus(s_pointerFocusOptions);
        }
    }

    private void OnHandleFocus(WindowRangePart part, FocusEvent e)
    {
        _focusedPart = part;
        _showFocusRing = e.Origin == FocusOrigin.Keyboard;
        InvalidateSurface();
    }

    private void OnHandleBlur(WindowRangePart part, FocusEvent _)
    {
        if (_focusedPart == part)
        {
            _focusedPart = WindowRangePart.None;
            _showFocusRing = false;
            InvalidateSurface();
        }
    }

    private void OnHandleKeyDown(WindowRangePart part, KeyEvent e)
    {
        if (Disabled || e.DefaultPrevented)
        {
            return;
        }

        double large = EffectiveLargeStep;
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        double now = ValueOf(part);
        double wanted;

        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowRight:
            case PhysicalKey.ArrowUp:
                wanted = now + (shift ? large : _grid);
                break;
            case PhysicalKey.ArrowLeft:
            case PhysicalKey.ArrowDown:
                wanted = now - (shift ? large : _grid);
                break;
            case PhysicalKey.PageUp:
                wanted = now + large;
                break;
            case PhysicalKey.PageDown:
                wanted = now - large;
                break;
            case PhysicalKey.Home:
                wanted = MinimumOf(part);
                break;
            case PhysicalKey.End:
                wanted = MaximumOf(part);
                break;
            default:
                return;
        }

        e.PreventDefault();
        _focusedPart = part;
        _showFocusRing = true;
        SetPartValue(part, wanted, fromKeyboard: true);
    }

    internal void SetPartValue(WindowRangePart part, double wanted, bool fromKeyboard)
    {
        if (Disabled)
        {
            return;
        }

        double now = ValueOf(part);
        double next = Math.Clamp(Snap(wanted), MinimumOf(part), MaximumOf(part));
        if (next == now)
        {
            Nudge(part, Math.Sign(wanted - now));
            InvalidateSurface();
            return;
        }

        double span = _end - _start;
        var (start, end) = part switch
        {
            WindowRangePart.Start => (next, _end),
            WindowRangePart.End => (_start, next),
            _ => (next, next + span),
        };

        SetValues(start, end, roll: true, raise: true);
        Glide(WindowRangeTokens.GlideSpring, commitWhenSettled: fromKeyboard);
        SyncDomAttributes();
        InvalidateSurface();
    }

    #endregion

    #region DOM Attribute Sync & Build

    private string ModeString() => _mode switch
    {
        WindowRangeMode.Pan => "pan",
        WindowRangeMode.Glide => "glide",
        WindowRangeMode.Start => "start",
        WindowRangeMode.End => "end",
        WindowRangeMode.Coast => "coast",
        _ => "idle",
    };

    private void SyncDomAttributes()
    {
        if (_hasSyncedDom
            && _domMode == _mode
            && _domDragging == _drag.Active
            && _domStart == _start
            && _domEnd == _end
            && _domMin == _min
            && _domMax == _max
            && _domMinSpan == _minSpan
            && _domMaxSpan == _maxSpan
            && ReferenceEquals(_domFormatter, ValueFormatter))
        {
            return;
        }

        _hasSyncedDom = true;
        _domMode = _mode;
        _domDragging = _drag.Active;
        _domStart = _start;
        _domEnd = _end;
        _domMin = _min;
        _domMax = _max;
        _domMinSpan = _minSpan;
        _domMaxSpan = _maxSpan;
        _domFormatter = ValueFormatter;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-mode", ModeString());
            root.SetAttributeOverride("data-dragging", _drag.Active ? "true" : "false");
            root.SetAttributeOverride("data-start", _start.ToString("G17", CultureInfo.InvariantCulture));
            root.SetAttributeOverride("data-end", _end.ToString("G17", CultureInfo.InvariantCulture));
        }

        string startText = FormatValue(_start);
        string endText = FormatValue(_end);
        SyncSliderHandle(_startHandleRef.Current, WindowRangePart.Start, startText);
        SyncSliderHandle(_windowHandleRef.Current, WindowRangePart.Window, $"{startText} to {endText}");
        SyncSliderHandle(_endHandleRef.Current, WindowRangePart.End, endText);
    }

    private void SyncSliderHandle(Element? el, WindowRangePart part, string valueText)
    {
        if (el is null) return;
        el.SetAttributeOverride("aria-valuemin", MinimumOf(part).ToString("G17", CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuemax", MaximumOf(part).ToString("G17", CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuenow", ValueOf(part).ToString("G17", CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuetext", valueText);
    }

    private Div BuildHandleNode(WindowRangePart part, Ref<Element> handleRef, string slot, string ariaName, string valueText)
    {
        var handle = new Div
        {
            Ref = handleRef,
            TabIndex = Disabled ? -1 : 0,
            Class = "pointer-events-none absolute inset-0 outline-none",
            Style = "width:1px;height:1px;opacity:0;",
            OnFocus = e => OnHandleFocus(part, e),
            OnBlur = e => OnHandleBlur(part, e),
            OnKeyDown = e => OnHandleKeyDown(part, e),
        };
        handle.Attributes["data-slot"] = slot;
        handle.Attributes["role"] = "slider";
        handle.Attributes["aria-label"] = ariaName;
        handle.Attributes["aria-valuemin"] = MinimumOf(part).ToString("G17", CultureInfo.InvariantCulture);
        handle.Attributes["aria-valuemax"] = MaximumOf(part).ToString("G17", CultureInfo.InvariantCulture);
        handle.Attributes["aria-valuenow"] = ValueOf(part).ToString("G17", CultureInfo.InvariantCulture);
        handle.Attributes["aria-valuetext"] = valueText;
        if (Disabled)
        {
            handle.Attributes["aria-disabled"] = "true";
        }
        return handle;
    }

    protected override Node Build()
    {
        SyncProps(fromMount: false);

        float chartH = ClampedChartHeight;
        float totalH = WindowRangePainter.ComputeTotalHeight(chartH, _ticks.Length > 0);

        var surface = new DrawingSurface(_paintSurfaceCallback ??= PaintSurface)
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = totalH,
            ClipToBounds = false,
            Class = "block w-full select-none",
            Style = FormattableString.Invariant($"height:{totalH:0.##}px;cursor:{(Disabled ? "not-allowed" : "pointer")};"),
            OnPointerDown = OnSurfacePointerDown,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
            OnWheel = OnSurfaceWheel,
        };
        surface.Attributes["data-slot"] = "arc-window-range-track";

        string startText = FormatValue(_start);
        string endText = FormatValue(_end);

        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                surface,
                BuildHandleNode(WindowRangePart.Start, _startHandleRef, "arc-window-range-start", $"{Label}, start", startText),
                BuildHandleNode(WindowRangePart.Window, _windowHandleRef, "arc-window-range-window", $"{Label}, window", $"{startText} to {endText}"),
                BuildHandleNode(WindowRangePart.End, _endHandleRef, "arc-window-range-end", $"{Label}, end", endText),
            ],
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = Label;
        root.Attributes["data-mode"] = ModeString();
        root.Attributes["data-dragging"] = _drag.Active ? "true" : "false";
        root.Attributes["data-start"] = _start.ToString("G17", CultureInfo.InvariantCulture);
        root.Attributes["data-end"] = _end.ToString("G17", CultureInfo.InvariantCulture);
        if (Disabled)
        {
            root.Attributes["aria-disabled"] = "true";
        }

        return ArcSpecialParts.Style(
            root,
            "arc-window-range",
            "relative block w-full select-none",
            Class,
            Rest);
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var (pulseScale, pulseOpacity) = ComputePulse();
        var state = new WindowRangePainter.PaintState(
            ShownData: _shownData,
            ShownScaleTop: _shownTop,
            ShapeVersion: _shapeVersion,
            ShownStartUnits: _shownStart.Value,
            ShownEndUnits: _shownEnd.Value,
            PanPress: Math.Max(0.0, _panPress.Value),
            StartGripScale: GripScaleOf(WindowRangePart.Start),
            EndGripScale: GripScaleOf(WindowRangePart.End),
            HoverPart: _hover,
            ActivePart: _drag.Active ? _drag.Part : WindowRangePart.None,
            FocusRingPart: _showFocusRing ? _focusedPart : WindowRangePart.None,
            ShowSpan: ShowSpan,
            IsLive: IsLive,
            PulseScale: pulseScale,
            PulseOpacity: pulseOpacity,
            Disabled: Disabled,
            ChartHeight: ClampedChartHeight,
            AccentOverride: Accent,
            Ticks: _ticks,
            UnitsOfValue: _unitsOfCallback ??= UnitsOf,
            StartReadout: StartReadout,
            SpanReadout: SpanReadout,
            EndReadout: EndReadout);

        Painter.Paint(ctx, state);
    }

    #endregion
}
