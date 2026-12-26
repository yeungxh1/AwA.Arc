using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Platform;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Column specification for <see cref="Table"/>.</summary>
public sealed record TableColumn(
    string Header,
    string Key,
    bool AlignRight = false,
    bool Sortable = true,
    TableColumnAlignment? Alignment = null,
    string? Width = null,
    double? MinWidth = null,
    bool Resizable = false,
    bool? IsNumeric = null,
    Func<string, string, int>? Comparer = null)
{
    /// <summary>Resolved horizontal alignment, honoring <see cref="Alignment"/> then <see cref="AlignRight"/>.</summary>
    public TableColumnAlignment EffectiveAlignment =>
        Alignment ?? (AlignRight || IsNumeric == true ? TableColumnAlignment.Right : TableColumnAlignment.Left);
}

/// <summary>Row specification for <see cref="Table"/> with string cell values and optional custom <see cref="Node"/> overrides.</summary>
public sealed record TableRow(
    string Id,
    IReadOnlyDictionary<string, string> Cells,
    IReadOnlyDictionary<string, Node>? CellNodes = null,
    bool Disabled = false);

/// <summary>
/// 1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single &amp; multi-row
/// selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing,
/// density/bordered/striped modes, empty &amp; loading skeleton states, footer summary / pagination slot,
/// full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for
/// 5,000+ rows.
/// </summary>
public sealed partial class Table : Component
{
    private readonly State<string?> _uncontrolledSortKey = new((string?)null);
    private readonly State<TableSortDirection> _uncontrolledSortDir = new(TableSortDirection.None);
    private readonly State<int> _uncontrolledSelectedIndex = new(-1);
    private readonly State<int> _selectionVersion = new(0);
    private readonly State<int> _focusedDisplayIndex = new(-1);
    private readonly State<int> _windowRevision = new(0);
    private readonly State<int> _columnWidthVersion = new(0);

    private readonly HashSet<string> _uncontrolledSelectedIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _resizedWidths = new(StringComparer.Ordinal);
    private readonly TableViewIndex _viewIndex = new();
    private readonly ScrollController _scrollController = new();
    private readonly RowFlipAnimator _flipAnimator = new();
    private readonly Ref<Element> _tableRootRef = new();
    private readonly Ref<Element> _innerWrapperRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly List<Element> _resizingColElements = new();

    private string? _anchorRowId;
    private double _scrollTop;
    private int _lastWindowStart = -1;
    private int _lastWindowEnd = -1;
    private int _lastTotalRows;
    private bool _lastVirtualized;
    private int _buildCount;
    private bool _readyNotified;
    private bool _hasUserSort;
    private long _lastOrderHash;
    private bool _hasOrderHash;

    // Column resize drag state (imperative zero-rebuild during move)
    private string? _resizingColumnKey;
    private long? _resizePointerId;
    private Element? _resizingHandleEl;
    private double _resizeStartX;
    private double _resizeStartWidth;
    private bool _hasPendingResize;

    /// <summary>Column definitions rendered in the header and each row.</summary>
    public IReadOnlyList<TableColumn> Columns { get; set; } = Array.Empty<TableColumn>();

    /// <summary>Row items displayed by the table.</summary>
    public IReadOnlyList<TableRow> Rows { get; set; } = Array.Empty<TableRow>();

    /// <summary>Alternates subtle OKLCH zebra shading across visible rows.</summary>
    public bool Striped { get; set; }

    /// <summary>Adds vertical cell dividers between columns.</summary>
    public bool Bordered { get; set; }

    /// <summary>Highlights rows on pointer hover (default <c>true</c>).</summary>
    public bool Hoverable { get; set; } = true;

    /// <summary>Row and header density preset (Default / Compact / Comfortable).</summary>
    public TableDensity Density { get; set; } = TableDensity.Default;

    /// <summary>Keeps the header pinned above the scrollable table body (default <c>true</c>).</summary>
    public bool StickyHeader { get; set; } = true;

    /// <summary>Enables pointer-drag column resizing on headers.</summary>
    public bool ResizableColumns { get; set; }

    /// <summary>Controlled single-selected source row index.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Invoked when a row is selected in single-select mode (passes the original source index).</summary>
    public Action<int>? SelectedIndexChanged { get; set; }

    /// <summary>Enables the checkbox column, multi-select, Shift-click range selection, and footer count/Clear bar.</summary>
    public bool Selectable { get; set; }

    /// <summary>Explicit selection mode override. Defaults to Multiple when <see cref="Selectable"/> is true, else Single when <see cref="SelectedIndex"/> or <see cref="SelectedIndexChanged"/> is set.</summary>
    public TableSelectionMode? SelectionMode { get; set; }

    /// <summary>When true (default), clicking anywhere on a row toggles selection; when false, only the checkbox does.</summary>
    public bool SelectsOnRowClick { get; set; } = true;

    /// <summary>Controlled set of selected row IDs for multi-select mode.</summary>
    public IReadOnlyCollection<string>? SelectedIds { get; set; }

    /// <summary>Invoked whenever the multi-selection changes, passing selected row IDs in display order.</summary>
    public Action<IReadOnlyList<string>>? SelectedIdsChanged { get; set; }

    /// <summary>Invoked when a row is activated via Enter or double-click (passes row and original source index).</summary>
    public Action<TableRow, int>? OnRowActivated { get; set; }

    /// <summary>Controlled active sort column key.</summary>
    public string? SortKey { get; set; }

    /// <summary>Controlled active sort direction.</summary>
    public TableSortDirection? SortDirection { get; set; }

    /// <summary>Initial uncontrolled sort column key applied once on first build (matching official Arc <c>defaultSort</c>).</summary>
    public string? DefaultSortKey { get; set; }

    /// <summary>Initial uncontrolled sort direction used with <see cref="DefaultSortKey"/> (defaults to <see cref="TableSortDirection.Ascending"/>).</summary>
    public TableSortDirection DefaultSortDirection { get; set; } = TableSortDirection.Ascending;

    /// <summary>Invoked when the user changes sort column or direction.</summary>
    public Action<string?, TableSortDirection>? SortChanged { get; set; }

    /// <summary>When true (default), a third click on a sorted column clears the sort; when false, toggles Asc/Desc.</summary>
    public bool IsSortClearable { get; set; } = true;

    /// <summary>
    /// When true, displays sort indicators and invokes <see cref="SortChanged"/> without reordering <see cref="Rows"/>
    /// locally, preserving server-side or SQL sort order (including <c>NULLS FIRST</c>).
    /// </summary>
    public bool ExternalSort { get; set; }

    /// <summary>Optional substring filter applied across row IDs and cell values (cached in view index).</summary>
    public string? FilterQuery { get; set; }

    /// <summary>Optional predicate filter applied before sorting (cached in view index).</summary>
    public Func<TableRow, bool>? FilterPredicate { get; set; }

    /// <summary>Message shown when there are no visible rows.</summary>
    public string EmptyText { get; set; } = "No rows to display.";

    /// <summary>Displays a loading skeleton (when empty) or a loading veil over existing rows.</summary>
    public bool IsLoading { get; set; }

    /// <summary>Label shown alongside the loading indicator.</summary>
    public string LoadingMessage { get; set; } = "Loading rows";

    /// <summary>Number of skeleton placeholder rows rendered when loading with no data.</summary>
    public int SkeletonRows { get; set; } = 5;

    /// <summary>Accessible table caption / aria-label.</summary>
    public string Caption { get; set; } = "Data table";

    /// <summary>Singular item noun in the footer count line (default <c>"row"</c>).</summary>
    public string ItemNameOne { get; set; } = "row";

    /// <summary>Plural item noun in the footer count line (default <c>"rows"</c>).</summary>
    public string ItemNameOther { get; set; } = "rows";

    /// <summary>Noun used when rows are selected in the footer count line (default <c>"selected"</c>).</summary>
    public string SelectedNoun { get; set; } = "selected";

    /// <summary>Accessible name of the Select-All checkbox in the header.</summary>
    public string SelectAllLabel { get; set; } = "Select all rows";

    /// <summary>Label of the Clear selection button in the footer.</summary>
    public string ClearSelectionLabel { get; set; } = "Clear selection";

    /// <summary>Controls footer visibility. Null shows the footer automatically when <see cref="Selectable"/> is true or <see cref="Footer"/> is provided.</summary>
    public bool? ShowFooter { get; set; }

    /// <summary>Optional custom footer summary or pagination node rendered inside the footer bar.</summary>
    public Node? Footer { get; set; }

    /// <summary>Optional fixed viewport height (in logical pixels) for internal vertical scrolling.</summary>
    public double? MaxHeight { get; set; }

    /// <summary>
    /// When true, stretches the table to fill its parent's flex/fixed height (<c>h-full min-h-0</c> with
    /// <c>flex-1 min-h-0</c> scroller and body) so Classic scrollbar gutters and sticky headers never trigger
    /// spurious outer vertical overflow.
    /// </summary>
    public bool FillHeight { get; set; }

    /// <summary>Controls viewport row virtualization. Null enables virtualization automatically above <see cref="TableTokens.VirtualizationThreshold"/> rows.</summary>
    public bool? Virtualize { get; set; }

