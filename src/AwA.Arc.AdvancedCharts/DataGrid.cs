using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Horizontal alignment of a <see cref="DataGridColumn"/>.</summary>
public enum DataGridAlign
{
    Left,
    Center,
    Right,
}

/// <summary>Typed formatting and editing mode for a <see cref="DataGridColumn"/>.</summary>
public enum DataGridColumnType
{
    Text,
    Number,
    Currency,
    Percent,
    Select,
    Date,
}

/// <summary>Row height density preset for <see cref="DataGrid"/> (32px / 40px / 48px).</summary>
public enum DataGridDensity
{
    Compact,
    Standard,
    Comfortable,
}

/// <summary>Column definition for Arc Pro spreadsheet <see cref="DataGrid"/>.</summary>
public sealed record DataGridColumn(
    string Key,
    string Header,
    DataGridAlign Align = DataGridAlign.Left,
    bool Sortable = true,
    bool Numeric = false,
    bool IsBadge = false,
    string? WidthClass = null,
    bool Editable = true,
    bool IsPercent = false,
    DataGridColumnType Type = DataGridColumnType.Text,
    float Width = 140f,
    float MinWidth = 72f,
    bool Pinned = false,
    IReadOnlyList<string>? Options = null);

/// <summary>Row payload for Arc Pro <see cref="DataGrid"/>.</summary>
public sealed record DataGridRow(
    string Id,
    IReadOnlyDictionary<string, string> Cells);

/// <summary>Single sort key in multi-column sort priority order.</summary>
public readonly record struct DataGridSort(string Key, bool Descending);

/// <summary>
/// Arc Pro spreadsheet data grid: virtualized scrolling for 10,000+ rows, sticky header &amp; rolling totals,
/// pinned left gutter &amp; columns, drag-resizable column widths, active cell &amp; rectangular range selection,
/// draggable series-extending fill handle, inline typed cell editing (text/number/currency/percent/select),
/// multi-column sorting (Shift-click), column header menu (group by / pin / hide), per-column expression
/// filters, clipboard TSV copy/paste, row deletion with full Undo/Redo, and animated cell flash feedback.
/// </summary>
/// <remarks>
/// For new callers, prefer <c>AwA.Arc.DataGrid</c> (in package <c>AwA.Arc.DataGrid</c>) as the canonical data grid control.
/// This type remains in <c>AwA.Arc.AdvancedCharts</c> for backwards compatibility with existing callers and tests.
/// </remarks>
public sealed partial class DataGrid : Component
{
    private readonly record struct CellCoord(int RowIdx, int ColIdx);
    private readonly record struct CellPatch(string RowId, string ColKey, string Prev, string Next);
    private readonly record struct GridUndoEntry(string Label, CellPatch[]? CellPatches, string[]? DeletedRowIds);

    private readonly record struct DisplayItem(bool IsGroup, string? GroupKey, string? GroupLabel, int GroupCount, DataGridRow? Row, int RowNumber);

    private readonly State<string> _query = new("");
    private readonly State<List<DataGridSort>> _sorts = new(() => new List<DataGridSort>());
    private readonly State<HashSet<string>> _selectedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _deletedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _hiddenCols = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _pinnedCols = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<Dictionary<string, float>> _colWidths = new(() => new Dictionary<string, float>(StringComparer.Ordinal));
    private readonly State<string?> _groupByCol = new((string?)null);
    private readonly State<HashSet<string>> _collapsedGroups = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string?> _openColMenu = new((string?)null);
    private readonly State<bool> _columnsMenuOpen = new(false);
    private readonly State<bool> _filterRowOpen = new(false);
    private readonly State<Dictionary<string, string>> _colFilters = new(() => new Dictionary<string, string>(StringComparer.Ordinal));
    private readonly State<DataGridDensity> _density = new(DataGridDensity.Standard);
    private readonly State<int> _page = new(1);
    private readonly State<float> _scrollTop = new(0f);

