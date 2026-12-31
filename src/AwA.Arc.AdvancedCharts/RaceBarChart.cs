using System;
using System.Collections.Generic;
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
/// Official Arc animated leaderboard bar chart race (<c>TKCode.Arc.RaceBarChart</c> 1:1 port):
/// continuous-time playback between periods, per-bar under-damped spring rank overtakes,
/// smooth entering/exiting past the top-N cutoff, critically damped X-axis domain &amp; crossfading nice ticks,
/// large faded rolling period watermark behind the bars, crisp tabular value counters &amp; category color legend,
/// responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight &amp; floating
/// 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard
/// navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's <see cref="DrawingSurface"/> with
/// ZERO per-frame DOM rebuilds.
/// </summary>
public sealed partial class RaceBarChart : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly double[] s_speedSteps = [0.5, 1.0, 1.5, 2.0];

    private readonly record struct ChromeState(bool Playing, bool AtEnd, bool Narrow, double Speed, int StageHeightPx);

    private readonly RaceBarEngine _engine = new();
    private readonly RaceBarRenderer _renderer = new();
    private State<ChromeState> _chrome = new(new ChromeState(false, false, false, 1.0, 0));
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _timelineRef = new();
    private readonly List<RaceBarTooltipRow> _tooltipRows = new(3);
    private readonly List<string> _tooltipLines = new(3);
    private Ref<Element>[] _rowAnchorRefs = [];
    private int[] _lastSyncedRanks = [];

    // Zero-DOM-rebuild playback & interaction fields
    private Ref<Element>? _demoRoot;
    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private bool _inFrame;
    private TimeSpan _lastTickTime;
    private bool _hasLastTick;
    private bool _initialized;
    private bool _isPlaying;
    private int _frameIndex;
    private double _clock;
    private double _hold;
    private double _speed = 1.0;
    private bool _keepPosition;
    private bool _advancing;
    private int _readingItem = -1;
    private bool _scrubbing;
    private long? _scrubPointerId;
    private bool _stageFocused;
    private bool _timelineFocused;
    private bool _keyboardFocus;
    private double _stageWidth = 560.0;
    private double _stageHeight = 260.0;
    private double _lastObservedStageWidth = -1.0;
    private double _lastBuiltStageHeight = -1.0;
    private double _timelineWidth = 360.0;
    private double _timelineHeight = 36.0;
    private TextEngine? _lastTextEngine;
    private Size _tooltipSize;
    private int _tipItem = -1;
    private int _tipRank = -1;
    private int _tipFrame = -1;
    private string? _tipValue;
    private double _tipBarEnd;

    // Prop change tracking
    private int _lastDataFingerprint;
    private int _lastThemeFingerprint;
    private int? _lastPropFrameIndex;
    private bool? _lastPropIsPlaying;
    private double _lastPropSpeed = 1.0;
    private int _lastBarCount = -1;
    private int _buildCount;
    private RaceBarFrameChangedEventArgs? _pendingFrameEvent;
    private RaceBarPlayingChangedEventArgs? _pendingPlayingEvent;
    private int _pendingCallbackVersion;

    // Cached delegates (zero per-Build / per-frame closure churn)
    private Action<DrawingSurfacePaintContext>? _paintStageDelegate;
    private Action<DrawingSurfacePaintContext>? _paintTimelineDelegate;
    private Action<Rect, float>? _stageBoxChangedDelegate;
    private Action<Rect, float>? _timelineBoxChangedDelegate;
    private Action? _onFrameDelegate;
    private Func<double, string>? _formatEntryValueDelegate;
    private Func<double, string>? _formatAxisTickDelegate;

    // ---- Public API (100% backwards-compatible + full official TKCode.Arc API) ---------------------------------

    /// <summary>Optional visible title rendered above the chart.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle/description rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Optional unit suffix appended when no custom formatter is set.</summary>
    public string? Unit { get; set; }

    /// <summary>Accessible chart name (official Arc property, e.g. "Rooftop solar installations by district, cumulative").</summary>
    public string? Label { get; set; }

    /// <summary>Competitors (one per bar, official Arc property). When null/empty, items are derived from <see cref="Frames"/> entries.</summary>
    public IReadOnlyList<RaceBarItem>? Items { get; set; }

    /// <summary>Optional category groups: the first four take Series1..Series4 hues and appear in the legend.</summary>
    public IReadOnlyList<RaceBarGroup>? Groups { get; set; }

    /// <summary>Ordered time-period keyframes.</summary>
    public IReadOnlyList<RaceBarFrame> Frames { get; set; } = Array.Empty<RaceBarFrame>();

    /// <summary>Id of the item whose name and value are emphasized without changing its color.</summary>
    public string? HighlightId { get; set; }

    /// <summary>How many bars are shown (legacy alias for <see cref="BarCount"/>, default 8).</summary>
    public int MaxBars { get; set; } = 8;

    /// <summary>How many bars are shown (official Arc property; wins over <see cref="MaxBars"/> when set).</summary>
    public int? BarCount { get; set; }

    /// <summary>Milliseconds per period while playing (legacy alias for <see cref="FrameDuration"/>, default 1400).</summary>
    public int StepIntervalMs { get; set; } = 1400;

    /// <summary>Duration of one period while playing (official Arc property; wins over <see cref="StepIntervalMs"/> when set).</summary>
    public TimeSpan? FrameDuration { get; set; }

    /// <summary>Playback speed multiplier (default 1.0; clamped to [0.25, 4.0]).</summary>
    public double SpeedMultiplier { get; set; } = 1.0;

    /// <summary>When true, displays a compact playback speed pill (0.5× / 1× / 1.5× / 2×) beside the timeline.</summary>
    public bool ShowSpeedControl { get; set; }

    /// <summary>Controlled period index (two-way). Changing it glides smoothly through intermediate values under Full motion.</summary>
    public int? FrameIndex { get; set; }

    /// <summary>Initial period index for uncontrolled usage (default 0).</summary>
    public int DefaultFrameIndex { get; set; }

    /// <summary>Controlled playing state (two-way). Starting on the last period replays from the first.</summary>
    public bool? IsPlaying { get; set; }

    /// <summary>Starts playing automatically under Full motion (legacy alias for <see cref="IsAutoPlay"/>).</summary>
    public bool AutoPlay { get; set; }

    /// <summary>Official Arc alias for <see cref="AutoPlay"/>; wins over <see cref="AutoPlay"/> when set.</summary>
    public bool? IsAutoPlay { get; set; }

    /// <summary>Restarts from the first period after a brief hold on the last (legacy alias for <see cref="IsLooping"/>).</summary>
    public bool Loop { get; set; }

    /// <summary>Official Arc alias for <see cref="Loop"/>; wins over <see cref="Loop"/> when set.</summary>
    public bool? IsLooping { get; set; }

    /// <summary>Formats bar values and tooltip readouts (legacy alias for <see cref="ValueFormatter"/>).</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Formats bar values and tooltip readouts (official Arc property; default compact numbers).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Formats X-axis ticks (legacy alias for <see cref="TickFormatter"/>).</summary>
    public Func<double, string>? FormatTick { get; set; }

    /// <summary>Formats X-axis ticks (official Arc property; falls back to value formatter).</summary>
    public Func<double, string>? TickFormatter { get; set; }

    /// <summary>Message shown when there are no items or frames (default "No data yet").</summary>
    public string EmptyLabel { get; set; } = "No data yet";

    /// <summary>When true, omits the default card surface/border/padding frame for seamless embedding.</summary>
    public bool Frameless { get; set; }

    // Design token geometry overrides (exact TKCode.Arc RaceBarChartToken defaults)
    public double BarHeight { get; set; } = 28.0;
    public double BarGap { get; set; } = 6.0;
    public double BarRadius { get; set; } = 6.0;
    public double NameColumnWidth { get; set; } = 132.0;
    public double AxisHeight { get; set; } = 26.0;
    public double TickSpacing { get; set; } = 84.0;
    public double NarrowWidth { get; set; } = 400.0;
    public double TimelineHeight { get; set; } = 36.0;

    /// <summary>Raised whenever the period changes via playback, stepping, scrubbing, or controlled <see cref="FrameIndex"/>.</summary>
    public Action<RaceBarFrameChangedEventArgs>? FrameChanged { get; set; }

    /// <summary>Raised when playback starts or stops.</summary>
    public Action<RaceBarPlayingChangedEventArgs>? PlayingChanged { get; set; }

    /// <summary>Convenience callback raised with the new period index.</summary>
    public Action<int>? OnFrameIndexChanged { get; set; }

    /// <summary>Convenience callback raised with the new playing state.</summary>
    public Action<bool>? OnPlayingChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Inspection & Imperative API --------------------------------------------------------------------

    /// <summary>Number of times <see cref="Build"/> has executed (verifies ZERO per-frame DOM rebuilds).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Current period index [0..FrameCount-1].</summary>
    public int CurrentFrameIndex => _engine.FrameCount == 0 ? 0 : Math.Clamp(_frameIndex, 0, _engine.FrameCount - 1);

    /// <summary>Current continuous timeline position (fractional while playing or gliding).</summary>
    public double CurrentPosition => _engine.Position;

    /// <summary>Current period label.</summary>
    public string CurrentPeriod => _engine.FrameCount == 0 ? string.Empty : _engine.Frames[CurrentFrameIndex].Period;

    /// <summary>Whether playback is currently active.</summary>
    public bool CurrentIsPlaying => _isPlaying;

    /// <summary>Current animated X-axis domain (right edge value).</summary>
    public double CurrentDomain => _engine.Domain;

    /// <summary>Current axis tick step.</summary>
    public double CurrentTickStep => _engine.TickStep;

    /// <summary>Current animated timeline thumb position (in frame units).</summary>
    public double CurrentThumb => _engine.Thumb;

    /// <summary>Whether the layout is currently in narrow (&lt; NarrowWidth) mode.</summary>
    public bool IsNarrow => _stageWidth > 0.0 && _stageWidth < NarrowWidth;

    /// <summary>Whether any spring, tween, or playback loop is active.</summary>
    public bool IsAnimating => (_isPlaying && _engine.FrameCount > 1) || !_engine.IsSettled;

    /// <summary>Whether all springs have settled.</summary>
    public bool IsSettled => _engine.IsSettled;

    /// <summary>Id of the item currently being read/hovered, or null.</summary>
    public string? ReadingItemId => _readingItem >= 0 && _readingItem < _engine.ItemCount ? _engine.Items[_readingItem].Id : null;

    /// <summary>Whether the floating spotlight tooltip is currently open.</summary>
    public bool IsTooltipOpen => _engine.TooltipOpen;

    /// <summary>Current animated tooltip opacity [0..1].</summary>
    public double TooltipPresence => _engine.TooltipPresence;

    /// <summary>Current tooltip text lines for inspection.</summary>
    public IReadOnlyList<string> TooltipLines => _tooltipLines;

    /// <summary>Current ticks on the X-axis.</summary>
    public IReadOnlyList<double> TickValues => _engine.TickValues();

    /// <summary>Number of legend items rendered.</summary>
    public int LegendCount => _renderer.LegendCount;

    /// <summary>Slider accessible value text (e.g. "Mar, period 3 of 12").</summary>
    public string TimelineValueText
        => _engine.FrameCount == 0 ? string.Empty : $"{CurrentPeriod}, period {CurrentFrameIndex + 1} of {_engine.FrameCount}";

    /// <summary>Accessible name with keyboard instructions.</summary>
    public string AccessibleName
        => $"{(string.IsNullOrEmpty(EffectiveLabel) ? "Race bar chart" : EffectiveLabel)}. Space plays or pauses, left and right arrows step a period, up and down arrows read the bars.";

    /// <summary>Live accessible text: reading bar if active, else current period and its leader.</summary>
    public string LiveText => ReadingText ?? PeriodText;

    /// <summary>Current live row position (in row units, fractional during overtake spring) of <paramref name="id"/>.</summary>
    public double RowPositionOf(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 ? _engine.Row[i] : -1.0;
    }

    /// <summary>Current 0-based rank of <paramref name="id"/> (0 = leader).</summary>
    public int RankOf(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 ? _engine.Rank[i] : -1;
    }

    /// <summary>Resolved series hue index of <paramref name="id"/> (0..3 for first four groups, -1 for neutral).</summary>
    public int HueOf(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 ? _engine.Hue[i] : -1;
    }

    /// <summary>Current interpolated value of <paramref name="id"/>.</summary>
    public double ShownValueOf(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 ? _engine.Shown[i] : 0.0;
    }

    /// <summary>Current presence opacity [0..1] of <paramref name="id"/>.</summary>
    public double PresenceOf(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 ? _engine.Presence[i] : 0.0;
    }

    /// <summary>Current dim opacity [0.42..1] of <paramref name="id"/>.</summary>
    public double DimOf(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 ? _engine.Dim[i] : 1.0;
    }

    /// <summary>Current rendered bar width in pixels of <paramref name="id"/>.</summary>
    public double BarWidthOf(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 ? BarWidthOfIndex(i) : 0.0;
    }

    /// <summary>Whether <paramref name="id"/>'s name is currently drawn inside the bar (narrow mode).</summary>
    public bool NameIsInside(string id)
    {
        int i = _engine.IndexOf(id);
        return i >= 0 && _renderer.NameIsInside(i);
    }

    /// <summary>Center point in local stage coordinates for the bar currently at <paramref name="rank"/> (0-based).</summary>
    public Point PointOfRank(int rank)
    {
        double plotLeft = _renderer.PlotLeftFor(_stageWidth, NarrowWidth);
        double plotTop = _renderer.PlotTopFor(AxisHeight);
        double pitch = BarHeight + BarGap;
        double y = plotTop + rank * pitch + BarHeight * 0.5;
        double x = plotLeft + Math.Min(80.0, _renderer.PlotWidthFor(_stageWidth, NarrowWidth) * 0.35);
        return new Point((float)x, (float)y);
    }

    /// <summary>Plays from the current period (or replays from period 0 if on the last period).</summary>
    public void Play() => SetPlayingInternal(true);

    /// <summary>Pauses cleanly on the next period boundary.</summary>
    public void Pause() => SetPlayingInternal(false);

    /// <summary>Goes back to period 0 and plays.</summary>
    public void Replay()
    {
        SeekTo(0);
        Play();
    }

    /// <summary>Stops playback and glides (Full motion) or jumps (Reduced/Off) to <paramref name="index"/>.</summary>
    public void SeekTo(int index)
    {
        if (_engine.FrameCount == 0) return;
        StopForSeek();
        int target = Math.Clamp(index, 0, _engine.FrameCount - 1);
        if (target != _frameIndex)
        {
            SetFrameIndexInternal(target, fromPlayback: false);
        }
        else if (Animates)
        {
            _engine.GlideTarget = target;
            _engine.IsGliding = true;
            _engine.Unsettle();
            EnsureLoop();
        }
    }

    /// <summary>Steps forward or backward by <paramref name="delta"/> periods.</summary>
    public void StepBy(int delta) => SeekTo(CurrentFrameIndex + delta);

    /// <summary>Sets or clears the active reading/spotlight item by id.</summary>
    public void SetReading(string? itemId) => SetReadingIndex(_engine.IndexOf(itemId));

    // ---- Effective property helpers ----------------------------------------------------------------------------

    private int EffectiveBarCount => Math.Max(1, BarCount ?? MaxBars);
    private bool EffectiveAutoPlay => IsAutoPlay ?? AutoPlay;
    private bool EffectiveLoop => IsLooping ?? Loop;
    private string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label : (Title ?? "Race bar chart");
    private double EffectiveFrameSeconds
    {
        get
        {
            double sec = FrameDuration.HasValue ? FrameDuration.Value.TotalSeconds : StepIntervalMs / 1000.0;
            return Math.Max(0.05, sec);
        }
    }
    private double EffectiveSpeed => Math.Clamp(_speed, 0.25, 4.0);
    private ArcMotionLevel MotionLevel => ArcThemeManager.Peek().MotionLevel;
    private bool Animates => MotionLevel == ArcMotionLevel.Full && IsMounted;
    private bool IsReady => _engine.FrameCount > 0 && _engine.ItemCount > 0;
    private int ShownBars => Math.Min(EffectiveBarCount, _engine.ItemCount);
    private int HighlightItemIndex => _engine.IndexOf(HighlightId);
    private int TickCount => Math.Clamp((int)Math.Floor(_renderer.PlotWidthFor(_stageWidth, NarrowWidth) / Math.Max(24.0, TickSpacing)), 2, 8);

    private string? ReadingText
    {
        get
        {
            if (_readingItem < 0 || _readingItem >= _engine.ItemCount) return null;
            return $"{_engine.Items[_readingItem].Label}, rank {_engine.Rank[_readingItem] + 1} of {_engine.ItemCount}, {FormatEntryValue(_engine.Shown[_readingItem])}";
        }
    }

    private string PeriodText
    {
        get
        {
            if (!IsReady) return EmptyLabel;
            int frame = CurrentFrameIndex;
            int leader = _engine.LeaderOf(frame);
            if (leader < 0) return EmptyLabel;
            return $"{_engine.Frames[frame].Period}. Leader: {_engine.Items[leader].Label}, {FormatEntryValue(_engine.ValueAt(leader, frame))}";
        }
    }

    private string FormatEntryValue(double value)
    {
        if (ValueFormatter is { } vf) return vf(value);
        if (FormatValue is { } fv) return fv(value);
        string core = ArcFormatting.Compact(value);
        return string.IsNullOrWhiteSpace(Unit) ? core : core + " " + Unit;
    }

    private string FormatAxisTick(double value)
    {
        if (TickFormatter is { } tf) return tf(value);
        if (FormatTick is { } ft) return ft(value);
        return FormatEntryValue(value);
    }

    private double BarWidthOfIndex(int item)
    {
        double ratio = _engine.Domain > 0.0 ? _engine.Shown[item] / _engine.Domain : 0.0;
        return Math.Clamp(ratio, 0.0, 1.0) * _renderer.PlotWidthFor(_stageWidth, NarrowWidth);
    }

    // ---- Lifecycle & Build -------------------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        SyncFromProps(tokens);
        var chrome = _chrome.Value;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                if (IsPlaying.HasValue)
                {
                    if (IsPlaying.Value && _engine.FrameCount > 1)
                    {
                        SetPlayingInternal(true, silent: true);
                    }
                }
                else if (EffectiveAutoPlay && MotionLevel == ArcMotionLevel.Full && _engine.FrameCount > 1)
                {
                    SetPlayingInternal(true, silent: true);
                }
            }
            if ((_isPlaying && _engine.FrameCount > 1) || !_engine.IsSettled)
            {
                EnsureLoop();
            }
            SyncRowAnchorAttributes();
            SyncAccessibilityAttributes();
            return null;
        });

        UseEffect(() =>
        {
            if (_pendingFrameEvent is { } frameEvt)
            {
                _pendingFrameEvent = null;
                FrameChanged?.Invoke(frameEvt);
                OnFrameIndexChanged?.Invoke(frameEvt.Index);
            }
            if (_pendingPlayingEvent is { } playEvt)
            {
                _pendingPlayingEvent = null;
                PlayingChanged?.Invoke(playEvt);
                OnPlayingChanged?.Invoke(playEvt.IsPlaying);
            }
            return null;
        }, _pendingCallbackVersion);

        _paintStageDelegate ??= PaintStageSurface;
        _paintTimelineDelegate ??= PaintTimelineSurface;
        _stageBoxChangedDelegate ??= OnStageBoxChanged;
        _timelineBoxChangedDelegate ??= OnTimelineBoxChanged;

        double stageH = _renderer.ComputeStageMetrics(
            _lastTextEngine,
            tokens,
            _engine,
            _stageWidth,
            NameColumnWidth,
            BarHeight,
            BarGap,
            AxisHeight,
            EffectiveBarCount,
            FormatEntryValue);
        _stageHeight = Math.Max(48.0, stageH);
        _lastBuiltStageHeight = _stageHeight;

        var stageSurface = new DrawingSurface(_paintStageDelegate)
        {
            Ref = _stageRef,
            Height = (float)_stageHeight,
            ClipToBounds = false,
            TabIndex = IsReady ? 0 : null,
            OnContentBoxChanged = _stageBoxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0.##}px;", _stageHeight),
            Class = "block w-full select-none outline-none cursor-pointer",
            OnPointerMove = OnStagePointerMove,
            OnPointerDown = OnStagePointerDown,
            OnPointerLeave = OnStagePointerLeave,
            OnFocus = OnStageFocus,
            OnBlur = OnStageBlur,
            OnKeyDown = OnChartKeyDown,
        };
        stageSurface.Attributes["data-slot"] = "arc-race-stage";
        stageSurface.Attributes["role"] = "group";
        stageSurface.Attributes["aria-roledescription"] = "race bar chart";
        stageSurface.Attributes["aria-label"] = AccessibleName;
        stageSurface.Attributes["aria-description"] = LiveText;

        // Backwards-compatible pointer-events-none semantic row anchors (updated via SetAttributeOverride -> ZERO DOM rebuilds!)
        EnsureRowAnchors(_engine.ItemCount);
        var stageChildren = new NodeList(_engine.ItemCount + 1) { stageSurface };
        int highlightIdx = HighlightItemIndex;
        for (int i = 0; i < _engine.ItemCount; i++)
        {
            var item = _engine.Items[i];
            int rank1 = _engine.Rank[i] + 1;
            _lastSyncedRanks[i] = rank1;
            var anchor = new Span
            {
                Key = item.Id,
                Ref = _rowAnchorRefs[i],
                Class = "pointer-events-none sr-only",
            };
            anchor.Attributes["data-slot"] = "arc-race-row";
            anchor.Attributes["data-item-id"] = item.Id;
            anchor.Attributes["data-rank"] = rank1.ToString(CultureInfo.InvariantCulture);
            anchor.Attributes["data-highlighted"] = i == highlightIdx ? "true" : "false";
            stageChildren.Add(anchor);
        }

        var stageHost = new Div
        {
            Class = "relative w-full",
            Children = stageChildren,
        };

        // Controls row: [Play 36px] [FirstPeriod] [Timeline 36px] [LastPeriod] [Optional Speed]
        bool canPlay = IsReady && _engine.FrameCount > 1;
        bool playing = _isPlaying;
        bool atEnd = canPlay && !playing && CurrentFrameIndex >= _engine.FrameCount - 1;
        string playLabel = playing ? "Pause" : atEnd ? "Replay from the start" : "Play";

        var playBtn = new UIButton
        {
            Disabled = !canPlay,
            Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-control border border-border bg-surface text-foreground arc-press-96 hover:bg-surface-muted disabled:opacity-50 disabled:pointer-events-none transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => Toggle(),
            Children =
            [
                AdvChartParts.Glyph(
                    playing ? ArcIcons.Pause : (atEnd ? ArcIcons.RotateCcw : ArcIcons.Play),
                    "size-4 pointer-events-none"),
            ],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["aria-label"] = playLabel;
        playBtn.Attributes["data-slot"] = "arc-race-play";
        playBtn.Attributes["data-playing"] = playing ? "true" : "false";

        var timelineSurface = new DrawingSurface(_paintTimelineDelegate)
        {
            Ref = _timelineRef,
            Height = (float)TimelineHeight,
            ClipToBounds = false,
            Role = Role.Slider,
            TabIndex = canPlay ? 0 : null,
            OnContentBoxChanged = _timelineBoxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0.##}px; touch-action: none;", TimelineHeight),
            Class = canPlay
                ? "block flex-1 min-w-0 select-none outline-none cursor-pointer"
                : "block flex-1 min-w-0 select-none outline-none cursor-default",
            OnPointerDown = OnTimelinePointerDown,
            OnPointerMove = OnTimelinePointerMove,
            OnPointerUp = OnTimelinePointerUp,
            OnPointerCancel = OnTimelinePointerUp,
            OnFocus = OnTimelineFocus,
            OnBlur = OnTimelineBlur,
            OnKeyDown = OnChartKeyDown,
        };
        timelineSurface.Attributes["data-slot"] = "arc-race-slider";
        timelineSurface.Attributes["aria-label"] = string.IsNullOrEmpty(EffectiveLabel) ? "Timeline" : $"{EffectiveLabel} timeline";
        timelineSurface.Attributes["aria-valuemin"] = "0";
        timelineSurface.Attributes["aria-valuemax"] = Math.Max(0, _engine.FrameCount - 1).ToString(CultureInfo.InvariantCulture);
        timelineSurface.Attributes["aria-valuenow"] = CurrentFrameIndex.ToString(CultureInfo.InvariantCulture);
        timelineSurface.Attributes["aria-valuetext"] = TimelineValueText;

        string firstPeriod = _engine.FrameCount > 0 ? _engine.Frames[0].Period : string.Empty;
        string lastPeriod = _engine.FrameCount > 0 ? _engine.Frames[^1].Period : string.Empty;
        bool showPeriodEndpoints = !chrome.Narrow && _engine.FrameCount > 0;

        var controlsChildren = new NodeList(5) { playBtn };
        if (showPeriodEndpoints)
        {
            var firstNode = new UIText(firstPeriod)
            {
                Class = "ml-3 mr-1 shrink-0 text-xs tabular-nums text-muted select-none",
            };
            firstNode.Attributes["data-slot"] = "arc-race-first-period";
            controlsChildren.Add(firstNode);
        }
        else
        {
            // Keep clean spacing between play button and timeline in narrow mode
            timelineSurface.Class = AdvChartParts.Cn(timelineSurface.Class.Text, "ml-2");
        }

        controlsChildren.Add(timelineSurface);

        if (showPeriodEndpoints)
        {
            var lastNode = new UIText(lastPeriod)
            {
                Class = "ml-1 shrink-0 text-xs tabular-nums text-muted select-none",
            };
            lastNode.Attributes["data-slot"] = "arc-race-last-period";
            controlsChildren.Add(lastNode);
        }

        if (ShowSpeedControl)
        {
            string speedLabel = string.Create(CultureInfo.InvariantCulture, $"{EffectiveSpeed:0.#}×");
            var speedBtn = new UIButton
            {
                Disabled = !canPlay,
                Class = "ml-2 inline-flex h-8 min-w-[44px] shrink-0 items-center justify-center rounded-control border border-border bg-surface px-2 text-xs font-medium tabular-nums text-foreground arc-press-96 hover:bg-surface-muted disabled:opacity-50 disabled:pointer-events-none transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => CycleSpeed(),
                Children = [new UIText(speedLabel)],
            };
            speedBtn.Attributes["type"] = "button";
            speedBtn.Attributes["data-slot"] = "arc-race-speed";
            speedBtn.Attributes["aria-label"] = $"Playback speed {speedLabel}";
            controlsChildren.Add(speedBtn);
        }

        var controlsRow = new Div
        {
            Class = "mt-3 flex w-full items-center",
            Children = controlsChildren,
        };
        controlsRow.Attributes["data-slot"] = "arc-race-controls";

        var bodyChildren = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "mb-3 flex flex-col gap-0.5" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-secondary" });
            }
            bodyChildren.Add(header);
        }
        bodyChildren.Add(stageHost);
        bodyChildren.Add(controlsRow);

        var root = new Div
        {
            Ref = DemoViewport.Enabled ? _demoRoot ??= new() : null,
            OnKeyDown = OnChartKeyDown,
            Children = bodyChildren,
        };
        root.Attributes["data-playing"] = playing ? "true" : "false";
        root.Attributes["data-narrow"] = chrome.Narrow ? "true" : "false";
        root.Attributes["data-empty"] = IsReady ? "false" : "true";

        string defaultClasses = Frameless
            ? "flex w-full flex-col text-foreground"
            : "flex w-full flex-col rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground";

        return AdvChartParts.Style(root, "arc-race-bar-chart", defaultClasses, Class, Rest);
    }

    private void SyncFromProps(ArcDesignTokens tokens)
    {
        // Speed multiplier prop sync
        double propSpeed = Math.Clamp(SpeedMultiplier, 0.25, 4.0);
        if (Math.Abs(propSpeed - _lastPropSpeed) > 1e-6)
        {
            _lastPropSpeed = propSpeed;
            _speed = propSpeed;
        }

        int themeFp = HashCode.Combine(tokens.IsDark, tokens.Density, tokens.MotionLevel, tokens.AccentPreset);
        if (themeFp != _lastThemeFingerprint)
        {
            _lastThemeFingerprint = themeFp;
            _renderer.InvalidateText();
        }

        int dataFp = ComputeDataFingerprint();
        int barCount = EffectiveBarCount;
        bool dataChanged = dataFp != _lastDataFingerprint;

        if (dataChanged)
        {
            _lastDataFingerprint = dataFp;
            bool firstLoad = _engine.ItemCount == 0 && _engine.FrameCount == 0;
            _engine.Load(Items, Frames, Groups);
            _renderer.InvalidateText();

            if (_readingItem >= _engine.ItemCount)
            {
                _readingItem = -1;
                _engine.HideTooltip(Animates);
            }

            if (firstLoad)
            {
                int initial = FrameIndex ?? DefaultFrameIndex;
                _frameIndex = _engine.FrameCount == 0 ? 0 : Math.Clamp(initial, 0, _engine.FrameCount - 1);
                bool initialPlaying = IsPlaying.HasValue
                    ? IsPlaying.Value && _engine.FrameCount > 1
                    : EffectiveAutoPlay && MotionLevel == ArcMotionLevel.Full && _engine.FrameCount > 1;
                _isPlaying = initialPlaying;
                if (_isPlaying && _frameIndex >= _engine.FrameCount - 1)
                {
                    _frameIndex = 0;
                }
                _engine.Position = _frameIndex;
                _engine.SetPeriod(CurrentPeriod, 1, ArcMotionLevel.Off);
                _engine.Place(barCount, _readingItem, TickCount);
                _lastPropFrameIndex = FrameIndex;
                _lastPropIsPlaying = IsPlaying;
                _initialized = _engine.FrameCount > 0;
            }
            else
            {
                if (_engine.FrameCount > 0)
                {
                    _frameIndex = Math.Clamp(_frameIndex, 0, _engine.FrameCount - 1);
                }
                else
                {
                    _frameIndex = 0;
                }

                if (Animates && _engine.HasSurvivingRows)
                {
                    _engine.Refresh(barCount);
                    _engine.GlideTarget = CurrentFrameIndex;
                    _engine.IsGliding = !_isPlaying;
                    _engine.Unsettle();
                    EnsureLoop();
                }
                else
                {
                    _engine.Position = CurrentFrameIndex;
                    _engine.Place(barCount, _readingItem, TickCount);
                }

                _engine.SetPeriod(CurrentPeriod, 1, MotionLevel);

                if (_isPlaying && _engine.FrameCount <= 1)
                {
                    _isPlaying = false;
                }
            }
            SyncTooltip(force: true);
        }

        if (barCount != _lastBarCount)
        {
            _lastBarCount = barCount;
            if (_readingItem >= 0 && _readingItem < _engine.Rank.Length && _engine.Rank[_readingItem] >= barCount)
            {
                _readingItem = -1;
                _engine.HideTooltip(Animates);
            }
            if (Animates)
            {
                _engine.Unsettle();
                EnsureLoop();
            }
            else
            {
                _engine.Place(barCount, _readingItem, TickCount);
            }
        }

        // Controlled FrameIndex changes
        if (FrameIndex.HasValue && FrameIndex != _lastPropFrameIndex)
        {
            _lastPropFrameIndex = FrameIndex;
            if (_engine.FrameCount > 0)
            {
                int target = Math.Clamp(FrameIndex.Value, 0, _engine.FrameCount - 1);
                if (target != _frameIndex)
                {
                    SetFrameIndexInternal(target, fromPlayback: false, notifyCallbacks: true, fromBuild: true);
                }
            }
        }

        // Controlled IsPlaying changes
        if (IsPlaying.HasValue && IsPlaying != _lastPropIsPlaying)
        {
            _lastPropIsPlaying = IsPlaying;
            if (IsPlaying.Value != _isPlaying)
            {
                SetPlayingInternal(IsPlaying.Value, silent: false, fromBuild: true);
            }
        }

        SyncChromeStateIfNeeded(fromBuild: true);
    }

    private int ComputeDataFingerprint()
    {
        var hc = new HashCode();
        hc.Add(Items?.Count ?? 0);
        if (Items is not null)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                hc.Add(it?.Id);
                hc.Add(it?.Label);
                hc.Add(it?.Group);
                hc.Add(it?.Color);
            }
        }
        hc.Add(Groups?.Count ?? 0);
        if (Groups is not null)
        {
            for (int g = 0; g < Groups.Count; g++)
            {
                var grp = Groups[g];
                hc.Add(grp?.Id);
                hc.Add(grp?.Label);
                hc.Add(grp?.Color);
            }
        }
        hc.Add(Frames?.Count ?? 0);
        if (Frames is not null)
        {
            for (int f = 0; f < Frames.Count; f++)
            {
                var fr = Frames[f];
                hc.Add(fr?.PeriodLabel);
                hc.Add(fr?.Entries?.Count ?? 0);
                if (fr?.Entries is { Count: > 0 } entries)
                {
                    hc.Add(entries[0].Id);
                    hc.Add(entries[0].Value);
                    hc.Add(entries[^1].Id);
                    hc.Add(entries[^1].Value);
                }
            }
        }
        hc.Add(HighlightId);
        return hc.ToHashCode();
    }

    private void EnsureRowAnchors(int count)
    {
        if (_rowAnchorRefs.Length != count)
        {
            _rowAnchorRefs = new Ref<Element>[count];
            _lastSyncedRanks = new int[count];
            for (int i = 0; i < count; i++)
            {
                _rowAnchorRefs[i] = new Ref<Element>();
                _lastSyncedRanks[i] = -1;
            }
        }
    }

    // ---- Timeline & Playback State Machine (1:1 TKCode.Arc) ----------------------------------------------------

    private void SetFrameIndexInternal(int value, bool fromPlayback, bool notifyCallbacks = true, bool fromBuild = false)
    {
        if (_engine.FrameCount == 0) return;
        int clamped = Math.Clamp(value, 0, _engine.FrameCount - 1);
        int old = _frameIndex;
        if (clamped == old && fromPlayback) return;

        _frameIndex = clamped;
        _lastPropFrameIndex = FrameIndex.HasValue ? clamped : _lastPropFrameIndex;

        if (!fromPlayback)
        {
            _clock = 0.0;
            _hold = 0.0;
            if (Animates)
            {
                _engine.GlideTarget = clamped;
                _engine.IsGliding = true;
                _engine.Unsettle();
                EnsureLoop();
            }
            else
            {
                _engine.Position = clamped;
                PlaceNow();
            }
        }

        _engine.SetPeriod(_engine.Frames[clamped].Period, clamped >= old ? 1 : -1, MotionLevel);
        if (MotionLevel != ArcMotionLevel.Off && !_engine.IsSettled)
        {
            EnsureLoop();
        }

        SyncRowAnchorAttributes();
        SyncAccessibilityAttributes();
        SyncChromeStateIfNeeded(fromBuild: fromBuild);

        if (notifyCallbacks && clamped != old)
        {
            int leaderIdx = _engine.LeaderOf(clamped);
            var leader = leaderIdx >= 0 ? _engine.Items[leaderIdx] : null;
            var args = new RaceBarFrameChangedEventArgs(old, clamped, _engine.Frames[clamped].Period, leader);
            if (fromBuild)
            {
                _pendingFrameEvent = args;
                _pendingCallbackVersion++;
            }
            else
            {
                FrameChanged?.Invoke(args);
                OnFrameIndexChanged?.Invoke(clamped);
            }
        }

        Repaint();
    }

    private void SetPlayingInternal(bool playing, bool silent = false, bool fromBuild = false)
    {
        if (playing == _isPlaying) return;

        if (playing)
        {
            if (_engine.FrameCount <= 1)
            {
                _isPlaying = false;
                SyncChromeStateIfNeeded(fromBuild: fromBuild);
                return;
            }
            _isPlaying = true;
            _clock = 0.0;
            _hold = 0.0;
            if (CurrentFrameIndex >= _engine.FrameCount - 1)
            {
                // Pressing play on the last period replays from the start
                SetFrameIndexInternal(0, fromPlayback: false, notifyCallbacks: true, fromBuild: fromBuild);
            }
            else
            {
                _engine.IsGliding = false;
                _engine.PositionVelocity = 0.0;
            }
            EnsureLoop();
        }
        else
        {
            _isPlaying = false;
            _hold = 0.0;
            if (!_keepPosition && Animates && !_engine.IsGliding)
            {
                // Mid-period pause: finish gliding cleanly to the next period boundary
                int next = Math.Clamp((int)Math.Ceiling(_engine.Position - 1e-6), 0, Math.Max(0, _engine.FrameCount - 1));
                if (next != CurrentFrameIndex)
                {
                    SetFrameIndexInternal(next, fromPlayback: false, notifyCallbacks: true, fromBuild: fromBuild);
                }
                else if (Math.Abs(_engine.Position - next) > 1e-6)
                {
                    _engine.GlideTarget = next;
                    _engine.IsGliding = true;
                }
            }
            if (Animates)
            {
                _engine.Unsettle();
                EnsureLoop();
            }
        }

        _lastPropIsPlaying = IsPlaying.HasValue ? _isPlaying : _lastPropIsPlaying;
        SyncChromeStateIfNeeded(fromBuild: fromBuild);
        SyncAccessibilityAttributes();

        if (!silent)
        {
            var args = new RaceBarPlayingChangedEventArgs(_isPlaying, CurrentFrameIndex);
            if (fromBuild)
            {
                _pendingPlayingEvent = args;
                _pendingCallbackVersion++;
            }
            else
            {
                PlayingChanged?.Invoke(args);
                OnPlayingChanged?.Invoke(_isPlaying);
            }
        }
    }

    private void Toggle()
    {
        if (_engine.FrameCount > 1)
        {
            SetPlayingInternal(!_isPlaying);
        }
    }

    private void CycleSpeed()
    {
        int best = 0;
        double bestDiff = double.MaxValue;
        for (int i = 0; i < s_speedSteps.Length; i++)
        {
            double diff = Math.Abs(s_speedSteps[i] - _speed);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                best = i;
            }
        }
        _speed = s_speedSteps[(best + 1) % s_speedSteps.Length];
        SyncChromeStateIfNeeded();
    }

    private void StopForSeek()
    {
        if (_isPlaying)
        {
            _keepPosition = true;
            SetPlayingInternal(false);
            _keepPosition = false;
        }
    }

    private void ScrubTo(double fraction)
    {
        if (_engine.FrameCount == 0) return;
        StopForSeek();
        double position = Math.Clamp(fraction, 0.0, 1.0) * (_engine.FrameCount - 1);
        int nearest = (int)Math.Round(position);
        if (Animates)
        {
            SetFrameFromPlayback(nearest);
            _engine.GlideTarget = position;
            _engine.IsGliding = true;
            _engine.Unsettle();
            EnsureLoop();
        }
        else if (nearest != _frameIndex)
        {
            SetFrameIndexInternal(nearest, fromPlayback: false);
        }
    }

    private void EndScrub()
    {
        if (Animates)
        {
            _engine.GlideTarget = CurrentFrameIndex;
            _engine.IsGliding = true;
            _engine.Unsettle();
            EnsureLoop();
        }
    }

    private void SetReadingIndex(int item)
    {
        if (item == _readingItem) return;
        _readingItem = item;
        if (Animates)
        {
            _engine.Unsettle();
            EnsureLoop();
        }
        else
        {
            PlaceNow();
        }
        SyncTooltip(force: true);
        SyncAccessibilityAttributes();
        Repaint();
    }

    private void MoveReading(int direction)
    {
        int shown = ShownBars;
        if (shown == 0) return;
        int rank = _readingItem < 0 ? 0 : Math.Clamp(_engine.Rank[_readingItem] + direction, 0, shown - 1);
        SetReadingIndex(_engine.Order[rank]);
    }

    private void PlaceNow()
    {
        _engine.Place(EffectiveBarCount, _readingItem, TickCount);
        SyncTooltip(force: false);
        SyncRowAnchorAttributes();
        Repaint();
    }

    // ---- Frame Loop (InvalidatePaint ONLY — ZERO DOM Rebuilds!) ------------------------------------------------

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTick = false;
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || _inFrame || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        _lastTickTime = clock.Now;
        _hasLastTick = true;
        _onFrameDelegate ??= OnLoopFrame;
        _loopTimer = clock.Schedule(FrameInterval, _onFrameDelegate);
    }

    private void OnLoopFrame()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clk)
        {
            return;
        }

        if (DemoViewport.Enabled && _demoRoot is not null && _isPlaying && EffectiveAutoPlay && !IsPlaying.HasValue &&
            (_viewport ??= new(_demoRoot, EnsureLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastTick ? (clk.Now - _lastTickTime).TotalSeconds : FrameDtSec;
        _lastTickTime = clk.Now;
        _hasLastTick = true;
        if (dt <= 0.0001) dt = FrameDtSec;
        if (dt > 0.1) dt = 0.1;

        _inFrame = true;
        bool keepRunning;
        try
        {
            keepRunning = Tick(dt);
        }
        finally
        {
            _inFrame = false;
        }

        if (keepRunning && _loopTimer is null && IsMounted && Root?.Clock is { } nextClk)
        {
            _onFrameDelegate ??= OnLoopFrame;
            _loopTimer = nextClk.Schedule(FrameInterval, _onFrameDelegate);
        }
    }

    /// <summary>Advances playback clock, springs, tooltip, and repaints via InvalidatePaint (ZERO DOM rebuilds).</summary>
    internal bool Tick(double dt)
    {
        if (!IsReady) return false;

        bool full = Animates;
        if (_isPlaying && _engine.FrameCount > 1)
        {
            if (full)
            {
                AdvancePlayhead(dt);
            }
            else
            {
                AdvanceInSteps(dt);
            }
        }

        bool overlayMoving = false;
        if (full)
        {
            _engine.Update(dt, EffectiveBarCount, _readingItem, TickCount);
            if (_readingItem >= 0 && _readingItem < _engine.Rank.Length && _engine.Rank[_readingItem] >= EffectiveBarCount)
            {
                _readingItem = -1;
                _engine.HideTooltip(fullMotion: true);
                SyncAccessibilityAttributes();
            }
            SyncTooltip(force: false);
            SyncRowAnchorAttributes();
            Repaint();
        }
        else if (MotionLevel == ArcMotionLevel.Reduced)
        {
            overlayMoving = _engine.UpdateReducedOverlays(dt);
            if (overlayMoving) Repaint();
        }

        return (_isPlaying && _engine.FrameCount > 1) || (full && !_engine.IsSettled) || overlayMoving;
    }

    private void AdvancePlayhead(double dt)
    {
        if (_hold > 0.0)
        {
            _hold -= dt;
            if (_hold <= 0.0)
            {
                _hold = 0.0;
                SetFrameIndexInternal(0, fromPlayback: false);
            }
            return;
        }
        if (_engine.IsGliding)
        {
            return;
        }
        int last = _engine.FrameCount - 1;
        double position = _engine.Position + dt * EffectiveSpeed / EffectiveFrameSeconds;
        if (position >= last)
        {
            _engine.Position = last;
            SetFrameFromPlayback(last);
            if (EffectiveLoop)
            {
                _hold = Math.Min(0.8, EffectiveFrameSeconds * 0.6);
            }
            else
            {
                _keepPosition = true;
                SetPlayingInternal(false);
                _keepPosition = false;
            }
            return;
        }
        _engine.Position = position;
        SetFrameFromPlayback((int)Math.Floor(position));
    }

    // Reduced or Off: discrete steps per FrameDuration, no interpolation
    private void AdvanceInSteps(double dt)
    {
        _clock += dt * EffectiveSpeed / EffectiveFrameSeconds;
        if (_clock < 1.0)
        {
            return;
        }
        _clock -= Math.Floor(_clock);
        double clock = _clock;
        int last = _engine.FrameCount - 1;
        int index = CurrentFrameIndex;
        if (index >= last)
        {
            SetFrameIndexInternal(0, fromPlayback: false);
        }
        else
        {
            SetFrameIndexInternal(index + 1, fromPlayback: false);
            if (index + 1 >= last && !EffectiveLoop)
            {
                SetPlayingInternal(false);
            }
        }
        _clock = clock;
    }

    private void SetFrameFromPlayback(int index)
    {
        if (index == CurrentFrameIndex || _advancing) return;
        _advancing = true;
        SetFrameIndexInternal(index, fromPlayback: true);
        _advancing = false;
    }

    // ---- Tooltip Sync (matching TKCode.Arc RaceBarStage.SyncTooltip 1:1) --------------------------------------

    private void SyncTooltip(bool force)
    {
        int item = _readingItem;
        if (item < 0 || item >= _engine.ItemCount || _stageWidth <= 1.0)
        {
            if (_engine.TooltipOpen)
            {
                _engine.HideTooltip(Animates);
                Repaint();
            }
            _tipItem = -1;
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        string valStr = _renderer.GetRowValueString(_engine, item, ValueFormatter is not null || FormatValue is not null, FormatEntryValue);
        int rank = _engine.Rank[item];
        int frame = CurrentFrameIndex;
        double barEnd = BarWidthOfIndex(item);

        bool contentChanged = force || item != _tipItem || rank != _tipRank || frame != _tipFrame || !string.Equals(valStr, _tipValue, StringComparison.Ordinal);
        if (!contentChanged && Math.Abs(barEnd - _tipBarEnd) < 12.0)
        {
            return;
        }

        if (contentChanged)
        {
            float xs = (float)tokens.TypeXS;
            float sm = (float)tokens.TypeSM;
            string itemLabel = _engine.Items[item].Label;
            string rankStr = $"{rank + 1} of {_engine.ItemCount}";
            string periodStr = CurrentPeriod;

            _tooltipRows.Clear();
            _tooltipRows.Add(new RaceBarTooltipRow
            {
                LeftText = itemLabel,
                LeftSize = xs,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.TextSecondary,
                Swatch = RaceBarRenderer.ColorOf(_engine, tokens, item),
                MinHeight = xs * 1.5,
            });
            _tooltipRows.Add(new RaceBarTooltipRow
            {
                MarginTop = 2.0,
                MinHeight = sm * 1.4,
                LeftText = periodStr,
                LeftSize = xs,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.TextMuted,
                RightText = valStr,
                RightSize = sm,
                RightWeight = FontWeight.Medium,
                RightColor = tokens.Foreground,
                RightTabular = true,
            });
            _tooltipRows.Add(new RaceBarTooltipRow
            {
                MinHeight = xs * 1.5,
                LeftText = "Rank",
                LeftSize = xs,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.TextMuted,
                RightText = rankStr,
                RightSize = xs,
                RightWeight = FontWeight.Normal,
                RightColor = tokens.Foreground,
                RightTabular = true,
            });

            _tooltipLines.Clear();
            _tooltipLines.Add(itemLabel);
            _tooltipLines.Add($"{periodStr}: {valStr}");
            _tooltipLines.Add($"Rank {rankStr}");

            _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows);
        }

        _tipItem = item;
        _tipRank = rank;
        _tipFrame = frame;
        _tipValue = valStr;
        _tipBarEnd = barEnd;

        double plotLeft = _renderer.PlotLeftFor(_stageWidth, NarrowWidth);
        double plotTop = _renderer.PlotTopFor(AxisHeight);
        double pitch = BarHeight + BarGap;
        double ax = plotLeft + barEnd;
        double ay = plotTop + rank * pitch;
        double left = ax + RaceBarRenderer.TipGap;
        if (left + _tooltipSize.Width > _stageWidth)
        {
            left = ax - RaceBarRenderer.TipGap - _tooltipSize.Width;
        }
        double y = ay + (BarHeight - _tooltipSize.Height) * 0.5;
        double clampedX = Math.Clamp(left, 0.0, Math.Max(0.0, _stageWidth - _tooltipSize.Width));
        double clampedY = Math.Clamp(y, 0.0, Math.Max(0.0, _stageHeight - _tooltipSize.Height));
        _engine.ShowTooltip(clampedX, clampedY, Animates);
    }

    // ---- Surface Painting & Resize Callbacks -------------------------------------------------------------------

    private void OnStageBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 1f) return;
        if (Math.Abs(box.Width - _lastObservedStageWidth) > 0.5)
        {
            _lastObservedStageWidth = box.Width;
            _stageWidth = box.Width;
            var tokens = ArcThemeManager.PeekTokens();
            double newH = _renderer.ComputeStageMetrics(
                _lastTextEngine,
                tokens,
                _engine,
                _stageWidth,
                NameColumnWidth,
                BarHeight,
                BarGap,
                AxisHeight,
                EffectiveBarCount,
                FormatEntryValue);
            _stageHeight = Math.Max(48.0, newH);

            if (Animates)
            {
                _engine.Unsettle();
                EnsureLoop();
            }
            else
            {
                PlaceNow();
            }

            SyncChromeStateIfNeeded(syncHeight: Math.Abs(_stageHeight - _lastBuiltStageHeight) > 1.5);
            SyncTooltip(force: true);
            Repaint();
        }
    }

    private void OnTimelineBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 1f || box.Height <= 1f) return;
        _timelineWidth = box.Width;
        _timelineHeight = box.Height;
        InvalidateTimelinePaint();
    }

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        var textEngine = ctx.TextEngine;
        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _renderer.InvalidateText();
            if (_tooltipRows.Count > 0)
            {
                _tooltipSize = _renderer.MeasureTooltip(textEngine, _tooltipRows);
            }
        }

        double w = ctx.ContentBox.Width > 1f ? ctx.ContentBox.Width : _stageWidth;
        double h = ctx.ContentBox.Height > 1f ? ctx.ContentBox.Height : _stageHeight;

        var tokens = ArcThemeManager.PeekTokens();
        _formatEntryValueDelegate ??= FormatEntryValue;
        _formatAxisTickDelegate ??= FormatAxisTick;
        var state = new RaceBarRenderer.StagePaintState
        {
            Tokens = tokens,
            Engine = _engine,
            Width = w,
            Height = h,
            BarCount = EffectiveBarCount,
            BarHeight = BarHeight,
            BarGap = BarGap,
            BarRadius = BarRadius,
            NameColumnWidth = NameColumnWidth,
            AxisHeight = AxisHeight,
            NarrowWidth = NarrowWidth,
            HighlightItem = HighlightItemIndex,
            ReadingItem = _readingItem,
            FullMotion = MotionLevel == ArcMotionLevel.Full,
            MotionLevel = MotionLevel,
            HasCustomValueFormatter = ValueFormatter is not null || FormatValue is not null,
            FormatValue = _formatEntryValueDelegate,
            FormatTick = _formatAxisTickDelegate,
            EmptyLabel = EmptyLabel,
            ShowFocusRing = _stageFocused && _keyboardFocus,
            TooltipRows = _tooltipRows,
            TooltipSize = _tooltipSize,
        };
        _renderer.PaintStage(ctx.DrawingContext, textEngine, in state);
    }

    private void PaintTimelineSurface(DrawingSurfacePaintContext ctx)
    {
        double w = ctx.ContentBox.Width > 1f ? ctx.ContentBox.Width : _timelineWidth;
        double h = ctx.ContentBox.Height > 1f ? ctx.ContentBox.Height : _timelineHeight;
        _timelineWidth = w;
        _timelineHeight = h;

        var state = new RaceBarRenderer.TimelinePaintState
        {
            Tokens = ArcThemeManager.PeekTokens(),
            Engine = _engine,
            Width = w,
            Height = h,
            IsEnabled = IsReady && _engine.FrameCount > 1,
            ShowFocusRing = _timelineFocused && _keyboardFocus,
        };
        RaceBarRenderer.PaintTimeline(ctx.DrawingContext, in state);
    }

    private void Repaint()
    {
        if (_stageRef.Current is DrawingSurfaceElement stageEl)
        {
            stageEl.InvalidatePaint();
        }
        InvalidateTimelinePaint();
    }

    private void InvalidateTimelinePaint()
    {
        if (_timelineRef.Current is DrawingSurfaceElement timelineEl)
        {
            timelineEl.InvalidatePaint();
        }
    }

    // ---- Imperative Attribute Sync (ZERO DOM Rebuilds!) --------------------------------------------------------

    private void SyncRowAnchorAttributes()
    {
        int count = Math.Min(_engine.ItemCount, _rowAnchorRefs.Length);
        for (int i = 0; i < count; i++)
        {
            int rank1 = _engine.Rank[i] + 1;
            if (rank1 != _lastSyncedRanks[i])
            {
                _lastSyncedRanks[i] = rank1;
                _rowAnchorRefs[i].Current?.SetAttributeOverride("data-rank", rank1.ToString(CultureInfo.InvariantCulture));
            }
        }
    }

    private void SyncAccessibilityAttributes()
    {
        if (_timelineRef.Current is { IsAttached: true } tl)
        {
            tl.SetAttributeOverride("aria-valuenow", CurrentFrameIndex.ToString(CultureInfo.InvariantCulture));
            tl.SetAttributeOverride("aria-valuetext", TimelineValueText);
        }
        if (_stageRef.Current is { IsAttached: true } st && !_isPlaying)
        {
            st.SetAttributeOverride("aria-description", LiveText);
        }
    }

    private void SyncChromeStateIfNeeded(bool syncHeight = false, bool fromBuild = false)
    {
        var cur = _chrome.Peek();
        bool canPlay = IsReady && _engine.FrameCount > 1;
        bool atEnd = canPlay && !_isPlaying && CurrentFrameIndex >= _engine.FrameCount - 1;
        bool narrow = IsNarrow;
        int roundedH = syncHeight ? (int)Math.Ceiling(_stageHeight) : cur.StageHeightPx;
        var next = new ChromeState(_isPlaying, atEnd, narrow, EffectiveSpeed, roundedH);
        if (next != cur)
        {
            if (fromBuild)
            {
                _chrome = new(next);
            }
            else
            {
                _chrome.Value = next;
            }
        }
    }

    // ---- Pointer & Keyboard Input ------------------------------------------------------------------------------

    private bool TryGetLocalPoint(Element? el, PointerEvent e, out Point localPoint)
    {
        localPoint = default;
        if (el is null || !el.IsAttached) return false;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 1f) return false;
        localPoint = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        return true;
    }

    private int PickRow(Point localPt)
    {
        if (!IsReady) return -1;
        double plotTop = _renderer.PlotTopFor(AxisHeight);
        if (localPt.Y < plotTop) return -1;
        double pitch = BarHeight + BarGap;
        int rank = (int)Math.Floor((localPt.Y - plotTop) / pitch);
        return rank >= 0 && rank < ShownBars ? _engine.Order[rank] : -1;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        if (TryGetLocalPoint(_stageRef.Current, e, out var pt))
        {
            SetReadingIndex(PickRow(pt));
        }
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        _keyboardFocus = false;
        if (TryGetLocalPoint(_stageRef.Current, e, out var pt))
        {
            SetReadingIndex(PickRow(pt));
        }
    }

    private void OnStagePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse)
        {
            SetReadingIndex(-1);
        }
    }

    private void OnStageFocus(FocusEvent e)
    {
        _stageFocused = true;
        _keyboardFocus = true;
        Repaint();
    }

    private void OnStageBlur(FocusEvent e)
    {
        _stageFocused = false;
        SetReadingIndex(-1);
        Repaint();
    }

    private double TimelineFractionFromPointer(PointerEvent e)
    {
        if (!TryGetLocalPoint(_timelineRef.Current, e, out var pt)) return 0.0;
        double trackX = RaceBarRenderer.TimelinePadX;
        double trackW = Math.Max(1.0, _timelineWidth - RaceBarRenderer.TimelinePadX * 2.0);
        return Math.Clamp((pt.X - trackX) / trackW, 0.0, 1.0);
    }

    private void OnTimelinePointerDown(PointerEvent e)
    {
        if (!IsReady || _engine.FrameCount <= 1) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        _keyboardFocus = false;
        _scrubbing = true;
        _scrubPointerId = e.PointerId;
        if (_timelineRef.Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
            el.Focus();
        }
        ScrubTo(TimelineFractionFromPointer(e));
    }

    private void OnTimelinePointerMove(PointerEvent e)
    {
        if (!_scrubbing || _scrubPointerId != e.PointerId) return;
        ScrubTo(TimelineFractionFromPointer(e));
    }

    private void OnTimelinePointerUp(PointerEvent e)
    {
        if (!_scrubbing || _scrubPointerId != e.PointerId) return;
        _scrubbing = false;
        _scrubPointerId = null;
        if (_timelineRef.Current is { } el)
        {
            el.ReleasePointerCapture(e.PointerId);
        }
        EndScrub();
    }

    private void OnTimelineFocus(FocusEvent e)
    {
        _timelineFocused = true;
        _keyboardFocus = true;
        InvalidateTimelinePaint();
    }

    private void OnTimelineBlur(FocusEvent e)
    {
        _timelineFocused = false;
        SetReadingIndex(-1);
        InvalidateTimelinePaint();
    }

    private void OnChartKeyDown(KeyEvent e)
    {
        if (!IsReady || e.DefaultPrevented) return;
        if (e.Modifiers != KeyModifiers.None) return;

        switch (e.Key)
        {
            case " ":
            case "Space":
            case "Enter":
                _keyboardFocus = true;
                e.PreventDefault();
                e.StopPropagation();
                Toggle();
                break;
            case "ArrowLeft":
                _keyboardFocus = true;
                e.PreventDefault();
                e.StopPropagation();
                SeekTo(CurrentFrameIndex - 1);
                break;
            case "ArrowRight":
                _keyboardFocus = true;
                e.PreventDefault();
                e.StopPropagation();
                SeekTo(CurrentFrameIndex + 1);
                break;
            case "Home":
                _keyboardFocus = true;
                e.PreventDefault();
                e.StopPropagation();
                SeekTo(0);
                break;
            case "End":
                _keyboardFocus = true;
                e.PreventDefault();
                e.StopPropagation();
                SeekTo(_engine.FrameCount - 1);
                break;
            case "ArrowDown":
                _keyboardFocus = true;
                e.PreventDefault();
                e.StopPropagation();
                MoveReading(1);
                break;
            case "ArrowUp":
                _keyboardFocus = true;
                e.PreventDefault();
                e.StopPropagation();
                MoveReading(-1);
                break;
            case "Escape" when _readingItem >= 0:
                e.PreventDefault();
                e.StopPropagation();
                SetReadingIndex(-1);
                break;
        }
    }
}
