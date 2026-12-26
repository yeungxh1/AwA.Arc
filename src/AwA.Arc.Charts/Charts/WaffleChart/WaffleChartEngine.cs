using System;
using System.Collections.Generic;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained zero-allocation simulation and state engine for <see cref="WaffleChart"/>.
/// Owns persistent cell identity &amp; minimal-movement reassignment across dataset changes,
/// staggered spring reveal &amp; travel-with-dip cell tracks evaluated against one shared clock,
/// per-category dimming &amp; spotlighting channels, rolling Smooth-spring legend percentages,
/// spring-gliding hover tooltip state, and keyboard/pointer navigation — all with pre-allocated
/// arrays so animation frames allocate zero heap objects and trigger zero DOM rebuilds.
/// </summary>
internal sealed class WaffleChartEngine
{
    internal struct Cell
    {
        public int Id;
        public string? Key;
        public int CategoryIndex;
        public int Slot;
    }

    internal struct CellTrack
    {
        public double FromCol;
        public double FromRow;
        public double ToCol;
        public double ToRow;
        public double VelCol;
        public double VelRow;
        public double Delay;
        public bool Dip;
        public double ScaleFrom;
        public double ScaleTo;
        public double ScaleVelocity;
        public double ScaleDelay;
        public double OpacityFrom;
        public double OpacityTo;
        public double OpacityDelay;
        public Color ColorFrom;
        public Color ColorTo;
        public double ColorDelay;
        public double RoundFrom;
        public double RoundTo;
        public double FrameFrom;
        public double FrameTo;
    }

    internal struct CellPose
    {
        public double Col;
        public double Row;
        public double VelCol;
        public double VelRow;
        public double Scale;
        public double ScaleVelocity;
        public double Opacity;
        public Color Color;
        public double Round;
        public double Frame;
    }

    internal sealed class CategoryState
    {
        public string Key = string.Empty;
        public string Label = string.Empty;
        public double Value;
        public double Share;
        public int CellCount;
        public int BlockStart;
        public Color Color;
        public WaffleSwatchShape Shape;
        public WaffleCategory Category = default!;

        // Grid dimming & spotlight channels
        public WaffleChartMath.TweenChannel Dim = new(0.0);
        public WaffleChartMath.SpringChannel Spotlight = new(0.0, ArcMotionPresets.Snappy);

        // Legend row channels (exact TKCode.Arc WaffleLegendItem)
        public WaffleChartMath.SpringChannel LegendShare = new(0.0, ArcMotionPresets.Smooth);
        public WaffleChartMath.TweenChannel LegendOn = new(0.0);
        public WaffleChartMath.TweenChannel LegendDim = new(0.0);
        public WaffleChartMath.TweenChannel LegendEmphasis = new(0.0);
        public WaffleChartMath.TweenChannel LegendPress = new(0.0);
        public bool IsLegendHovered;
        public bool IsLegendPressed;
        public Rect LegendBounds;

        // Per-row rolling share layout cache so animated percentages never bloat the shared text cache
        public string CachedShareText = string.Empty;
        public double CachedShareValue = double.NaN;
        public int CachedShareDecimals = -1;
        public TextLayout? CachedShareLayout;
        public TextEngine? CachedShareEngine;
        public float CachedShareSize;

        public bool IsAnimating => Dim.Active
            || Spotlight.Active
            || LegendShare.Active
            || LegendOn.Active
            || LegendDim.Active
            || LegendEmphasis.Active
            || LegendPress.Active;
    }

    // Current resolved categories & counts
    private readonly List<CategoryState> _categories = new(8);
    private readonly Dictionary<string, int> _keyToCategory = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CategoryState> _retainedStates = new(StringComparer.Ordinal);
    private int[] _cellCounts = Array.Empty<int>();
    private (int Index, double Rem)[] _allocScratch = Array.Empty<(int, double)>();

    // Pre-allocated persistent cell arrays (resized only when Rows * Columns changes)
    private Cell[] _cells = Array.Empty<Cell>();
    private CellTrack[] _tracks = Array.Empty<CellTrack>();
    private CellPose[] _scratchPoses = Array.Empty<CellPose>();
    private Cell[] _scratchPrev = Array.Empty<Cell>();
    private Cell[] _scratchBySlot = Array.Empty<Cell>();
    private Cell[] _scratchNext = Array.Empty<Cell>();
    private int[] _slotToCellId = Array.Empty<int>();
    private int[] _scratchPoolIds = Array.Empty<int>();
    private int[] _scratchKeptHead = Array.Empty<int>();
    private int[] _scratchKeptTail = Array.Empty<int>();
    private int[] _scratchKeptCount = Array.Empty<int>();
    private int[] _scratchKeptNext = Array.Empty<int>();
    private int[] _scratchOwnBuf = Array.Empty<int>();

    // Shared cell-wave clock
    private bool _clockRunning;
    private double _clockElapsed;
    private double _clockDuration;
    private bool _revealed;

    // Grid dimensions & configuration
    private int _columns = WaffleChartMath.DefaultColumns;
    private int _rows = WaffleChartMath.DefaultRows;
    private int _totalCells = WaffleChartMath.DefaultColumns * WaffleChartMath.DefaultRows;
    private int _filledCells;
    private double _total;
    private WaffleFillOrientation _orientation = WaffleFillOrientation.ColumnBottomUp;
    private string? _accentKey;
    private bool _showShapeChannel = true;
    private int _decimals;
    private string? _unit;
    private Func<double, WaffleCategory, string>? _valueFormatter;
    private Func<double, string>? _formatValue;

    // Interactive focus / pointer / pin / hover-pop state
    private int? _pointerSlot;
    private string? _pointerKey;
    private string? _previewKey;
    private string? _activeKey;
    private bool _previewClearPending;
    private double _previewClearRemaining;
    private WaffleChartMath.SpringChannel _hoverCellPop = new(0.0, ArcMotionPresets.Snappy);
    private int _hoverPopSlot = -1;

    // Floating tooltip state (glides on SpringSpec(520, 44), holds last content while fading out)
    private WaffleChartMath.SpringChannel _tipX = new(0.0, WaffleChartMath.TooltipFollowSpring);
    private WaffleChartMath.SpringChannel _tipY = new(0.0, WaffleChartMath.TooltipFollowSpring);
    private WaffleChartMath.TweenChannel _tipPresence = new(0.0);
    private bool _tipOpen;
    private string? _tipKey;
    private string _tipLabel = string.Empty;
    private string _tipShare = string.Empty;
    private string _tipValue = string.Empty;
    private Color _tipSwatch;
    private WaffleSwatchShape _tipShape;
    private double _tipMeasuredWidth = WaffleChartMath.TooltipMinWidth;
    private double _tipMeasuredHeight = 52.0;