    // Spreadsheet selection, range drag, fill handle drag, inline editing, flash wash, undo/redo
    private readonly State<Dictionary<string, Dictionary<string, string>>> _edits = new(() => new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal));
    private readonly State<CellCoord?> _anchor = new((CellCoord?)null);
    private readonly State<CellCoord?> _extent = new((CellCoord?)null);
    private readonly State<CellCoord?> _fillExtent = new((CellCoord?)null);
    private readonly State<(string RowId, string ColKey)?> _editingCell = new(((string, string)?)null);
    private readonly State<string> _editDraft = new("");
    private readonly State<bool> _editInvalid = new(false);
    private readonly State<HashSet<string>> _flashedKeys = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string?> _statusMessage = new((string?)null);
    private readonly State<int> _historyVersion = new(0);

    private struct SpringRect
    {
        public bool Active;
        public double X, Y, W, H;
        public double Vx, Vy, Vw, Vh;
        public double Tx, Ty, Tw, Th;

        public bool SetTarget(double tx, double ty, double tw, double th, bool snap)
        {
            Tx = tx; Ty = ty; Tw = tw; Th = th;
            if (!Active || snap)
            {
                Active = true;
                X = tx; Y = ty; W = tw; H = th;
                Vx = Vy = Vw = Vh = 0;
                return false;
            }
            return Math.Abs(Tx - X) > 0.25 || Math.Abs(Ty - Y) > 0.25
                || Math.Abs(Tw - W) > 0.25 || Math.Abs(Th - H) > 0.25
                || Math.Abs(Vx) > 0.5 || Math.Abs(Vy) > 0.5
                || Math.Abs(Vw) > 0.5 || Math.Abs(Vh) > 0.5;
        }

        public void Clear()
        {
            Active = false;
            Vx = Vy = Vw = Vh = 0;
        }

        public bool Step(double dt, in SpringSpec spec)
        {
            if (!Active) return false;
            bool moving = false;
            moving |= StepAxis(ref X, ref Vx, Tx, dt, spec);
            moving |= StepAxis(ref Y, ref Vy, Ty, dt, spec);
            moving |= StepAxis(ref W, ref Vw, Tw, dt, spec);
            moving |= StepAxis(ref H, ref Vh, Th, dt, spec);
            return moving;
        }

        private static bool StepAxis(ref double pos, ref double vel, double target, double dt, in SpringSpec spec)
        {
            double dx = pos - target;
            if (Math.Abs(dx) < 0.15 && Math.Abs(vel) < 0.4)
            {
                pos = target;
                vel = 0;
                return false;
            }
            // Exact closed-form analytical spring step (ArcMotionPresets.Snappy, preserves velocity on retarget!)
            var (disp, nextVel) = SpringSolver.Evaluate(spec, dx, vel, dt);
            pos = target + disp;
            vel = nextVel;
            return true;
        }
    }

    // Exact official motionTokens.spring.snappy (visualDuration: 0.26s, bounce: 0.12) & smooth (0.40s, 0) matching Arc UI
    private static readonly SpringSpec SnappySpring = ArcMotionPresets.Snappy;
    private static readonly TimeSpan AnimFrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly Ref<Element> _selOverlayRef = new();
    private readonly Ref<Element> _actOverlayRef = new();
    private readonly Ref<Element> _fillOverlayRef = new();
    private readonly Ref<Element> _fillHandleRef = new();
    private readonly RowFlipAnimator _flipAnimator = new();
    private readonly List<Element> _resizingColElements = new();
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsOverlayAnimating => _animTimer is not null;
    private SpringRect _selRect;
    private SpringRect _actRect;
    private SpringRect _fillRect;
    private int _lastSelMinR = -1, _lastSelMaxR = -1, _lastSelMinC = -1, _lastSelMaxC = -1;
    private bool _lastSelLeftPinned, _lastSelRightPinned;
    private int _lastActR = -1, _lastActC = -1;
    private bool _lastActPinned;
    private bool _snapNextOverlay;
    private IDisposable? _animTimer;
    private TimeSpan _lastAnimTime;
    private bool _hasLastAnimTime;
    private float _scrollLeft;
    private double _lastCellDownMs = -1000;
    private CellCoord? _lastCellDownCoord;
    private bool _draggingRows;

    // Rendered layout cache for O(1) pointer drag hit-testing
    private float[] _renderedColLefts = Array.Empty<float>();
    private float[] _renderedColWidths = Array.Empty<float>();
    private float[] _renderedStickyLefts = Array.Empty<float>();
    private float _renderedRowH = 40f;
    private int _renderedDisplayCount;
    private List<DisplayItem>? _lastDisplayItems;
    private long? _dragPointerId;

    private readonly Stack<GridUndoEntry> _undoStack = new();
    private readonly Stack<GridUndoEntry> _redoStack = new();
    private IDisposable? _flashTimer;
    private bool _selectingRange;
    private bool _draggingFill;
    private string? _resizingColKey;
    private Element? _resizingHandleEl;
    private double _resizeStartX;
    private float _resizeStartW;
    private float _resizePendingW;
    private bool _hasPendingResize;
    private long? _resizePointerId;
    private bool _initialized;

    // Memoized processed rows + totals so scrolling 10,000 rows is O(visible)!
    private IReadOnlyList<DataGridRow>? _cachedRows;
    private IReadOnlyList<DataGridColumn>? _cachedCols;
    private string? _cachedQuery;
    private List<DataGridSort>? _cachedSorts;
    private Dictionary<string, Dictionary<string, string>>? _cachedEdits;
    private Dictionary<string, string>? _cachedColFilters;
    private HashSet<string>? _cachedDeleted;
    private List<DataGridRow>? _cachedFiltered;
    private Dictionary<string, (double Sum, int Count, bool IsDollar, bool IsPct)>? _cachedTotals;

    public string? Title { get; set; }
    public IReadOnlyList<DataGridColumn> Columns { get; set; } = Array.Empty<DataGridColumn>();
    public IReadOnlyList<DataGridRow> Rows { get; set; } = Array.Empty<DataGridRow>();
    public bool Selectable { get; set; } = true;
    public bool ShowRowNumbers { get; set; } = true;
    public bool ShowTotals { get; set; } = true;
    public bool ShowSelectionStats { get; set; } = true;
    public bool ShowReset { get; set; }
    public float MaxHeight { get; set; } = 400f;
    public int PageSize { get; set; } = 0; // <= 0 uses virtualized scrolling (matching official Arc DataGrid)
    public DataGridDensity DefaultDensity { get; set; } = DataGridDensity.Standard;
    public string SearchPlaceholder { get; set; } = "Search";
    public Action<IReadOnlyList<DataGridRow>>? OnBulkExport { get; set; }
    public Action<DataGridRow>? OnRowClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        ClearResizeOverrides();
        _flashTimer?.Dispose();
        _flashTimer = null;
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastAnimTime = false;
        _flipAnimator.Dispose();
        _cachedRows = null;
        _cachedCols = null;
        _cachedFiltered = null;
        _cachedTotals = null;
        _cachedEdits = null;
        _cachedColFilters = null;
        _cachedDeleted = null;
        _cachedSorts = null;
        ClearVirtualSlotCaches();
    }

    private string ReadCell(DataGridRow row, string colKey, Dictionary<string, Dictionary<string, string>> edits)
    {
        if (edits.TryGetValue(row.Id, out var rowMap) && rowMap.TryGetValue(colKey, out var edited))
        {
            return edited;
        }
        return row.Cells.TryGetValue(colKey, out var raw) ? raw : "";
    }

    private float GetColWidth(DataGridColumn col, Dictionary<string, float> overrides)
    {
        if (overrides.TryGetValue(col.Key, out float w)) return Math.Clamp(w, col.MinWidth, 560f);
        return Math.Clamp(col.Width > 0 ? col.Width : 140f, col.MinWidth, 560f);
    }

    protected override Node Build()
    {
        _buildCount++;
        var allCols = Columns ?? Array.Empty<DataGridColumn>();
        var allRows = Rows ?? Array.Empty<DataGridRow>();

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _density.Value = DefaultDensity;
                var pins = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < allCols.Count; i++)
                {
                    if (allCols[i].Pinned) pins.Add(allCols[i].Key);
                }
                if (pins.Count == 0 && allCols.Count > 0) pins.Add(allCols[0].Key);
                _pinnedCols.Value = pins;
                if (allRows.Count > 0 && allCols.Count > 0 && !_anchor.Peek().HasValue)
                {
                    var a1 = new CellCoord(0, 0);
                    _anchor.Value = a1;
                    _extent.Value = a1;
                }
            }
            return null;
        });

        string query = _query.Value.Trim();
        var sorts = _sorts.Value;
        var selected = _selectedIds.Value;
        var deleted = _deletedIds.Value;
        var hiddenCols = _hiddenCols.Value;
        var pinnedCols = _pinnedCols.Value;
        var colWidths = _colWidths.Value;
        string? groupByCol = _groupByCol.Value;
        var collapsedGroups = _collapsedGroups.Value;
        string? openColMenu = _openColMenu.Value;
        bool colsMenuOpen = _columnsMenuOpen.Value;
        bool filterRowOpen = _filterRowOpen.Value;
        var colFilters = _colFilters.Value;
        var density = _initialized ? _density.Value : DefaultDensity;
        float stateScrollTop = _scrollTop.Value;
        var edits = _edits.Value;
        var anchor = _anchor.Value;
        var extent = _extent.Value;
        var fillExtent = _fillExtent.Value;
        var editingCell = _editingCell.Value;
        string editDraft = _editDraft.Value;
        bool editInvalid = _editInvalid.Value;
        var flashedKeys = _flashedKeys.Value;
        string? statusMsg = _statusMessage.Value;
        _ = _historyVersion.Value;

        // Visible columns ordered with pinned columns first (matching official Arc DataGrid)
        var visibleCols = new List<DataGridColumn>(allCols.Count);
        for (int i = 0; i < allCols.Count; i++)
        {
            if (!hiddenCols.Contains(allCols[i].Key) && pinnedCols.Contains(allCols[i].Key))
                visibleCols.Add(allCols[i]);
        }
        for (int i = 0; i < allCols.Count; i++)
        {
            if (!hiddenCols.Contains(allCols[i].Key) && !pinnedCols.Contains(allCols[i].Key))
                visibleCols.Add(allCols[i]);
        }
        if (visibleCols.Count == 0 && allCols.Count > 0) visibleCols.Add(allCols[0]);

        // Memoized filter + multi-column sort + totals aggregation
        List<DataGridRow> filtered;
        Dictionary<string, (double Sum, int Count, bool IsDollar, bool IsPct)> totalsMap;
        if (_cachedFiltered is not null
            && _cachedTotals is not null
            && ReferenceEquals(_cachedRows, allRows)
            && ReferenceEquals(_cachedCols, allCols)
            && ReferenceEquals(_cachedEdits, edits)
            && ReferenceEquals(_cachedColFilters, colFilters)
            && ReferenceEquals(_cachedDeleted, deleted)
            && ReferenceEquals(_cachedSorts, sorts)
            && string.Equals(_cachedQuery, query, StringComparison.Ordinal))
        {
            filtered = _cachedFiltered;
            totalsMap = _cachedTotals;
        }
        else
        {
            filtered = new List<DataGridRow>(allRows.Count);
            for (int i = 0; i < allRows.Count; i++)
            {
                var row = allRows[i];
                if (deleted.Contains(row.Id)) continue;
                if (query.Length > 0 && !RowMatches(row, query, edits)) continue;
                if (colFilters.Count > 0 && !RowMatchesColumnFilters(row, colFilters, edits)) continue;
                filtered.Add(row);
            }

            if (sorts.Count > 0 && filtered.Count > 1)
            {
                var colLookup = new Dictionary<string, DataGridColumn>(allCols.Count, StringComparer.Ordinal);
                for (int i = 0; i < allCols.Count; i++) colLookup[allCols[i].Key] = allCols[i];

                filtered.Sort((a, b) =>
                {
                    for (int s = 0; s < sorts.Count; s++)
                    {
                        var sk = sorts[s];
                        string ta = ReadCell(a, sk.Key, edits);
                        string tb = ReadCell(b, sk.Key, edits);
                        bool isNum = colLookup.TryGetValue(sk.Key, out var cDef)
                            && (cDef.Numeric || cDef.Type is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent);
                        int cmp;
                        if (isNum && TryParseNumeric(ta, out double na) && TryParseNumeric(tb, out double nb))
                        {
                            cmp = na.CompareTo(nb);
                        }
                        else
                        {
                            cmp = string.Compare(ta, tb, StringComparison.OrdinalIgnoreCase);
                        }
                        if (cmp != 0) return sk.Descending ? -cmp : cmp;
                    }
                    return 0;
                });
            }

            totalsMap = new Dictionary<string, (double, int, bool, bool)>(allCols.Count, StringComparer.Ordinal);
            for (int c = 0; c < allCols.Count; c++)
            {
                var col = allCols[c];
                bool isNum = col.Numeric || col.Type is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent;
                if (!isNum) continue;
                double sum = 0;
                int cnt = 0;
                bool isDollar = col.Type == DataGridColumnType.Currency;
                bool isPct = col.IsPercent || col.Type == DataGridColumnType.Percent;
                for (int i = 0; i < filtered.Count; i++)
                {
                    string raw = ReadCell(filtered[i], col.Key, edits);
                    if (!isDollar && raw.Contains('$')) isDollar = true;
                    if (!isPct && raw.Contains('%')) isPct = true;
                    if (TryParseNumeric(raw, out double nv))
                    {
                        sum += nv;
                        cnt++;
                    }
                }
                totalsMap[col.Key] = (sum, cnt, isDollar, isPct);
            }

            _cachedRows = allRows;
            _cachedCols = allCols;
            _cachedEdits = edits;
            _cachedColFilters = colFilters;
            _cachedDeleted = deleted;
            _cachedSorts = sorts;
            _cachedQuery = query;
            _cachedFiltered = filtered;
            _cachedTotals = totalsMap;
        }

        // Optional pagination fallback when caller explicitly sets PageSize > 0
        List<DataGridRow> activeRows = filtered;
        int startIdx = 0;
        int totalPages = 1;
        int currentPage = 1;
        if (PageSize > 0)
        {
            totalPages = Math.Max(1, (filtered.Count + PageSize - 1) / PageSize);
            currentPage = Math.Clamp(_page.Value, 1, totalPages);
            startIdx = (currentPage - 1) * PageSize;
            int endIdx = Math.Min(filtered.Count, startIdx + PageSize);
            activeRows = filtered.GetRange(startIdx, Math.Max(0, endIdx - startIdx));
        }

        // Memoized display list (flat or grouped by groupByCol) — avoids ~400KB LOH List<DisplayItem>(10_000) allocation per scroll/interaction!
        GetOrBuildDisplayItems(activeRows, startIdx, groupByCol, collapsedGroups, edits, hiddenCols, visibleCols, out var displayItems, out var groupSubtotals);

        float rowH = density switch
        {
            DataGridDensity.Compact => 32f,
            DataGridDensity.Comfortable => 48f,
            _ => 40f,
        };
        float gutterW = Selectable ? 48f : 0f;
        float totalColW = gutterW;
        for (int c = 0; c < visibleCols.Count; c++) totalColW += GetColWidth(visibleCols[c], colWidths);

        // Compute virtualized visible window (only visible rows + 6 overscan above/below -> instant 10,000 rows!)
        float viewH = MathF.Max(160f, MaxHeight);
        int totalDisplay = displayItems.Count;
        bool virtualize = PageSize <= 0 && totalDisplay > 30;
        bool useRecycledSlots = virtualize && string.IsNullOrEmpty(groupByCol);
        float scrollTop = useRecycledSlots ? _lastScrollTop : stateScrollTop;
        int visStart = virtualize ? Math.Max(0, (int)MathF.Floor(scrollTop / rowH) - 6) : 0;
        int visEnd = virtualize ? Math.Min(totalDisplay, (int)MathF.Ceiling((scrollTop + viewH) / rowH) + 6) : totalDisplay;

        // Selection & axis-locked fill range bounds
        GetBounds(anchor, extent, out int selMinR, out int selMaxR, out int selMinC, out int selMaxC);
        bool hasFillPreview = _draggingFill && fillExtent.HasValue && selMinR >= 0;
        int fillMinR = selMinR, fillMaxR = selMaxR, fillMinC = selMinC, fillMaxC = selMaxC;
        if (hasFillPreview)
        {
            ComputeAxisLockedFillBounds(selMinR, selMaxR, selMinC, selMaxC, fillExtent!.Value,
                out fillMinR, out fillMaxR, out fillMinC, out fillMaxC);
            hasFillPreview = !(fillMinR == selMinR && fillMaxR == selMaxR && fillMinC == selMinC && fillMaxC == selMaxC);
        }

        // Exact rendered column metrics for pixel-perfect spring overlays & continuous pointer drag hit-testing
        float bodyMeasuredW = _bodyRef.Current is { } bodyEl && bodyEl.BoundingRect.Width > 0f
            ? MathF.Max(totalColW, bodyEl.BoundingRect.Width)
            : totalColW;
        float dataAvailW = MathF.Max(1f, bodyMeasuredW - gutterW);
        float weightSum = MathF.Max(1f, totalColW - gutterW);
        if (_renderedColLefts.Length != visibleCols.Count)
        {
            _renderedColLefts = new float[visibleCols.Count];
            _renderedColWidths = new float[visibleCols.Count];
        }
        float colCursorX = gutterW;
        for (int c = 0; c < visibleCols.Count; c++)
        {
            float rw = dataAvailW * (GetColWidth(visibleCols[c], colWidths) / weightSum);
            _renderedColLefts[c] = colCursorX;
            _renderedColWidths[c] = rw;
            colCursorX += rw;
        }
        _renderedRowH = rowH;
        _renderedDisplayCount = totalDisplay;
        _lastDisplayItems = displayItems;

        // Update spring overlay targets (selection rect, active cell outline, dashed fill-handle preview)
        var motion = ArcThemeManager.Peek().MotionLevel;
        bool reducedMotion = motion != ArcMotionLevel.Full;
        bool snapOverlay = reducedMotion || _snapNextOverlay;
        _snapNextOverlay = false;
        bool needAnim = false;

        if (selMinR >= 0 && selMinC >= 0 && selMaxC < visibleCols.Count && totalDisplay > 0)
        {
            int cMinR = Math.Clamp(selMinR, 0, totalDisplay - 1);
            int cMaxR = Math.Clamp(selMaxR, 0, totalDisplay - 1);
            bool leftPinned = pinnedCols.Contains(visibleCols[selMinC].Key);
            bool rightPinned = pinnedCols.Contains(visibleCols[selMaxC].Key);
            _lastSelMinR = cMinR;
            _lastSelMaxR = cMaxR;
            _lastSelMinC = selMinC;
            _lastSelMaxC = selMaxC;
            _lastSelLeftPinned = leftPinned;
            _lastSelRightPinned = rightPinned;
            double sx = _renderedColLefts[selMinC] + (leftPinned ? _scrollLeft : 0.0);
            double sy = cMinR * rowH;
            double rightX = _renderedColLefts[selMaxC] + _renderedColWidths[selMaxC] + (rightPinned ? _scrollLeft : 0.0);
            double sw = Math.Max(4.0, rightX - sx);
            double sh = (cMaxR - cMinR + 1) * rowH;
            needAnim |= _selRect.SetTarget(sx, sy, sw, sh, snapOverlay);
        }
        else
        {
            _lastSelMinR = _lastSelMaxR = _lastSelMinC = _lastSelMaxC = -1;
            _selRect.Clear();
        }

        if (anchor.HasValue && anchor.Value.ColIdx >= 0 && anchor.Value.ColIdx < visibleCols.Count && totalDisplay > 0)
        {
            int aR = Math.Clamp(anchor.Value.RowIdx, 0, totalDisplay - 1);
            int aC = anchor.Value.ColIdx;
            bool actPinned = pinnedCols.Contains(visibleCols[aC].Key);
            _lastActR = aR;
            _lastActC = aC;
            _lastActPinned = actPinned;
            double ax = _renderedColLefts[aC] + (actPinned ? _scrollLeft : 0.0);
            needAnim |= _actRect.SetTarget(ax, aR * rowH, _renderedColWidths[aC], rowH, snapOverlay);
        }
        else
        {
            _lastActR = _lastActC = -1;
            _actRect.Clear();
        }

        if (hasFillPreview && fillMinC >= 0 && fillMaxC < visibleCols.Count && totalDisplay > 0)
        {
            int fMinR = Math.Clamp(fillMinR, 0, totalDisplay - 1);
            int fMaxR = Math.Clamp(fillMaxR, 0, totalDisplay - 1);
            double fx = _renderedColLefts[fillMinC];
            double fy = fMinR * rowH;
            double fw = (_renderedColLefts[fillMaxC] + _renderedColWidths[fillMaxC]) - fx;
            double fh = (fMaxR - fMinR + 1) * rowH;
            if (!_fillRect.Active && _selRect.Active)
            {
                // Start fill preview seamlessly from the current selection box!
                _fillRect.SetTarget(_selRect.X, _selRect.Y, _selRect.W, _selRect.H, snap: true);
            }
            needAnim |= _fillRect.SetTarget(fx, fy, fw, fh, snapOverlay);
        }
        else
        {
            _fillRect.Clear();
        }

        if (needAnim)
        {
            EnsureAnimLoop();
        }

        // 1. Clean single-row Ghost Toolbar inside the card (matching official uiarc.dev #图1/#图2!)
        var searchInput = new UIInput
        {
            Value = _query.Value,
            Placeholder = SearchPlaceholder,
            Class = "h-8 flex-1 min-w-0 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                _query.Value = e.Value;
                _page.Value = 1;
                _lastScrollTop = 0f;
                _forceResetSlots = true;
                _scrollTop.Value = 0f;
            },
        };
        searchInput.Attributes["aria-label"] = "Search " + (Title ?? "data grid");

        var searchBox = new Div
        {
            Class = "flex h-8 w-[196px] items-center gap-2 overflow-hidden rounded-control border border-border-subtle bg-surface-muted/45 px-2.5 focus-within:border-border-strong focus-within:bg-surface transition-colors",
            Children =
            [
                AdvChartParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0 pointer-events-none"),
                searchInput,
            ],
        };

        var undoBtn = new UIButton
        {
            Disabled = _undoStack.Count == 0,
            Class = "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent text-muted arc-press-96 hover:bg-surface-muted hover:text-foreground disabled:opacity-30 transition-colors cursor-pointer outline-none",
            OnClick = _ => Undo(),
            Children = [AdvChartParts.Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none")],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["aria-label"] = "Undo";
        undoBtn.Attributes["data-slot"] = "arc-datagrid-undo";

        var redoBtn = new UIButton
        {
            Disabled = _redoStack.Count == 0,
            Class = "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent text-muted arc-press-96 hover:bg-surface-muted hover:text-foreground disabled:opacity-30 transition-colors cursor-pointer outline-none",
            OnClick = _ => Redo(),
            Children = [AdvChartParts.Glyph(ArcIcons.RotateCw, "size-3.5 pointer-events-none")],
        };
        redoBtn.Attributes["type"] = "button";
        redoBtn.Attributes["aria-label"] = "Redo";

        var filterBtn = new UIButton
        {
            Class = AdvChartParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium arc-press-96 hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                filterRowOpen || colFilters.Count > 0 ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary"),
            OnClick = _ => _filterRowOpen.Value = !_filterRowOpen.Peek(),
            Children =
            [
                AdvChartParts.Glyph(ArcIcons.ListFilter, "size-3.5 pointer-events-none"),
                new UIText(colFilters.Count > 0 ? $"Filter ({colFilters.Count})" : "Filter"),
            ],
        };
        filterBtn.Attributes["type"] = "button";
        filterBtn.Attributes["data-slot"] = "arc-datagrid-filter-toggle";

        var colsBtn = new UIButton
        {
            Class = AdvChartParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium arc-press-96 hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                colsMenuOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary"),
            OnClick = _ => _columnsMenuOpen.Value = !_columnsMenuOpen.Peek(),
            Children =
            [
                AdvChartParts.Glyph(ArcIcons.Columns2, "size-3.5 pointer-events-none"),
                new UIText("Columns"),
            ],
        };
        colsBtn.Attributes["type"] = "button";
        colsBtn.Attributes["data-slot"] = "arc-datagrid-columns-trigger";

        string densityLbl = density switch
        {
            DataGridDensity.Compact => "Compact",
            DataGridDensity.Comfortable => "Comfortable",
            _ => "Standard",
        };
        var densityBtn = new UIButton
        {
            Class = "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent text-secondary arc-press-96 hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => CycleDensity(),
            Children =
            [
                AdvChartParts.Glyph(ArcIcons.Rows2, "size-3.5 pointer-events-none"),
                new Span(densityLbl) { Class = "sr-only" },
            ],
        };
        densityBtn.Attributes["type"] = "button";
        densityBtn.Attributes["aria-label"] = "Row density: " + densityLbl;
        densityBtn.Attributes["data-slot"] = "arc-datagrid-density";
        densityBtn.Attributes["data-density"] = densityLbl;

        var exportAllBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-control border-0 bg-transparent px-2.5 text-xs font-medium text-secondary arc-press-96 hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ =>
            {
                OnBulkExport?.Invoke(filtered);
                CopyCheckedRows(filtered, visibleCols, null, edits, limit: 200);
                _statusMessage.Value = $"Exported {filtered.Count:N0} rows (TSV copied)";
            },
            Children =
            [
                AdvChartParts.Glyph(ArcIcons.Download, "size-3.5 pointer-events-none"),
                new UIText("Export"),
            ],
        };
        exportAllBtn.Attributes["type"] = "button";

        var leftTools = new NodeList { searchBox };
        leftTools.Add(new Div
        {
            Class = "inline-flex items-center gap-1 text-xs text-muted tabular-nums pl-1",
            Children =
            [
                new ArcRollingDigits { Text = filtered.Count.ToString("N0", CultureInfo.InvariantCulture) },
                new UIText("rows"),
            ],
        });
        if (!string.IsNullOrEmpty(groupByCol))
        {
            var ungroupBtn = new UIButton($"Grouped: {groupByCol} ×")
            {
                Class = "h-6 rounded-pill border border-accent/35 bg-accent-subtle px-2 text-[11px] font-medium text-accent cursor-pointer",
                OnClick = _ => _groupByCol.Value = null,
            };
            ungroupBtn.Attributes["type"] = "button";
            leftTools.Add(ungroupBtn);
        }

        var topBar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-3 py-2",
            Children =
            [
                new Div { Class = "flex items-center gap-2", Children = leftTools },
                new Div { Class = "flex items-center gap-0.5", Children = [undoBtn, redoBtn, filterBtn, colsBtn, densityBtn, exportAllBtn] },
            ],
        };

        var rootChildren = new NodeList { topBar };

        if (Selectable && selected.Count > 0)
        {
            var copyRowsBtn = new UIButton("Copy")
            {
                Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted cursor-pointer",
                OnClick = _ => CopyCheckedRows(allRows, visibleCols, selected, edits),
            };
            copyRowsBtn.Attributes["type"] = "button";

            var exportBtn = new UIButton("Export selected")
            {
                Class = "h-7 rounded-pill bg-foreground px-3 text-xs font-medium text-background arc-press-97 hover:opacity-90 cursor-pointer",
                OnClick = _ =>
                {
                    var picked = new List<DataGridRow>();
                    for (int i = 0; i < allRows.Count; i++)
                    {
                        if (selected.Contains(allRows[i].Id) && !deleted.Contains(allRows[i].Id)) picked.Add(allRows[i]);
                    }
                    OnBulkExport?.Invoke(picked);
                    _statusMessage.Value = $"Exported {picked.Count} rows";
                },
            };
            exportBtn.Attributes["type"] = "button";

            var deleteBtn = new UIButton("Delete")
            {
                Class = "h-7 rounded-pill border border-danger/35 bg-danger-subtle px-2.5 text-xs font-medium text-danger arc-press-96 hover:opacity-90 cursor-pointer",
                OnClick = _ => DeleteSelectedRows(selected),
            };
            deleteBtn.Attributes["type"] = "button";

            var clearBtn = new UIButton("Clear")
            {
                Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal),
            };
            clearBtn.Attributes["type"] = "button";

            var bulkBar = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle bg-accent-subtle/60 px-3.5 py-2 animate-arc-menu-item-in",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-1.5 text-xs font-semibold tabular-nums text-foreground",
                        Children =
                        [
                            new ArcRollingDigits { Text = selected.Count.ToString("N0", CultureInfo.InvariantCulture) },
                            new UIText("selected"),
                        ],
                    },
                    new Div { Class = "flex flex-wrap items-center gap-1.5", Children = [copyRowsBtn, exportBtn, deleteBtn, clearBtn] },
                ],
            };
            bulkBar.Attributes["data-slot"] = "arc-datagrid-bulk-bar";
            rootChildren.Add(bulkBar);
        }

        // Optional Columns drawer
        if (colsMenuOpen)
        {
            var colChips = new NodeList(allCols.Count);
            for (int i = 0; i < allCols.Count; i++)
            {
                var col = allCols[i];
                bool vis = !hiddenCols.Contains(col.Key);
                var chip = new UIButton
                {
                    Key = col.Key,
                    Class = AdvChartParts.Cn(
                        "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium arc-press-96 transition-colors cursor-pointer",
                        vis
                            ? "border-control-on bg-control-on-subtle text-foreground"
                            : "border-border bg-surface text-muted hover:text-foreground"),
                    OnClick = _ => ToggleColumn(col.Key, allCols.Count),
                    Children =
                    [
                        AdvChartParts.Glyph(vis ? ArcIcons.Check : ArcIcons.Plus, "size-3 pointer-events-none"),
                        new UIText(col.Header),
                    ],
                };
                chip.Attributes["type"] = "button";
                chip.Attributes["data-slot"] = "arc-datagrid-column-chip";
                colChips.Add(chip);
            }

            rootChildren.Add(new Div
            {
                Class = "flex flex-wrap items-center gap-1.5 border-b border-border-subtle bg-surface-muted/45 px-3.5 py-2 animate-arc-menu-item-in",
                Children = colChips,
            });
        }

        // 2. Unified horizontally-aligned spreadsheet canvas (Header + Filter Row + Virtualized Rows + Totals)
        int selectedOnView = 0;
        int checkableCount = Math.Min(activeRows.Count, 200);
        for (int i = 0; i < checkableCount; i++)
        {
            if (selected.Contains(activeRows[i].Id)) selectedOnView++;
        }
        bool allChecked = checkableCount > 0 && selectedOnView == checkableCount;
        bool someChecked = selectedOnView > 0 && !allChecked;

        // Compute sticky left offsets for pinned columns using exact rendered widths
        var stickyLefts = new float[visibleCols.Count];
        float pinCursor = Selectable ? gutterW : 0f;
        int lastPinnedIdx = -1;
        for (int c = 0; c < visibleCols.Count; c++)
        {
            if (pinnedCols.Contains(visibleCols[c].Key))
            {
                stickyLefts[c] = pinCursor;
                pinCursor += _renderedColWidths[c];
                lastPinnedIdx = c;
            }
            else
            {
                stickyLefts[c] = -1f;
            }
        }
        _renderedStickyLefts = stickyLefts;

        var headerCells = new NodeList(visibleCols.Count + 1);
        if (Selectable)
        {
            headerCells.Add(new Div
            {
                Class = "sticky left-0 z-30 flex shrink-0 items-center justify-center bg-surface",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                Children =
                [
                    new Checkbox
                    {
                        Checked = allChecked,
                        Indeterminate = someChecked,
                        CheckedChanged = check => ToggleAllSelection(activeRows, check),
                    },
                ],
            });
        }

        for (int c = 0; c < visibleCols.Count; c++)
        {
            var col = visibleCols[c];
            float colW = GetColWidth(col, colWidths);
            int sortIdx = FindSortIndex(sorts, col.Key);
            bool isSorted = sortIdx >= 0;
            bool sortDesc = isSorted && sorts[sortIdx].Descending;
            bool isPinned = pinnedCols.Contains(col.Key);
            bool menuOpen = string.Equals(openColMenu, col.Key, StringComparison.Ordinal);

            string alignClass = col.Align switch
            {
                DataGridAlign.Right => "justify-end text-right",
                DataGridAlign.Center => "justify-center text-center",
                _ => "justify-start text-left",
            };

            var sortContent = new NodeList(3);
            var hdrLabel = new UIText(col.Header) { Class = "truncate" };
            if (col.Sortable)
            {
                string deg = sortDesc ? "180deg" : "0deg";
                string scale = isSorted ? "1" : "0.8";
                string glyphStyle = motion == ArcMotionLevel.Off
                    ? $"transform: rotate({deg}) scale({scale});"
                    : motion == ArcMotionLevel.Reduced
                        ? $"transform: rotate({deg}) scale({scale}); transition: opacity 120ms ease;"
                        : $"transform: rotate({deg}) scale({scale}); transition: transform 467ms var(--ease-arc-snappy), opacity 160ms var(--ease-arc-standard);";

                var sortGlyph = new Span
                {
                    Key = "__dg-sort-glyph",
                    Class = AdvChartParts.Cn(
                        "inline-flex size-3.5 shrink-0 items-center justify-center pointer-events-none",
                        isSorted
                            ? "opacity-100 text-foreground"
                            : "opacity-0 text-muted group-hover/hdr:opacity-35"),
                    Style = glyphStyle,
                    Children = [AdvChartParts.Glyph(ArcIcons.ArrowUp, "size-3 shrink-0 pointer-events-none")],
                };
                sortGlyph.Attributes["aria-hidden"] = "true";
                sortGlyph.Attributes["data-slot"] = "arc-datagrid-sort-icon";
                sortGlyph.Attributes["data-direction"] = !isSorted ? "none" : (sortDesc ? "desc" : "asc");

                if (col.Align == DataGridAlign.Right)
                {
                    if (isSorted && sorts.Count > 1)
                    {
                        sortContent.Add(new Span((sortIdx + 1).ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "rounded-pill bg-accent-subtle px-1 text-[9px] font-semibold text-accent tabular-nums",
                        });
                    }
                    sortContent.Add(sortGlyph);
                    sortContent.Add(hdrLabel);
                }
                else
                {
                    sortContent.Add(hdrLabel);
                    sortContent.Add(sortGlyph);
                    if (isSorted && sorts.Count > 1)
                    {
                        sortContent.Add(new Span((sortIdx + 1).ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "rounded-pill bg-accent-subtle px-1 text-[9px] font-semibold text-accent tabular-nums",
                        });
                    }
                }
            }
            else
            {
                sortContent.Add(hdrLabel);
            }

            var sortBtn = new UIButton
            {
                Class = AdvChartParts.Cn(
                    "flex flex-1 min-w-0 h-full items-center gap-1 border-0 bg-transparent px-3 text-xs font-medium transition-colors cursor-pointer outline-none",
                    alignClass,
                    isSorted ? "text-foreground" : "text-muted hover:text-foreground"),
                OnClick = e => { if (col.Sortable) CycleSort(col.Key, (e.Modifiers & KeyModifiers.Shift) != 0); },
                Children = sortContent,
            };
            sortBtn.Attributes["type"] = "button";
            sortBtn.Attributes["data-slot"] = "arc-datagrid-sort";
            sortBtn.Attributes["data-sort-dir"] = isSorted ? (sortDesc ? "desc" : "asc") : "none";

            var menuBtn = new UIButton("⋮")
            {
                Class = AdvChartParts.Cn(
                    "inline-flex size-6 shrink-0 items-center justify-center rounded-[5px] border-0 bg-transparent text-xs text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer transition-opacity",
                    menuOpen ? "opacity-100" : "opacity-0 group-hover/hdr:opacity-100"),
                OnClick = _ => _openColMenu.Value = menuOpen ? null : col.Key,
            };
            menuBtn.Attributes["type"] = "button";
            menuBtn.Attributes["aria-label"] = col.Header + " column options";

            // Drag handle on right edge to resize column width
            var resizer = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 w-1.5 cursor-col-resize hover:bg-accent/50 transition-colors",
                OnPointerDown = e => BeginResize(e, col.Key, colW),
                OnPointerMove = e => MoveResize(e, col),
                OnPointerUp = e => EndResize(e),
                OnPointerCancel = e => EndResize(e),
            };

            var hdrCellKids = new NodeList { sortBtn, menuBtn, resizer };
            if (menuOpen)
            {
                hdrCellKids.Add(BuildColumnOptionsMenu(col, isPinned, string.Equals(groupByCol, col.Key, StringComparison.Ordinal), allCols.Count));
            }

            bool isStickyPin = stickyLefts[c] >= 0f;
            bool colInRange = selMinC >= 0 && c >= selMinC && c <= selMaxC;
            var hdrCell = new Div
            {
                Key = col.Key,
                Class = AdvChartParts.Cn(
                    isStickyPin ? "group/hdr sticky z-20 flex h-9 min-w-0 items-center bg-surface pr-1" : "group/hdr relative flex h-9 min-w-0 items-center bg-surface pr-1",
                    c == lastPinnedIdx ? "border-r border-border" : null,
                    colInRange ? "text-foreground" : null),
                Style = isStickyPin
                    ? FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px; left: {stickyLefts[c]:0.##}px;")
                    : FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px;"),
                Children = hdrCellKids,
            };
            hdrCell.Attributes["data-col-key"] = col.Key;
            if (colInRange) hdrCell.Attributes["data-in-range"] = "true";
            headerCells.Add(hdrCell);
        }

        var stickyHeader = new Div
        {
            Class = "sticky top-0 z-20 flex w-full items-stretch border-b border-border bg-surface",
            Style = FormattableString.Invariant($"min-width: {totalColW:0}px;"),
            Children = headerCells,
        };

        var scrollContentChildren = new NodeList { stickyHeader };

        // Optional sticky filter row aligned pixel-for-pixel with columns
        if (filterRowOpen)
        {
            var filterCells = new NodeList(visibleCols.Count + 1);
            if (Selectable)
            {
                filterCells.Add(new Div
                {
                    Class = "sticky left-0 z-30 shrink-0 border-r border-border bg-surface",
                    Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                });
            }
            for (int c = 0; c < visibleCols.Count; c++)
            {
                var col = visibleCols[c];
                float colW = GetColWidth(col, colWidths);
                string fVal = colFilters.TryGetValue(col.Key, out var fv) ? fv : "";
                var fi = new UIInput
                {
                    Value = fVal,
                    Placeholder = IsNumericCol(col) ? ">100 or 10..50" : "Filter...",
                    Class = "h-7 w-full min-w-0 rounded-[5px] border border-border bg-surface px-2 text-[11px] text-foreground placeholder:text-muted outline-none focus-visible:border-accent",
                    OnInput = e => SetColumnFilter(col.Key, e.Value),
                };
                fi.Attributes["aria-label"] = "Filter " + col.Header;
                bool isStickyPin = stickyLefts[c] >= 0f;
                filterCells.Add(new Div
                {
                    Key = "flt-" + col.Key,
                    Class = AdvChartParts.Cn(
                        isStickyPin ? "sticky z-20 flex min-w-0 items-center bg-surface px-1.5 py-1" : "flex min-w-0 items-center px-1.5 py-1",
                        c == lastPinnedIdx ? "border-r border-border" : "border-r border-border-subtle last:border-r-0"),
                    Style = isStickyPin
                        ? FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px; left: {stickyLefts[c]:0.##}px;")
                        : FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px;"),
                    Children = [fi],
                });
            }
            scrollContentChildren.Add(new Div
            {
                Class = "sticky top-9 z-[19] flex w-full items-stretch border-b border-border-subtle bg-surface",
                Style = FormattableString.Invariant($"min-width: {totalColW:0}px;"),
                Children = filterCells,
            });
        }

        // Virtualized body
        if (totalDisplay == 0)
        {
            scrollContentChildren.Add(new Div
            {
                Class = "flex h-36 items-center justify-center gap-2 text-xs text-muted",
                Children =
                [
                    new UIText("No rows match"),
                    colFilters.Count > 0 || query.Length > 0
                        ? new UIButton("Clear filters")
                        {
                            Class = "h-6 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground cursor-pointer",
                            OnClick = _ =>
                            {
                                _query.Value = "";
                                _colFilters.Value = new Dictionary<string, string>(StringComparer.Ordinal);
                            },
                        }
                        : new Span(""),
                ],
            });
        }
        else if (useRecycledSlots)
        {
            _flipAnimator.Cancel();
            SyncRecycledSlotsForBuild(
                displayItems, visibleCols, edits, selected, selMinR, selMaxR,
                scrollTop, viewH, rowH, editingCell);
            int bodyVersion = PrepareRecycledBodyComponent(
                displayItems, visibleCols, colWidths, stickyLefts, lastPinnedIdx,
                edits, selected, editingCell, editDraft, editInvalid, flashedKeys,
                selMinR, selMaxR, rowH);
            var bodyNodes = new NodeList(5)
            {
                new DataGridRecycledRows
                {
                    Key = "__arc-dg-recycled-rows",
                    Owner = this,
                    BodyVersion = bodyVersion,
                },
            };

            // Floating spring-animated selection & fill-handle overlay layers (imperative 60Hz updates -> zero per-frame VDOM rebuilds)
            ClearOverlayStyleOverrides();
            if (_fillRect.Active && hasFillPreview)
            {
                var fillOverlay = new Div
                {
                    Key = "__arc-fill-rect",
                    Ref = _fillOverlayRef,
                    Class = "pointer-events-none absolute top-0 left-0 z-[24] rounded-[2px] border-[1.5px] border-dashed border-accent bg-accent-subtle/35",
                    Style = FormattableString.Invariant($"transform: translate3d({_fillRect.X:0.##}px, {_fillRect.Y:0.##}px, 0); width: {_fillRect.W:0.##}px; height: {_fillRect.H:0.##}px;"),
                };
                fillOverlay.Attributes["data-slot"] = "arc-datagrid-fill-rect";
                bodyNodes.Add(fillOverlay);
            }

            if (_selRect.Active && selMinR >= 0 && selMinC >= 0 && selMaxC < visibleCols.Count)
            {
                var selOverlay = new Div
                {
                    Key = "__arc-sel-rect",
                    Ref = _selOverlayRef,
                    Class = "pointer-events-none absolute top-0 left-0 z-[25] rounded-[2px] border border-accent bg-accent-subtle/20",
                    Style = FormattableString.Invariant($"transform: translate3d({_selRect.X:0.##}px, {_selRect.Y:0.##}px, 0); width: {_selRect.W:0.##}px; height: {_selRect.H:0.##}px;"),
                };
                selOverlay.Attributes["data-slot"] = "arc-datagrid-selection-rect";
                bodyNodes.Add(selOverlay);
            }

            if (_actRect.Active && anchor.HasValue && !editingCell.HasValue)
            {
                var actOverlay = new Div
                {
                    Key = "__arc-act-rect",
                    Ref = _actOverlayRef,
                    Class = "pointer-events-none absolute top-0 left-0 z-[26] rounded-[2px] border-2 border-accent",
                    Style = FormattableString.Invariant($"transform: translate3d({_actRect.X:0.##}px, {_actRect.Y:0.##}px, 0); width: {_actRect.W:0.##}px; height: {_actRect.H:0.##}px;"),
                };
                actOverlay.Attributes["data-slot"] = "arc-datagrid-active-rect";
                bodyNodes.Add(actOverlay);
            }

            // Fill handle mounted as a direct interactive sibling (never inside pointer-events-none!)
            if (_selRect.Active && selMinR >= 0 && selMinC >= 0 && selMaxC < visibleCols.Count && !editingCell.HasValue && visibleCols[selMaxC].Editable)
            {
                double hx = _selRect.X + _selRect.W - 8.0;
                double hy = _selRect.Y + _selRect.H - 8.0;
                var fillHandle = new Div
                {
                    Key = "__arc-fill-handle",
                    Ref = _fillHandleRef,
                    Class = "absolute z-[28] flex size-[16px] items-center justify-center cursor-crosshair",
                    Style = FormattableString.Invariant($"left: {hx:0.##}px; top: {hy:0.##}px;"),
                    OnPointerDown = e => BeginFillDrag(e, selMaxR, selMaxC),
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none size-[8px] rounded-[2px] border-[1.5px] border-surface bg-accent shadow-sm",
                        },
                    ],
                };
                fillHandle.Attributes["data-slot"] = "arc-datagrid-fill-handle";
                bodyNodes.Add(fillHandle);
            }

            scrollContentChildren.Add(new Div
            {
                Ref = _bodyRef,
                Class = editingCell.HasValue ? "relative z-40 w-full" : "relative z-0 w-full",
                Style = FormattableString.Invariant($"height: {totalDisplay * rowH:0}px; min-width: {totalColW:0}px;"),
                OnPointerMove = e => HandleBodyPointerMove(e),
                OnPointerUp = e => FinishPointerInteractions(e, displayItems, visibleCols, edits),
                OnPointerCancel = e => FinishPointerInteractions(e, displayItems, visibleCols, edits),
                Children = bodyNodes,
            });
        }
        else
        {
            _flipAnimator.BeginBuild(isAbsolutePositioned: virtualize);
            var bodyNodes = new NodeList(Math.Max(1, visEnd - visStart));
            for (int idx = visStart; idx < visEnd; idx++)
            {
                var item = displayItems[idx];
                float topPx = idx * rowH;

                if (item.IsGroup)
                {
                    string gk = item.GroupKey!;
                    bool collapsed = collapsedGroups.Contains(gk);
                    var gCells = new NodeList(visibleCols.Count + 1);
                    if (Selectable)
                    {
                        gCells.Add(new Div
                        {
                            Class = "sticky left-0 z-10 flex shrink-0 items-center justify-center border-r border-border bg-surface-muted",
                            Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                        });
                    }

                    for (int c = 0; c < visibleCols.Count; c++)
                    {
                        var col = visibleCols[c];
                        float colW = GetColWidth(col, colWidths);
                        Node cellBody;
                        if (c == 0)
                        {
                            var toggleBtn = new UIButton
                            {
                                Class = "inline-flex items-center gap-1.5 border-0 bg-transparent p-0 text-xs font-semibold text-foreground cursor-pointer",
                                OnClick = _ => ToggleGroupCollapse(gk),
                                Children =
                                [
                                    AdvChartParts.Glyph(collapsed ? ArcIcons.ChevronRight : ArcIcons.ChevronDown, "size-3.5 text-muted"),
                                    new UIText(item.GroupLabel ?? ""),
                                    new Span(item.GroupCount.ToString("N0", CultureInfo.InvariantCulture))
                                    {
                                        Class = "rounded-pill bg-surface px-1.5 py-0.5 text-[10px] font-medium tabular-nums text-muted",
                                    },
                                ],
                            };
                            toggleBtn.Attributes["type"] = "button";
                            cellBody = toggleBtn;
                        }
                        else if (IsNumericCol(col) && groupSubtotals is not null && groupSubtotals[gk].TryGetValue(col.Key, out var sub))
                        {
                            bool isPct = col.IsPercent || col.Type == DataGridColumnType.Percent;
                            bool isDollar = col.Type == DataGridColumnType.Currency;
                            string subTxt = isPct && sub.Count > 0
                                ? FormattableString.Invariant($"{sub.Sum / sub.Count:0.1}%")
                                : isDollar
                                    ? FormattableString.Invariant($"${sub.Sum:N0}")
                                    : FormattableString.Invariant($"{sub.Sum:N0}");
                            cellBody = new UIText(subTxt) { Class = "text-xs font-semibold tabular-nums text-secondary" };
                        }
                        else
                        {
                            cellBody = new Span("");
                        }

                        string alignClass = col.Align == DataGridAlign.Right ? "justify-end text-right" : "justify-start text-left";
                        gCells.Add(new Div
                        {
                            Key = "gc-" + col.Key,
                            Class = AdvChartParts.Cn("flex min-w-0 items-center overflow-hidden border-r border-border-subtle last:border-r-0 px-2.5", alignClass),
                            Style = FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px;"),
                            Children = [cellBody],
                        });
                    }

                    var grpEl = new Div
                    {
                        Key = "grp-" + gk,
                        Class = virtualize
                            ? "absolute inset-x-0 top-0 flex w-full items-stretch border-b border-border-subtle bg-surface-muted/55"
                            : "flex w-full items-stretch border-b border-border-subtle bg-surface-muted/55",
                        Style = virtualize
                            ? FormattableString.Invariant($"height: {rowH:0}px; transform: translateY({topPx:0}px);")
                            : FormattableString.Invariant($"height: {rowH:0}px;"),
                        Children = gCells,
                    };
                    grpEl.Attributes["data-slot"] = "arc-datagrid-group-row";
                    bodyNodes.Add(grpEl);
                    continue;
                }

                var row = item.Row!;
                int rowIdx = idx;
                bool isSel = selected.Contains(row.Id);
                bool rowInRange = selMinR >= 0 && rowIdx >= selMinR && rowIdx <= selMaxR;
                var rowCells = new NodeList(visibleCols.Count + 1);

                if (Selectable)
                {
                    bool alwaysShowCheck = !ShowRowNumbers || selected.Count > 0 || isSel;
                    var gutterKids = new NodeList();
                    if (ShowRowNumbers)
                    {
                        gutterKids.Add(new Span(item.RowNumber.ToString(CultureInfo.InvariantCulture))
                        {
                            Class = AdvChartParts.Cn(
                                "text-[11px] tabular-nums select-none transition-opacity",
                                alwaysShowCheck ? "opacity-0" : "group-hover/row:opacity-0",
                                rowInRange ? "font-medium text-foreground" : "text-muted"),
                        });
                    }
                    gutterKids.Add(new Div
                    {
                        Class = AdvChartParts.Cn(
                            "absolute inset-0 flex items-center justify-center transition-opacity",
                            alwaysShowCheck ? "opacity-100" : "opacity-0 group-hover/row:opacity-100"),
                        Children =
                        [
                            new Checkbox
                            {
                                Checked = isSel,
                                CheckedChanged = check => ToggleRowSelection(row.Id, check),
                            },
                        ],
                    });

                    var gutterCell = new Div
                    {
                        Class = AdvChartParts.Cn(
                            "sticky left-0 z-10 flex shrink-0 items-center justify-center cursor-pointer transition-colors",
                            isSel ? "bg-accent-subtle/35" : "bg-surface"),
                        Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                        OnPointerDown = e => BeginRowGutterDrag(e, rowIdx, visibleCols.Count),
                        Children = gutterKids,
                    };
                    if (rowInRange) gutterCell.Attributes["data-in-range"] = "true";
                    rowCells.Add(gutterCell);
                }

                for (int c = 0; c < visibleCols.Count; c++)
                {
                    int colIdx = c;
                    var col = visibleCols[c];
                    float colW = GetColWidth(col, colWidths);
                    string val = ReadCell(row, col.Key, edits);
                    bool isEditing = editingCell.HasValue
                        && string.Equals(editingCell.Value.RowId, row.Id, StringComparison.Ordinal)
                        && string.Equals(editingCell.Value.ColKey, col.Key, StringComparison.Ordinal);
                    bool isFlashed = flashedKeys.Contains(row.Id + ":" + col.Key);

                    string alignClass = col.Align switch
                    {
                        DataGridAlign.Right => "justify-end text-right",
                        DataGridAlign.Center => "justify-center text-center",
                        _ => "justify-start text-left",
                    };

                    Node content;
                    if (isEditing && col.Type == DataGridColumnType.Select && col.Options is { Count: > 0 } opts)
                    {
                        var optBtns = new NodeList(opts.Count);
                        for (int oi = 0; oi < opts.Count; oi++)
                        {
                            string opt = opts[oi];
                            var ob = new UIButton(opt)
                            {
                                Key = opt,
                                Class = AdvChartParts.Cn(
                                    "flex w-full items-center justify-start rounded-[5px] border-0 px-2 py-1 text-left text-xs cursor-pointer",
                                    string.Equals(opt, val, StringComparison.OrdinalIgnoreCase)
                                        ? "bg-accent-subtle text-accent font-medium"
                                        : "bg-transparent text-foreground hover:bg-surface-muted"),
                                OnPointerDown = e => e.StopPropagation(),
                                OnClick = _ => CommitDirectValue(row, col, val, opt),
                            };
                            ob.Attributes["type"] = "button";
                            optBtns.Add(ob);
                        }
                        content = new Div
                        {
                            Class = "absolute top-full left-0 z-40 mt-0.5 flex min-w-[136px] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating animate-arc-menu-in",
                            OnPointerDown = e => e.StopPropagation(),
                            Children = optBtns,
                        };
                    }
                    else if (isEditing)
                    {
                        var editor = new UIInput
                        {
                            Value = editDraft,
                            Class = AdvChartParts.Cn(
                                "h-7 w-full min-w-0 rounded-[4px] border bg-surface px-1.5 text-xs text-foreground outline-none",
                                editInvalid ? "border-danger arc-grid-shake" : "border-accent",
                                col.Align == DataGridAlign.Right ? "text-right tabular-nums" : null),
                            OnInput = e =>
                            {
                                _editDraft.Value = e.Value;
                                _editInvalid.Value = false;
                            },
                            OnSubmit = _ => CommitEdit(row, col, val),
                            OnKeyDown = e =>
                            {
                                if (e.Key == "Escape")
                                {
                                    _editingCell.Value = null;
                                    _editInvalid.Value = false;
                                }
                            },
                        };
                        editor.Attributes["aria-label"] = $"Edit {col.Header}";
                        content = editor;
                    }
                    else if (col.IsBadge)
                    {
                        content = BuildStatusBadge(val);
                    }
                    else
                    {
                        content = new UIText(val)
                        {
                            Class = AdvChartParts.Cn(
                                "truncate text-xs",
                                c == 0 ? "font-medium text-foreground" : "text-secondary",
                                IsNumericCol(col) ? "tabular-nums font-medium text-foreground" : null),
                        };
                    }

                    Node cellInner = (isEditing && col.Type == DataGridColumnType.Select)
                        ? content
                        : new Div
                        {
                            Class = AdvChartParts.Cn("flex w-full min-w-0 items-center overflow-hidden", alignClass),
                            Children = [content],
                        };

                    bool isStickyPin = stickyLefts[c] >= 0f;
                    var cellDiv = new Div
                    {
                        Key = col.Key,
                        Class = AdvChartParts.Cn(
                            isStickyPin
                                ? "sticky z-10 flex min-w-0 items-center bg-surface px-3 cursor-cell select-none"
                                : "relative flex min-w-0 items-center px-3 cursor-cell select-none",
                            c == lastPinnedIdx ? "border-r border-border" : null,
                            alignClass,
                            isFlashed ? "arc-grid-cell-flash" : (isEditing ? "z-30 bg-surface" : null)),
                        Style = isStickyPin
                            ? FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px; left: {stickyLefts[c]:0.##}px;")
                            : FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px;"),
                        OnPointerDown = e => HandleCellPointerDown(e, row, col, rowIdx, colIdx, val),
                        OnPointerEnter = _ => HandleCellPointerEnter(rowIdx, colIdx),
                        Children = [cellInner],
                    };
                    cellDiv.Attributes["data-slot"] = "arc-datagrid-cell";
                    cellDiv.Attributes["data-col-key"] = col.Key;
                    rowCells.Add(cellDiv);
                }

                _flipAnimator.RegisterRow(row.Id, topPx);

                string rowStyle = virtualize
                    ? FormattableString.Invariant($"height: {rowH:0}px; transform: translateY({topPx:0.##}px);")
                    : FormattableString.Invariant($"height: {rowH:0}px;");

                bool isEditingRow = editingCell.HasValue && string.Equals(editingCell.Value.RowId, row.Id, StringComparison.Ordinal);
                var rowEl = new Div
                {
                    Key = row.Id,
                    Ref = _flipAnimator.GetRowRef(row.Id),
                    Class = AdvChartParts.Cn(
                        virtualize
                            ? "group/row arc-grid-row absolute inset-x-0 top-0 flex items-stretch border-b border-border-subtle"
                            : "group/row arc-grid-row flex items-stretch border-b border-border-subtle last:border-b-0",
                        isEditingRow ? (virtualize ? "z-40" : "relative z-40") : null,
                        isSel ? "bg-accent-subtle/35" : "hover:bg-surface-muted/35"),
                    Style = rowStyle,
                    OnClick = _ => OnRowClick?.Invoke(row),
                    Children = rowCells,
                };
                rowEl.Attributes["data-slot"] = "arc-datagrid-row";
                rowEl.Attributes["data-selected"] = isSel ? "true" : "false";
                bodyNodes.Add(rowEl);
            }

            _flipAnimator.EndBuild(Root, _bodyRef.Current, motion);

            // Floating spring-animated selection & fill-handle overlay layers (imperative 60Hz updates -> zero per-frame VDOM rebuilds)
            ClearOverlayStyleOverrides();
            if (_fillRect.Active && hasFillPreview)
            {
                var fillOverlay = new Div
                {
                    Key = "__arc-fill-rect",
                    Ref = _fillOverlayRef,
                    Class = "pointer-events-none absolute top-0 left-0 z-[24] rounded-[2px] border-[1.5px] border-dashed border-accent bg-accent-subtle/35",
                    Style = FormattableString.Invariant($"transform: translate3d({_fillRect.X:0.##}px, {_fillRect.Y:0.##}px, 0); width: {_fillRect.W:0.##}px; height: {_fillRect.H:0.##}px;"),
                };
                fillOverlay.Attributes["data-slot"] = "arc-datagrid-fill-rect";
                bodyNodes.Add(fillOverlay);
            }

            if (_selRect.Active && selMinR >= 0 && selMinC >= 0 && selMaxC < visibleCols.Count)
            {
                var selOverlay = new Div
                {
                    Key = "__arc-sel-rect",
                    Ref = _selOverlayRef,
                    Class = "pointer-events-none absolute top-0 left-0 z-[25] rounded-[2px] border border-accent bg-accent-subtle/20",
                    Style = FormattableString.Invariant($"transform: translate3d({_selRect.X:0.##}px, {_selRect.Y:0.##}px, 0); width: {_selRect.W:0.##}px; height: {_selRect.H:0.##}px;"),
                };
                selOverlay.Attributes["data-slot"] = "arc-datagrid-selection-rect";
                bodyNodes.Add(selOverlay);
            }

            if (_actRect.Active && anchor.HasValue && !editingCell.HasValue)
            {
                var actOverlay = new Div
                {
                    Key = "__arc-act-rect",
                    Ref = _actOverlayRef,
                    Class = "pointer-events-none absolute top-0 left-0 z-[26] rounded-[2px] border-2 border-accent",
                    Style = FormattableString.Invariant($"transform: translate3d({_actRect.X:0.##}px, {_actRect.Y:0.##}px, 0); width: {_actRect.W:0.##}px; height: {_actRect.H:0.##}px;"),
                };
                actOverlay.Attributes["data-slot"] = "arc-datagrid-active-rect";
                bodyNodes.Add(actOverlay);
            }

            // Fill handle mounted as a direct interactive sibling (never inside pointer-events-none!)
            if (_selRect.Active && selMinR >= 0 && selMinC >= 0 && selMaxC < visibleCols.Count && !editingCell.HasValue && visibleCols[selMaxC].Editable)
            {
                double hx = _selRect.X + _selRect.W - 8.0;
                double hy = _selRect.Y + _selRect.H - 8.0;
                var fillHandle = new Div
                {
                    Key = "__arc-fill-handle",
                    Ref = _fillHandleRef,
                    Class = "absolute z-[28] flex size-[16px] items-center justify-center cursor-crosshair",
                    Style = FormattableString.Invariant($"left: {hx:0.##}px; top: {hy:0.##}px;"),
                    OnPointerDown = e => BeginFillDrag(e, selMaxR, selMaxC),
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none size-[8px] rounded-[2px] border-[1.5px] border-surface bg-accent shadow-sm",
                        },
                    ],
                };
                fillHandle.Attributes["data-slot"] = "arc-datagrid-fill-handle";
                bodyNodes.Add(fillHandle);
            }

            scrollContentChildren.Add(new Div
            {
                Ref = _bodyRef,
                Class = editingCell.HasValue
                    ? (virtualize ? "relative z-40 w-full" : "relative z-40 flex w-full flex-col")
                    : (virtualize ? "relative z-0 w-full" : "relative z-0 flex w-full flex-col"),
                Style = virtualize
                    ? FormattableString.Invariant($"height: {totalDisplay * rowH:0}px; min-width: {totalColW:0}px;")
                    : FormattableString.Invariant($"min-width: {totalColW:0}px;"),
                OnPointerMove = e => HandleBodyPointerMove(e),
                OnPointerUp = e => FinishPointerInteractions(e, displayItems, visibleCols, edits),
                OnPointerCancel = e => FinishPointerInteractions(e, displayItems, visibleCols, edits),
                Children = bodyNodes,
            });
        }

        // Sticky Totals footer row aligned strictly with column widths
        if (ShowTotals && filtered.Count > 0)
        {
            var totalCells = new NodeList(visibleCols.Count + 1);
            if (Selectable)
            {
                totalCells.Add(new Div
                {
                    Class = "sticky left-0 z-30 shrink-0 bg-surface",
                    Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                });
            }

            for (int c = 0; c < visibleCols.Count; c++)
            {
                var col = visibleCols[c];
                float colW = GetColWidth(col, colWidths);
                string alignClass = col.Align == DataGridAlign.Right ? "justify-end text-right" : "justify-start text-left";
                Node totNode;
                if (c == 0)
                {
                    totNode = new Div
                    {
                        Class = "inline-flex items-center gap-1 text-xs font-medium text-muted tabular-nums",
                        Children =
                        [
                            new ArcRollingDigits { Text = filtered.Count.ToString("N0", CultureInfo.InvariantCulture) },
                            new UIText("rows"),
                        ],
                    };
                }
                else if (totalsMap.TryGetValue(col.Key, out var agg))
                {
                    string formatted = agg.IsPct && agg.Count > 0
                        ? FormattableString.Invariant($"{agg.Sum / agg.Count:0.1}%")
                        : FormatTotalValue(agg.Sum, agg.IsDollar);
                    string prefix = agg.IsPct ? "Avg" : "Sum";
                    totNode = new Div
                    {
                        Class = "inline-flex items-center gap-1.5 text-xs font-medium tabular-nums text-foreground",
                        Children =
                        [
                            new Span(prefix) { Class = "text-[11px] font-normal text-muted" },
                            new ArcRollingDigits { Text = formatted },
                        ],
                    };
                }
                else
                {
                    totNode = new Span("");
                }

                bool isStickyPin = stickyLefts[c] >= 0f;
                var totCell = new Div
                {
                    Key = "tot-" + col.Key,
                    Class = AdvChartParts.Cn(
                        isStickyPin ? "sticky z-20 flex h-9 min-w-0 items-center overflow-hidden bg-surface px-3" : "flex h-9 min-w-0 items-center overflow-hidden bg-surface px-3",
                        c == lastPinnedIdx ? "border-r border-border" : null,
                        alignClass),
                    Style = isStickyPin
                        ? FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px; left: {stickyLefts[c]:0.##}px;")
                        : FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px;"),
                    Children = [totNode],
                };
                totCell.Attributes["data-col-key"] = col.Key;
                totalCells.Add(totCell);
            }

            var totRow = new Div
            {
                Class = "sticky bottom-0 z-20 flex w-full items-stretch border-t border-border bg-surface",
                Style = FormattableString.Invariant($"min-width: {totalColW:0}px;"),
                Children = totalCells,
            };
            totRow.Attributes["data-slot"] = "arc-datagrid-totals";
            totRow.Attributes["data-row-count"] = filtered.Count.ToString("N0", CultureInfo.InvariantCulture);
            scrollContentChildren.Add(totRow);
        }

        var gridViewport = new Div
        {
            Ref = _viewportRef,
            TabIndex = 0,
            Class = "relative w-full overflow-auto outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant($"max-height: {viewH:0}px;"),
            OnScroll = e =>
            {
                bool changedX = MathF.Abs(e.Offset.X - _scrollLeft) > 0.5f;
                if (changedX)
                {
                    _scrollLeft = e.Offset.X;
                    SnapPinnedOverlaysOnHorizontalScroll();
                }
                if (useRecycledSlots)
                {
                    UpdateRecycledSlotsForScroll(e.Offset.Y, viewH, rowH, displayItems.Count);
                }
                else if (virtualize)
                {
                    float bufferPx = rowH * 2f;
                    float renderedTop = visStart * rowH;
                    float renderedBottom = visEnd * rowH;
                    bool nearTop = visStart > 0 && e.Offset.Y < renderedTop + bufferPx;
                    bool nearBottom = visEnd < displayItems.Count && (e.Offset.Y + viewH) > renderedBottom - bufferPx;
                    if (nearTop || nearBottom)
                    {
                        _scrollTop.Value = e.Offset.Y;
                    }
                }
            },
            OnPointerUp = e => FinishPointerInteractions(e, displayItems, visibleCols, edits),
            OnKeyDown = e => HandleGridKeyDown(e, displayItems, visibleCols, edits),
            Children = scrollContentChildren,
        };
        gridViewport.Attributes["role"] = "grid";
        rootChildren.Add(gridViewport);

        // 3. Bottom spreadsheet status bar (Active cell address + Count / Sum / Avg + Status / Undo)
        var statusLeft = new NodeList();
        if (ShowSelectionStats && selMinR >= 0 && selMaxR >= selMinR && selMinC >= 0 && selMaxC >= selMinC)
        {
            int count = 0, numCount = 0;
            double sum = 0;
            for (int r = selMinR; r <= selMaxR && r < displayItems.Count; r++)
            {
                var dr = displayItems[r].Row;
                if (dr is null) continue;
                for (int c = selMinC; c <= selMaxC && c < visibleCols.Count; c++)
                {
                    count++;
                    if (TryParseNumeric(ReadCell(dr, visibleCols[c].Key, edits), out double nv)) { sum += nv; numCount++; }
                }
            }
            string addr1 = $"{ColLetter(selMinC)}{selMinR + 1}";
            string addr = selMinR == selMaxR && selMinC == selMaxC
                ? addr1
                : $"{addr1}:{ColLetter(selMaxC)}{selMaxR + 1}";
            statusLeft.Add(new Span(addr)
            {
                Class = "font-mono text-xs font-medium text-foreground tabular-nums",
            });
            statusLeft.Add(new UIText(numCount > 0
                ? FormattableString.Invariant($"Count {count}   Sum {sum:N0}   Avg {sum / numCount:0.#}")
                : FormattableString.Invariant($"Count {count}"))
            {
                Class = "text-xs tabular-nums text-muted pl-2",
            });
        }
        else
        {
            statusLeft.Add(new Span(""));
        }

        var statusRight = new NodeList();
        if (!string.IsNullOrEmpty(statusMsg))
        {
            statusRight.Add(new UIText(statusMsg) { Class = "text-xs font-medium text-accent" });
        }
        if (PageSize > 0 && filtered.Count > 0)
        {
            var prevBtn = new UIButton("Prev")
            {
                Disabled = currentPage <= 1,
                Class = "h-6 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-foreground disabled:opacity-40 cursor-pointer",
                OnClick = _ => _page.Value = Math.Max(1, currentPage - 1),
            };
            prevBtn.Attributes["type"] = "button";
            var nextBtn = new UIButton("Next")
            {
                Disabled = currentPage >= totalPages,
                Class = "h-6 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-foreground disabled:opacity-40 cursor-pointer",
                OnClick = _ => _page.Value = Math.Min(totalPages, currentPage + 1),
            };
            nextBtn.Attributes["type"] = "button";
            statusRight.Add(new UIText($"Page {currentPage}/{totalPages}") { Class = "text-[11px] tabular-nums text-muted" });
            statusRight.Add(prevBtn);
            statusRight.Add(nextBtn);
        }

        rootChildren.Add(new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle bg-surface px-3.5 py-2 text-xs",
            Children =
            [
                new Div { Class = "flex items-center gap-2", Children = statusLeft },
                new Div { Class = "flex items-center gap-2", Children = statusRight },
            ],
        });

        UseEffect(() =>
        {
            FlushPendingRecycledSlotStates();
            return null;
        }, _lastSyncedDataKey, _slotVisStart, _slotVisEnd);

        var gridCard = new Div
        {
            Class = "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting text-foreground",
            Children = rootChildren,
        };

        if (string.IsNullOrEmpty(Title) && !ShowReset)
        {
            return AdvChartParts.Style(gridCard, "arc-data-grid", "", Class, Rest);
        }

        // Official outer header bar above the grid card: Title on left, Reset ghost button on right (#图1/#图2)
        var outerHeaderKids = new NodeList();
        outerHeaderKids.Add(!string.IsNullOrEmpty(Title)
            ? new UIText(Title) { Class = "text-sm font-semibold text-foreground" }
            : new Span(""));

        if (ShowReset)
        {
            bool hasChanges = _undoStack.Count > 0 || deleted.Count > 0 || colFilters.Count > 0 || !string.IsNullOrEmpty(groupByCol) || sorts.Count > 0 || query.Length > 0;
            var resetBtn = new UIButton
            {
                Disabled = !hasChanges,
                Class = AdvChartParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-control border-0 bg-transparent px-2 text-xs font-medium transition-colors",
                    hasChanges ? "text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer" : "text-muted opacity-50"),
                OnClick = _ => ResetAll(),
                Children =
                [
                    AdvChartParts.Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none"),
                    new UIText("Reset"),
                ],
            };
            resetBtn.Attributes["type"] = "button";
            outerHeaderKids.Add(resetBtn);
        }

        var outerWrap = new Div
        {
            Children =
            [
                new Div { Class = "flex items-center justify-between gap-2 pb-2.5 px-0.5", Children = outerHeaderKids },
                gridCard,
            ],
        };

        return AdvChartParts.Style(outerWrap, "arc-data-grid", "flex w-full flex-col", Class, Rest);
    }

    private Node BuildColumnOptionsMenu(DataGridColumn col, bool isPinned, bool isGrouped, int totalCols)
    {
        Node MenuItem(string text, Action onClick)
        {
            var b = new UIButton(text)
            {
                Class = "flex w-full items-center justify-start rounded-[5px] border-0 bg-transparent px-2.5 py-1.5 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer whitespace-nowrap",
                OnClick = _ =>
                {
                    _openColMenu.Value = null;
                    onClick();
                },
            };
            b.Attributes["type"] = "button";
            return b;
        }

        var items = new NodeList
        {
            MenuItem("Sort ascending", () => { CaptureSortSnapshot(); _sorts.Value = [new DataGridSort(col.Key, false)]; }),
            MenuItem("Sort descending", () => { CaptureSortSnapshot(); _sorts.Value = [new DataGridSort(col.Key, true)]; }),
            MenuItem(isGrouped ? "Clear grouping" : "Group by " + col.Header, () =>
            {
                _groupByCol.Value = isGrouped ? null : col.Key;
                _collapsedGroups.Value = new HashSet<string>(StringComparer.Ordinal);
            }),
            MenuItem(isPinned ? "Unpin column" : "Pin to left", () =>
            {
                var next = new HashSet<string>(_pinnedCols.Peek(), StringComparer.Ordinal);
                if (!next.Remove(col.Key)) next.Add(col.Key);
                _pinnedCols.Value = next;
            }),
            MenuItem("Hide column", () => ToggleColumn(col.Key, totalCols)),
        };

        return new Div
        {
            Class = "absolute top-full right-0 z-30 mt-1 flex min-w-[148px] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating animate-arc-menu-in",
            Children = items,
        };
    }

    private void HandleCellPointerDown(PointerEvent e, DataGridRow row, DataGridColumn col, int rowIdx, int colIdx, string currentVal)
    {
        if (e.Button != PointerButtons.Left) return;
        _openColMenu.Value = null;

        var prevAnchor = _anchor.Peek();
        var clicked = new CellCoord(rowIdx, colIdx);
        double nowMs = e.Timestamp.TotalMilliseconds;
        bool doubleClick = _lastCellDownCoord.HasValue
            && _lastCellDownCoord.Value == clicked
            && (nowMs - _lastCellDownMs) <= 400.0;
        _lastCellDownCoord = clicked;
        _lastCellDownMs = nowMs;

        if ((e.Modifiers & KeyModifiers.Shift) != 0 && prevAnchor.HasValue)
        {
            _extent.Value = clicked;
            _editingCell.Value = null;
            return;
        }

        if (doubleClick && col.Editable)
        {
            _editDraft.Value = currentVal;
            _editInvalid.Value = false;
            _editingCell.Value = (row.Id, col.Key);
            return;
        }

        e.PreventDefault();
        _editingCell.Value = null;
        _editInvalid.Value = false;
        _anchor.Value = clicked;
        _extent.Value = clicked;
        _selectingRange = true;
        _draggingRows = false;
        _dragPointerId = e.PointerId;
        _bodyRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void BeginRowGutterDrag(PointerEvent e, int rowIdx, int colCount)
    {
        if (e.Button != PointerButtons.Left || colCount <= 0) return;
        // Let clicks directly on the Checkbox (or any descendant inside it) pass through cleanly
        for (Element? cur = e.Target as Element; cur is not null && !ReferenceEquals(cur, e.CurrentTarget); cur = cur.Parent)
        {
            if (cur.GetAttribute("data-slot") == "arc-checkbox" || cur.Tag == "button") return;
        }
        e.PreventDefault();
        _openColMenu.Value = null;
        _editingCell.Value = null;
        if ((e.Modifiers & KeyModifiers.Shift) != 0 && _anchor.Peek() is { } prev)
        {
            _anchor.Value = new CellCoord(prev.RowIdx, 0);
            _extent.Value = new CellCoord(rowIdx, colCount - 1);
        }
        else
        {
            _anchor.Value = new CellCoord(rowIdx, 0);
            _extent.Value = new CellCoord(rowIdx, colCount - 1);
        }
        _draggingRows = true;
        _selectingRange = false;
        _draggingFill = false;
        _dragPointerId = e.PointerId;
        _bodyRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void BeginFillDrag(PointerEvent e, int startRowIdx, int startColIdx)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        _draggingFill = true;
        _selectingRange = false;
        _draggingRows = false;
        _dragPointerId = e.PointerId;
        _fillExtent.Value = new CellCoord(startRowIdx, startColIdx);
        _bodyRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void HandleBodyPointerMove(PointerEvent e)
    {
        if (!_selectingRange && !_draggingFill && !_draggingRows) return;
        if (_dragPointerId.HasValue && e.PointerId != _dragPointerId.Value) return;
        if (_bodyRef.Current is not { } body || _renderedDisplayCount <= 0 || _renderedColLefts.Length == 0) return;

        var rect = body.GetBoundingClientRect();
        float localX = e.Position.X - rect.X;
        float localY = e.Position.Y - rect.Y;

        int r = Math.Clamp((int)MathF.Floor(localY / MathF.Max(1f, _renderedRowH)), 0, _renderedDisplayCount - 1);
        if (_draggingRows)
        {
            var rowCoord = new CellCoord(r, _renderedColLefts.Length - 1);
            var prev = _extent.Peek();
            if (!prev.HasValue || prev.Value != rowCoord)
            {
                _extent.Value = rowCoord;
            }
            return;
        }

        int c = HitTestColumn(localX);
        var coord = new CellCoord(r, c);

        if (_draggingFill)
        {
            var prev = _fillExtent.Peek();
            if (!prev.HasValue || prev.Value != coord)
            {
                _fillExtent.Value = coord;
            }
        }
        else if (_selectingRange)
        {
            var prev = _extent.Peek();
            if (!prev.HasValue || prev.Value != coord)
            {
                _extent.Value = coord;
            }
        }
    }

    private int HitTestColumn(float localX)
    {
        int count = _renderedColLefts.Length;
        if (count == 0) return 0;

        if (_scrollLeft > 0.5f && _renderedStickyLefts.Length == count)
        {
            float viewportLocalX = localX - _scrollLeft;
            for (int i = 0; i < count; i++)
            {
                float pinLeft = _renderedStickyLefts[i];
                if (pinLeft >= 0f && viewportLocalX >= pinLeft && viewportLocalX < pinLeft + _renderedColWidths[i])
                {
                    return i;
                }
            }
        }

        if (localX <= _renderedColLefts[0]) return 0;
        for (int i = 0; i < count; i++)
        {
            if (localX < _renderedColLefts[i] + _renderedColWidths[i])
            {
                return i;
            }
        }
        return count - 1;
    }

    private void HandleCellPointerEnter(int rowIdx, int colIdx)
    {
        if (_draggingFill)
        {
            _fillExtent.Value = new CellCoord(rowIdx, colIdx);
        }
        else if (_selectingRange)
        {
            _extent.Value = new CellCoord(rowIdx, colIdx);
        }
    }

    private void FinishPointerInteractions(PointerEvent e, List<DisplayItem> displayItems, List<DataGridColumn> visibleCols, Dictionary<string, Dictionary<string, string>> edits)
    {
        if (_dragPointerId.HasValue)
        {
            _bodyRef.Current?.ReleasePointerCapture(_dragPointerId.Value);
            _dragPointerId = null;
        }
        _selectingRange = false;
        _draggingRows = false;
        if (_draggingFill)
        {
            _draggingFill = false;
            var fe = _fillExtent.Peek();
            _fillExtent.Value = null;
            _fillRect.Clear();
            if (fe.HasValue)
            {
                ApplyFillHandle(displayItems, visibleCols, edits, fe.Value);
            }
        }
    }

    private static void ComputeAxisLockedFillBounds(
        int selMinR, int selMaxR, int selMinC, int selMaxC, CellCoord target,
        out int fillMinR, out int fillMaxR, out int fillMinC, out int fillMaxC)
    {
        int dR = target.RowIdx > selMaxR ? target.RowIdx - selMaxR : (target.RowIdx < selMinR ? selMinR - target.RowIdx : 0);
        int dC = target.ColIdx > selMaxC ? target.ColIdx - selMaxC : (target.ColIdx < selMinC ? selMinC - target.ColIdx : 0);
        if (dR >= dC)
        {
            fillMinR = Math.Min(selMinR, target.RowIdx);
            fillMaxR = Math.Max(selMaxR, target.RowIdx);
            fillMinC = selMinC;
            fillMaxC = selMaxC;
        }
        else
        {
            fillMinR = selMinR;
            fillMaxR = selMaxR;
            fillMinC = Math.Min(selMinC, target.ColIdx);
            fillMaxC = Math.Max(selMaxC, target.ColIdx);
        }
    }

    private void EnsureAnimLoop()
    {
        if (_animTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastAnimTime = clock.Now;
        _hasLastAnimTime = true;

        void ScheduleNext()
        {
            _animTimer = clock.Schedule(AnimFrameInterval, OnFrame);
        }

        void OnFrame()
        {
            _animTimer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;

            double dt = _hasLastAnimTime ? (clk.Now - _lastAnimTime).TotalSeconds : 0.016;
            _lastAnimTime = clk.Now;
            _hasLastAnimTime = true;
            if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

            bool stillMoving = false;
            stillMoving |= _selRect.Step(dt, SnappySpring);
            stillMoving |= _actRect.Step(dt, SnappySpring);
            stillMoving |= _fillRect.Step(dt, SnappySpring);

            ApplyOverlayRectsImperatively();
            if (stillMoving)
            {
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    private void SnapPinnedOverlaysOnHorizontalScroll()
    {
        bool updated = false;
        if (_selRect.Active && _lastSelMinR >= 0 && _lastSelMinC >= 0 && _lastSelMaxC < _renderedColLefts.Length)
        {
            if (_lastSelLeftPinned || _lastSelRightPinned)
            {
                double sx = _renderedColLefts[_lastSelMinC] + (_lastSelLeftPinned ? _scrollLeft : 0.0);
                double rightX = _renderedColLefts[_lastSelMaxC] + _renderedColWidths[_lastSelMaxC] + (_lastSelRightPinned ? _scrollLeft : 0.0);
                double sw = Math.Max(4.0, rightX - sx);
                _selRect.SetTarget(sx, _lastSelMinR * _renderedRowH, sw, (_lastSelMaxR - _lastSelMinR + 1) * _renderedRowH, snap: true);
                updated = true;
            }
        }
        if (_actRect.Active && _lastActR >= 0 && _lastActC >= 0 && _lastActC < _renderedColLefts.Length && _lastActPinned)
        {
            double ax = _renderedColLefts[_lastActC] + _scrollLeft;
            _actRect.SetTarget(ax, _lastActR * _renderedRowH, _renderedColWidths[_lastActC], _renderedRowH, snap: true);
            updated = true;
        }
        if (updated)
        {
            ApplyOverlayRectsImperatively();
        }
    }

    private void ApplyOverlayRectsImperatively()
    {
        if (_fillRect.Active && _fillOverlayRef.Current is { IsAttached: true } fillEl)
        {
            fillEl.SetStyleOverrides(
            [
                new("transform", FormattableString.Invariant($"translate3d({_fillRect.X:0.##}px, {_fillRect.Y:0.##}px, 0)")),
                new("width", FormattableString.Invariant($"{_fillRect.W:0.##}px")),
                new("height", FormattableString.Invariant($"{_fillRect.H:0.##}px")),
            ]);
        }
        if (_selRect.Active && _selOverlayRef.Current is { IsAttached: true } selEl)
        {
            selEl.SetStyleOverrides(
            [
                new("transform", FormattableString.Invariant($"translate3d({_selRect.X:0.##}px, {_selRect.Y:0.##}px, 0)")),
                new("width", FormattableString.Invariant($"{_selRect.W:0.##}px")),
                new("height", FormattableString.Invariant($"{_selRect.H:0.##}px")),
            ]);
        }
        if (_actRect.Active && _actOverlayRef.Current is { IsAttached: true } actEl)
        {
            actEl.SetStyleOverrides(
            [
                new("transform", FormattableString.Invariant($"translate3d({_actRect.X:0.##}px, {_actRect.Y:0.##}px, 0)")),
                new("width", FormattableString.Invariant($"{_actRect.W:0.##}px")),
                new("height", FormattableString.Invariant($"{_actRect.H:0.##}px")),
            ]);
        }
        if (_selRect.Active && _fillHandleRef.Current is { IsAttached: true } handleEl)
        {
            double hx = _selRect.X + _selRect.W - 8.0;
            double hy = _selRect.Y + _selRect.H - 8.0;
            handleEl.SetStyleOverrides(
            [
                new("left", FormattableString.Invariant($"{hx:0.##}px")),
                new("top", FormattableString.Invariant($"{hy:0.##}px")),
            ]);
        }
    }

    private void ClearOverlayStyleOverrides()
    {
        static void ClearRect(Element? el)
        {
            if (el is null) return;
            el.SetStyleOverride("transform", null);
            el.SetStyleOverride("width", null);
            el.SetStyleOverride("height", null);
        }
        ClearRect(_fillOverlayRef.Current);
        ClearRect(_selOverlayRef.Current);
        ClearRect(_actOverlayRef.Current);
        if (_fillHandleRef.Current is { } handleEl)
        {
            handleEl.SetStyleOverride("left", null);
            handleEl.SetStyleOverride("top", null);
        }
    }

    private void CaptureSortSnapshot()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;
        _flipAnimator.CaptureBeforeReorder(_bodyRef.Current, fadeNewRows: true);
    }

    private void ApplyFillHandle(List<DisplayItem> displayItems, List<DataGridColumn> visibleCols, Dictionary<string, Dictionary<string, string>> edits, CellCoord target)
    {
        GetBounds(_anchor.Peek(), _extent.Peek(), out int minR, out int maxR, out int minC, out int maxC);
        if (minR < 0) return;

        ComputeAxisLockedFillBounds(minR, maxR, minC, maxC, target,
            out int destMinR, out int destMaxR, out int destMinC, out int destMaxC);
        if (destMinR == minR && destMaxR == maxR && destMinC == minC && destMaxC == maxC) return;

        var patches = new List<CellPatch>();
        var copy = CloneEdits(edits);
        bool horizontalFill = destMinR == minR && destMaxR == maxR && (destMinC != minC || destMaxC != maxC);

        if (horizontalFill)
        {
            for (int r = destMinR; r <= destMaxR && r < displayItems.Count; r++)
            {
                if (displayItems[r].Row is not { } dr) continue;
                var srcVals = new List<string>();
                for (int c = minC; c <= maxC && c < visibleCols.Count; c++)
                    srcVals.Add(ReadCell(dr, visibleCols[c].Key, copy));
                if (srcVals.Count == 0) continue;

                for (int c = destMinC; c <= destMaxC && c < visibleCols.Count; c++)
                {
                    if (c >= minC && c <= maxC) continue;
                    var col = visibleCols[c];
                    if (!col.Editable) continue;
                    string prev = ReadCell(dr, col.Key, copy);
                    int srcIdx = ((c - minC) % srcVals.Count + srcVals.Count) % srcVals.Count;
                    string nextVal = srcVals[srcIdx];
                    if (!string.Equals(prev, nextVal, StringComparison.Ordinal))
                    {
                        SetEditValue(copy, dr.Id, col.Key, nextVal);
                        patches.Add(new CellPatch(dr.Id, col.Key, prev, nextVal));
                    }
                }
            }
        }
        else
        {
            // Extend vertically per selected column (continuing arithmetic series when >= 2 numeric source cells!)
            for (int c = destMinC; c <= destMaxC && c < visibleCols.Count; c++)
            {
                var col = visibleCols[c];
                if (!col.Editable) continue;

                var srcVals = new List<string>();
                for (int r = minR; r <= maxR && r < displayItems.Count; r++)
                {
                    if (displayItems[r].Row is { } sr) srcVals.Add(ReadCell(sr, col.Key, copy));
                }
                if (srcVals.Count == 0) continue;

                bool arithmetic = false;
                double baseNum = 0, stepNum = 0;
                bool hasDollar = col.Type == DataGridColumnType.Currency || srcVals[0].Contains('$');
                bool hasPct = col.IsPercent || col.Type == DataGridColumnType.Percent || srcVals[0].Contains('%');
                if (IsNumericCol(col) && srcVals.Count >= 2
                    && TryParseNumeric(srcVals[0], out double n0) && TryParseNumeric(srcVals[1], out double n1))
                {
                    arithmetic = true;
                    baseNum = n0;
                    stepNum = n1 - n0;
                }

                for (int r = destMinR; r <= destMaxR && r < displayItems.Count; r++)
                {
                    if (r >= minR && r <= maxR && c >= minC && c <= maxC) continue;
                    if (displayItems[r].Row is not { } dr) continue;

                    string prev = ReadCell(dr, col.Key, copy);
                    string nextVal;
                    if (arithmetic)
                    {
                        double nv = baseNum + stepNum * (r - minR);
                        nextVal = FormatNumericForColumn(nv, hasDollar, hasPct);
                    }
                    else
                    {
                        int srcIdx = ((r - minR) % srcVals.Count + srcVals.Count) % srcVals.Count;
                        nextVal = srcVals[srcIdx];
                    }

                    if (!string.Equals(prev, nextVal, StringComparison.Ordinal))
                    {
                        SetEditValue(copy, dr.Id, col.Key, nextVal);
                        patches.Add(new CellPatch(dr.Id, col.Key, prev, nextVal));
                    }
                }
            }
        }

        if (patches.Count > 0)
        {
            _edits.Value = copy;
            _undoStack.Push(new GridUndoEntry($"Filled {patches.Count} cells", patches.ToArray(), null));
            _redoStack.Clear();
            _historyVersion.Value = _historyVersion.Peek() + 1;
            _anchor.Value = new CellCoord(destMinR, destMinC);
            _extent.Value = new CellCoord(destMaxR, destMaxC);
            _statusMessage.Value = $"Filled {patches.Count} cells";
            FlashPatches(patches);
        }
    }

    private void CommitEdit(DataGridRow row, DataGridColumn col, string previousValue)
    {
        string raw = _editDraft.Peek().Trim();
        if (IsNumericCol(col) && raw.Length > 0)
        {
            if (!TryParseNumeric(raw, out double nv))
            {
                _editInvalid.Value = true;
                return;
            }
            bool hasDollar = col.Type == DataGridColumnType.Currency || previousValue.Contains('$') || raw.Contains('$');
            bool hasPct = col.IsPercent || col.Type == DataGridColumnType.Percent || previousValue.Contains('%') || raw.Contains('%');
            raw = FormatNumericForColumn(nv, hasDollar, hasPct);
        }
        CommitDirectValue(row, col, previousValue, raw);
    }

    private void CommitDirectValue(DataGridRow row, DataGridColumn col, string previousValue, string nextVal)
    {
        _editingCell.Value = null;
        _editInvalid.Value = false;
        if (string.Equals(nextVal, previousValue, StringComparison.Ordinal)) return;

        var copy = CloneEdits(_edits.Peek());
        SetEditValue(copy, row.Id, col.Key, nextVal);
        var patch = new CellPatch(row.Id, col.Key, previousValue, nextVal);
        _edits.Value = copy;
        _undoStack.Push(new GridUndoEntry($"Updated {col.Header}", [patch], null));
        _redoStack.Clear();
        _historyVersion.Value = _historyVersion.Peek() + 1;
        _statusMessage.Value = $"Updated {col.Header} → {nextVal}";
        FlashPatches([patch]);
    }

    private void HandleGridKeyDown(KeyEvent e, List<DisplayItem> displayItems, List<DataGridColumn> visibleCols, Dictionary<string, Dictionary<string, string>> edits)
    {
        if (e.DefaultPrevented || _editingCell.Peek().HasValue) return;
        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;

        if (ctrl && (e.Key == "z" || e.Key == "Z"))
        {
            e.PreventDefault();
            if (shift) Redo();
            else Undo();
            return;
        }
        if (ctrl && (e.Key == "y" || e.Key == "Y"))
        {
            e.PreventDefault();
            Redo();
            return;
        }

        if (displayItems.Count == 0 || visibleCols.Count == 0) return;
        var cur = _extent.Peek() ?? _anchor.Peek() ?? new CellCoord(0, 0);

        switch (e.Key)
        {
            case "ArrowDown":
            case "ArrowUp":
            case "ArrowLeft":
            case "ArrowRight":
                e.PreventDefault();
                int nr = cur.RowIdx + (e.Key == "ArrowDown" ? 1 : e.Key == "ArrowUp" ? -1 : 0);
                int nc = cur.ColIdx + (e.Key == "ArrowRight" ? 1 : e.Key == "ArrowLeft" ? -1 : 0);
                nr = Math.Clamp(nr, 0, displayItems.Count - 1);
                nc = Math.Clamp(nc, 0, visibleCols.Count - 1);
                var nextCoord = new CellCoord(nr, nc);
                if (shift) _extent.Value = nextCoord;
                else { _anchor.Value = nextCoord; _extent.Value = nextCoord; }
                break;

            case "Enter":
            case "F2":
                if (cur.RowIdx < displayItems.Count && displayItems[cur.RowIdx].Row is { } editRow)
                {
                    var col = visibleCols[Math.Clamp(cur.ColIdx, 0, visibleCols.Count - 1)];
                    if (col.Editable)
                    {
                        e.PreventDefault();
                        _editDraft.Value = ReadCell(editRow, col.Key, edits);
                        _editInvalid.Value = false;
                        _editingCell.Value = (editRow.Id, col.Key);
                    }
                }
                break;

            case "Delete":
            case "Backspace":
                e.PreventDefault();
                ClearSelectedCells(displayItems, visibleCols, edits);
                break;

            case "d" when ctrl:
            case "D" when ctrl:
                e.PreventDefault();
                GetBounds(_anchor.Peek(), _extent.Peek(), out int minR, out int maxR, out _, out int maxC);
                if (minR >= 0 && maxR > minR)
                {
                    var savedExtent = _extent.Peek();
                    _extent.Value = new CellCoord(minR, maxC);
                    ApplyFillHandle(displayItems, visibleCols, edits, new CellCoord(maxR, maxC));
                    _extent.Value = savedExtent;
                }
                break;

            case "c" when ctrl:
            case "C" when ctrl:
                e.PreventDefault();
                CopySelectionRange(displayItems, visibleCols, edits);
                break;

            case "Escape":
                _openColMenu.Value = null;
                if (_anchor.Peek() != _extent.Peek()) _extent.Value = _anchor.Peek();
                else _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
                break;
        }
    }

    private void ClearSelectedCells(List<DisplayItem> displayItems, List<DataGridColumn> visibleCols, Dictionary<string, Dictionary<string, string>> edits)
    {
        GetBounds(_anchor.Peek(), _extent.Peek(), out int minR, out int maxR, out int minC, out int maxC);
        if (minR < 0) return;

        var copy = CloneEdits(edits);
        var patches = new List<CellPatch>();
        for (int r = minR; r <= maxR && r < displayItems.Count; r++)
        {
            if (displayItems[r].Row is not { } dr) continue;
            for (int c = minC; c <= maxC && c < visibleCols.Count; c++)
            {
                var col = visibleCols[c];
                if (!col.Editable) continue;
                string prev = ReadCell(dr, col.Key, copy);
                if (prev.Length == 0) continue;
                SetEditValue(copy, dr.Id, col.Key, "");
                patches.Add(new CellPatch(dr.Id, col.Key, prev, ""));
            }
        }
        if (patches.Count > 0)
        {
            _edits.Value = copy;
            _undoStack.Push(new GridUndoEntry($"Cleared {patches.Count} cells", patches.ToArray(), null));
            _redoStack.Clear();
            _historyVersion.Value = _historyVersion.Peek() + 1;
            _statusMessage.Value = $"Cleared {patches.Count} cells";
            FlashPatches(patches);
        }
    }

    private void CopySelectionRange(List<DisplayItem> displayItems, List<DataGridColumn> visibleCols, Dictionary<string, Dictionary<string, string>> edits)
    {
        GetBounds(_anchor.Peek(), _extent.Peek(), out int minR, out int maxR, out int minC, out int maxC);
        if (minR < 0) return;
        var sb = new StringBuilder();
        int count = 0;
        for (int r = minR; r <= maxR && r < displayItems.Count; r++)
        {
            if (displayItems[r].Row is not { } dr) continue;
            if (count > 0) sb.Append('\n');
            for (int c = minC; c <= maxC && c < visibleCols.Count; c++)
            {
                if (c > minC) sb.Append('\t');
                sb.Append(ReadCell(dr, visibleCols[c].Key, edits));
                count++;
            }
        }
        if (Root?.Input.Clipboard is { } clip) _ = clip.SetTextAsync(sb.ToString());
        _statusMessage.Value = $"Copied {count} cells";
    }

    private void CopyCheckedRows(IReadOnlyList<DataGridRow> rows, List<DataGridColumn> cols, HashSet<string>? selected, Dictionary<string, Dictionary<string, string>> edits, int limit = 1000)
    {
        var sb = new StringBuilder();
        for (int c = 0; c < cols.Count; c++)
        {
            if (c > 0) sb.Append('\t');
            sb.Append(cols[c].Header);
        }
        int copied = 0;
        for (int i = 0; i < rows.Count && copied < limit; i++)
        {
            if (selected is not null && !selected.Contains(rows[i].Id)) continue;
            sb.Append('\n');
            for (int c = 0; c < cols.Count; c++)
            {
                if (c > 0) sb.Append('\t');
                sb.Append(ReadCell(rows[i], cols[c].Key, edits));
            }
            copied++;
        }
        if (Root?.Input.Clipboard is { } clip) _ = clip.SetTextAsync(sb.ToString());
        _statusMessage.Value = $"Copied {copied} rows";
    }

    private void DeleteSelectedRows(HashSet<string> selected)
    {
        if (selected.Count == 0) return;
        var ids = new string[selected.Count];
        selected.CopyTo(ids);
        var nextDel = new HashSet<string>(_deletedIds.Peek(), StringComparer.Ordinal);
        for (int i = 0; i < ids.Length; i++) nextDel.Add(ids[i]);
        _deletedIds.Value = nextDel;
        _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
        _undoStack.Push(new GridUndoEntry($"Deleted {ids.Length} rows", null, ids));
        _redoStack.Clear();
        _historyVersion.Value = _historyVersion.Peek() + 1;
        _statusMessage.Value = $"Deleted {ids.Length} rows (Ctrl+Z to undo)";
    }

    private void Undo()
    {
        if (_undoStack.Count == 0) return;
        var entry = _undoStack.Pop();
        _redoStack.Push(entry);
        if (entry.CellPatches is { Length: > 0 } patches)
        {
            var copy = CloneEdits(_edits.Peek());
            for (int i = patches.Length - 1; i >= 0; i--)
                SetEditValue(copy, patches[i].RowId, patches[i].ColKey, patches[i].Prev);
            _edits.Value = copy;
            FlashPatches(patches);
        }
        if (entry.DeletedRowIds is { Length: > 0 } delIds)
        {
            var nextDel = new HashSet<string>(_deletedIds.Peek(), StringComparer.Ordinal);
            for (int i = 0; i < delIds.Length; i++) nextDel.Remove(delIds[i]);
            _deletedIds.Value = nextDel;
        }
        _historyVersion.Value = _historyVersion.Peek() + 1;
        _statusMessage.Value = "Undid: " + entry.Label;
    }

    private void Redo()
    {
        if (_redoStack.Count == 0) return;
        var entry = _redoStack.Pop();
        _undoStack.Push(entry);
        if (entry.CellPatches is { Length: > 0 } patches)
        {
            var copy = CloneEdits(_edits.Peek());
            for (int i = 0; i < patches.Length; i++)
                SetEditValue(copy, patches[i].RowId, patches[i].ColKey, patches[i].Next);
            _edits.Value = copy;
            FlashPatches(patches);
        }
        if (entry.DeletedRowIds is { Length: > 0 } delIds)
        {
            var nextDel = new HashSet<string>(_deletedIds.Peek(), StringComparer.Ordinal);
            for (int i = 0; i < delIds.Length; i++) nextDel.Add(delIds[i]);
            _deletedIds.Value = nextDel;
        }
        _historyVersion.Value = _historyVersion.Peek() + 1;
        _statusMessage.Value = "Redid: " + entry.Label;
    }

    private void ResetAll()
    {
        _edits.Value = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        _deletedIds.Value = new HashSet<string>(StringComparer.Ordinal);
        _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
        _colFilters.Value = new Dictionary<string, string>(StringComparer.Ordinal);
        _sorts.Value = new List<DataGridSort>();
        _groupByCol.Value = null;
        _query.Value = "";
        _undoStack.Clear();
        _redoStack.Clear();
        _historyVersion.Value = _historyVersion.Peek() + 1;
        _statusMessage.Value = "Reset grid";
    }

    private void FlashPatches(IReadOnlyList<CellPatch> patches)
    {
        _flashTimer?.Dispose();
        var set = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < patches.Count; i++) set.Add(patches[i].RowId + ":" + patches[i].ColKey);
        _flashedKeys.Value = set;
        if (Root?.Clock is { } clock)
        {
            _flashTimer = clock.Schedule(TimeSpan.FromMilliseconds(920), () =>
            {
                _flashTimer = null;
                if (IsMounted) _flashedKeys.Value = new HashSet<string>(StringComparer.Ordinal);
            });
        }
    }

    private void BeginResize(PointerEvent e, string colKey, float startW)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        ClearResizeOverrides();
        _resizingColKey = colKey;
        _resizeStartX = e.Position.X;
        _resizeStartW = startW;
        _resizePendingW = startW;
        _hasPendingResize = false;
        _resizePointerId = e.PointerId;
        CollectColumnElements(_viewportRef.Current, colKey, _resizingColElements);
        if (e.CurrentTarget is { } handleEl)
        {
            handleEl.SetPointerCapture(e.PointerId);
            _resizingHandleEl = handleEl;
            handleEl.SetStyleOverride("background-color", "var(--arc-accent)");
        }
    }

    private void MoveResize(PointerEvent e, DataGridColumn col)
    {
        if (_resizingColKey != col.Key || _resizePointerId != e.PointerId) return;
        float nextW = Math.Clamp(_resizeStartW + (float)(e.Position.X - _resizeStartX), col.MinWidth, 560f);
        if (MathF.Abs(nextW - _resizePendingW) < 0.5f) return;
        _resizePendingW = nextW;
        _hasPendingResize = true;
        string flexVal = FormattableString.Invariant($"{nextW:0} 0 {nextW:0}px");
        for (int i = 0; i < _resizingColElements.Count; i++)
        {
            var cell = _resizingColElements[i];
            if (cell.IsAttached)
            {
                cell.SetStyleOverride("flex", flexVal);
            }
        }
    }

    private void EndResize(PointerEvent e)
    {
        if (_resizePointerId != e.PointerId) return;
        string? colKey = _resizingColKey;
        float pendingW = _resizePendingW;
        bool commit = _hasPendingResize;
        _resizingColKey = null;
        _resizePointerId = null;
        _hasPendingResize = false;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        ClearResizeOverrides();
        if (commit && colKey is not null)
        {
            _snapNextOverlay = true; // Official motion spec: resizing a column snaps selection immediately
            var next = new Dictionary<string, float>(_colWidths.Peek(), StringComparer.Ordinal) { [colKey] = pendingW };
            _colWidths.Value = next;
        }
    }

    private void ClearResizeOverrides()
    {
        if (_resizingHandleEl is { } h)
        {
            h.SetStyleOverride("background-color", null);
            _resizingHandleEl = null;
        }
        for (int i = 0; i < _resizingColElements.Count; i++)
        {
            _resizingColElements[i].SetStyleOverride("flex", null);
        }
        _resizingColElements.Clear();
    }

    private static void CollectColumnElements(Element? root, string colKey, List<Element> results)
    {
        results.Clear();
        if (root is null) return;
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            if (string.Equals(cur.GetAttribute("data-col-key"), colKey, StringComparison.Ordinal))
            {
                results.Add(cur);
            }
            for (int i = cur.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(cur.Children[i]);
            }
        }
    }

    private void CycleSort(string key, bool multi)
    {
        CaptureSortSnapshot();
        var cur = _sorts.Peek();
        var next = multi ? new List<DataGridSort>(cur) : new List<DataGridSort>();
        int idx = FindSortIndex(cur, key);
        if (idx < 0)
        {
            next.Add(new DataGridSort(key, false));
        }
        else if (!cur[idx].Descending)
        {
            if (multi) next[idx] = new DataGridSort(key, true);
            else next.Add(new DataGridSort(key, true));
        }
        else if (multi)
        {
            next.RemoveAt(idx);
        }
        _sorts.Value = next;
    }

    private static int FindSortIndex(List<DataGridSort> sorts, string key)
    {
        for (int i = 0; i < sorts.Count; i++)
            if (string.Equals(sorts[i].Key, key, StringComparison.Ordinal)) return i;
        return -1;
    }

    private void CycleDensity()
    {
        _density.Value = _density.Peek() switch
        {
            DataGridDensity.Compact => DataGridDensity.Standard,
            DataGridDensity.Standard => DataGridDensity.Comfortable,
            _ => DataGridDensity.Compact,
        };
    }

    private void ToggleRowSelection(string id, bool selected)
    {
        var next = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
        if (selected) next.Add(id);
        else next.Remove(id);
        _selectedIds.Value = next;
    }

    private void ToggleAllSelection(List<DataGridRow> rows, bool selectAll)
    {
        var next = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
        int limit = Math.Min(rows.Count, 200);
        for (int i = 0; i < limit; i++)
        {
            if (selectAll) next.Add(rows[i].Id);
            else next.Remove(rows[i].Id);
        }
        _selectedIds.Value = next;
    }

    private void ToggleColumn(string key, int totalColumns)
    {
        var next = new HashSet<string>(_hiddenCols.Peek(), StringComparer.Ordinal);
        if (next.Contains(key)) next.Remove(key);
        else if (totalColumns - next.Count > 1) next.Add(key);
        _hiddenCols.Value = next;
    }

    private void ToggleGroupCollapse(string gk)
    {
        var next = new HashSet<string>(_collapsedGroups.Peek(), StringComparer.Ordinal);
        if (!next.Remove(gk)) next.Add(gk);
        _collapsedGroups.Value = next;
    }

    private void SetColumnFilter(string colKey, string val)
    {
        var next = new Dictionary<string, string>(_colFilters.Peek(), StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(val)) next.Remove(colKey);
        else next[colKey] = val.Trim();
        _colFilters.Value = next;
        _page.Value = 1;
        _lastScrollTop = 0f;
        _forceResetSlots = true;
        _scrollTop.Value = 0f;
    }

    private static void GetBounds(CellCoord? a, CellCoord? b, out int minR, out int maxR, out int minC, out int maxC)
    {
        if (!a.HasValue) { minR = maxR = minC = maxC = -1; return; }
        var e = b ?? a.Value;
        minR = Math.Min(a.Value.RowIdx, e.RowIdx);
        maxR = Math.Max(a.Value.RowIdx, e.RowIdx);
        minC = Math.Min(a.Value.ColIdx, e.ColIdx);
        maxC = Math.Max(a.Value.ColIdx, e.ColIdx);
    }

    private static string ColLetter(int colIndex) => ((char)('A' + Math.Clamp(colIndex, 0, 25))).ToString();

    private static bool IsNumericCol(DataGridColumn col)
        => col.Numeric || col.Type is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent;

    private static string FormatNumericForColumn(double nv, bool hasDollar, bool hasPct)
        => hasPct ? FormattableString.Invariant($"{nv:0.#}%")
         : hasDollar ? FormattableString.Invariant($"${nv:N0}")
         : FormattableString.Invariant($"{nv:N0}");

    private static Dictionary<string, Dictionary<string, string>> CloneEdits(Dictionary<string, Dictionary<string, string>> src)
    {
        var copy = new Dictionary<string, Dictionary<string, string>>(src.Count, StringComparer.Ordinal);
        foreach (var kv in src) copy[kv.Key] = new Dictionary<string, string>(kv.Value, StringComparer.Ordinal);
        return copy;
    }

    private static void SetEditValue(Dictionary<string, Dictionary<string, string>> map, string rowId, string colKey, string value)
    {
        if (!map.TryGetValue(rowId, out var rowMap))
        {
            rowMap = new Dictionary<string, string>(StringComparer.Ordinal);
            map[rowId] = rowMap;
        }
        rowMap[colKey] = value;
    }

    private static Node BuildStatusBadge(string value)
    {
        var variant = BadgeVariant.Secondary;
        if (value.Equals("active", StringComparison.OrdinalIgnoreCase)
            || value.Equals("healthy", StringComparison.OrdinalIgnoreCase)
            || value.Equals("paid", StringComparison.OrdinalIgnoreCase)
            || value.Equals("live", StringComparison.OrdinalIgnoreCase)
            || value.Equals("closed won", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Success;
        }
        else if (value.Equals("committed", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Accent;
        }
        else if (value.Equals("pending", StringComparison.OrdinalIgnoreCase)
            || value.Equals("degraded", StringComparison.OrdinalIgnoreCase)
            || value.Equals("review", StringComparison.OrdinalIgnoreCase)
            || value.Equals("proposal", StringComparison.OrdinalIgnoreCase)
            || value.Equals("negotiation", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Warning;
        }
        else if (value.Equals("failed", StringComparison.OrdinalIgnoreCase)
            || value.Equals("blocked", StringComparison.OrdinalIgnoreCase)
            || value.Equals("paused", StringComparison.OrdinalIgnoreCase)
            || value.Equals("error", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Danger;
        }
        return new Badge { Variant = variant, ShowDot = true, Children = [new UIText(value)] };
    }

    private bool RowMatches(DataGridRow row, string query, Dictionary<string, Dictionary<string, string>> edits)
    {
        foreach (var kv in row.Cells)
        {
            if (ReadCell(row, kv.Key, edits).Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private bool RowMatchesColumnFilters(DataGridRow row, Dictionary<string, string> colFilters, Dictionary<string, Dictionary<string, string>> edits)
    {
        foreach (var kv in colFilters)
        {
            string val = ReadCell(row, kv.Key, edits);
            string expr = kv.Value;
            if (expr.Contains("..", StringComparison.Ordinal))
            {
                string[] parts = expr.Split("..", 2, StringSplitOptions.TrimEntries);
                if (parts.Length == 2
                    && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double lo)
                    && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double hi))
                {
                    if (!TryParseNumeric(val, out double nv) || nv < lo || nv > hi) return false;
                    continue;
                }
            }
            if (expr.StartsWith(">=", StringComparison.Ordinal) && double.TryParse(expr[2..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double ge))
            {
                if (!TryParseNumeric(val, out double nv) || nv < ge) return false;
            }
            else if (expr.StartsWith("<=", StringComparison.Ordinal) && double.TryParse(expr[2..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double le))
            {
                if (!TryParseNumeric(val, out double nv) || nv > le) return false;
            }
            else if (expr.StartsWith('>') && double.TryParse(expr[1..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double gt))
            {
                if (!TryParseNumeric(val, out double nv) || nv <= gt) return false;
            }
            else if (expr.StartsWith('<') && double.TryParse(expr[1..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double lt))
            {
                if (!TryParseNumeric(val, out double nv) || nv >= lt) return false;
            }
            else if (expr.StartsWith('='))
            {
                if (!string.Equals(val, expr[1..].Trim(), StringComparison.OrdinalIgnoreCase)) return false;
            }
            else if (expr.StartsWith('!'))
            {
                if (val.Contains(expr[1..].Trim(), StringComparison.OrdinalIgnoreCase)) return false;
            }
            else if (!val.Contains(expr, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return true;
    }

    private static bool TryParseNumeric(string text, out double value)
    {
        ReadOnlySpan<char> span = text.AsSpan().Trim();
        while (span.Length > 0 && (span[0] == '$' || span[0] == '€' || span[0] == '£')) span = span[1..];
        if (span.EndsWith("ms", StringComparison.OrdinalIgnoreCase)) span = span[..^2];
        else while (span.Length > 0 && (span[^1] == '%' || span[^1] == 'x' || span[^1] == 's')) span = span[..^1];
        span = span.Trim();
        if (span.IsEmpty) { value = 0; return false; }
        if (span.IndexOf(',') < 0) return double.TryParse(span, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        Span<char> buf = span.Length <= 64 ? stackalloc char[span.Length] : new char[span.Length];
        int len = 0;
        for (int i = 0; i < span.Length; i++) if (span[i] != ',') buf[len++] = span[i];
        return double.TryParse(buf[..len], NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static string FormatTotalValue(double sum, bool isDollar)
    {
        double abs = Math.Abs(sum);
        string sign = sum < 0 ? "-" : "";
        string prefix = isDollar ? "$" : "";
        if (abs >= 1_000_000_000)
        {
            return FormattableString.Invariant($"{sign}{prefix}{abs / 1_000_000_000:0.#}B");
        }
        if (abs >= 1_000_000)
        {
            return FormattableString.Invariant($"{sign}{prefix}{abs / 1_000_000:0.#}M");
        }
        return FormattableString.Invariant($"{sign}{prefix}{abs:N0}");
    }
}