    /// <summary>Optional fixed row height override used by the virtualizer.</summary>
    public double? EstimatedRowHeight { get; set; }

    /// <summary>Number of overscan rows materialized above and below the visible viewport.</summary>
    public int OverscanRows { get; set; } = TableTokens.DefaultOverscanRows;

    /// <summary>Optional per-instance motion level override (<see cref="ArcMotionLevel.Full"/>, <see cref="ArcMotionLevel.Reduced"/>, or <see cref="ArcMotionLevel.Off"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional callback invoked once after the first build with this <see cref="Table"/> instance.</summary>
    public Action<Table>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer table container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional unmatched HTML/ARIA attributes merged onto the outer table container.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // --- Diagnostic & programmatic inspection properties ---

    /// <summary>Number of times <see cref="Build"/> has executed on this instance.</summary>
    public int BuildCount => _buildCount;

    /// <summary>Number of row nodes currently materialized in the DOM.</summary>
    public int VisibleRowCount => Math.Max(0, _lastWindowEnd - _lastWindowStart);

    /// <summary>First materialized display row index (inclusive).</summary>
    public int VisibleStartIndex => Math.Max(0, _lastWindowStart);

    /// <summary>Last materialized display row index (exclusive).</summary>
    public int VisibleEndIndex => Math.Max(0, _lastWindowEnd);

    /// <summary>Total number of rows after filtering.</summary>
    public int TotalRowCount => _lastTotalRows;

    /// <summary>True when viewport row virtualization is currently active.</summary>
    public bool IsVirtualized => _lastVirtualized;

    /// <summary>Current active sort column key (controlled or uncontrolled).</summary>
    public string? ActiveSortKey => SortKey ?? (_hasUserSort ? _uncontrolledSortKey.Peek() : (DefaultSortKey ?? _uncontrolledSortKey.Peek()));

    /// <summary>Current active sort direction (controlled or uncontrolled).</summary>
    public TableSortDirection ActiveSortDirection => ResolveSortDirection(ActiveSortKey, ResolveUncontrolledSortDirectionPeek());

    /// <summary>Current keyboard-focused display row index, or -1 if none.</summary>
    public int FocusedDisplayIndex => _focusedDisplayIndex.Peek();

    /// <summary>Number of currently selected rows.</summary>
    public int SelectedCount
    {
        get
        {
            var mode = ResolveSelectionMode();
            if (mode == TableSelectionMode.Multiple)
            {
                return CountSelectedInView(ResolveSelectedIdSet());
            }
            if (mode == TableSelectionMode.Single)
            {
                int idx = SelectedIndex ?? _uncontrolledSelectedIndex.Peek();
                return idx >= 0 && idx < (Rows?.Count ?? 0) ? 1 : 0;
            }
            return 0;
        }
    }

    /// <summary>True only during an active sort FLIP glide animation; always <c>false</c> when idle or when motion is Reduced/Off.</summary>
    public bool HasActiveAnimationTimer => _flipAnimator.IsAnimating;

    internal double GetRowFlipOffset(string rowId) => _flipAnimator.GetCurrentOffsetY(rowId);

    protected override void OnUnmount()
    {
        ClearResizeOverrides();
        _flipAnimator.Dispose();
        _uncontrolledSelectedIds.Clear();
        _resizedWidths.Clear();
        _scrollController.Stop();
        _anchorRowId = null;
        _resizingColumnKey = null;
        _resizePointerId = null;
        _readyNotified = false;
        _hasOrderHash = false;
    }

    /// <summary>Programmatically sets the sort column and direction.</summary>
    public void Sort(string? key, TableSortDirection direction)
    {
        TableSortDirection normalizedDir = string.IsNullOrEmpty(key) ? TableSortDirection.None : direction;
        string? normalizedKey = normalizedDir == TableSortDirection.None ? null : key;

        if (SortKey is null && SortDirection is null)
        {
            _hasUserSort = true;
            _uncontrolledSortKey.Value = normalizedKey;
            _uncontrolledSortDir.Value = normalizedDir;
        }
        SortChanged?.Invoke(normalizedKey, normalizedDir);
    }