    public int Columns => _columns;
    public int Rows => _rows;
    public int TotalCells => _totalCells;
    public int FilledCells => _filledCells;
    public double Total => _total;
    public bool IsEmpty => _categories.Count == 0 || _total <= 0.0;
    public bool IsRevealed => _revealed;
    public WaffleFillOrientation Orientation => _orientation;
    public int Decimals => _decimals;
    public IReadOnlyList<CategoryState> Categories => _categories;
    public IReadOnlyList<int> CellCounts => _cellCounts;
    public ReadOnlySpan<Cell> Cells => _cells.AsSpan(0, _totalCells);
    public ReadOnlySpan<CellTrack> Tracks => _tracks.AsSpan(0, _totalCells);
    public double ClockTime => _clockRunning ? _clockElapsed : double.PositiveInfinity;
    public bool IsClockRunning => _clockRunning;

    public string? PointerKey => _pointerKey;
    public int? PointerSlot => _pointerSlot;
    public string? PreviewKey => _previewKey;
    public string? ActiveKey => _activeKey;
    public double HoverCellPop => _hoverCellPop.Value;
    public int HoverPopSlot => _hoverPopSlot;

    public bool TooltipOpen => _tipOpen;
    public double TooltipPresence => _tipPresence.Value;
    public double TooltipX => _tipX.Value;
    public double TooltipY => _tipY.Value;
    public string TooltipLabel => _tipLabel;
    public string TooltipShare => _tipShare;
    public string TooltipValue => _tipValue;
    public Color TooltipSwatch => _tipSwatch;
    public WaffleSwatchShape TooltipShape => _tipShape;
    public double TooltipMeasuredWidth => _tipMeasuredWidth;
    public double TooltipMeasuredHeight => _tipMeasuredHeight;

    public string? Reading { get; private set; }

    public string? EffectiveAccent
    {
        get
        {
            if (_accentKey is null)
            {
                return _categories.Count > 0 ? _categories[0].Key : null;
            }
            return _accentKey.Length == 0 ? null : _accentKey;
        }
    }

    /// <summary>Focus key priority matching TKCode.Arc: pointer/keyboard cell reading → legend preview → pinned ActiveKey.</summary>
    public string? FocusKey
    {
        get
        {
            string? candidate = _pointerKey ?? _previewKey ?? _activeKey;
            return candidate is not null && _keyToCategory.ContainsKey(candidate) ? candidate : null;
        }
    }

    public bool IsMoving
    {
        get
        {
            if (_clockRunning || _previewClearPending || _hoverCellPop.Active
                || _tipX.Active || _tipY.Active || _tipPresence.Active)
            {
                return true;
            }
            for (int i = 0; i < _categories.Count; i++)
            {
                if (_categories[i].IsAnimating)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public void UpdateConfig(
        string? accentKey,
        bool showShapeChannel,
        int decimals,
        string? unit,
        Func<double, WaffleCategory, string>? valueFormatter,
        Func<double, string>? formatValue)
    {
        _accentKey = accentKey;
        _showShapeChannel = showShapeChannel;
        _decimals = Math.Clamp(decimals, 0, 4);
        _unit = unit;
        _valueFormatter = valueFormatter;
        _formatValue = formatValue;
    }

    public void SyncData(
        IReadOnlyList<WaffleCategory> categories,
        int columns,
        int rows,
        WaffleFillOrientation orientation,
        ArcDesignTokens tokens,
        ArcMotionLevel motion,
        bool animateReveal,
        bool isFirstSync)
    {
        int nextCols = Math.Clamp(columns, 1, 30);
        int nextRows = Math.Clamp(rows, 1, 30);
        int nextTotalCells = nextCols * nextRows;
        bool gridShapeChanged = isFirstSync || nextCols != _columns || nextRows != _rows || orientation != _orientation;

        // Snapshot current poses before mutating dimensions/tracks
        double now = _clockRunning ? _clockElapsed : double.PositiveInfinity;
        int prevTotalCells = _totalCells;
        bool canMorph = !isFirstSync && _revealed && motion == ArcMotionLevel.Full && !gridShapeChanged && _cells.Length >= nextTotalCells;
        bool reducedFade = !isFirstSync && _revealed && motion == ArcMotionLevel.Reduced && !gridShapeChanged && _cells.Length >= nextTotalCells;

        EnsureCellCapacity(nextTotalCells);

        if (canMorph || reducedFade)
        {
            for (int id = 0; id < nextTotalCells; id++)
            {
                _scratchPoses[id] = EvaluateTrack(in _tracks[id], now);
                _scratchPrev[id] = _cells[id];
            }
        }
        else
        {
            for (int id = 0; id < nextTotalCells; id++)
            {
                var (c, r) = WaffleChartMath.SlotToGrid(id, nextCols, nextRows, orientation);
                _scratchPoses[id] = new CellPose
                {
                    Col = c,
                    Row = r,
                    Scale = 0.4,
                    Opacity = 0.0,
                    Color = Color.Transparent,
                    Round = 0.22,
                    Frame = 0.0,
                };
                _scratchPrev[id] = new Cell { Id = id, Key = null, CategoryIndex = -1, Slot = id };
            }
        }

        _columns = nextCols;
        _rows = nextRows;
        _totalCells = nextTotalCells;
        _orientation = orientation;

        // Allocate discrete integer cell counts via Hamilton largest remainder
        int catCount = categories.Count;
        EnsureCategoryCapacity(catCount);

        double total = WaffleChartMath.AllocateInto(
            categories,
            _cellCounts.AsSpan(0, catCount),
            _allocScratch.AsSpan(0, catCount),
            nextTotalCells);
        _total = total;

        // Rebuild category state list while preserving per-key spring/tween states across updates
        _categories.Clear();
        _keyToCategory.Clear();

        string? effAccent = _accentKey is null
            ? (catCount > 0 ? categories[0].Key : null)
            : (_accentKey.Length == 0 ? null : _accentKey);

        int neutralRank = 0;
        int blockCursor = 0;
        bool animateShare = !isFirstSync && motion == ArcMotionLevel.Full;

        for (int i = 0; i < catCount; i++)
        {
            var cat = categories[i];
            if (!_retainedStates.TryGetValue(cat.Key, out var state))
            {
                state = new CategoryState();
                _retainedStates[cat.Key] = state;
            }

            double v = double.IsFinite(cat.Value) && cat.Value > 0.0 ? cat.Value : 0.0;
            double share = total > 0.0 ? v / total * 100.0 : 0.0;
            bool isAccent = effAccent is not null && string.Equals(cat.Key, effAccent, StringComparison.Ordinal);
            int rank = isAccent ? -1 : neutralRank++;

            state.Key = cat.Key;
            state.Label = cat.Label;
            state.Value = v;
            state.Share = share;
            state.CellCount = _cellCounts[i];
            state.BlockStart = blockCursor;
            state.Category = cat;
            state.Color = WaffleChartMath.ResolveCategoryColor(cat, effAccent, rank, tokens);
            state.Shape = WaffleChartMath.ResolveCategoryShape(cat.Key, effAccent, rank, _showShapeChannel);

            if (animateShare && Math.Abs(state.LegendShare.Value - share) > 1e-6)
            {
                state.LegendShare.AnimateTo(share, ArcMotionPresets.Smooth, animate: true);
            }
            else
            {
                state.LegendShare.Jump(share);
            }

            blockCursor += _cellCounts[i];
            _keyToCategory[cat.Key] = i;
            _categories.Add(state);
        }

        _filledCells = Math.Min(blockCursor, nextTotalCells);

        // Minimal-movement persistent cell reassignment (1:1 TKCode.Arc WaffleGrid.Reassign, zero allocations!)
        ReassignPersistentCells(nextTotalCells);

        // Update pointer slot ownership if still valid
        if (_pointerSlot is { } ps)
        {
            if (ps >= 0 && ps < _totalCells)
            {
                int cellId = _slotToCellId[ps];
                string? k = cellId >= 0 ? _cells[cellId].Key : null;
                _pointerKey = k;
                if (k is null) _pointerSlot = null;
            }
            else
            {
                _pointerSlot = null;
                _pointerKey = null;
            }
        }

        // Build per-cell animation tracks
        if (isFirstSync)
        {
            _revealed = true;
            bool playReveal = animateReveal && motion != ArcMotionLevel.Off && !IsEmpty;
            BuildRevealTracks(motion, playReveal);
        }
        else if (canMorph)
        {
            BuildMorphTracks(nextTotalCells);
        }
        else if (reducedFade)
        {
            BuildReducedFadeTracks(nextTotalCells);
        }
        else
        {
            BuildInstantRestTracks(nextTotalCells);
        }

        SyncFocusChannels(motion, immediate: isFirstSync || motion == ArcMotionLevel.Off);
        RefreshReading();
    }

    public void RefreshColorsAndShapes(ArcDesignTokens tokens, ArcMotionLevel motion, bool animate)
    {
        string? effAccent = EffectiveAccent;
        int neutralRank = 0;
        for (int i = 0; i < _categories.Count; i++)
        {
            var state = _categories[i];
            bool isAccent = effAccent is not null && string.Equals(state.Key, effAccent, StringComparison.Ordinal);
            int rank = isAccent ? -1 : neutralRank++;
            state.Color = WaffleChartMath.ResolveCategoryColor(state.Category, effAccent, rank, tokens);
            state.Shape = WaffleChartMath.ResolveCategoryShape(state.Key, effAccent, rank, _showShapeChannel);
        }

        if (_totalCells <= 0)
        {
            return;
        }

        bool fullAnimate = animate && _revealed && motion == ArcMotionLevel.Full;
        double now = _clockRunning ? _clockElapsed : double.PositiveInfinity;

        for (int id = 0; id < _totalCells; id++)
        {
            var cell = _cells[id];
            Color targetColor = ResolveCellColor(cell.CategoryIndex);
            var (round, frame) = ResolveCellShapeMetrics(cell.CategoryIndex);

            if (!fullAnimate)
            {
                _tracks[id].ColorFrom = _tracks[id].ColorTo = targetColor;
                _tracks[id].RoundFrom = _tracks[id].RoundTo = round;
                _tracks[id].FrameFrom = _tracks[id].FrameTo = frame;
                continue;
            }

            var pose = EvaluateTrack(in _tracks[id], now);
            double delay = (double)cell.Slot / _totalCells * WaffleChartMath.StaggerSeconds;
            _tracks[id] = new CellTrack
            {
                FromCol = pose.Col,
                FromRow = pose.Row,
                ToCol = _tracks[id].ToCol,
                ToRow = _tracks[id].ToRow,
                VelCol = pose.VelCol,
                VelRow = pose.VelRow,
                Delay = delay,
                Dip = false,
                ScaleFrom = pose.Scale,
                ScaleTo = 1.0,
                ScaleVelocity = pose.ScaleVelocity,
                ScaleDelay = delay * 0.6,
                OpacityFrom = pose.Opacity,
                OpacityTo = _tracks[id].OpacityTo,
                OpacityDelay = delay * 0.6,
                ColorFrom = pose.Color,
                ColorTo = targetColor,
                ColorDelay = delay,
                RoundFrom = pose.Round,
                RoundTo = round,
                FrameFrom = pose.Frame,
                FrameTo = frame,
            };
        }

        if (fullAnimate)
        {
            StartClock(WaffleChartMath.StaggerSeconds + Math.Max(WaffleChartMath.MorphSettleSeconds, ArcMotionPresets.Considered.TotalSeconds) + 0.04);
        }

        RefreshTooltipCopy();
    }

    public void ReplayReveal(ArcMotionLevel motion)
    {
        if (IsEmpty)
        {
            return;
        }
        _revealed = true;
        bool animate = motion != ArcMotionLevel.Off;
        BuildRevealTracks(motion, animate);
    }

    public void SettleAll(bool includeFades)
    {
        if (_clockRunning)
        {
            _clockRunning = false;
            _clockElapsed = _clockDuration;
        }

        for (int id = 0; id < _totalCells; id++)
        {
            ref var t = ref _tracks[id];
            t.FromCol = t.ToCol;
            t.FromRow = t.ToRow;
            t.VelCol = 0.0;
            t.VelRow = 0.0;
            t.Dip = false;
            t.ScaleFrom = t.ScaleTo;
            t.ScaleVelocity = 0.0;
            t.OpacityFrom = t.OpacityTo;
            t.ColorFrom = t.ColorTo;
            t.RoundFrom = t.RoundTo;
            t.FrameFrom = t.FrameTo;
        }

        _hoverCellPop.Jump(_hoverCellPop.Target);
        _tipX.Jump(_tipX.Target);
        _tipY.Jump(_tipY.Target);
        if (includeFades)
        {
            _tipPresence.Jump(_tipPresence.Target);
            _previewClearPending = false;
            _previewClearRemaining = 0.0;
        }

        for (int i = 0; i < _categories.Count; i++)
        {
            var cat = _categories[i];
            cat.LegendShare.Jump(cat.LegendShare.Target);
            cat.Spotlight.Jump(cat.Spotlight.Target);
            if (includeFades)
            {
                cat.Dim.Jump(cat.Dim.Target);
                cat.LegendOn.Jump(cat.LegendOn.Target);
                cat.LegendDim.Jump(cat.LegendDim.Target);
                cat.LegendEmphasis.Jump(cat.LegendEmphasis.Target);
                cat.LegendPress.Jump(cat.LegendPress.Target);
            }
        }
    }

    // ---- Interaction --------------------------------------------------------------------------

    public bool SetPointerSlot(int? slot, ArcMotionLevel motion, double cellSize, double cellGap, double gridWidth, double gridHeight)
    {
        string? nextKey = null;
        int? resolvedSlot = null;
        if (slot is { } s && s >= 0 && s < _totalCells)
        {
            int cellId = _slotToCellId[s];
            if (cellId >= 0 && _cells[cellId].Key is { } k)
            {
                resolvedSlot = s;
                nextKey = k;
            }
        }

        bool slotChanged = resolvedSlot != _pointerSlot;
        bool keyChanged = !string.Equals(nextKey, _pointerKey, StringComparison.Ordinal);
        if (!slotChanged && !keyChanged)
        {
            return false;
        }

        _pointerSlot = resolvedSlot;
        _pointerKey = nextKey;

        if (resolvedSlot is { } activeSlot)
        {
            if (_hoverPopSlot != activeSlot)
            {
                _hoverPopSlot = activeSlot;
                if (motion == ArcMotionLevel.Full)
                {
                    _hoverCellPop.Jump(0.0);
                    _hoverCellPop.AnimateTo(1.0, ArcMotionPresets.Snappy, animate: true);
                }
                else
                {
                    _hoverCellPop.Jump(1.0);
                }
            }
        }
        else
        {
            _hoverPopSlot = -1;
            _hoverCellPop.AnimateTo(0.0, ArcMotionPresets.Snappy, animate: motion == ArcMotionLevel.Full);
        }

        if (keyChanged)
        {
            SyncFocusChannels(motion, immediate: motion == ArcMotionLevel.Off);
        }

        RefreshReading();
        UpdateTooltipPosition(motion, cellSize, cellGap, gridWidth, gridHeight);
        return true;
    }

    public bool SetPreview(string? key, ArcMotionLevel motion)
    {
        _previewClearPending = false;
        _previewClearRemaining = 0.0;
        if (string.Equals(_previewKey, key, StringComparison.Ordinal))
        {
            return false;
        }
        _previewKey = key;
        SyncFocusChannels(motion, immediate: motion == ArcMotionLevel.Off);
        return true;
    }

    public void SchedulePreviewClear(ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            SetPreview(null, motion);
            return;
        }
        _previewClearPending = true;
        _previewClearRemaining = WaffleChartMath.PreviewClearDelaySeconds;
    }

    public void CancelPreviewClear()
    {
        _previewClearPending = false;
        _previewClearRemaining = 0.0;
    }

    public bool SetActiveKey(string? key, ArcMotionLevel motion, out WaffleCategory? activeCategory)
    {
        string? normalized = key is not null && _keyToCategory.ContainsKey(key) ? key : null;
        if (string.Equals(_activeKey, normalized, StringComparison.Ordinal))
        {
            activeCategory = normalized is not null && _keyToCategory.TryGetValue(normalized, out int curIdx)
                ? _categories[curIdx].Category
                : null;
            return false;
        }

        _activeKey = normalized;
        activeCategory = normalized is not null && _keyToCategory.TryGetValue(normalized, out int idx)
            ? _categories[idx].Category
            : null;

        SyncFocusChannels(motion, immediate: motion == ArcMotionLevel.Off);
        return true;
    }

    public bool ToggleActiveKey(string key, ArcMotionLevel motion, out string? nextKey, out WaffleCategory? nextCategory)
    {
        string? desired = string.Equals(_activeKey, key, StringComparison.Ordinal) ? null : key;
        bool changed = SetActiveKey(desired, motion, out nextCategory);
        nextKey = _activeKey;
        return changed;
    }

    public void SetLegendHover(string? key, ArcMotionLevel motion)
    {
        bool animate = motion != ArcMotionLevel.Off;
        for (int i = 0; i < _categories.Count; i++)
        {
            var cat = _categories[i];
            bool hovered = key is not null && string.Equals(cat.Key, key, StringComparison.Ordinal);
            if (cat.IsLegendHovered != hovered)
            {
                cat.IsLegendHovered = hovered;
                UpdateLegendEmphasis(cat, animate);
            }
        }
    }

    public void SetLegendPress(string? key, ArcMotionLevel motion)
    {
        bool animate = motion == ArcMotionLevel.Full;
        for (int i = 0; i < _categories.Count; i++)
        {
            var cat = _categories[i];
            bool pressed = key is not null && string.Equals(cat.Key, key, StringComparison.Ordinal);
            if (cat.IsLegendPressed != pressed)
            {
                cat.IsLegendPressed = pressed;
                double dur = pressed ? ArcMotionPresets.Instant.TotalSeconds : ArcMotionPresets.Fast.TotalSeconds;
                cat.LegendPress.AnimateTo(pressed ? 1.0 : 0.0, dur, animate);
            }
        }
    }

    public bool HandleGridKeyDown(
        string key,
        ArcMotionLevel motion,
        double cellSize,
        double cellGap,
        double gridWidth,
        double gridHeight,
        out bool toggledPin,
        out string? newActiveKey,
        out WaffleCategory? newActiveCategory)
    {
        toggledPin = false;
        newActiveKey = _activeKey;
        newActiveCategory = null;

        if (IsEmpty)
        {
            return false;
        }

        if (key == "Escape")
        {
            if (_pointerSlot is not null)
            {
                SetPointerSlot(null, motion, cellSize, cellGap, gridWidth, gridHeight);
                return true;
            }
            if (_activeKey is not null)
            {
                toggledPin = SetActiveKey(null, motion, out newActiveCategory);
                newActiveKey = null;
                return toggledPin;
            }
            return false;
        }

        if (key == "Enter" || key == " ")
        {
            string? targetKey = _pointerKey ?? (_categories.Count > 0 ? _categories[0].Key : null);
            if (targetKey is not null)
            {
                toggledPin = ToggleActiveKey(targetKey, motion, out newActiveKey, out newActiveCategory);
                return true;
            }
            return false;
        }

        int filled = Math.Max(1, _filledCells);
        int at = _pointerSlot ?? 0;
        var (colD, vRowD) = WaffleChartMath.SlotToGrid(at, _columns, _rows, _orientation);
        int col = (int)Math.Round(colD);
        int vRow = (int)Math.Round(vRowD);

        int? targetSlot = key switch
        {
            "ArrowUp" => WaffleChartMath.GridToSlot(col, Math.Max(0, vRow - 1), _columns, _rows, _orientation),
            "ArrowDown" => WaffleChartMath.GridToSlot(col, Math.Min(_rows - 1, vRow + 1), _columns, _rows, _orientation),
            "ArrowRight" => WaffleChartMath.GridToSlot(Math.Min(_columns - 1, col + 1), vRow, _columns, _rows, _orientation),
            "ArrowLeft" => WaffleChartMath.GridToSlot(Math.Max(0, col - 1), vRow, _columns, _rows, _orientation),
            "PageDown" => NextBlockStart(at),
            "PageUp" => PreviousBlockStart(at),
            "Home" => 0,
            "End" => filled - 1,
            _ => null,
        };

        if (targetSlot is null)
        {
            return false;
        }

        int resolved = _pointerSlot is null ? 0 : Math.Clamp(targetSlot.Value, 0, filled - 1);
        SetPointerSlot(resolved, motion, cellSize, cellGap, gridWidth, gridHeight);
        return true;
    }

    public int? HitTestSlot(Point localPoint, double cellSize, double cellGap)
    {
        if (IsEmpty || cellSize <= 0.0)
        {
            return null;
        }
        double step = cellSize + cellGap;
        double gridW = _columns * step - cellGap;
        double gridH = _rows * step - cellGap;
        if (localPoint.X < 0 || localPoint.Y < 0 || localPoint.X > gridW || localPoint.Y > gridH)
        {
            return null;
        }
        int col = Math.Clamp((int)Math.Floor(localPoint.X / step), 0, _columns - 1);
        int vRow = Math.Clamp((int)Math.Floor(localPoint.Y / step), 0, _rows - 1);
        return WaffleChartMath.GridToSlot(col, vRow, _columns, _rows, _orientation);
    }

    public Point GetSlotCenter(int slot, double cellSize, double cellGap)
    {
        double step = cellSize + cellGap;
        var (col, vRow) = WaffleChartMath.SlotToGrid(slot, _columns, _rows, _orientation);
        return new Point((float)(col * step + cellSize * 0.5), (float)(vRow * step + cellSize * 0.5));
    }

    public void UpdateTooltipMetrics(double width, double height, ArcMotionLevel motion, double cellSize, double cellGap, double gridWidth, double gridHeight)
    {
        bool changed = Math.Abs(_tipMeasuredWidth - width) > 0.5 || Math.Abs(_tipMeasuredHeight - height) > 0.5;
        _tipMeasuredWidth = width;
        _tipMeasuredHeight = height;
        if (changed && _tipOpen)
        {
            UpdateTooltipPosition(motion, cellSize, cellGap, gridWidth, gridHeight);
        }
    }

    // ---- Simulation Step (Zero Allocations!) --------------------------------------------------

    public bool Step(double dt, ArcMotionLevel motion) => Step(dt, motion, out _, out _);

    public bool Step(double dt, ArcMotionLevel motion, out bool gridChanged, out bool legendChanged)
    {
        double clampedDt = Math.Clamp(dt, 0.001, WaffleChartMath.MaxFrameDt);
        bool anyMoving = false;
        gridChanged = false;
        legendChanged = false;

        if (_clockRunning)
        {
            gridChanged = true;
            _clockElapsed += clampedDt;
            if (_clockElapsed >= _clockDuration)
            {
                _clockRunning = false;
                _clockElapsed = _clockDuration;
            }
            else
            {
                anyMoving = true;
            }
        }

        if (_previewClearPending)
        {
            _previewClearRemaining -= clampedDt;
            if (_previewClearRemaining <= 0.0)
            {
                _previewClearPending = false;
                _previewClearRemaining = 0.0;
                if (_previewKey is not null)
                {
                    _previewKey = null;
                    SyncFocusChannels(motion, immediate: motion == ArcMotionLevel.Off);
                    gridChanged = true;
                    legendChanged = true;
                }
            }
            else
            {
                anyMoving = true;
            }
        }

        if (_hoverCellPop.Active) { gridChanged = true; if (_hoverCellPop.Step(clampedDt)) anyMoving = true; }
        if (_tipX.Active) { gridChanged = true; if (_tipX.Step(clampedDt)) anyMoving = true; }
        if (_tipY.Active) { gridChanged = true; if (_tipY.Step(clampedDt)) anyMoving = true; }
        if (_tipPresence.Active) { gridChanged = true; if (_tipPresence.Step(clampedDt)) anyMoving = true; }

        for (int i = 0; i < _categories.Count; i++)
        {
            var cat = _categories[i];
            if (cat.Dim.Active) { gridChanged = true; if (cat.Dim.Step(clampedDt)) anyMoving = true; }
            if (cat.Spotlight.Active) { gridChanged = true; if (cat.Spotlight.Step(clampedDt)) anyMoving = true; }
            if (cat.LegendShare.Active) { legendChanged = true; if (cat.LegendShare.Step(clampedDt)) anyMoving = true; }
            if (cat.LegendOn.Active) { legendChanged = true; if (cat.LegendOn.Step(clampedDt)) anyMoving = true; }
            if (cat.LegendDim.Active) { legendChanged = true; if (cat.LegendDim.Step(clampedDt)) anyMoving = true; }
            if (cat.LegendEmphasis.Active) { legendChanged = true; if (cat.LegendEmphasis.Step(clampedDt)) anyMoving = true; }
            if (cat.LegendPress.Active) { legendChanged = true; if (cat.LegendPress.Step(clampedDt)) anyMoving = true; }
        }

        return anyMoving;
    }

    // ---- Query Helpers ------------------------------------------------------------------------

    public Color ColorOf(string? key)
    {
        if (key is null || !_keyToCategory.TryGetValue(key, out int idx))
        {
            return Color.Transparent;
        }
        return _categories[idx].Color;
    }

    public WaffleSwatchShape ShapeOf(string? key)
    {
        if (key is null || !_keyToCategory.TryGetValue(key, out int idx))
        {
            return WaffleSwatchShape.Square;
        }
        return _categories[idx].Shape;
    }

    public double CategoryDimAt(int categoryIndex)
        => categoryIndex >= 0 && categoryIndex < _categories.Count ? _categories[categoryIndex].Dim.Value : 0.0;

    public double CategorySpotlightAt(int categoryIndex)
        => categoryIndex >= 0 && categoryIndex < _categories.Count ? _categories[categoryIndex].Spotlight.Value : 0.0;

    public double GetCategoryDim(string key)
        => _keyToCategory.TryGetValue(key, out int idx) ? _categories[idx].Dim.Value : 0.0;

    public double GetLegendRollingShare(string key)
        => _keyToCategory.TryGetValue(key, out int idx) ? _categories[idx].LegendShare.Value : 0.0;

    public string FormatValue(CategoryState cat)
    {
        string text = _valueFormatter is not null
            ? _valueFormatter(cat.Value, cat.Category)
            : _formatValue is not null
                ? _formatValue(cat.Value)
                : WaffleChartMath.Grouped(cat.Value);
        return string.IsNullOrEmpty(_unit) ? text : $"{text} {_unit}";
    }

    public string BuildSummary(string label, string emptyLabel)
    {
        if (IsEmpty)
        {
            return $"{label}. {emptyLabel}.";
        }
        var sb = new StringBuilder(label.Length + _categories.Count * 20);
        sb.Append(label).Append(". ");
        for (int i = 0; i < _categories.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            var c = _categories[i];
            sb.Append(c.Label).Append(' ').Append(WaffleChartMath.ShareText(c.Share, _decimals));
        }
        sb.Append('.');
        return sb.ToString();
    }

    public WaffleCellSnapshot GetCellSnapshot(int cellId)
    {
        if (cellId < 0 || cellId >= _totalCells)
        {
            return default;
        }
        var cell = _cells[cellId];
        var pose = EvaluateTrack(in _tracks[cellId], ClockTime);
        double dim = CategoryDimAt(cell.CategoryIndex);
        double pop = cell.Slot == _hoverPopSlot ? _hoverCellPop.Value : 0.0;
        return new WaffleCellSnapshot(
            cell.Id,
            cell.Slot,
            cell.Key,
            pose.Col,
            pose.Row,
            pose.Scale,
            pose.Opacity,
            pose.Color,
            pose.Round,
            pose.Frame,
            dim,
            pop);
    }

    public static CellPose EvaluateTrack(in CellTrack track, double t)
    {
        if (double.IsPositiveInfinity(t))
        {
            return new CellPose
            {
                Col = track.ToCol,
                Row = track.ToRow,
                Scale = track.ScaleTo,
                Opacity = track.OpacityTo,
                Color = track.ColorTo,
                Round = track.RoundTo,
                Frame = track.FrameTo,
            };
        }

        var morph = ArcMotionPresets.Morph;
        var (col, vCol) = WaffleChartMath.EvaluateSpring(in morph, track.FromCol, track.ToCol, track.VelCol, t - track.Delay);
        var (row, vRow) = WaffleChartMath.EvaluateSpring(in morph, track.FromRow, track.ToRow, track.VelRow, t - track.Delay);

        double scale;
        double scaleVel = 0.0;
        if (track.Dip)
        {
            // Exact TKCode.Arc travelling cell dip: [1, 0.62, 1] over 0.62s, low point at 42%
            double p = WaffleChartMath.Clamp((t - track.Delay) / WaffleChartMath.DipDurationSeconds, 0.0, 1.0);
            scale = p < WaffleChartMath.DipLowPoint
                ? WaffleChartMath.Mix(1.0, WaffleChartMath.DipMinScale, WaffleChartMath.EaseInOut(p / WaffleChartMath.DipLowPoint))
                : WaffleChartMath.Mix(WaffleChartMath.DipMinScale, 1.0, WaffleChartMath.EaseInOut((p - WaffleChartMath.DipLowPoint) / (1.0 - WaffleChartMath.DipLowPoint)));
        }
        else
        {
            var snappy = ArcMotionPresets.Snappy;
            (scale, scaleVel) = WaffleChartMath.EvaluateSpring(in snappy, track.ScaleFrom, track.ScaleTo, track.ScaleVelocity, t - track.ScaleDelay);
        }

        double oT = WaffleChartMath.Clamp((t - track.OpacityDelay) / ArcMotionPresets.Standard.TotalSeconds, 0.0, 1.0);
        double opacity = WaffleChartMath.Mix(track.OpacityFrom, track.OpacityTo, WaffleChartMath.EaseStandard(oT));

        double cT = WaffleChartMath.EaseStandard(WaffleChartMath.Clamp((t - track.ColorDelay) / ArcMotionPresets.Considered.TotalSeconds, 0.0, 1.0));
        Color color = WaffleChartMath.LerpSrgb(track.ColorFrom, track.ColorTo, cT);
        double round = WaffleChartMath.Mix(track.RoundFrom, track.RoundTo, cT);
        double frame = WaffleChartMath.Mix(track.FrameFrom, track.FrameTo, cT);

        return new CellPose
        {
            Col = col,
            Row = row,
            VelCol = vCol,
            VelRow = vRow,
            Scale = scale,
            ScaleVelocity = scaleVel,
            Opacity = opacity,
            Color = color,
            Round = round,
            Frame = frame,
        };
    }

    // ---- Internal Helpers ---------------------------------------------------------------------

    private void EnsureCellCapacity(int count)
    {
        if (_cells.Length >= count) return;
        _cells = new Cell[count];
        _tracks = new CellTrack[count];
        _scratchPoses = new CellPose[count];
        _scratchPrev = new Cell[count];
        _scratchBySlot = new Cell[count];
        _scratchNext = new Cell[count];
        _slotToCellId = new int[count];
        _scratchPoolIds = new int[count];
        _scratchKeptNext = new int[count];
        _scratchOwnBuf = new int[count];
    }

    private void EnsureCategoryCapacity(int catCount)
    {
        if (_cellCounts.Length < catCount)
        {
            _cellCounts = new int[catCount];
            _allocScratch = new (int, double)[catCount];
            _scratchKeptHead = new int[catCount];
            _scratchKeptTail = new int[catCount];
            _scratchKeptCount = new int[catCount];
        }
        else if (_cellCounts.Length != catCount)
        {
            // Keep exact public CellCounts length matching categories.Count
            _cellCounts = new int[catCount];
            if (_allocScratch.Length < catCount) _allocScratch = new (int, double)[catCount];
            if (_scratchKeptHead.Length < catCount)
            {
                _scratchKeptHead = new int[catCount];
                _scratchKeptTail = new int[catCount];
                _scratchKeptCount = new int[catCount];
            }
        }
    }

    /// <summary>
    /// Exact zero-allocation port of TKCode.Arc <c>WaffleGrid.Reassign</c>:
    /// cells whose category still exists stay with their category in slot order up to the new quota;
    /// excess cells enter a pool and fill growing/new categories in slot order so the fewest cells fly.
    /// </summary>
    private void ReassignPersistentCells(int count)
    {
        int catCount = _categories.Count;

        // 1. Place previous cells in slot order (insertion / bucket placement)
        for (int i = 0; i < count; i++)
        {
            _scratchBySlot[i] = _scratchPrev[i];
        }
        // Sort _scratchBySlot[0..count) by Slot ascending (already nearly sorted -> O(n))
        for (int i = 1; i < count; i++)
        {
            var cur = _scratchBySlot[i];
            int j = i - 1;
            while (j >= 0 && _scratchBySlot[j].Slot > cur.Slot)
            {
                _scratchBySlot[j + 1] = _scratchBySlot[j];
                j--;
            }
            _scratchBySlot[j + 1] = cur;
        }

        for (int c = 0; c < catCount; c++)
        {
            _scratchKeptHead[c] = -1;
            _scratchKeptTail[c] = -1;
            _scratchKeptCount[c] = 0;
        }

        int poolLen = 0;
        for (int i = 0; i < count; i++)
        {
            var cell = _scratchBySlot[i];
            if (cell.Key is not null && _keyToCategory.TryGetValue(cell.Key, out int ci))
            {
                int wanted = _cellCounts[ci];
                if (_scratchKeptCount[ci] < wanted)
                {
                    // Append index `i` (index into _scratchBySlot) into category ci's kept linked list
                    _scratchKeptNext[i] = -1;
                    if (_scratchKeptHead[ci] == -1)
                    {
                        _scratchKeptHead[ci] = i;
                        _scratchKeptTail[ci] = i;
                    }
                    else
                    {
                        _scratchKeptNext[_scratchKeptTail[ci]] = i;
                        _scratchKeptTail[ci] = i;
                    }
                    _scratchKeptCount[ci]++;
                    continue;
                }
            }
            _scratchPoolIds[poolLen++] = i;
        }

        int slot = 0;
        int poolIdx = 0;
        for (int ci = 0; ci < catCount; ci++)
        {
            int ownLen = 0;
            for (int cur = _scratchKeptHead[ci]; cur != -1; cur = _scratchKeptNext[cur])
            {
                _scratchOwnBuf[ownLen++] = cur;
            }
            int needed = _cellCounts[ci];
            while (ownLen < needed && poolIdx < poolLen)
            {
                _scratchOwnBuf[ownLen++] = _scratchPoolIds[poolIdx++];
            }

            // Sort own indices by their previous Slot ascending (since _scratchBySlot is already sorted by Slot, index order == slot order!)
            for (int a = 1; a < ownLen; a++)
            {
                int keyIdx = _scratchOwnBuf[a];
                int b = a - 1;
                while (b >= 0 && _scratchOwnBuf[b] > keyIdx)
                {
                    _scratchOwnBuf[b + 1] = _scratchOwnBuf[b];
                    b--;
                }
                _scratchOwnBuf[b + 1] = keyIdx;
            }

            string catKey = _categories[ci].Key;
            for (int k = 0; k < ownLen && slot < count; k++)
            {
                var src = _scratchBySlot[_scratchOwnBuf[k]];
                _scratchNext[src.Id] = new Cell
                {
                    Id = src.Id,
                    Key = catKey,
                    CategoryIndex = ci,
                    Slot = slot,
                };
                _slotToCellId[slot] = src.Id;
                slot++;
            }
        }

        for (; poolIdx < poolLen && slot < count; poolIdx++)
        {
            var src = _scratchBySlot[_scratchPoolIds[poolIdx]];
            _scratchNext[src.Id] = new Cell
            {
                Id = src.Id,
                Key = null,
                CategoryIndex = -1,
                Slot = slot,
            };
            _slotToCellId[slot] = src.Id;
            slot++;
        }

        for (int id = 0; id < count; id++)
        {
            _cells[id] = _scratchNext[id];
        }
    }

    private void BuildRevealTracks(ArcMotionLevel motion, bool animate)
    {
        for (int id = 0; id < _totalCells; id++)
        {
            var cell = _cells[id];
            var (toCol, toRow) = WaffleChartMath.SlotToGrid(cell.Slot, _columns, _rows, _orientation);
            double opacity = cell.Key is null ? 0.0 : 1.0;
            Color color = ResolveCellColor(cell.CategoryIndex);
            var (round, frame) = ResolveCellShapeMetrics(cell.CategoryIndex);

            var track = RestTrack(toCol, toRow, opacity, 1.0, color, round, frame);
            if (animate)
            {
                double delay = (double)cell.Slot / _totalCells * WaffleChartMath.StaggerSeconds;
                if (motion == ArcMotionLevel.Full)
                {
                    track.ScaleFrom = 0.4;
                    track.ScaleDelay = delay * 0.6;
                    track.OpacityFrom = 0.0;
                    track.OpacityDelay = delay * 0.6;
                }
                else
                {
                    // Reduced motion: gentle uniform fade only, no spatial scale bounce
                    track.OpacityFrom = 0.0;
                    track.OpacityDelay = 0.0;
                }
            }
            _tracks[id] = track;
        }

        if (animate)
        {
            double dur = motion == ArcMotionLevel.Full
                ? WaffleChartMath.StaggerSeconds * 0.6 + Math.Max(WaffleChartMath.SnappySettleSeconds, ArcMotionPresets.Standard.TotalSeconds) + 0.05
                : ArcMotionPresets.Standard.TotalSeconds + 0.02;
            StartClock(dur);
        }
        else
        {
            _clockRunning = false;
            _clockElapsed = 0.0;
            _clockDuration = 0.0;
        }
    }

    private void BuildMorphTracks(int count)
    {
        for (int id = 0; id < count; id++)
        {
            var cell = _cells[id];
            var prev = _scratchPrev[id];
            bool moved = prev.Slot != cell.Slot || !string.Equals(prev.Key, cell.Key, StringComparison.Ordinal);
            var (toCol, toRow) = WaffleChartMath.SlotToGrid(cell.Slot, _columns, _rows, _orientation);
            double opacity = cell.Key is null ? 0.0 : 1.0;
            Color color = ResolveCellColor(cell.CategoryIndex);
            var (round, frame) = ResolveCellShapeMetrics(cell.CategoryIndex);
            var pose = _scratchPoses[id];
            double delay = (double)cell.Slot / count * WaffleChartMath.StaggerSeconds;

            _tracks[id] = new CellTrack
            {
                FromCol = pose.Col,
                FromRow = pose.Row,
                ToCol = toCol,
                ToRow = toRow,
                VelCol = pose.VelCol,
                VelRow = pose.VelRow,
                Delay = delay,
                Dip = moved,
                ScaleFrom = pose.Scale,
                ScaleTo = 1.0,
                ScaleVelocity = pose.ScaleVelocity,
                ScaleDelay = delay * 0.6,
                OpacityFrom = pose.Opacity,
                OpacityTo = opacity,
                OpacityDelay = delay * 0.6,
                ColorFrom = pose.Color.A == 0 ? Color.Transparent : pose.Color,
                ColorTo = color,
                ColorDelay = delay,
                RoundFrom = pose.Round,
                RoundTo = round,
                FrameFrom = pose.Frame,
                FrameTo = frame,
            };
        }

        StartClock(WaffleChartMath.StaggerSeconds + Math.Max(WaffleChartMath.MorphSettleSeconds, WaffleChartMath.DipDurationSeconds) + 0.05);
    }

    private void BuildReducedFadeTracks(int count)
    {
        for (int id = 0; id < count; id++)
        {
            var cell = _cells[id];
            var (toCol, toRow) = WaffleChartMath.SlotToGrid(cell.Slot, _columns, _rows, _orientation);
            double opacity = cell.Key is null ? 0.0 : 1.0;
            Color color = ResolveCellColor(cell.CategoryIndex);
            var (round, frame) = ResolveCellShapeMetrics(cell.CategoryIndex);
            var pose = _scratchPoses[id];

            _tracks[id] = new CellTrack
            {
                FromCol = toCol,
                FromRow = toRow,
                ToCol = toCol,
                ToRow = toRow,
                ScaleFrom = 1.0,
                ScaleTo = 1.0,
                OpacityFrom = pose.Opacity,
                OpacityTo = opacity,
                OpacityDelay = 0.0,
                ColorFrom = pose.Color.A == 0 ? color : pose.Color,
                ColorTo = color,
                ColorDelay = 0.0,
                RoundFrom = round,
                RoundTo = round,
                FrameFrom = frame,
                FrameTo = frame,
            };
        }
        StartClock(ArcMotionPresets.Considered.TotalSeconds + 0.02);
    }

    private void BuildInstantRestTracks(int count)
    {
        for (int id = 0; id < count; id++)
        {
            var cell = _cells[id];
            var (toCol, toRow) = WaffleChartMath.SlotToGrid(cell.Slot, _columns, _rows, _orientation);
            double opacity = cell.Key is null ? 0.0 : 1.0;
            Color color = ResolveCellColor(cell.CategoryIndex);
            var (round, frame) = ResolveCellShapeMetrics(cell.CategoryIndex);
            _tracks[id] = RestTrack(toCol, toRow, opacity, 1.0, color, round, frame);
        }
        _clockRunning = false;
        _clockElapsed = 0.0;
        _clockDuration = 0.0;
    }

    private static CellTrack RestTrack(double col, double row, double opacity, double scale, Color color, double round, double frame) => new()
    {
        FromCol = col,
        FromRow = row,
        ToCol = col,
        ToRow = row,
        ScaleFrom = scale,
        ScaleTo = 1.0,
        OpacityFrom = opacity,
        OpacityTo = opacity,
        ColorFrom = color,
        ColorTo = color,
        RoundFrom = round,
        RoundTo = round,
        FrameFrom = frame,
        FrameTo = frame,
    };

    private void StartClock(double durationSeconds)
    {
        _clockRunning = true;
        _clockElapsed = 0.0;
        _clockDuration = Math.Max(0.016, durationSeconds);
    }

    private Color ResolveCellColor(int categoryIndex)
        => categoryIndex >= 0 && categoryIndex < _categories.Count ? _categories[categoryIndex].Color : Color.Transparent;

    private (double Round, double Frame) ResolveCellShapeMetrics(int categoryIndex)
        => categoryIndex >= 0 && categoryIndex < _categories.Count
            ? WaffleChartMath.ShapeMetrics(_categories[categoryIndex].Shape)
            : (0.22, 0.0);

    private void SyncFocusChannels(ArcMotionLevel motion, bool immediate)
    {
        string? focus = FocusKey;
        bool animateFade = !immediate && motion != ArcMotionLevel.Off;
        bool animateSpring = !immediate && motion == ArcMotionLevel.Full;

        for (int i = 0; i < _categories.Count; i++)
        {
            var cat = _categories[i];
            bool isFocused = focus is not null && string.Equals(focus, cat.Key, StringComparison.Ordinal);
            bool isDimmed = focus is not null && !isFocused;
            bool isPinned = _activeKey is not null && string.Equals(_activeKey, cat.Key, StringComparison.Ordinal);

            cat.Dim.AnimateTo(isDimmed ? 1.0 : 0.0, ArcMotionPresets.Standard.TotalSeconds, animateFade);
            cat.Spotlight.AnimateTo(isFocused ? 1.0 : 0.0, ArcMotionPresets.Snappy, animateSpring);
            cat.LegendOn.AnimateTo(isFocused ? 1.0 : 0.0, ArcMotionPresets.Fast.TotalSeconds, animateFade);
            cat.LegendDim.AnimateTo(isDimmed ? 1.0 : 0.0, ArcMotionPresets.Fast.TotalSeconds, animateFade);
            double empTarget = isFocused || isPinned || cat.IsLegendHovered ? 1.0 : 0.0;
            cat.LegendEmphasis.AnimateTo(empTarget, ArcMotionPresets.Fast.TotalSeconds, animateFade);
        }
    }

    private void UpdateLegendEmphasis(CategoryState cat, bool animate)
    {
        string? focus = FocusKey;
        bool isFocused = focus is not null && string.Equals(focus, cat.Key, StringComparison.Ordinal);
        bool isPinned = _activeKey is not null && string.Equals(_activeKey, cat.Key, StringComparison.Ordinal);
        double target = isFocused || isPinned || cat.IsLegendHovered ? 1.0 : 0.0;
        cat.LegendEmphasis.AnimateTo(target, ArcMotionPresets.Fast.TotalSeconds, animate);
    }

    public void RefreshReading()
    {
        if (_pointerKey is not null && _keyToCategory.TryGetValue(_pointerKey, out int idx))
        {
            var cat = _categories[idx];
            Reading = $"{cat.Label}, {WaffleChartMath.ShareText(cat.Share, _decimals)}, {FormatValue(cat)}";
        }
        else
        {
            Reading = null;
        }
        RefreshTooltipCopy();
    }

    public void RefreshTooltipCopy()
    {
        if (_pointerKey is not null && _keyToCategory.TryGetValue(_pointerKey, out int idx))
        {
            var cat = _categories[idx];
            _tipKey = cat.Key;
            _tipLabel = cat.Label;
            _tipShare = WaffleChartMath.ShareText(cat.Share, _decimals);
            _tipValue = FormatValue(cat);
            _tipSwatch = cat.Color;
            _tipShape = cat.Shape;
        }
    }

    public void UpdateTooltipPosition(ArcMotionLevel motion, double cellSize, double cellGap, double gridWidth, double gridHeight)
    {
        if (_pointerSlot is not { } slot || _pointerKey is null || !_keyToCategory.ContainsKey(_pointerKey) || cellSize <= 0.0)
        {
            if (_tipOpen)
            {
                _tipOpen = false;
                _tipPresence.AnimateTo(0.0, ArcMotionPresets.Fast.TotalSeconds, motion != ArcMotionLevel.Off);
            }
            return;
        }

        RefreshTooltipCopy();

        double step = cellSize + cellGap;
        var (col, vRow) = WaffleChartMath.SlotToGrid(slot, _columns, _rows, _orientation);
        double cx = col * step + cellSize * 0.5;
        double cy = vRow * step;

        double tipW = Math.Clamp(_tipMeasuredWidth, WaffleChartMath.TooltipMinWidth, WaffleChartMath.TooltipMaxWidth);
        double tipH = _tipMeasuredHeight;

        double top = cy - tipH - WaffleChartMath.TooltipAnchorGap;
        if (top < 0.0)
        {
            top = cy + cellSize + WaffleChartMath.TooltipAnchorGap;
        }
        double left = WaffleChartMath.Clamp(cx - tipW * 0.5, 0.0, Math.Max(0.0, gridWidth - tipW));
        top = WaffleChartMath.Clamp(top, 0.0, Math.Max(0.0, gridHeight - tipH));

        bool full = motion == ArcMotionLevel.Full;
        if ((!_tipOpen && _tipPresence.Value <= 0.001) || !full)
        {
            _tipX.Jump(left);
            _tipY.Jump(top);
        }
        else
        {
            _tipX.AnimateTo(left, WaffleChartMath.TooltipFollowSpring, animate: true);
            _tipY.AnimateTo(top, WaffleChartMath.TooltipFollowSpring, animate: true);
        }

        if (!_tipOpen)
        {
            _tipOpen = true;
            _tipPresence.AnimateTo(1.0, ArcMotionPresets.Fast.TotalSeconds, motion != ArcMotionLevel.Off);
        }
    }

    private int NextBlockStart(int currentSlot)
    {
        int currentBlock = -1;
        int firstNonEmpty = -1;
        for (int i = 0; i < _categories.Count; i++)
        {
            var c = _categories[i];
            if (c.CellCount <= 0) continue;
            if (firstNonEmpty < 0) firstNonEmpty = i;
            if (currentSlot >= c.BlockStart && currentSlot < c.BlockStart + c.CellCount)
            {
                currentBlock = i;
                break;
            }
        }
        if (firstNonEmpty < 0) return 0;
        int start = currentBlock < 0 ? firstNonEmpty : currentBlock;
        for (int i = start + 1; i < _categories.Count; i++)
        {
            if (_categories[i].CellCount > 0) return _categories[i].BlockStart;
        }
        return _categories[start].BlockStart;
    }

    private int PreviousBlockStart(int currentSlot)
    {
        int currentBlock = -1;
        int prevBlock = -1;
        for (int i = 0; i < _categories.Count; i++)
        {
            var c = _categories[i];
            if (c.CellCount <= 0) continue;
            if (currentSlot >= c.BlockStart && currentSlot < c.BlockStart + c.CellCount)
            {
                currentBlock = i;
                break;
            }
            prevBlock = i;
        }
        if (currentBlock < 0) return 0;
        if (currentSlot > _categories[currentBlock].BlockStart)
        {
            return _categories[currentBlock].BlockStart;
        }
        return prevBlock >= 0 ? _categories[prevBlock].BlockStart : _categories[currentBlock].BlockStart;
    }
}