    /// <summary>Selects all enabled visible rows in multi-select mode.</summary>
    public void SelectAll()
    {
        if (ResolveSelectionMode() != TableSelectionMode.Multiple)
        {
            return;
        }
        var rows = Rows ?? Array.Empty<TableRow>();
        var order = _viewIndex.Order;
        var next = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < order.Length; i++)
        {
            var row = rows[order[i]];
            if (!row.Disabled)
            {
                next.Add(row.Id);
            }
        }
        CommitMultiSelection(next);
    }

    /// <summary>Clears all row selections.</summary>
    public void ClearSelection()
    {
        var mode = ResolveSelectionMode();
        if (mode == TableSelectionMode.Multiple)
        {
            CommitMultiSelection(new HashSet<string>(StringComparer.Ordinal));
            _anchorRowId = null;
        }
        else if (mode == TableSelectionMode.Single)
        {
            if (SelectedIndex is null)
            {
                _uncontrolledSelectedIndex.Value = -1;
            }
            SelectedIndexChanged?.Invoke(-1);
        }
    }

    /// <summary>Scrolls the viewport so <paramref name="displayIndex"/> is visible.</summary>
    public void ScrollToRow(int displayIndex)
    {
        if (displayIndex < 0 || displayIndex >= _lastTotalRows)
        {
            return;
        }
        if (!_lastVirtualized)
        {
            // Non-virtual rows may be taller than the estimate (e.g. custom cells).
            var row = Rows[_viewIndex.Order[displayIndex]];
            if (_flipAnimator.GetRowRef(row.Id).Current is { } element)
            {
                _ = _scrollController.ScrollIntoView(element, ScrollAlignment.Nearest);
            }
            return;
        }
        double rowHeight = ResolveRowHeight();
        double viewportHeight = ResolveViewportHeight();
        double rowTop = displayIndex * rowHeight;
        double rowBottom = rowTop + rowHeight;

        double targetTop = _scrollTop;
        if (rowTop < _scrollTop)
        {
            targetTop = rowTop;
        }
        else if (rowBottom > _scrollTop + viewportHeight)
        {
            targetTop = rowBottom - viewportHeight;
        }
        SetScrollOffset(targetTop);
    }

    /// <summary>Programmatically sets the vertical scroll offset (in logical pixels) and updates the virtualized window.</summary>
    public void SetScrollOffset(double offsetY)
    {
        double rowHeight = ResolveRowHeight();
        double viewportHeight = ResolveViewportHeight();
        double maxOffset = Math.Max(0.0, _lastTotalRows * rowHeight - viewportHeight);
        double clamped = Math.Clamp(offsetY, 0.0, maxOffset);
        _scrollTop = clamped;
        _scrollController.JumpTo(0, clamped);
        UpdateVirtualWindowIfChanged(clamped);
    }

    protected override Node Build()
    {
        _buildCount++;

        var columns = Columns ?? Array.Empty<TableColumn>();
        var rows = Rows ?? Array.Empty<TableRow>();
        var palette = TableTokens.ResolvePalette(ArcThemeManager.Tokens);
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;

        // Subscribe to reactive state
        string? rawUncontrolledKey = _uncontrolledSortKey.Value;
        TableSortDirection rawUncontrolledDir = _uncontrolledSortDir.Value;
        string? sortKey = SortKey ?? (_hasUserSort ? rawUncontrolledKey : (DefaultSortKey ?? rawUncontrolledKey));
        TableSortDirection uncontrolledSortDir = _hasUserSort || string.IsNullOrEmpty(DefaultSortKey)
            ? rawUncontrolledDir
            : (DefaultSortDirection == TableSortDirection.None ? TableSortDirection.Ascending : DefaultSortDirection);
        TableSortDirection sortDir = ResolveSortDirection(sortKey, uncontrolledSortDir);
        int singleSelected = SelectedIndex ?? _uncontrolledSelectedIndex.Value;
        _ = _selectionVersion.Value;
        int focusedIdx = _focusedDisplayIndex.Value;
        _ = _windowRevision.Value;
        _ = _columnWidthVersion.Value;

        var selectionMode = ResolveSelectionMode();
        bool isMultiSelect = selectionMode == TableSelectionMode.Multiple;
        bool isSingleSelect = selectionMode == TableSelectionMode.Single;
        var selectedIds = isMultiSelect ? ResolveSelectedIdSet() : null;

        // Resolve custom comparer for active sort column
        Func<string, string, int>? sortComparer = null;
        int sortedColumnIndex = -1;
        if (!string.IsNullOrEmpty(sortKey) && sortDir != TableSortDirection.None)
        {
            for (int ci = 0; ci < columns.Count; ci++)
            {
                if (string.Equals(columns[ci].Key, sortKey, StringComparison.Ordinal))
                {
                    sortedColumnIndex = ci;
                    sortComparer = columns[ci].Comparer;
                    break;
                }
            }
        }

        // Memoized O(1) cache hit when rows/sort/filter are unchanged
        _viewIndex.Ensure(rows, sortKey, sortDir, sortComparer, FilterQuery, FilterPredicate, skipSort: ExternalSort);
        int[] order = _viewIndex.Order;
        int totalRows = order.Length;
        _lastTotalRows = totalRows;

        double rowHeight = ResolveRowHeight();
        double headerHeight = TableTokens.HeaderHeightFor(Density);
        double viewportHeight = ResolveViewportHeight();
        bool isVirtualized = Virtualize ?? (totalRows > TableTokens.VirtualizationThreshold);
        _lastVirtualized = isVirtualized;

        // A flex body gets its actual height after Build. Resizing it need not change
        // the scroll offset, so OnScroll alone cannot keep the row window in sync.
        bool watchViewport = isVirtualized && FillHeight;
        UseEffect(() =>
        {
            if (!watchViewport || Root is not { } root) return null;
            void Measure()
            {
                if (!IsMounted || _bodyRef.Current is null) return;
                _scrollTop = Math.Max(0.0, _scrollController.Offset.Y);
                UpdateVirtualWindowIfChanged(_scrollTop);
            }
            var watch = ArcLayoutWatch.Subscribe(root, Measure);
            Measure();
            return watch.Dispose;
        }, watchViewport);

        // Detect sort / filter / data order changes for official Arc Smooth FLIP row glide (zero animation on scroll/hover/select)
        long orderHash = ComputeOrderHash(rows, order, sortKey, sortDir);
        if (_hasOrderHash && orderHash != _lastOrderHash && motion == ArcMotionLevel.Full)
        {
            _flipAnimator.CaptureBeforeReorder(_bodyRef.Current, fadeNewRows: isVirtualized);
        }
        _lastOrderHash = orderHash;
        _hasOrderHash = true;
        _flipAnimator.BeginBuild(isAbsolutePositioned: false);

        TableViewportWindow window;
        if (isVirtualized && totalRows > 0)
        {
            window = TableViewIndex.ComputeWindow(totalRows, _scrollTop, viewportHeight, rowHeight, OverscanRows);
        }
        else
        {
            window = new TableViewportWindow(0, totalRows, 0, 0, totalRows * rowHeight);
        }
        _lastWindowStart = window.StartIndex;
        _lastWindowEnd = window.EndIndex;

        string transitionClass = motion == ArcMotionLevel.Off ? "" : "transition-colors duration-200";
        string padXClass = Density switch
        {
            TableDensity.Compact => "px-3",
            TableDensity.Comfortable => "px-[18px]",
            _ => "px-4",
        };
        string primaryPadXClass = Density switch
        {
            TableDensity.Compact => "pl-2 pr-3",
            TableDensity.Comfortable => "pl-2.5 pr-[18px]",
            _ => "pl-2 pr-4",
        };
        string headerPyClass = Density switch
        {
            TableDensity.Compact => "py-1.5",
            TableDensity.Comfortable => "py-2.5",
            _ => "py-2",
        };
        string rowPyClass = Density switch
        {
            TableDensity.Compact => "py-1.5",
            TableDensity.Comfortable => "py-3",
            _ => "py-2.5",
        };
        string borderCellClass = Bordered ? "border-r border-border-subtle last:border-r-0" : "";

        // 1. Header row
        int selectedInViewCount = isMultiSelect ? CountSelectedInView(selectedIds!) : 0;
        int selectableRowCount = isMultiSelect ? CountSelectableInView(rows, order) : 0;
        bool allSelected = isMultiSelect && selectableRowCount > 0 && selectedInViewCount == selectableRowCount;
        bool isIndeterminate = isMultiSelect && selectedInViewCount > 0 && selectedInViewCount < selectableRowCount;

        var headerRow = BuildHeaderRow(
            columns,
            sortedColumnIndex,
            sortDir,
            isMultiSelect,
            allSelected,
            isIndeterminate,
            palette,
            motion,
            transitionClass,
            padXClass,
            primaryPadXClass,
            headerPyClass,
            borderCellClass,
            headerHeight);

        // 2. Body (empty, loading skeleton, or normal/virtualized rows)
        var bodyChildren = new NodeList(Math.Max(1, window.VisibleCount + 2));

        if (totalRows == 0)
        {
            if (IsLoading)
            {
                BuildLoadingSkeletonRows(bodyChildren, columns, isMultiSelect, palette, motion, padXClass, primaryPadXClass, rowPyClass);
            }
            else
            {
                var emptyNode = new Div
                {
                    Class = "flex flex-col items-center justify-center gap-2 px-4 text-sm text-muted",
                    Style = FormattableString.Invariant($"min-height: {TableTokens.EmptyRowHeight:F0}px;"),
                    Children = [new UIText(EmptyText ?? "")],
                };
                emptyNode.Attributes["data-slot"] = "arc-table-empty";
                bodyChildren.Add(emptyNode);
            }
        }
        else
        {
            if (window.TopSpacerHeight > 0.5)
            {
                var topSpacer = new Div
                {
                    Key = "__spacer-top",
                    Class = "shrink-0 pointer-events-none",
                    Style = FormattableString.Invariant($"height: {window.TopSpacerHeight:F1}px;"),
                };
                topSpacer.Attributes["aria-hidden"] = "true";
                topSpacer.Attributes["data-slot"] = "arc-table-spacer-top";
                bodyChildren.Add(topSpacer);
            }

            for (int displayIdx = window.StartIndex; displayIdx < window.EndIndex; displayIdx++)
            {
                int originalIndex = order[displayIdx];
                var row = rows[originalIndex];
                bool isSelected = isMultiSelect
                    ? selectedIds!.Contains(row.Id)
                    : (isSingleSelect && singleSelected == originalIndex);
                bool isFocused = focusedIdx == displayIdx;
                bool isStriped = Striped && (displayIdx % 2 == 1);

                _flipAnimator.RegisterRow(row.Id, displayIdx * rowHeight);

                bodyChildren.Add(BuildDataRow(
                    row,
                    displayIdx,
                    originalIndex,
                    columns,
                    sortedColumnIndex,
                    isMultiSelect,
                    isSingleSelect,
                    isSelected,
                    isFocused,
                    isStriped,
                    palette,
                    motion,
                    transitionClass,
                    padXClass,
                    primaryPadXClass,
                    rowPyClass,
                    borderCellClass,
                    isVirtualized ? rowHeight : (double?)null,
                    rowHeight,
                    _flipAnimator.GetRowRef(row.Id)));
            }

            if (window.BottomSpacerHeight > 0.5)
            {
                var bottomSpacer = new Div
                {
                    Key = "__spacer-bottom",
                    Class = "shrink-0 pointer-events-none",
                    Style = FormattableString.Invariant($"height: {window.BottomSpacerHeight:F1}px;"),
                };
                bottomSpacer.Attributes["aria-hidden"] = "true";
                bottomSpacer.Attributes["data-slot"] = "arc-table-spacer-bottom";
                bodyChildren.Add(bottomSpacer);
            }
        }

        _flipAnimator.EndBuild(Root, _bodyRef.Current, motion);

        // Scrollable body container — explicitly lock horizontal overflow to prevent duplicate scrollbars under Classic gutters
        bool scrollableBody = isVirtualized || MaxHeight.HasValue || FillHeight;
        string? bodyStyle = null;
        if (FillHeight)
        {
            bodyStyle = MaxHeight.HasValue
                ? FormattableString.Invariant($"max-height: {MaxHeight.Value:F0}px;")
                : null;
        }
        else if (scrollableBody)
        {
            bodyStyle = FormattableString.Invariant($"height: {viewportHeight:F0}px; max-height: {viewportHeight:F0}px;");
        }

        var bodyDiv = new Div
        {
            Ref = _bodyRef,
            Role = Role.Group,
            Class = ArcParts.Cn(
                "relative flex flex-col w-full overflow-x-hidden",
                FillHeight ? "flex-1 min-h-0" : null,
                scrollableBody ? "overflow-y-auto overscroll-contain" : null),
            Style = bodyStyle,
            ScrollController = scrollableBody ? _scrollController : null,
            OnScroll = scrollableBody ? HandleScroll : null,
            Children = bodyChildren,
        };
        bodyDiv.Attributes["data-slot"] = "arc-table-body";

        // Loading veil over existing rows (matches TKCode.Arc EnsureLoading)
        Node bodySection;
        if (IsLoading && totalRows > 0)
        {
            var loadingVeil = BuildLoadingVeil(palette, motion);
            bodySection = new Div
            {
                Class = ArcParts.Cn("relative flex flex-col w-full", FillHeight ? "flex-1 min-h-0" : null),
                Children = [bodyDiv, loadingVeil],
            };
        }
        else
        {
            bodySection = bodyDiv;
        }

        // Horizontal scroller with locked Y axis and min-width synced to explicit / resized column widths
        double innerMinWidth = ComputeInnerMinWidth(columns, isMultiSelect, scrollableBody);
        var tableScroller = new Div
        {
            Class = ArcParts.Cn(
                "relative w-full overflow-x-auto overflow-y-hidden overscroll-x-contain",
                FillHeight ? "flex flex-col flex-1 min-h-0" : null),
            Children =
            [
                new Div
                {
                    Ref = _innerWrapperRef,
                    Class = ArcParts.Cn("flex flex-col w-full", FillHeight ? "flex-1 min-h-0" : null),
                    Style = innerMinWidth > 0.0
                        ? FormattableString.Invariant($"min-width: {innerMinWidth:0.##}px;")
                        : null,
                    Children = [headerRow, bodySection],
                },
            ],
        };
        tableScroller.Attributes["data-slot"] = "arc-table-scroller";

        // 3. Optional footer (selection count + Clear selection + custom Footer slot)
        bool showFooter = ShowFooter ?? (isMultiSelect || Footer is not null);
        var rootChildren = new NodeList(showFooter ? 2 : 1);
        rootChildren.Add(tableScroller);

        if (showFooter)
        {
            rootChildren.Add(BuildFooter(
                totalRows,
                selectedInViewCount,
                isMultiSelect,
                palette,
                motion,
                transitionClass));
        }

        var tableRoot = new Div
        {
            Ref = _tableRootRef,
            Role = Role.Grid,
            TabIndex = 0,
            OnKeyDown = HandleKeyDown,
            Children = rootChildren,
        };
        tableRoot.Attributes["aria-label"] = Caption;
        tableRoot.Attributes["aria-rowcount"] = (totalRows + 1).ToString(CultureInfo.InvariantCulture);
        tableRoot.Attributes["aria-colcount"] = (columns.Count + (isMultiSelect ? 1 : 0)).ToString(CultureInfo.InvariantCulture);
        tableRoot.Attributes["data-density"] = Density.ToString().ToLowerInvariant();
        tableRoot.Attributes["data-motion"] = motion.ToString().ToLowerInvariant();
        if (isVirtualized)
        {
            tableRoot.Attributes["data-virtualized"] = "true";
        }
        if (IsLoading)
        {
            tableRoot.Attributes["aria-busy"] = "true";
            tableRoot.Attributes["data-loading"] = "true";
        }
        if (totalRows == 0)
        {
            tableRoot.Attributes["data-empty"] = "true";
        }
        if (selectedInViewCount > 0 || (isSingleSelect && singleSelected >= 0))
        {
            tableRoot.Attributes["data-has-selection"] = "true";
        }

        if (!_readyNotified && OnReady is not null)
        {
            _readyNotified = true;
            OnReady(this);
        }

        return ArcParts.Style(
            tableRoot,
            "arc-table",
            ArcParts.Cn(
                "flex w-full min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                FillHeight ? "h-full min-h-0" : null),
            Class,
            Rest);
    }

    private Div BuildHeaderRow(
        IReadOnlyList<TableColumn> columns,
        int sortedColumnIndex,
        TableSortDirection sortDir,
        bool isMultiSelect,
        bool allSelected,
        bool isIndeterminate,
        TablePalette palette,
        ArcMotionLevel motion,
        string transitionClass,
        string padXClass,
        string primaryPadXClass,
        string headerPyClass,
        string borderCellClass,
        double headerHeight)
    {
        var headerCells = new NodeList(columns.Count + (isMultiSelect ? 1 : 0));

        if (isMultiSelect)
        {
            double selectWidth = TableTokens.SelectColumnWidthFor(Density);
            var checkboxBtn = BuildCheckboxButton(
                key: "__select-all",
                isChecked: allSelected,
                isIndeterminate: isIndeterminate,
                disabled: _lastTotalRows == 0,
                ariaLabel: SelectAllLabel,
                slot: "arc-table-select-all",
                motion: motion,
                onClick: _ => ToggleSelectAll());

            var selectCell = new Div
            {
                Key = "__hdr-select",
                Class = ArcParts.Cn("flex self-stretch shrink-0 items-center justify-center pl-2", borderCellClass),
                Style = FormattableString.Invariant($"width: {selectWidth:F0}px;"),
                Children = [checkboxBtn],
            };
            selectCell.Attributes["role"] = "columnheader";
            headerCells.Add(selectCell);
        }

        for (int ci = 0; ci < columns.Count; ci++)
        {
            var col = columns[ci];
            bool isSorted = ci == sortedColumnIndex && sortDir != TableSortDirection.None;
            bool isDescending = isSorted && sortDir == TableSortDirection.Descending;
            bool canResize = ResizableColumns || col.Resizable;
            var align = col.EffectiveAlignment;
            string alignClass = align switch
            {
                TableColumnAlignment.Right => "justify-end text-right",
                TableColumnAlignment.Center => "justify-center text-center",
                _ => "justify-start text-left",
            };
            string cellPadClass = (ci == 0 && isMultiSelect) ? primaryPadXClass : padXClass;
            string? widthStyle = ResolveColumnWidthStyle(col, out bool hasFixedWidth);
            string flexClass = hasFixedWidth ? "shrink-0 min-w-0" : "flex-1 min-w-0";
            string? sortedBgStyle = isSorted
                ? $"background-color: {palette.ColumnTintCss};"
                : null;
            string? cellStyle = CombineStyles(widthStyle, sortedBgStyle);

            if (col.Sortable)
            {
                string colKey = col.Key;
                var sortGlyph = BuildSortGlyph(isSorted, isDescending, motion);

                var labelAndGlyph = align == TableColumnAlignment.Right
                    ? new NodeList { sortGlyph, new UIText(col.Header) { Class = "truncate" } }
                    : new NodeList { new UIText(col.Header) { Class = "truncate" }, sortGlyph };

                if (!canResize)
                {
                    var btn = new UIButton
                    {
                        Key = "hdr-" + col.Key,
                        Class = TailwindMerge.Cn(
                            flexClass,
                            "group self-stretch inline-flex items-center gap-1.5 text-sm font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                            cellPadClass,
                            headerPyClass,
                            transitionClass,
                            alignClass,
                            isSorted ? "text-foreground" : "text-muted hover:text-foreground",
                            borderCellClass),
                        Style = cellStyle,
                        OnClick = _ => ToggleSort(colKey),
                        Children = labelAndGlyph,
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["role"] = "columnheader";
                    btn.Attributes["data-col-key"] = col.Key;
                    btn.Attributes["aria-sort"] = !isSorted ? "none" : (isDescending ? "descending" : "ascending");
                    if (isSorted) btn.Attributes["data-sorted"] = "true";
                    headerCells.Add(btn);
                }
                else
                {
                    var btn = new UIButton
                    {
                        Class = TailwindMerge.Cn(
                            "group flex-1 self-stretch min-w-0 inline-flex items-center gap-1.5 text-sm font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                            cellPadClass,
                            headerPyClass,
                            transitionClass,
                            alignClass,
                            isSorted ? "text-foreground" : "text-muted hover:text-foreground"),
                        OnClick = _ => ToggleSort(colKey),
                        Children = labelAndGlyph,
                    };
                    btn.Attributes["type"] = "button";

                    var wrapper = new Div
                    {
                        Key = "hdr-" + col.Key,
                        Class = ArcParts.Cn(flexClass, "relative flex self-stretch items-center", transitionClass, borderCellClass),
                        Style = cellStyle,
                        Children = [btn, BuildResizeHandle(col)],
                    };
                    wrapper.Attributes["role"] = "columnheader";
                    wrapper.Attributes["data-col-key"] = col.Key;
                    wrapper.Attributes["aria-sort"] = !isSorted ? "none" : (isDescending ? "descending" : "ascending");
                    if (isSorted) wrapper.Attributes["data-sorted"] = "true";
                    headerCells.Add(wrapper);
                }
            }
            else
            {
                var nonSortChildren = canResize
                    ? new NodeList { new UIText(col.Header) { Class = "truncate flex-1 min-w-0" }, BuildResizeHandle(col) }
                    : new NodeList { new UIText(col.Header) { Class = "truncate" } };

                var nonSortHeader = new Div
                {
                    Key = "hdr-" + col.Key,
                    Class = TailwindMerge.Cn(
                        flexClass,
                        "relative flex self-stretch items-center text-sm font-medium text-muted",
                        cellPadClass,
                        headerPyClass,
                        alignClass,
                        borderCellClass),
                    Style = cellStyle,
                    Children = nonSortChildren,
                };
                nonSortHeader.Attributes["role"] = "columnheader";
                nonSortHeader.Attributes["data-col-key"] = col.Key;
                headerCells.Add(nonSortHeader);
            }
        }

        var headerRow = new Div
        {
            Role = Role.Row,
            Class = ArcParts.Cn(
                "flex w-full items-stretch border-b border-border bg-surface",
                StickyHeader ? "sticky top-0 z-10" : null),
            Style = FormattableString.Invariant($"min-height: {headerHeight:F0}px;"),
            Children = headerCells,
        };
        headerRow.Attributes["data-slot"] = "arc-table-header";
        return headerRow;
    }

    private Div BuildDataRow(
        TableRow row,
        int displayIndex,
        int originalIndex,
        IReadOnlyList<TableColumn> columns,
        int sortedColumnIndex,
        bool isMultiSelect,
        bool isSingleSelect,
        bool isSelected,
        bool isFocused,
        bool isStriped,
        TablePalette palette,
        ArcMotionLevel motion,
        string transitionClass,
        string padXClass,
        string primaryPadXClass,
        string rowPyClass,
        string borderCellClass,
        double? fixedRowHeight,
        double nominalRowHeight,
        Ref<Element> rowRef)
    {
        var cellNodes = new NodeList(columns.Count + (isMultiSelect ? 1 : 0));

        if (isMultiSelect)
        {
            double selectWidth = TableTokens.SelectColumnWidthFor(Density);
            string rowId = row.Id;
            bool rowDisabled = row.Disabled;
            var checkboxBtn = BuildCheckboxButton(
                key: "chk-" + row.Id,
                isChecked: isSelected,
                isIndeterminate: false,
                disabled: rowDisabled,
                ariaLabel: $"Select row {row.Id}",
                slot: "arc-table-checkbox",
                motion: motion,
                onClick: e =>
                {
                    e.StopPropagation();
                    if (!rowDisabled)
                    {
                        ToggleMultiRow(rowId, displayIndex, extendRange: e.Modifiers.HasFlag(KeyModifiers.Shift));
                    }
                });

            cellNodes.Add(new Div
            {
                Key = "sel-" + row.Id,
                Role = Role.Cell,
                Class = ArcParts.Cn("flex self-stretch shrink-0 items-center justify-center pl-2", borderCellClass),
                Style = FormattableString.Invariant($"width: {selectWidth:F0}px;"),
                Children = [checkboxBtn],
            });
        }

        for (int ci = 0; ci < columns.Count; ci++)
        {
            var col = columns[ci];
            var align = col.EffectiveAlignment;
            string alignClass = align switch
            {
                TableColumnAlignment.Right => "justify-end text-right",
                TableColumnAlignment.Center => "justify-center text-center",
                _ => "justify-start text-left",
            };
            string cellPadClass = (ci == 0 && isMultiSelect) ? primaryPadXClass : padXClass;
            string? widthStyle = ResolveColumnWidthStyle(col, out bool hasFixedWidth);
            string flexClass = hasFixedWidth ? "shrink-0 min-w-0" : "flex-1 min-w-0";

            Node content;
            if (row.CellNodes is not null && row.CellNodes.TryGetValue(col.Key, out var customNode) && customNode is not null)
            {
                content = customNode;
            }
            else
            {
                string text = row.Cells.TryGetValue(col.Key, out var val) ? val ?? "" : "";
                content = new UIText(text)
                {
                    Class = ArcParts.Cn("truncate", align == TableColumnAlignment.Right || col.IsNumeric == true ? "tabular-nums" : null),
                };
            }

            string? colTint = null;
            if (ci == sortedColumnIndex)
            {
                colTint = $"background-color: {TableTokens.SortedColumnOverlayCss(palette)};";
            }

            var cellDiv = new Div
            {
                Key = "c-" + col.Key,
                Role = Role.Cell,
                Class = TailwindMerge.Cn(
                    flexClass,
                    "flex self-stretch items-center text-sm text-foreground",
                    cellPadClass,
                    rowPyClass,
                    transitionClass,
                    alignClass,
                    borderCellClass),
                Style = CombineStyles(widthStyle, colTint),
                Children = [content],
            };
            cellDiv.Attributes["data-col-key"] = col.Key;
            if (ci == sortedColumnIndex)
            {
                cellDiv.Attributes["data-sorted"] = "true";
            }
            cellNodes.Add(cellDiv);
        }

        // Compute OKLCH row fill
        string? bgStyle = null;
        if (isSelected)
        {
            bgStyle = $"background-color: {palette.SelectedBaseCss};";
        }
        else if (isStriped)
        {
            bgStyle = $"background-color: {palette.StripeBaseCss};";
        }

        string heightStyle = fixedRowHeight.HasValue
            ? FormattableString.Invariant($"height: {fixedRowHeight.Value:F0}px; box-sizing: border-box;")
            : FormattableString.Invariant($"min-height: {nominalRowHeight:F0}px; box-sizing: border-box;");

        int capturedOriginal = originalIndex;
        int capturedDisplay = displayIndex;
        bool capturedDisabled = row.Disabled;
        bool clickable = !capturedDisabled && ((isMultiSelect && SelectsOnRowClick) || isSingleSelect || OnRowActivated is not null);

        var rowEl = new Div
        {
            Key = row.Id,
            Ref = rowRef,
            Role = Role.Row,
            Class = TailwindMerge.Cn(
                "flex w-full items-stretch border-b border-border-subtle last:border-b-0 bg-surface",
                transitionClass,
                Hoverable && !isSelected && !capturedDisabled ? "hover:bg-surface-muted/70" : null,
                isFocused ? "ring-2 ring-inset ring-focus-ring" : null,
                capturedDisabled ? "opacity-45 cursor-not-allowed" : (clickable ? "cursor-pointer" : null)),
            Style = CombineStyles(bgStyle, heightStyle),
            OnClick = e => HandleRowClick(e, row, capturedDisplay, capturedOriginal),
            OnDoubleClick = e => HandleRowDoubleClick(e, row, capturedDisplay, capturedOriginal),
            Children = cellNodes,
        };
        rowEl.Attributes["data-slot"] = "arc-table-row";
        rowEl.Attributes["data-row-id"] = row.Id;
        rowEl.Attributes["aria-rowindex"] = (displayIndex + 2).ToString(CultureInfo.InvariantCulture);
        if (isSelected)
        {
            rowEl.Attributes["data-selected"] = "true";
            rowEl.Attributes["aria-selected"] = "true";
        }
        if (isFocused)
        {
            rowEl.Attributes["data-focused"] = "true";
        }
        if (capturedDisabled)
        {
            rowEl.Attributes["aria-disabled"] = "true";
        }

        return rowEl;
    }

    private static Node BuildSortGlyph(bool isSorted, bool isDescending, ArcMotionLevel motion)
    {
        // Official Arc SortableDataTable sort icon:
        // Persistent single ArrowUp glyph so CSS/spring transforms smoothly interpolate 0deg <-> 180deg
        // without unmounting the SVG node. Unsorted columns stay visually quiet until hovered/focused.
        string deg = isDescending ? "180deg" : "0deg";
        string scale = isSorted ? "1" : "0.75";
        string transformStyle = motion switch
        {
            ArcMotionLevel.Off => $"transform: rotate({deg}) scale({scale});",
            ArcMotionLevel.Reduced => $"transform: rotate({deg}) scale({scale}); transition: opacity 120ms ease;",
            _ => $"transform: rotate({deg}) scale({scale}); transition: transform 467ms var(--ease-arc-snappy), opacity 200ms var(--ease-arc-enter);",
        };

        var glyph = ArcParts.Glyph(ArcIcons.ArrowUp, "size-4 shrink-0 pointer-events-none");
        var iconHost = new Span
        {
            Key = "__sort-glyph",
            Class = ArcParts.Cn(
                "inline-flex size-4 shrink-0 items-center justify-center pointer-events-none",
                isSorted
                    ? "opacity-100 text-foreground"
                    : "opacity-0 text-muted group-hover:opacity-60 group-focus-visible:opacity-60"),
            Style = transformStyle,
            Children = [glyph],
        };
        iconHost.Attributes["aria-hidden"] = "true";
        iconHost.Attributes["data-slot"] = "arc-table-sort-icon";
        iconHost.Attributes["data-direction"] = !isSorted ? "none" : (isDescending ? "desc" : "asc");
        return iconHost;
    }

    private static UIButton BuildCheckboxButton(
        string key,
        bool isChecked,
        bool isIndeterminate,
        bool disabled,
        string ariaLabel,
        string slot,
        ArcMotionLevel motion,
        Action<PointerEvent> onClick)
    {
        bool isOn = isChecked || isIndeterminate;
        var children = new NodeList(isOn ? 1 : 0);
        if (isIndeterminate)
        {
            children.Add(ArcParts.Glyph(ArcIcons.Minus, "size-3 pointer-events-none"));
        }
        else if (isChecked)
        {
            children.Add(ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none"));
        }

        var btn = new UIButton
        {
            Key = key,
            Role = Role.CheckBox,
            Disabled = disabled,
            Class = ArcParts.Cn(
                "inline-flex items-center justify-center rounded-[5px] border outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                motion == ArcMotionLevel.Off ? null : "transition-colors duration-150",
                disabled ? "opacity-40 cursor-not-allowed" : "cursor-pointer",
                isOn
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border-strong bg-surface hover:border-foreground"),
            Style = FormattableString.Invariant($"width: {TableTokens.CheckboxExtent:F0}px; height: {TableTokens.CheckboxExtent:F0}px;"),
            OnClick = onClick,
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["aria-checked"] = isIndeterminate ? "mixed" : (isChecked ? "true" : "false");
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["data-state"] = isIndeterminate ? "indeterminate" : (isChecked ? "checked" : "unchecked");
        return btn;
    }

    private Div BuildResizeHandle(TableColumn col)
    {
        string colKey = col.Key;
        double minWidth = col.MinWidth ?? TableTokens.MinColumnWidth;
        var handle = new Div
        {
            Class = "w-2 self-stretch shrink-0 cursor-col-resize hover:bg-accent/35 rounded-sm ml-1 touch-none select-none",
            OnPointerDown = e =>
            {
                if (e.Button != PointerButtons.Left) return;
                e.StopPropagation();
                e.PreventDefault();
                ClearResizeOverrides();
                _resizingColumnKey = colKey;
                _resizePointerId = e.PointerId;
                _resizeStartX = e.Position.X;
                _hasPendingResize = false;
                CollectColumnElements(_tableRootRef.Current, colKey, _resizingColElements);
                double measuredW = _resizingColElements.Count > 0 && _resizingColElements[0].BoundingRect.Width > 1f
                    ? _resizingColElements[0].BoundingRect.Width
                    : ParseWidthOrDefault(col.Width, Math.Max(minWidth, 140.0));
                _resizeStartWidth = _resizedWidths.TryGetValue(colKey, out double existing)
                    ? existing
                    : Math.Max(minWidth, measuredW);
                if (e.CurrentTarget is { } handleEl)
                {
                    handleEl.SetPointerCapture(e.PointerId);
                    _resizingHandleEl = handleEl;
                    handleEl.SetStyleOverride("background-color", "var(--arc-accent)");
                }
            },
            OnPointerMove = e =>
            {
                if (!string.Equals(_resizingColumnKey, colKey, StringComparison.Ordinal) || _resizePointerId != e.PointerId)
                {
                    return;
                }
                e.StopPropagation();
                double next = Math.Max(minWidth, _resizeStartWidth + (e.Position.X - _resizeStartX));
                if (!_resizedWidths.TryGetValue(colKey, out double prev) || Math.Abs(prev - next) >= 0.5)
                {
                    _resizedWidths[colKey] = next;
                    _hasPendingResize = true;
                    string wStr = FormattableString.Invariant($"{next:0.##}px");
                    for (int i = 0; i < _resizingColElements.Count; i++)
                    {
                        var cell = _resizingColElements[i];
                        if (cell.IsAttached)
                        {
                            cell.SetStyleOverrides([new("width", wStr), new("flex", "0 0 auto")]);
                        }
                    }
                    if (_innerWrapperRef.Current is { IsAttached: true } innerEl)
                    {
                        double minW = ComputeInnerMinWidth(
                            Columns ?? Array.Empty<TableColumn>(),
                            ResolveSelectionMode() == TableSelectionMode.Multiple,
                            _lastVirtualized || MaxHeight.HasValue || FillHeight);
                        if (minW > 0.0)
                        {
                            innerEl.SetStyleOverride("min-width", FormattableString.Invariant($"{minW:0.##}px"));
                        }
                    }
                }
            },
            OnPointerUp = e => FinishColumnResize(e, colKey, cancelled: false),
            OnPointerCancel = e => FinishColumnResize(e, colKey, cancelled: true),
        };
        handle.Attributes["data-slot"] = "arc-table-resize-handle";
        handle.Attributes["aria-hidden"] = "true";
        return handle;
    }

    private void FinishColumnResize(PointerEvent e, string colKey, bool cancelled)
    {
        if (!string.Equals(_resizingColumnKey, colKey, StringComparison.Ordinal) || _resizePointerId != e.PointerId)
        {
            return;
        }
        e.StopPropagation();
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        bool commit = _hasPendingResize;
        double startW = _resizeStartWidth;
        _resizingColumnKey = null;
        _resizePointerId = null;
        _hasPendingResize = false;
        ClearResizeOverrides();
        if (cancelled && commit)
        {
            _resizedWidths[colKey] = startW;
            _columnWidthVersion.Value = _columnWidthVersion.Peek() + 1;
        }
        else if (commit)
        {
            _columnWidthVersion.Value = _columnWidthVersion.Peek() + 1;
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
            var cell = _resizingColElements[i];
            cell.SetStyleOverride("width", null);
            cell.SetStyleOverride("flex", null);
        }
        _resizingColElements.Clear();
        _innerWrapperRef.Current?.SetStyleOverride("min-width", null);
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

    private void BuildLoadingSkeletonRows(
        NodeList bodyChildren,
        IReadOnlyList<TableColumn> columns,
        bool isMultiSelect,
        TablePalette palette,
        ArcMotionLevel motion,
        string padXClass,
        string primaryPadXClass,
        string rowPyClass)
    {
        int count = Math.Clamp(SkeletonRows, 1, 12);
        var container = new Div
        {
            Class = "flex flex-col w-full",
            Children = new NodeList(count),
        };
        container.Attributes["data-slot"] = "arc-table-loading";

        for (int r = 0; r < count; r++)
        {
            var cells = new NodeList(columns.Count + (isMultiSelect ? 1 : 0));
            if (isMultiSelect)
            {
                double selectWidth = TableTokens.SelectColumnWidthFor(Density);
                cells.Add(new Div
                {
                    Key = "sk-sel",
                    Class = "flex self-stretch shrink-0 items-center justify-center pl-2",
                    Style = FormattableString.Invariant($"width: {selectWidth:F0}px;"),
                    Children =
                    [
                        new Div
                        {
                            Class = "rounded-[5px]",
                            Style = FormattableString.Invariant($"width: 18px; height: 18px; background-color: {palette.SkeletonBaseCss};"),
                        },
                    ],
                });
            }

            for (int c = 0; c < columns.Count; c++)
            {
                var col = columns[c];
                int pct = 52 + ((r * 17 + c * 23) % 36);
                string cellPadClass = (c == 0 && isMultiSelect) ? primaryPadXClass : padXClass;
                string? widthStyle = ResolveColumnWidthStyle(col, out bool hasFixedWidth);
                string flexClass = hasFixedWidth ? "shrink-0 min-w-0" : "flex-1 min-w-0";
                cells.Add(new Div
                {
                    Key = "sk-" + col.Key,
                    Class = TailwindMerge.Cn(flexClass, "flex self-stretch items-center", cellPadClass, rowPyClass, col.EffectiveAlignment == TableColumnAlignment.Right ? "justify-end" : "justify-start"),
                    Style = widthStyle,
                    Children =
                    [
                        new Div
                        {
                            Class = ArcParts.Cn("h-3.5 rounded", motion == ArcMotionLevel.Full ? "animate-pulse" : null),
                            Style = FormattableString.Invariant($"width: {pct}%; background-color: {palette.SkeletonBaseCss};"),
                        },
                    ],
                });
            }

            container.Children.Add(new Div
            {
                Key = FormattableString.Invariant($"sk-row-{r}"),
                Class = "flex w-full items-stretch border-b border-border-subtle last:border-b-0",
                Style = FormattableString.Invariant($"min-height: {ResolveRowHeight():F0}px;"),
                Children = cells,
            });
        }

        bodyChildren.Add(container);
    }

    private Div BuildLoadingVeil(TablePalette palette, ArcMotionLevel motion)
    {
        var veil = new Div
        {
            Class = "absolute inset-0 z-20 flex items-center justify-center gap-2.5 backdrop-blur-[1px]",
            Style = $"background-color: {Oklch.ToCssHex(Oklch.WithAlpha(palette.Surface, 0.72))};",
            Children =
            [
                motion == ArcMotionLevel.Off
                    ? ArcParts.Glyph(ArcIcons.LoaderCircle, "size-4 text-accent")
                    : new ArcSpinner { Class = "size-4 text-accent" },
                new UIText(LoadingMessage ?? "Loading rows") { Class = "text-sm font-medium text-muted" },
            ],
        };
        veil.Attributes["data-slot"] = "arc-table-loading";
        return veil;
    }

    private Div BuildFooter(
        int totalRows,
        int selectedCount,
        bool isMultiSelect,
        TablePalette palette,
        ArcMotionLevel motion,
        string transitionClass)
    {
        double footerHeight = TableTokens.FooterHeightFor(Density);
        string padClass = Density == TableDensity.Compact ? "px-3" : "px-4";
        var footerChildren = new NodeList(3);

        if (isMultiSelect)
        {
            bool hasSelection = selectedCount > 0;
            string countText = hasSelection
                ? FormattableString.Invariant($"{selectedCount} {SelectedNoun}")
                : FormattableString.Invariant($"{totalRows} {(totalRows == 1 ? ItemNameOne : ItemNameOther)}");

            footerChildren.Add(new UIText(countText)
            {
                Key = "__footer-count",
                Class = ArcParts.Cn(
                    Density == TableDensity.Compact ? "text-xs font-medium tabular-nums" : "text-sm tabular-nums",
                    transitionClass,
                    hasSelection ? "text-foreground" : "text-muted"),
            });

            if (hasSelection)
            {
                var clearBtn = new UIButton
                {
                    Key = "__footer-clear",
                    Class = ArcParts.Cn(
                        "inline-flex items-center rounded-control px-3 font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        Density == TableDensity.Compact ? "text-xs" : "text-sm",
                        transitionClass,
                        motion == ArcMotionLevel.Full ? "animate-arc-pop-in" : null),
                    Style = FormattableString.Invariant($"height: {(Density == TableDensity.Compact ? TableTokens.CompactClearButtonHeight : TableTokens.ClearButtonHeight):F0}px;"),
                    OnClick = _ => ClearSelection(),
                    Children = [new UIText(ClearSelectionLabel)],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-table-clear-selection";
                footerChildren.Add(clearBtn);
            }
        }

        if (Footer is not null)
        {
            footerChildren.Add(new Div
            {
                Key = "__footer-custom",
                Class = "ml-auto flex items-center gap-2",
                Children = [Footer],
            });
        }

        var footer = new Div
        {
            Class = ArcParts.Cn(
                "flex items-center justify-between gap-3 border-t border-border bg-surface",
                padClass),
            Style = FormattableString.Invariant($"min-height: {footerHeight:F0}px;"),
            Children = footerChildren,
        };
        footer.Attributes["data-slot"] = "arc-table-footer";
        return footer;
    }

    // --- Event handlers ---

    private void HandleScroll(ScrollEvent e)
    {
        _scrollTop = Math.Max(0.0, e.Offset.Y);
        UpdateVirtualWindowIfChanged(_scrollTop);
    }

    private void UpdateVirtualWindowIfChanged(double scrollTop)
    {
        if (!_lastVirtualized || _lastTotalRows <= 0)
        {
            return;
        }
        var next = TableViewIndex.ComputeWindow(
            _lastTotalRows,
            scrollTop,
            ResolveViewportHeight(),
            ResolveRowHeight(),
            OverscanRows);

        if (next.StartIndex != _lastWindowStart || next.EndIndex != _lastWindowEnd)
        {
            _lastWindowStart = next.StartIndex;
            _lastWindowEnd = next.EndIndex;
            _windowRevision.Value = _windowRevision.Peek() + 1;
        }
    }

    private void ToggleSort(string key)
    {
        string? currentKey = ActiveSortKey;
        TableSortDirection currentDir = ActiveSortDirection;
        bool sameColumn = string.Equals(currentKey, key, StringComparison.Ordinal);

        TableSortDirection nextDir;
        string? nextKey;
        if (!sameColumn || currentDir == TableSortDirection.None)
        {
            nextKey = key;
            nextDir = TableSortDirection.Ascending;
        }
        else if (currentDir == TableSortDirection.Ascending)
        {
            nextKey = key;
            nextDir = TableSortDirection.Descending;
        }
        else if (IsSortClearable)
        {
            nextKey = null;
            nextDir = TableSortDirection.None;
        }
        else
        {
            nextKey = key;
            nextDir = TableSortDirection.Ascending;
        }

        if (SortKey is null && SortDirection is null)
        {
            _hasUserSort = true;
            _uncontrolledSortKey.Value = nextKey;
            _uncontrolledSortDir.Value = nextDir;
        }
        SortChanged?.Invoke(nextKey, nextDir);
    }

    private void HandleRowClick(PointerEvent e, TableRow row, int displayIndex, int originalIndex)
    {
        if (row.Disabled)
        {
            return;
        }

        _focusedDisplayIndex.Value = displayIndex;

        var mode = ResolveSelectionMode();
        if (mode == TableSelectionMode.Multiple)
        {
            if (SelectsOnRowClick)
            {
                ToggleMultiRow(row.Id, displayIndex, extendRange: e.Modifiers.HasFlag(KeyModifiers.Shift));
            }
        }
        else if (mode == TableSelectionMode.Single || SelectedIndexChanged is not null || SelectedIndex.HasValue)
        {
            if (SelectedIndex is null)
            {
                _uncontrolledSelectedIndex.Value = originalIndex;
            }
            SelectedIndexChanged?.Invoke(originalIndex);
        }
        else
        {
            // Keep original fallback: clicking any row updates uncontrolled selected index
            _uncontrolledSelectedIndex.Value = originalIndex;
        }
    }

    private void HandleRowDoubleClick(PointerEvent e, TableRow row, int displayIndex, int originalIndex)
    {
        if (row.Disabled || OnRowActivated is null || e.DefaultPrevented)
        {
            return;
        }
        if (IsInteractiveDescendant(e.Target, e.CurrentTarget))
        {
            return;
        }

        _focusedDisplayIndex.Value = displayIndex;
        OnRowActivated(row, originalIndex);
    }

    private static bool IsInteractiveDescendant(Element? target, Element? stopAt)
    {
        for (var cur = target; cur is not null && !ReferenceEquals(cur, stopAt); cur = cur.Parent)
        {
            string tag = cur.Tag;
            if (string.Equals(tag, "button", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tag, "input", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tag, "textarea", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tag, "select", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tag, "a", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            string? role = cur.GetAttribute("role");
            if (string.Equals(role, "button", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "checkbox", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "link", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "switch", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "textbox", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "combobox", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(cur.GetAttribute("data-slot"), "arc-table-checkbox", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private void ToggleSelectAll()
    {
        var rows = Rows ?? Array.Empty<TableRow>();
        var order = _viewIndex.Order;
        var current = ResolveSelectedIdSet();
        int selectableCount = CountSelectableInView(rows, order);
        int selectedCount = CountSelectedInView(current);

        if (selectableCount > 0 && selectedCount == selectableCount)
        {
            CommitMultiSelection(new HashSet<string>(StringComparer.Ordinal));
        }
        else
        {
            SelectAll();
        }
    }

    private void ToggleMultiRow(string rowId, int displayIndex, bool extendRange)
    {
        var rows = Rows ?? Array.Empty<TableRow>();
        var order = _viewIndex.Order;
        var current = ResolveSelectedIdSet();
        var next = new HashSet<string>(current, StringComparer.Ordinal);
        bool shouldSelect = !current.Contains(rowId);

        int fromDisplay = -1;
        if (extendRange && _anchorRowId is not null && _viewIndex.TryGetDisplayIndex(_anchorRowId, out int anchorIdx))
        {
            fromDisplay = anchorIdx;
        }

        if (fromDisplay >= 0 && displayIndex >= 0 && displayIndex < order.Length)
        {
            int lo = Math.Min(fromDisplay, displayIndex);
            int hi = Math.Max(fromDisplay, displayIndex);
            for (int d = lo; d <= hi; d++)
            {
                var r = rows[order[d]];
                if (r.Disabled)
                {
                    continue;
                }
                if (shouldSelect)
                {
                    next.Add(r.Id);
                }
                else
                {
                    next.Remove(r.Id);
                }
            }
        }
        else
        {
            if (shouldSelect)
            {
                next.Add(rowId);
            }
            else
            {
                next.Remove(rowId);
            }
        }

        _anchorRowId = rowId;
        CommitMultiSelection(next);
    }

    private void CommitMultiSelection(HashSet<string> next)
    {
        var rows = Rows ?? Array.Empty<TableRow>();
        var order = _viewIndex.Order;

        if (SelectedIds is null)
        {
            _uncontrolledSelectedIds.Clear();
            foreach (var id in next)
            {
                _uncontrolledSelectedIds.Add(id);
            }
            _selectionVersion.Value = _selectionVersion.Peek() + 1;
        }

        if (SelectedIdsChanged is not null)
        {
            var orderedIds = new List<string>(next.Count);
            for (int i = 0; i < order.Length; i++)
            {
                string id = rows[order[i]].Id;
                if (next.Contains(id))
                {
                    orderedIds.Add(id);
                }
            }
            SelectedIdsChanged(orderedIds);
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || IsInteractiveDescendant(e.Target, e.CurrentTarget))
        {
            return;
        }
        int total = _viewIndex.Count;
        if (e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (SelectedCount > 0)
            {
                e.PreventDefault();
                ClearSelection();
            }
            return;
        }

        if (ArcPlatformShortcuts.HasPrimaryModifier(e) && (e.PhysicalKey == PhysicalKey.KeyA || string.Equals(e.Key, "a", StringComparison.OrdinalIgnoreCase)))
        {
            if (ResolveSelectionMode() == TableSelectionMode.Multiple && total > 0)
            {
                e.PreventDefault();
                SelectAll();
            }
            return;
        }

        if (total == 0)
        {
            return;
        }

        int current = _focusedDisplayIndex.Peek();
        int page = Math.Max(1, (int)(ResolveViewportHeight() / ResolveRowHeight()) - 1);

        int? nextFocus = null;
        if (e.PhysicalKey == PhysicalKey.ArrowDown || string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
        {
            nextFocus = current < 0 ? 0 : Math.Min(total - 1, current + 1);
        }
        else if (e.PhysicalKey == PhysicalKey.ArrowUp || string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
        {
            nextFocus = current < 0 ? 0 : Math.Max(0, current - 1);
        }
        else if (e.PhysicalKey == PhysicalKey.Home || string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            nextFocus = 0;
        }
        else if (e.PhysicalKey == PhysicalKey.End || string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            nextFocus = total - 1;
        }
        else if (e.PhysicalKey == PhysicalKey.PageDown || string.Equals(e.Key, "PageDown", StringComparison.Ordinal))
        {
            nextFocus = current < 0 ? Math.Min(total - 1, page) : Math.Min(total - 1, current + page);
        }
        else if (e.PhysicalKey == PhysicalKey.PageUp || string.Equals(e.Key, "PageUp", StringComparison.Ordinal))
        {
            nextFocus = current < 0 ? 0 : Math.Max(0, current - page);
        }
        else if (e.PhysicalKey == PhysicalKey.Space || string.Equals(e.Key, " ", StringComparison.Ordinal))
        {
            int target = current < 0 ? 0 : Math.Min(total - 1, current);
            int originalIdx = _viewIndex.Order[target];
            var row = (Rows ?? Array.Empty<TableRow>())[originalIdx];
            if (!row.Disabled)
            {
                e.PreventDefault();
                _focusedDisplayIndex.Value = target;
                var mode = ResolveSelectionMode();
                if (mode == TableSelectionMode.Multiple)
                {
                    ToggleMultiRow(row.Id, target, extendRange: e.Modifiers.HasFlag(KeyModifiers.Shift));
                }
                else
                {
                    if (SelectedIndex is null)
                    {
                        _uncontrolledSelectedIndex.Value = originalIdx;
                    }
                    SelectedIndexChanged?.Invoke(originalIdx);
                }
            }
            return;
        }
        else if (e.PhysicalKey == PhysicalKey.Enter || e.PhysicalKey == PhysicalKey.NumpadEnter || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            int target = current < 0 ? 0 : Math.Min(total - 1, current);
            int originalIdx = _viewIndex.Order[target];
            var row = (Rows ?? Array.Empty<TableRow>())[originalIdx];
            if (!row.Disabled)
            {
                e.PreventDefault();
                _focusedDisplayIndex.Value = target;
                if (OnRowActivated is not null)
                {
                    OnRowActivated(row, originalIdx);
                }
                else if (ResolveSelectionMode() == TableSelectionMode.Multiple)
                {
                    ToggleMultiRow(row.Id, target, extendRange: e.Modifiers.HasFlag(KeyModifiers.Shift));
                }
                else
                {
                    if (SelectedIndex is null)
                    {
                        _uncontrolledSelectedIndex.Value = originalIdx;
                    }
                    SelectedIndexChanged?.Invoke(originalIdx);
                }
            }
            return;
        }

        if (nextFocus.HasValue)
        {
            e.PreventDefault();
            _focusedDisplayIndex.Value = nextFocus.Value;
            if (_lastVirtualized || MaxHeight.HasValue || FillHeight)
            {
                ScrollToRow(nextFocus.Value);
            }
        }
    }

    // --- Helpers ---

    private TableSelectionMode ResolveSelectionMode()
    {
        if (SelectionMode.HasValue)
        {
            return SelectionMode.Value;
        }
        if (Selectable)
        {
            return TableSelectionMode.Multiple;
        }
        if (SelectedIndex.HasValue || SelectedIndexChanged is not null)
        {
            return TableSelectionMode.Single;
        }
        return TableSelectionMode.None;
    }

    private TableSortDirection ResolveSortDirection(string? activeKey)
        => ResolveSortDirection(activeKey, _uncontrolledSortDir.Peek());

    private TableSortDirection ResolveSortDirection(string? activeKey, TableSortDirection uncontrolled)
    {
        if (string.IsNullOrEmpty(activeKey))
        {
            return TableSortDirection.None;
        }
        if (SortDirection.HasValue)
        {
            return SortDirection.Value;
        }
        return uncontrolled == TableSortDirection.None && SortKey is not null
            ? TableSortDirection.Ascending
            : uncontrolled;
    }

    private HashSet<string> ResolveSelectedIdSet()
    {
        if (SelectedIds is null)
        {
            return _uncontrolledSelectedIds;
        }
        if (SelectedIds is HashSet<string> hs)
        {
            return hs;
        }
        return new HashSet<string>(SelectedIds, StringComparer.Ordinal);
    }

    private int CountSelectedInView(HashSet<string> selectedIds)
    {
        if (selectedIds.Count == 0)
        {
            return 0;
        }
        var rows = Rows ?? Array.Empty<TableRow>();
        var order = _viewIndex.Order;
        int count = 0;
        for (int i = 0; i < order.Length; i++)
        {
            var row = rows[order[i]];
            if (!row.Disabled && selectedIds.Contains(row.Id))
            {
                count++;
            }
        }
        return count;
    }

    private static int CountSelectableInView(IReadOnlyList<TableRow> rows, int[] order)
    {
        int count = 0;
        for (int i = 0; i < order.Length; i++)
        {
            if (!rows[order[i]].Disabled)
            {
                count++;
            }
        }
        return count;
    }

    private double ResolveRowHeight() => EstimatedRowHeight ?? TableTokens.RowHeightFor(Density);

    private double ResolveViewportHeight()
    {
        if (!FillHeight && MaxHeight.HasValue && MaxHeight.Value > 0)
        {
            return MaxHeight.Value;
        }
        double measured = _scrollController.ViewportSize.Height;
        if (measured > 32)
        {
            return measured;
        }
        if (_bodyRef.Current is { } bodyEl && bodyEl.BoundingRect.IsFinite && bodyEl.BoundingRect.Height > 32f)
        {
            return bodyEl.BoundingRect.Height;
        }
        return MaxHeight is > 0 ? MaxHeight.Value : TableTokens.DefaultViewportHeight;
    }

    private double ComputeInnerMinWidth(IReadOnlyList<TableColumn> columns, bool isMultiSelect, bool scrollableBody)
    {
        bool enforceMinWidth = columns.Count >= 3;
        bool hasExplicitOrResized = false;
        double sum = isMultiSelect ? TableTokens.SelectColumnWidthFor(Density) : 0.0;

        for (int i = 0; i < columns.Count; i++)
        {
            var col = columns[i];
            if (_resizedWidths.TryGetValue(col.Key, out double resizedPx) && resizedPx > 0.0)
            {
                sum += resizedPx;
                hasExplicitOrResized = true;
            }
            else if (TryParsePixelWidth(col.Width, out double fixedPx))
            {
                sum += fixedPx;
                hasExplicitOrResized = true;
            }
            else if (col.MinWidth.HasValue && col.MinWidth.Value > 0.0)
            {
                sum += col.MinWidth.Value;
                hasExplicitOrResized = true;
            }
            else
            {
                sum += TableTokens.MinColumnWidth;
            }
        }

        if (hasExplicitOrResized && scrollableBody)
        {
            // Reserve allowance for Classic vertical scrollbar gutter so resized/fixed columns never trigger horizontal overflow in body
            sum += 12.0;
        }

        double floor = enforceMinWidth ? TableTokens.MinTableWidth : 0.0;
        if (!enforceMinWidth && !hasExplicitOrResized)
        {
            return 0.0;
        }
        return Math.Max(floor, sum);
    }

    private static bool TryParsePixelWidth(string? width, out double pixels)
    {
        pixels = 0.0;
        if (string.IsNullOrWhiteSpace(width))
        {
            return false;
        }
        ReadOnlySpan<char> span = width.AsSpan().Trim();
        if (span.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^2].TrimEnd();
        }
        else if (span.EndsWith("%", StringComparison.Ordinal) || span.EndsWith("rem", StringComparison.OrdinalIgnoreCase) || span.EndsWith("em", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        return double.TryParse(span, NumberStyles.Float, CultureInfo.InvariantCulture, out pixels) && pixels > 0.0;
    }

    private TableSortDirection ResolveUncontrolledSortDirectionPeek()
    {
        if (!_hasUserSort && SortKey is null && SortDirection is null && !string.IsNullOrEmpty(DefaultSortKey))
        {
            return DefaultSortDirection == TableSortDirection.None ? TableSortDirection.Ascending : DefaultSortDirection;
        }
        return _uncontrolledSortDir.Peek();
    }

    private static long ComputeOrderHash(IReadOnlyList<TableRow> rows, int[] order, string? sortKey, TableSortDirection sortDir)
    {
        unchecked
        {
            long h = 1469598103934665603L;
            h = (h ^ (long)sortDir) * 1099511628211L;
            if (sortKey is not null)
            {
                h = (h ^ StringComparer.Ordinal.GetHashCode(sortKey)) * 1099511628211L;
            }
            h = (h ^ order.Length) * 1099511628211L;
            int sample = Math.Min(order.Length, 64);
            for (int i = 0; i < sample; i++)
            {
                h = (h ^ StringComparer.Ordinal.GetHashCode(rows[order[i]].Id)) * 1099511628211L;
            }
            return h;
        }
    }

    private string? ResolveColumnWidthStyle(TableColumn col, out bool hasFixedWidth)
    {
        if (_resizedWidths.TryGetValue(col.Key, out double px))
        {
            hasFixedWidth = true;
            return FormattableString.Invariant($"width: {px:F0}px; flex: 0 0 {px:F0}px;");
        }
        if (!string.IsNullOrWhiteSpace(col.Width))
        {
            hasFixedWidth = true;
            return $"width: {col.Width}; flex: 0 0 {col.Width};";
        }
        hasFixedWidth = false;
        if (col.MinWidth.HasValue)
        {
            return FormattableString.Invariant($"min-width: {col.MinWidth.Value:F0}px;");
        }
        return null;
    }

    private static double ParseWidthOrDefault(string? width, double fallback)
    {
        if (string.IsNullOrWhiteSpace(width))
        {
            return fallback;
        }
        ReadOnlySpan<char> span = width.AsSpan().Trim();
        if (span.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^2].TrimEnd();
        }
        return double.TryParse(span, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0
            ? v
            : fallback;
    }

    private static string? CombineStyles(string? a, string? b)
    {
        if (string.IsNullOrEmpty(a)) return b;
        if (string.IsNullOrEmpty(b)) return a;
        return a + " " + b;
    }
}
