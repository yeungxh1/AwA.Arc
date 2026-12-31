using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Sort direction for <see cref="TreeTable"/> columns.</summary>
public enum TreeTableSortDirection
{
    None,
    Ascending,
    Descending,
}

/// <summary>Column definition for <see cref="TreeTable"/>.</summary>
public sealed record TreeTableColumn(
    string Key,
    string Header,
    bool AlignRight = false,
    bool Sortable = false,
    string? Width = null,
    TreeTableAggregateKind Aggregate = TreeTableAggregateKind.None,
    string? AggregateFormat = null,
    Func<IReadOnlyList<TreeTableRow>, string>? AggregateReducer = null,
    bool Editable = false,
    Func<TreeTableCellContext, Node>? CellTemplate = null,
    Func<TreeTableCellEditContext, Node>? CellEditorTemplate = null,
    Func<TreeTableRow, string, string?>? Validator = null);

/// <summary>Hierarchical row item for <see cref="TreeTable"/>.</summary>
public sealed record TreeTableRow(
    string Id,
    IReadOnlyDictionary<string, string> Cells,
    IReadOnlyList<TreeTableRow>? Children = null,
    SvgDocument? Icon = null,
    string? Badge = null,
    bool Disabled = false,
    bool HasChildren = false);

/// <summary>
/// High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers,
/// crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons,
/// Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering,
/// full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.
/// </summary>
public sealed partial class TreeTable : Component
{
    private readonly TreeTableProjectionEngine _projection = new();
    private readonly RowFlipAnimator _flipAnimator = new();
    private readonly RowAccordionAnimator<TreeTableLine> _accordion = new();
    private readonly Ref<Element> _rowsHostRef = new();
    private readonly State<Dictionary<string, bool>> _expandedOverrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<int> _expandedVersion = new(0);
    private readonly State<int> _exitCleanupVersion = new(0);
    private readonly State<int> _loadVersion = new(0);
    private readonly Dictionary<string, IReadOnlyList<TreeTableRow>> _loadedChildren = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TreeNodeLoadState> _loadStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _loadErrors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CancellationTokenSource> _loadCts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _loadGenerations = new(StringComparer.Ordinal);
    private readonly Func<string, string, string?> _aggregateLookup;
    private bool _mounted;
    private string? _pendingExpandParent;

    public TreeTable()
    {
        _aggregateLookup = _projection.GetAggregatedValue;
    }
    private readonly State<HashSet<string>> _uncontrolledSelection = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string?> _uncontrolledSortKey = new((string?)null);
    private readonly State<TreeTableSortDirection> _uncontrolledSortDir = new(TreeTableSortDirection.None);
    private readonly State<string> _uncontrolledFilter = new("");
    private readonly State<string?> _focusedId = new((string?)null);
    private readonly State<double> _scrollTop = new(0.0);
    private readonly State<(string RowId, string ColumnKey)?> _editingCell = new(((string, string)?)null);
    private readonly State<string> _editDraft = new("");
    private readonly State<string?> _editError = new((string?)null);
    private readonly State<int> _editVersion = new(0);
    private readonly Dictionary<(string RowId, string ColumnKey), (string SourceValue, string CurrentValue)> _cellOverrides = new();
    private readonly List<(string RowId, string ColumnKey, string OldValue, string NewValue)> _undoStack = new();
    private readonly List<(string RowId, string ColumnKey, string OldValue, string NewValue)> _redoStack = new();
    private string? _pendingFocusRestoreRowId;

    private string? _hoveredId;
    private readonly Dictionary<string, (Ref<Element> RowRef, bool IsSelected, bool IsOddStripe)> _rowHoverMeta = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Ref<Element>>> _guideRefsByBranch = new(StringComparer.Ordinal);
    private readonly List<List<Ref<Element>>> _guideRefListPool = new();
    private readonly HashSet<Element> _overriddenRowEls = new();
    private readonly HashSet<Element> _overriddenGuideEls = new();
    private Action<string, Ref<Element>>? _registerGuideRefDelegate;

    private bool _readyNotified;
    private TreeTableViewportWindow _lastWindow;
    private TreeTablePalette? _lastPalette;
    private HashSet<string> _lastSelectedSet = new(StringComparer.Ordinal);
    private string? _lastActiveBranchId;
    private string? _lastSortSignature;
    private bool _hasSortSignature;

    /// <summary>Column schema rendered in the header and each row.</summary>
    public IReadOnlyList<TreeTableColumn> Columns { get; set; } = Array.Empty<TreeTableColumn>();

    /// <summary>Root hierarchical rows.</summary>
    public IReadOnlyList<TreeTableRow> Rows { get; set; } = Array.Empty<TreeTableRow>();

    /// <summary>Controlled expanded row IDs. When null, expansion state is managed internally.</summary>
    public IReadOnlyCollection<string>? ExpandedIds { get; set; }

    /// <summary>Initial expanded row IDs in uncontrolled mode.</summary>
    public IReadOnlyCollection<string>? DefaultExpandedIds { get; set; }

    /// <summary>Invoked when a row is expanded or collapsed.</summary>
    public Action<IReadOnlyList<string>>? ExpandedIdsChanged { get; set; }

    /// <summary>Enables row selection checkboxes.</summary>
    public bool Selectable { get; set; }

    /// <summary>Control-level read-only mode (distinct from per-row <see cref="TreeTableRow.Disabled"/>). Disables check toggles and cell edits while keeping expand/collapse and keyboard navigation active.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Enables inline cell editing across all non-aggregated columns (or leave false and mark individual <see cref="TreeTableColumn.Editable"/> columns).</summary>
    public bool Editable { get; set; }

    /// <summary>Invoked when a cell edit is committed, undone, or redone.</summary>
    public Action<TreeTableCellEditEventArgs>? OnCellCommit { get; set; }

    /// <summary>Invoked before committing a cell edit; set <see cref="TreeTableCellValidatingEventArgs.ErrorMessage"/> to reject.</summary>
    public Action<TreeTableCellValidatingEventArgs>? OnCellValidating { get; set; }

    /// <summary>True while a cell editor is open.</summary>
    public bool IsEditing => _editingCell.Peek() is not null;

    /// <summary>Currently active editing cell coordinates, or null when idle.</summary>
    public (string RowId, string ColumnKey)? EditingCell => _editingCell.Peek();

    /// <summary>Current draft value for the active cell editor.</summary>
    public string EditingDraft => _editDraft.Peek();

    /// <summary>Current validation error for the active cell editor, or null when valid.</summary>
    public string? EditingError => _editError.Peek();

    /// <summary>True when at least one committed cell edit can be undone.</summary>
    public bool CanUndo => _undoStack.Count > 0;

    /// <summary>True when at least one undone cell edit can be redone.</summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>Async callback invoked when expanding a row whose <see cref="TreeTableRow.HasChildren"/> is true and children are not yet loaded.</summary>
    public Func<TreeTableRow, CancellationToken, Task<IReadOnlyList<TreeTableRow>>>? LoadChildrenAsync { get; set; }

    /// <summary>When true (default), checking a parent cascades to descendants and computes indeterminate ancestor states.</summary>
    public bool CascadeSelection { get; set; } = true;

    /// <summary>Controlled selected row IDs.</summary>
    public IReadOnlyCollection<string>? SelectedIds { get; set; }

    /// <summary>Invoked when the selection changes.</summary>
    public Action<IReadOnlyList<string>>? SelectedIdsChanged { get; set; }

    /// <summary>Controlled active sort column key.</summary>
    public string? SortKey { get; set; }

    /// <summary>Controlled active sort direction.</summary>
    public TreeTableSortDirection? SortDirection { get; set; }

    /// <summary>Invoked when a sortable column header is clicked.</summary>
    public Action<string?, TreeTableSortDirection>? SortChanged { get; set; }

    /// <summary>Invoked when a row is clicked or activated via Enter.</summary>
    public Action<TreeTableRow>? OnRowActivated { get; set; }

    /// <summary>Alternates subtle OKLCH-mixed row background shading.</summary>
    public bool Striped { get; set; }

    /// <summary>Draws 1px vertical tree indent guide hairlines with active-branch highlighting. Defaults to true.</summary>
    public bool ShowGuides { get; set; } = true;

    /// <summary>Shows a built-in ancestor-preserving search input bar above the sticky header.</summary>
    public bool ShowSearch { get; set; }

    /// <summary>Placeholder text for the built-in search input.</summary>
    public string SearchPlaceholder { get; set; } = "Filter rows...";

    /// <summary>Controlled filter query string (preserves ancestor paths for matching descendants).</summary>
    public string? FilterQuery { get; set; }

    /// <summary>Invoked when the search query changes.</summary>
    public Action<string>? FilterQueryChanged { get; set; }

    /// <summary>Row density override. When null, follows the active <see cref="ArcThemeManager"/> density.</summary>
    public TreeTableDensity? Density { get; set; }

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Enables viewport row virtualization for large trees. Defaults to true.</summary>
    public bool Virtualized { get; set; } = true;

    /// <summary>Explicit scroll viewport height in pixels. When null, large trees (&gt; <see cref="VirtualizationThreshold"/> rows) auto-window at 440px.</summary>
    public double? ViewportHeight { get; set; }

    /// <summary>Row count above which virtualization automatically activates when <see cref="ViewportHeight"/> is null.</summary>
    public int VirtualizationThreshold { get; set; } = TreeTableTokens.DefaultVirtualizationThreshold;

    /// <summary>Extra rows realized above and below the visible viewport band.</summary>
    public int Overscan { get; set; } = TreeTableTokens.DefaultOverscan;

    /// <summary>Optional table caption/aria-label.</summary>
    public string? Caption { get; set; }

    /// <summary>Message shown when <see cref="Rows"/> is empty or no rows match the active filter.</summary>
    public string EmptyMessage { get; set; } = "No rows to display.";

    /// <summary>Invoked once when the component is mounted for programmatic control or test inspection.</summary>
    public Action<TreeTable>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Inspection / Perf metrics ----

    /// <summary>Number of DOM rows materialized in the most recent build (bounded by viewport window when virtualized).</summary>
    public int RealizedRowCount => _lastWindow.RealizedCount;

    /// <summary>Total flattened visible rows in the current tree state.</summary>
    public int TotalVisibleRowCount => _projection.Lines.Count;

    /// <summary>First realized row index in the current viewport window.</summary>
    public int RealizedFirstIndex => _lastWindow.FirstIndex;

    /// <summary>Last realized row index in the current viewport window.</summary>
    public int RealizedLastIndex => _lastWindow.LastIndex;

    /// <summary>Whether viewport virtualization is active for the current render.</summary>
    public bool IsVirtualized => _lastWindow.IsVirtualized;

    /// <summary>Number of <see cref="Build"/> executions for performance verification.</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of tree flattening/sorting projections performed (cached across scroll/hover/focus).</summary>
    public int ProjectionCount => _projection.ProjectionCount;

    /// <summary>Current active branch ID whose vertical indent guides are highlighted.</summary>
    public string? ActiveBranchId => _lastActiveBranchId;

    /// <summary>Current focused row ID.</summary>
    public string? FocusedRowId => _focusedId.Peek();

    /// <summary>True only during an active sort FLIP or expand/collapse accordion animation; always <c>false</c> when idle.</summary>
    public bool HasActiveAnimationTimer => _flipAnimator.IsAnimating || _accordion.IsAnimating;

    internal double GetRowFlipOffset(string rowId) => _flipAnimator.GetCurrentOffsetY(rowId);

    /// <summary>Current tri-state check status of <paramref name="rowId"/>.</summary>
    public TreeTableCheckState GetCheckState(string rowId)
        => _projection.GetRowCheckState(rowId, _lastSelectedSet);

    /// <summary>Current async lazy-load state of <paramref name="rowId"/>.</summary>
    public TreeNodeLoadState GetLoadState(string rowId)
        => _loadStates.TryGetValue(rowId, out var state) ? state : TreeNodeLoadState.Idle;

    /// <summary>Most recent lazy-load error message for <paramref name="rowId"/>, or null when none.</summary>
    public string? GetLoadError(string rowId)
        => _loadErrors.TryGetValue(rowId, out var err) ? err : null;

    /// <summary>Computed subtree roll-up aggregate display text for <paramref name="rowId"/> and <paramref name="columnKey"/>, or null when not aggregated.</summary>
    public string? GetAggregatedValue(string rowId, string columnKey)
        => _projection.GetAggregatedValue(rowId, columnKey);

    /// <summary>Retries lazy-loading children for a failed row while preserving expansion state.</summary>
    public Task RetryLoadChildrenAsync(string rowId)
    {
        if (LoadChildrenAsync is null) return Task.CompletedTask;
        var row = FindRowAnywhere(rowId);
        return row is null ? Task.CompletedTask : BeginLoadChildrenAsync(row, preserveExistingChildren: true);
    }

    /// <summary>Reloads lazy children for <paramref name="rowId"/> while preserving expansion state of the row and matching descendants.</summary>
    public Task ReloadChildrenAsync(string rowId)
    {
        if (LoadChildrenAsync is null) return Task.CompletedTask;
        var row = FindRowAnywhere(rowId);
        return row is null ? Task.CompletedTask : BeginLoadChildrenAsync(row, preserveExistingChildren: true);
    }

    // ---- Programmatic API ----

    /// <summary>Expands all expandable rows in the tree.</summary>
    public void ExpandAll()
    {
        _accordion.Cancel();
        _pendingExpandParent = null;
        var expandable = _projection.ExpandableIds;
        if (expandable.Count == 0) return;

        if (ExpandedIds is not null)
        {
            ExpandedIdsChanged?.Invoke(new List<string>(expandable));
            return;
        }

        var nextMap = new Dictionary<string, bool>(expandable.Count, StringComparer.Ordinal);
        for (int i = 0; i < expandable.Count; i++)
        {
            nextMap[expandable[i]] = true;
        }
        _expandedOverrides.Value = nextMap;
        _expandedVersion.Value = _expandedVersion.Peek() + 1;
        ExpandedIdsChanged?.Invoke(new List<string>(expandable));
    }

    /// <summary>Collapses all rows in the tree.</summary>
    public void CollapseAll()
    {
        _accordion.Cancel();
        _pendingExpandParent = null;
        if (ExpandedIds is not null)
        {
            ExpandedIdsChanged?.Invoke(Array.Empty<string>());
            return;
        }

        var expandable = _projection.ExpandableIds;
        var nextMap = new Dictionary<string, bool>(expandable.Count, StringComparer.Ordinal);
        for (int i = 0; i < expandable.Count; i++)
        {
            nextMap[expandable[i]] = false;
        }
        _expandedOverrides.Value = nextMap;
        _expandedVersion.Value = _expandedVersion.Peek() + 1;
        _scrollTop.Value = 0.0;
        ExpandedIdsChanged?.Invoke(Array.Empty<string>());
    }

    /// <summary>Toggles between Expand All and Collapse All.</summary>
    public void ToggleExpandAll()
    {
        if (_projection.EveryExpandableOpen) CollapseAll();
        else ExpandAll();
    }

    /// <summary>Expands a specific row by ID.</summary>
    public void ExpandRow(string id) => SetExpanded(id, true);

    /// <summary>Collapses a specific row by ID.</summary>
    public void CollapseRow(string id) => SetExpanded(id, false);

    /// <summary>Clears the current selection.</summary>
    public void ClearSelection()
    {
        if (ReadOnly) return;
        if (SelectedIds is null)
        {
            _uncontrolledSelection.Value = new HashSet<string>(StringComparer.Ordinal);
        }
        SelectedIdsChanged?.Invoke(Array.Empty<string>());
    }

    /// <summary>Updates the active filter query (uncontrolled or invokes <see cref="FilterQueryChanged"/>).</summary>
    public void SetFilterQuery(string query)
    {
        _accordion.Cancel();
        _pendingExpandParent = null;
        string normalized = query ?? "";
        if (FilterQuery is null)
        {
            _uncontrolledFilter.Value = normalized;
        }
        _scrollTop.Value = 0.0;
        FilterQueryChanged?.Invoke(normalized);
    }

    /// <summary>Scrolls the virtualized viewport to bring <paramref name="rowId"/> into view.</summary>
    public void ScrollToRow(string rowId)
    {
        if (_projection.TryGetVisibleIndex(rowId, out int idx))
        {
            ScrollToIndex(idx);
        }
    }

    /// <summary>Scrolls the virtualized viewport to bring row <paramref name="index"/> into view.</summary>
    public void ScrollToIndex(int index)
    {
        if (!_lastWindow.IsVirtualized || _lastPalette is null)
        {
            return;
        }
        double nextOffset = TreeTableRowsHost.ComputeScrollOffsetForIndex(
            index,
            _scrollTop.Peek(),
            _lastWindow.EffectiveViewportHeight,
            _lastPalette.RowHeight);
        if (Math.Abs(nextOffset - _scrollTop.Peek()) > 0.5)
        {
            _scrollTop.Value = nextOffset;
        }
    }

    /// <summary>Programmatically sets the vertical scroll offset (in pixels) for the virtualized viewport.</summary>
    public void ScrollToOffset(double scrollTop)
    {
        double clamped = Math.Max(0.0, scrollTop);
        if (Math.Abs(clamped - _scrollTop.Peek()) > 0.5)
        {
            _scrollTop.Value = clamped;
        }
    }

    protected override void OnMount()
    {
        _mounted = true;
        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        _mounted = false;
        foreach (var cts in _loadCts.Values)
        {
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
            cts.Dispose();
        }
        _loadCts.Clear();
        _loadGenerations.Clear();
        _loadStates.Clear();
        _loadErrors.Clear();
        _loadedChildren.Clear();
        _flipAnimator.Dispose();
        _accordion.Dispose();
        _pendingExpandParent = null;
        _expandedOverrides.Peek().Clear();
        _uncontrolledSelection.Peek().Clear();
        _projection.InvalidateCache();
        _hasSortSignature = false;
        _lastSortSignature = null;
        _hoveredId = null;
        _rowHoverMeta.Clear();
        _guideRefsByBranch.Clear();
        _guideRefListPool.Clear();
        _overriddenRowEls.Clear();
        _overriddenGuideEls.Clear();
    }

    protected override Node Build()
    {
        BuildCount++;
        ClearHoverOverrides();

        var tokens = ArcThemeManager.Tokens;
        var effectiveDensity = Density ?? (tokens.Density == ArcDensity.Compact ? TreeTableDensity.Compact : TreeTableDensity.Regular);
        var palette = TreeTableTokens.ResolvePalette(tokens, effectiveDensity);
        _lastPalette = palette;

        var motionLevel = MotionLevelOverride ?? ArcThemeManager.MotionLevel;

        var columns = Columns ?? Array.Empty<TreeTableColumn>();
        var roots = Rows ?? Array.Empty<TreeTableRow>();
        var overrides = _expandedOverrides.Value;
        int expandedVersion = _expandedVersion.Value;
        int loadVersion = _loadVersion.Value;
        _ = _exitCleanupVersion.Value;
        var selectedSet = ResolveSelection();
        string? activeSortKey = SortKey ?? _uncontrolledSortKey.Value;
        var activeSortDir = SortDirection ?? _uncontrolledSortDir.Value;
        string activeFilter = FilterQuery ?? _uncontrolledFilter.Value;
        string? focusedId = _focusedId.Value;
        string? hoveredId = _hoveredId;
        double scrollTop = _scrollTop.Value;

        // 1. Cached O(N) projection (skipped entirely on scroll/hover/focus!)
        _projection.EnsureProjected(
            roots,
            activeSortKey,
            activeSortDir,
            activeFilter,
            ExpandedIds,
            DefaultExpandedIds,
            overrides,
            expandedVersion,
            columns,
            _loadedChildren,
            loadVersion,
            _editVersion.Value,
            ResolveCellValue);

        var lines = _projection.Lines;
        UseEffect(() =>
        {
            if (LoadChildrenAsync is not null)
            {
                foreach (var line in lines)
                {
                    var row = line.Row;
                    if (line.Expanded && row.HasChildren && row.Children is not { Count: > 0 }
                        && !_loadedChildren.ContainsKey(row.Id) && GetLoadState(row.Id) == TreeNodeLoadState.Idle)
                    {
                        _ = BeginLoadChildrenAsync(row, preserveExistingChildren: false);
                    }
                }
            }
            return null;
        }, _projection.ProjectionCount, LoadChildrenAsync);
        _lastSelectedSet = selectedSet;

        // 2. Tri-state mixed computation & active branch
        if (Selectable && CascadeSelection)
        {
            _projection.ComputeMixed(selectedSet);
        }
        string? activeBranchId = ShowGuides ? _projection.ComputeActiveBranch(hoveredId, focusedId) : null;
        _lastActiveBranchId = activeBranchId;

        // 3. Viewport windowing (c5af74c8 virtualization)
        var window = TreeTableRowsHost.ComputeWindow(
            lines.Count,
            scrollTop,
            ViewportHeight,
            palette.RowHeight,
            Overscan,
            Virtualized,
            VirtualizationThreshold);
        _lastWindow = window;

        // Official Arc TreeTable layoutDependency: FLIP-glide rows on sort change (not expand/collapse)
        string sortSignature = activeSortKey is not null && activeSortDir != TreeTableSortDirection.None
            ? activeSortKey + ":" + activeSortDir
            : "none";
        if (_hasSortSignature && !string.Equals(sortSignature, _lastSortSignature, StringComparison.Ordinal) && motionLevel == ArcMotionLevel.Full)
        {
            _accordion.Cancel();
            _pendingExpandParent = null;
            _flipAnimator.CaptureBeforeReorder(_rowsHostRef.Current, fadeNewRows: window.IsVirtualized);
        }
        _lastSortSignature = sortSignature;
        _hasSortSignature = true;

        if (_pendingExpandParent is { } expandParent)
        {
            _pendingExpandParent = null;
            if (!window.IsVirtualized && motionLevel == ArcMotionLevel.Full)
            {
                var revealed = CollectDescendantLineIds(lines, expandParent);
                if (revealed.Count > 0)
                {
                    _accordion.BeginExpand(expandParent, revealed, palette.RowHeight, staggerSeconds: 0.018, maxStaggerIndex: 8, slideFromX: -4.0);
                }
            }
        }
        if (window.IsVirtualized && _accordion.ActiveCount > 0)
        {
            _accordion.Cancel();
        }
        _accordion.SyncLoop(Root, motionLevel, () => _exitCleanupVersion.Value = _exitCleanupVersion.Peek() + 1);

        _flipAnimator.BeginBuild(isAbsolutePositioned: false);

        // 4. Optional ancestor-preserving search bar
        var tableChildren = new NodeList(3);
        if (ShowSearch)
        {
            tableChildren.Add(BuildSearchBar(activeFilter, lines.Count, _projection.DirectFilterMatchCount, motionLevel));
        }

        // 5. Sticky header row
        var selectAllState = Selectable ? _projection.GetHeaderSelectAllState(selectedSet) : TreeTableCheckState.Unchecked;
        var header = TreeTableHeader.Build(
            columns,
            Selectable,
            ReadOnly,
            selectAllState,
            anyExpandable: _projection.ExpandableIds.Count > 0,
            everyOpen: _projection.EveryExpandableOpen,
            activeSortKey: activeSortKey,
            activeSortDir: activeSortDir,
            palette: palette,
            motionLevel: motionLevel,
            onToggleSelectAll: () => ToggleSelectAll(selectedSet),
            onToggleExpandAll: ToggleExpandAll,
            onToggleSort: colKey => ToggleSort(colKey, activeSortKey, activeSortDir));

        // 6. Realized rows inside virtualized (or natural) body host
        var bodyNodes = new NodeList(Math.Max(1, window.RealizedCount + 2));
        ResetHoverRefMaps();
        Action<string, Ref<Element>>? registerGuideRef = ShowGuides
            ? (_registerGuideRefDelegate ??= RegisterGuideRef)
            : null;
        if (lines.Count == 0)
        {
            var emptyNode = new Div
            {
                Class = "flex items-center justify-center px-4 py-8 text-sm text-muted",
                Children = [new UIText(EmptyMessage)],
            };
            emptyNode.Attributes["data-slot"] = "arc-tree-table-empty";
            bodyNodes.Add(emptyNode);
        }
        else
        {
            if (window.IsVirtualized && window.TopSpacerHeight > 0.0)
            {
                var topSpacer = new Div
                {
                    Class = "w-full shrink-0 pointer-events-none",
                    Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0}px;", window.TopSpacerHeight),
                };
                topSpacer.Attributes["data-slot"] = "arc-tree-table-spacer-top";
                topSpacer.Attributes["aria-hidden"] = "true";
                bodyNodes.Add(topSpacer);
            }

            for (int i = window.FirstIndex; i <= window.LastIndex; i++)
            {
                var line = lines[i];
                var checkState = Selectable
                    ? (CascadeSelection ? _projection.GetRowCheckState(line.Row.Id, selectedSet) : (selectedSet.Contains(line.Row.Id) ? TreeTableCheckState.Checked : TreeTableCheckState.Unchecked))
                    : TreeTableCheckState.Unchecked;
                var loadState = GetLoadState(line.Row.Id);
                bool isFocused = string.Equals(focusedId, line.Row.Id, StringComparison.Ordinal);
                bool isHovered = string.Equals(hoveredId, line.Row.Id, StringComparison.Ordinal);

                _flipAnimator.RegisterRow(line.Row.Id, i * palette.RowHeight);
                var rowRef = _flipAnimator.GetRowRef(line.Row.Id);
                bool isSelected = checkState == TreeTableCheckState.Checked;
                bool isOddStripe = Striped && (line.VisibleIndex & 1) == 1;
                _rowHoverMeta[line.Row.Id] = (rowRef, isSelected, isOddStripe);

                var editingCell = _editingCell.Value;
                string editDraft = _editDraft.Value;
                string? editError = _editError.Value;

                var rowNode = TreeTableRowRenderer.BuildRow(
                    line: line,
                    columns: columns,
                    selectable: Selectable,
                    readOnly: ReadOnly,
                    checkState: checkState,
                    loadState: loadState,
                    aggregateLookup: _aggregateLookup,
                    isFocused: isFocused,
                    isHovered: isHovered,
                    striped: Striped,
                    showGuides: ShowGuides,
                    activeBranchId: activeBranchId,
                    palette: palette,
                    motionLevel: motionLevel,
                    onSetExpanded: SetExpanded,
                    onToggleSelection: rowId => ToggleSelection(rowId, selectedSet),
                    onRowClick: clickedRow => HandleRowClick(clickedRow, selectedSet),
                    onRowKeyDown: (e, idx) => HandleRowKeyDown(e, idx, selectedSet),
                    rowRef: rowRef,
                    onRegisterGuideRef: registerGuideRef,
                    tableEditable: Editable,
                    resolveCellValue: ResolveCellValue,
                    editingCell: editingCell,
                    editDraft: editDraft,
                    editError: editError,
                    onBeginEdit: (rId, cKey) => BeginEdit(rId, cKey),
                    onSetDraft: SetEditDraft,
                    onCommitEdit: CommitEdit,
                    onCancelEdit: CancelEdit);
                bodyNodes.Add(window.IsVirtualized ? rowNode : _accordion.WrapIfAnimating(line.Row.Id, rowNode));

                if (line.Expanded && (loadState == TreeNodeLoadState.Loading || loadState == TreeNodeLoadState.Error))
                {
                    bodyNodes.Add(TreeTableRowRenderer.BuildStatusChildRow(
                        line,
                        loadState,
                        GetLoadError(line.Row.Id),
                        columns.Count,
                        Selectable,
                        palette,
                        motionLevel,
                        id => _ = RetryLoadChildrenAsync(id)));
                }

                if (!window.IsVirtualized && !line.Expanded && _accordion.TryGetExitingGroup(line.Row.Id, out var exitingLines))
                {
                    for (int ex = 0; ex < exitingLines.Count; ex++)
                    {
                        var exLine = exitingLines[ex].Row;
                        var exNode = TreeTableRowRenderer.BuildRow(
                            line: exLine,
                            columns: columns,
                            selectable: Selectable,
                            readOnly: ReadOnly,
                            checkState: TreeTableCheckState.Unchecked,
                            loadState: TreeNodeLoadState.Idle,
                            aggregateLookup: _aggregateLookup,
                            isFocused: false,
                            isHovered: false,
                            striped: Striped,
                            showGuides: ShowGuides,
                            activeBranchId: null,
                            palette: palette,
                            motionLevel: motionLevel,
                            onSetExpanded: SetExpanded,
                            onToggleSelection: _ => { },
                            onRowClick: _ => { },
                            onRowKeyDown: (_, _) => { },
                            isExiting: true);
                        bodyNodes.Add(_accordion.WrapIfAnimating(exLine.Row.Id, exNode, isExiting: true));
                    }
                }
            }

            if (window.IsVirtualized && window.BottomSpacerHeight > 0.0)
            {
                var bottomSpacer = new Div
                {
                    Class = "w-full shrink-0 pointer-events-none",
                    Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0}px;", window.BottomSpacerHeight),
                };
                bottomSpacer.Attributes["data-slot"] = "arc-tree-table-spacer-bottom";
                bottomSpacer.Attributes["aria-hidden"] = "true";
                bodyNodes.Add(bottomSpacer);
            }
        }

        _flipAnimator.EndBuild(Root, _rowsHostRef.Current, motionLevel);

        if (_pendingFocusRestoreRowId is { } restoreRowId)
        {
            _pendingFocusRestoreRowId = null;
            if (_rowHoverMeta.TryGetValue(restoreRowId, out var restoreMeta))
            {
                var targetRef = restoreMeta.RowRef;
                Root?.RequestAfterLayout(() => targetRef.Current?.Focus());
            }
        }

        var rowsContainer = new Div
        {
            Ref = _rowsHostRef,
            Class = "relative flex flex-col w-full",
            OnPointerMove = (ShowGuides || Striped) ? HandleBodyPointerMove : null,
            OnPointerLeave = (ShowGuides || Striped) ? HandleBodyPointerLeave : null,
            Children = bodyNodes,
        };
        rowsContainer.Attributes["data-slot"] = "arc-tree-table-body";

        if (window.IsVirtualized)
        {
            double viewportH = window.EffectiveViewportHeight;
            double rowH = palette.RowHeight;
            int totalCount = lines.Count;
            int realizedFirst = window.FirstIndex;
            int realizedLast = window.LastIndex;
            int overscan = Overscan;

            var viewport = new Div
            {
                Class = "relative flex w-full flex-col overflow-y-auto overflow-x-auto",
                Style = string.Format(CultureInfo.InvariantCulture, "max-height: {0:0}px;", viewportH + palette.HeaderHeight),
                OnScroll = e =>
                {
                    if (TreeTableRowsHost.ShouldUpdateWindow(
                        e.Offset.Y,
                        viewportH,
                        rowH,
                        totalCount,
                        realizedFirst,
                        realizedLast,
                        overscan))
                    {
                        _scrollTop.Value = e.Offset.Y;
                    }
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col w-full min-w-[520px]",
                        Children = [header, rowsContainer],
                    },
                ],
            };
            viewport.Attributes["data-slot"] = "arc-tree-table-viewport";
            viewport.Attributes["data-virtualized"] = "true";
            viewport.Attributes["data-realized-count"] = window.RealizedCount.ToString(CultureInfo.InvariantCulture);
            tableChildren.Add(viewport);
        }
        else
        {
            var scroller = new Div
            {
                Class = "relative w-full overflow-x-auto overscroll-x-contain",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col w-full min-w-[520px]",
                        Children = [header, rowsContainer],
                    },
                ],
            };
            tableChildren.Add(scroller);
        }

        var table = new Div
        {
            Role = Role.Grid,
            AriaLabel = Caption ?? "Tree table",
            Children = tableChildren,
        };
        table.Attributes["aria-rowcount"] = lines.Count.ToString(CultureInfo.InvariantCulture);
        table.Attributes["aria-colcount"] = (columns.Count + (Selectable ? 1 : 0)).ToString(CultureInfo.InvariantCulture);
        if (ReadOnly)
        {
            table.Attributes["aria-readonly"] = "true";
            table.Attributes["data-readonly"] = "true";
        }
        table.Attributes["data-density"] = effectiveDensity == TreeTableDensity.Compact ? "compact" : "regular";
        table.Attributes["data-motion"] = motionLevel.ToString().ToLowerInvariant();

        return ArcParts.Style(
            table,
            "arc-tree-table",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private Div BuildSearchBar(string activeFilter, int visibleCount, int directMatchCount, ArcMotionLevel motionLevel)
    {
        bool hasQuery = !string.IsNullOrWhiteSpace(activeFilter);
        var input = new UIInput
        {
            Value = activeFilter,
            Placeholder = SearchPlaceholder,
            Class = "min-w-0 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e => SetFilterQuery(e.Value ?? ""),
        };
        input.Attributes["aria-label"] = "Filter tree table rows";
        input.Attributes["data-slot"] = "arc-tree-table-search-input";

        var barChildren = new NodeList(4)
        {
            ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
            input,
        };

        if (hasQuery)
        {
            string summary = string.Format(
                CultureInfo.InvariantCulture,
                "{0} match{1} · {2} shown",
                directMatchCount,
                directMatchCount == 1 ? "" : "es",
                visibleCount);
            barChildren.Add(new Span(summary)
            {
                Class = "shrink-0 text-[11px] tabular-nums text-muted",
            });

            var clearBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex size-5 items-center justify-center rounded-md text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors"),
                OnClick = _ => SetFilterQuery(""),
                Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["aria-label"] = "Clear filter";
            clearBtn.Attributes["data-slot"] = "arc-tree-table-search-clear";
            barChildren.Add(clearBtn);
        }

        var bar = new Div
        {
            Class = "flex w-full items-center gap-2 border-b border-border bg-surface px-3 py-2",
            Children = barChildren,
        };
        bar.Attributes["data-slot"] = "arc-tree-table-search";
        return bar;
    }

    private void SetExpanded(string id, bool expanded)
    {
        if (!_lastWindow.IsVirtualized && (MotionLevelOverride ?? ArcThemeManager.MotionLevel) == ArcMotionLevel.Full && _lastPalette is { } pal)
        {
            if (expanded)
            {
                _pendingExpandParent = id;
            }
            else
            {
                _pendingExpandParent = null;
                var collapsing = CollectDescendantLines(_projection.Lines, id);
                if (collapsing.Count > 0)
                {
                    _accordion.BeginCollapse(id, collapsing, pal.RowHeight, slideToX: -3.0);
                }
            }
        }

        if (ExpandedIds is not null)
        {
            var next = new List<string>(ExpandedIds.Count + 1);
            foreach (var existing in ExpandedIds)
            {
                if (!string.Equals(existing, id, StringComparison.Ordinal))
                {
                    next.Add(existing);
                }
            }
            if (expanded) next.Add(id);
            ExpandedIdsChanged?.Invoke(next);
            return;
        }

        var nextMap = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal)
        {
            [id] = expanded,
        };
        _expandedOverrides.Value = nextMap;
        _expandedVersion.Value = _expandedVersion.Peek() + 1;

        if (ExpandedIdsChanged is not null)
        {
            var ids = _projection.CollectAllExpandedIds(null, DefaultExpandedIds, nextMap);
            ExpandedIdsChanged.Invoke(ids);
        }
    }

    private TreeTableRow? FindRowAnywhere(string id)
    {
        if (_projection.TryGetRow(id, out var indexed) && indexed is not null)
        {
            return indexed;
        }
        return FindRowById(Rows, id);
    }

    private async Task BeginLoadChildrenAsync(TreeTableRow row, bool preserveExistingChildren)
    {
        var loader = LoadChildrenAsync;
        if (loader is null) return;

        string id = row.Id;
        if (_loadCts.TryGetValue(id, out var previousCts))
        {
            try { previousCts.Cancel(); } catch (ObjectDisposedException) { }
            previousCts.Dispose();
        }

        var cts = new CancellationTokenSource();
        _loadCts[id] = cts;
        int gen = _loadGenerations.TryGetValue(id, out int prevGen) ? prevGen + 1 : 1;
        _loadGenerations[id] = gen;

        if (!preserveExistingChildren)
        {
            _loadedChildren.Remove(id);
        }
        _loadErrors.Remove(id);
        _loadStates[id] = TreeNodeLoadState.Loading;
        _loadVersion.Value = _loadVersion.Peek() + 1;

        try
        {
            var children = await loader(row, cts.Token).ConfigureAwait(true);
            if (!_mounted || !_loadGenerations.TryGetValue(id, out int curGen) || curGen != gen)
            {
                return;
            }
            _loadedChildren[id] = children ?? Array.Empty<TreeTableRow>();
            _loadStates[id] = TreeNodeLoadState.Loaded;
            _loadErrors.Remove(id);
            _loadVersion.Value = _loadVersion.Peek() + 1;
        }
        catch (OperationCanceledException)
        {
            if (!_mounted || !_loadGenerations.TryGetValue(id, out int curGen) || curGen != gen)
            {
                return;
            }
            _loadStates[id] = _loadedChildren.ContainsKey(id) ? TreeNodeLoadState.Loaded : TreeNodeLoadState.Idle;
            _loadVersion.Value = _loadVersion.Peek() + 1;
        }
        catch (Exception ex)
        {
            if (!_mounted || !_loadGenerations.TryGetValue(id, out int curGen) || curGen != gen)
            {
                return;
            }
            _loadStates[id] = TreeNodeLoadState.Error;
            _loadErrors[id] = string.IsNullOrWhiteSpace(ex.Message) ? "Failed to load children." : ex.Message;
            _loadVersion.Value = _loadVersion.Peek() + 1;
        }
        finally
        {
            if (_loadCts.TryGetValue(id, out var currentCts) && ReferenceEquals(currentCts, cts))
            {
                _loadCts.Remove(id);
            }
            cts.Dispose();
        }
    }

    private HashSet<string> ResolveSelection()
    {
        if (SelectedIds is not null)
        {
            return new HashSet<string>(SelectedIds, StringComparer.Ordinal);
        }
        return _uncontrolledSelection.Value;
    }

    private void ToggleSelection(string id, HashSet<string> current)
    {
        if (ReadOnly) return;
        var next = _projection.ComputeToggledSelection(id, current, CascadeSelection);
        if (SelectedIds is null)
        {
            _uncontrolledSelection.Value = next;
        }
        SelectedIdsChanged?.Invoke(new List<string>(next));
    }

    private void ToggleSelectAll(HashSet<string> current)
    {
        if (ReadOnly) return;
        var state = _projection.GetHeaderSelectAllState(current);
        bool clearAll = state == TreeTableCheckState.Checked;
        var next = new HashSet<string>(current, StringComparer.Ordinal);

        if (clearAll)
        {
            if (CascadeSelection)
            {
                next.Clear();
            }
            else
            {
                var lines = _projection.Lines;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (!lines[i].Row.Disabled) next.Remove(lines[i].Row.Id);
                }
            }
        }
        else
        {
            if (CascadeSelection)
            {
                var allIds = _projection.AllIds;
                for (int i = 0; i < allIds.Count; i++)
                {
                    if (_projection.TryGetRow(allIds[i], out var row) && row is not null && !row.Disabled)
                    {
                        next.Add(allIds[i]);
                    }
                }
                _projection.NormalizeSelection(next);
            }
            else
            {
                var lines = _projection.Lines;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (!lines[i].Row.Disabled) next.Add(lines[i].Row.Id);
                }
            }
        }

        if (SelectedIds is null)
        {
            _uncontrolledSelection.Value = next;
        }
        SelectedIdsChanged?.Invoke(new List<string>(next));
    }

    private void ToggleSort(string key, string? currentKey, TreeTableSortDirection currentDir)
    {
        TreeTableSortDirection nextDir;
        string? nextKey = key;
        if (!string.Equals(currentKey, key, StringComparison.Ordinal) || currentDir == TreeTableSortDirection.None)
        {
            nextDir = TreeTableSortDirection.Ascending;
        }
        else if (currentDir == TreeTableSortDirection.Ascending)
        {
            nextDir = TreeTableSortDirection.Descending;
        }
        else
        {
            nextDir = TreeTableSortDirection.None;
            nextKey = null;
        }

        if (SortKey is null && SortDirection is null)
        {
            _uncontrolledSortKey.Value = nextKey;
            _uncontrolledSortDir.Value = nextDir;
        }
        SortChanged?.Invoke(nextKey, nextDir);
    }

    private void HandleRowClick(TreeTableRow clickedRow, HashSet<string> selectedSet)
    {
        _focusedId.Value = clickedRow.Id;
        if (Selectable && !ReadOnly)
        {
            ToggleSelection(clickedRow.Id, selectedSet);
        }
        OnRowActivated?.Invoke(clickedRow);
    }

    private void HandleBodyPointerMove(PointerEvent e)
    {
        if (!ShowGuides && !Striped)
        {
            return;
        }
        var hostEl = _rowsHostRef.Current;
        string? rowId = null;
        for (var cur = e.Target; cur is not null && !ReferenceEquals(cur, hostEl); cur = cur.Parent)
        {
            if (string.Equals(cur.GetAttribute("data-slot"), "arc-tree-table-row", StringComparison.Ordinal))
            {
                rowId = cur.GetAttribute("data-row-id");
                break;
            }
        }
        SetHoveredRow(rowId);
    }

    private void HandleBodyPointerLeave(PointerEvent _) => SetHoveredRow(null);

    private void SetHoveredRow(string? nextHover)
    {
        if (!ShowGuides && !Striped)
        {
            return;
        }
        if (string.Equals(nextHover, _hoveredId, StringComparison.Ordinal))
        {
            return;
        }

        string? prevHover = _hoveredId;
        _hoveredId = nextHover;
        if (_lastPalette is not { } palette)
        {
            return;
        }

        if (prevHover is not null)
        {
            ApplyRowHoverVisual(prevHover, isHovered: false, palette);
        }
        if (nextHover is not null)
        {
            ApplyRowHoverVisual(nextHover, isHovered: true, palette);
        }

        if (ShowGuides)
        {
            string? nextBranchId = _projection.ComputeActiveBranch(_hoveredId, _focusedId.Peek());
            if (!string.Equals(nextBranchId, _lastActiveBranchId, StringComparison.Ordinal))
            {
                if (_lastActiveBranchId is not null)
                {
                    ApplyGuideBranchVisual(_lastActiveBranchId, isActive: false, palette);
                }
                if (nextBranchId is not null)
                {
                    ApplyGuideBranchVisual(nextBranchId, isActive: true, palette);
                }
                _lastActiveBranchId = nextBranchId;
            }
        }
    }

    private void ApplyRowHoverVisual(string rowId, bool isHovered, TreeTablePalette palette)
    {
        if (!_rowHoverMeta.TryGetValue(rowId, out var meta) || meta.IsSelected)
        {
            return;
        }
        if (meta.RowRef.Current is not { IsAttached: true } rowEl)
        {
            return;
        }
        string bg = isHovered
            ? (meta.IsOddStripe ? palette.StripeHoverBgCss : palette.RowHoverBgCss)
            : (meta.IsOddStripe ? palette.StripeBgCss : "transparent");
        rowEl.SetStyleOverride("background-color", bg);
        _overriddenRowEls.Add(rowEl);
    }

    private void ApplyGuideBranchVisual(string branchId, bool isActive, TreeTablePalette palette)
    {
        if (!_guideRefsByBranch.TryGetValue(branchId, out var list))
        {
            return;
        }
        string bg = isActive ? palette.GuideActiveColorCss : palette.GuideColorCss;
        string? attr = isActive ? "true" : null;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Current is { IsAttached: true } guideEl)
            {
                guideEl.SetStyleOverride("background-color", bg);
                guideEl.SetAttributeOverride("data-active", attr);
                _overriddenGuideEls.Add(guideEl);
            }
        }
    }

    private void RegisterGuideRef(string branchId, Ref<Element> guideRef)
    {
        if (!_guideRefsByBranch.TryGetValue(branchId, out var list))
        {
            if (_guideRefListPool.Count > 0)
            {
                int last = _guideRefListPool.Count - 1;
                list = _guideRefListPool[last];
                _guideRefListPool.RemoveAt(last);
            }
            else
            {
                list = new List<Ref<Element>>(4);
            }
            _guideRefsByBranch[branchId] = list;
        }
        list.Add(guideRef);
    }

    private void ResetHoverRefMaps()
    {
        _rowHoverMeta.Clear();
        foreach (var list in _guideRefsByBranch.Values)
        {
            list.Clear();
            _guideRefListPool.Add(list);
        }
        _guideRefsByBranch.Clear();
    }

    private void ClearHoverOverrides()
    {
        if (_overriddenRowEls.Count > 0)
        {
            foreach (var el in _overriddenRowEls)
            {
                if (el.IsAttached)
                {
                    el.SetStyleOverride("background-color", null);
                }
            }
            _overriddenRowEls.Clear();
        }
        if (_overriddenGuideEls.Count > 0)
        {
            foreach (var el in _overriddenGuideEls)
            {
                if (el.IsAttached)
                {
                    el.SetStyleOverride("background-color", null);
                    el.SetAttributeOverride("data-active", null);
                }
            }
            _overriddenGuideEls.Clear();
        }
    }

    private void FocusRowAtIndex(int targetIndex)
    {
        var lines = _projection.Lines;
        if (lines.Count == 0) return;
        int clamped = Math.Clamp(targetIndex, 0, lines.Count - 1);
        _focusedId.Value = lines[clamped].Row.Id;
        ScrollToIndex(clamped);
    }

    private void HandleRowKeyDown(KeyEvent e, int index, HashSet<string> selectedSet)
    {
        var lines = _projection.Lines;
        if (index < 0 || index >= lines.Count)
        {
            return;
        }
        var item = lines[index];

        switch (e.Key)
        {
            case "ArrowDown":
                if (index + 1 < lines.Count)
                {
                    e.PreventDefault();
                    FocusRowAtIndex(index + 1);
                }
                break;

            case "ArrowUp":
                if (index > 0)
                {
                    e.PreventDefault();
                    FocusRowAtIndex(index - 1);
                }
                break;

            case "Home":
                e.PreventDefault();
                FocusRowAtIndex(0);
                break;

            case "End":
                e.PreventDefault();
                FocusRowAtIndex(lines.Count - 1);
                break;

            case "PageDown":
                e.PreventDefault();
                FocusRowAtIndex(index + 10);
                break;

            case "PageUp":
                e.PreventDefault();
                FocusRowAtIndex(index - 10);
                break;

            case "ArrowRight":
                e.PreventDefault();
                if (item.HasChildren && !item.Expanded)
                {
                    SetExpanded(item.Row.Id, true);
                }
                else if (item.Expanded && index + 1 < lines.Count
                    && string.Equals(lines[index + 1].ParentId, item.Row.Id, StringComparison.Ordinal))
                {
                    FocusRowAtIndex(index + 1);
                }
                break;

            case "ArrowLeft":
                e.PreventDefault();
                if (item.HasChildren && item.Expanded)
                {
                    SetExpanded(item.Row.Id, false);
                }
                else if (item.ParentId is not null && _projection.TryGetVisibleIndex(item.ParentId, out int parentIdx))
                {
                    FocusRowAtIndex(parentIdx);
                }
                break;

            case "*":
                e.PreventDefault();
                ExpandSiblings(item);
                break;

            case "Enter":
                e.PreventDefault();
                OnRowActivated?.Invoke(item.Row);
                break;

            case " " when Selectable && !ReadOnly && !item.Row.Disabled:
                e.PreventDefault();
                ToggleSelection(item.Row.Id, selectedSet);
                break;

            case "a" or "A" when Selectable && !ReadOnly && ArcPlatformShortcuts.HasPrimaryModifier(e):
                e.PreventDefault();
                ToggleSelectAll(selectedSet);
                break;

            case "F2" when !ReadOnly && !item.Row.Disabled:
                if (TryBeginFirstEditableColumn(item.Row))
                {
                    e.PreventDefault();
                }
                break;

            case "z" or "Z" when !ReadOnly && ArcPlatformShortcuts.HasPrimaryModifier(e):
                if ((e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) != 0)
                {
                    if (Redo()) e.PreventDefault();
                }
                else
                {
                    if (Undo()) e.PreventDefault();
                }
                break;

            case "y" or "Y" when !ReadOnly && ArcPlatformShortcuts.HasPrimaryModifier(e):
                if (Redo()) e.PreventDefault();
                break;
        }
    }

    /// <summary>Starts editing the specified cell if it is editable and not aggregated.</summary>
    public bool BeginEdit(string rowId, string columnKey)
    {
        if (ReadOnly || string.IsNullOrEmpty(rowId) || string.IsNullOrEmpty(columnKey)) return false;
        var row = FindRowAnywhere(rowId);
        var col = FindColumnByKey(columnKey);
        if (row is null || col is null || row.Disabled) return false;
        if (!Editable && !col.Editable) return false;
        if (_aggregateLookup(rowId, columnKey) is not null) return false;

        string current = ResolveCellValue(row, columnKey);
        _focusedId.Value = rowId;
        _editDraft.Value = current;
        _editError.Value = null;
        _editingCell.Value = (rowId, columnKey);
        return true;
    }

    /// <summary>Updates the active cell editor draft value and clears any previous validation error.</summary>
    public void SetEditDraft(string value)
    {
        if (_editingCell.Peek() is null) return;
        _editDraft.Value = value ?? "";
        if (_editError.Peek() is not null)
        {
            _editError.Value = null;
        }
    }

    /// <summary>Validates and commits the active cell edit, recording an Undo entry and restoring row focus.</summary>
    public bool CommitEdit()
    {
        if (_editingCell.Peek() is not { } target) return false;
        var row = FindRowAnywhere(target.RowId);
        var col = FindColumnByKey(target.ColumnKey);
        if (row is null || col is null)
        {
            CancelEdit();
            return false;
        }

        string oldValue = ResolveCellValue(row, target.ColumnKey);
        string newValue = _editDraft.Peek() ?? "";

        if (col.Validator is { } colValidator)
        {
            string? err = colValidator(row, newValue);
            if (!string.IsNullOrEmpty(err))
            {
                _editError.Value = err;
                return false;
            }
        }

        if (OnCellValidating is { } validating)
        {
            var args = new TreeTableCellValidatingEventArgs(row, col, oldValue, newValue);
            validating(args);
            if (!string.IsNullOrEmpty(args.ErrorMessage))
            {
                _editError.Value = args.ErrorMessage;
                return false;
            }
        }

        _editingCell.Value = null;
        _editError.Value = null;
        _pendingFocusRestoreRowId = target.RowId;
        _focusedId.Value = target.RowId;

        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            string sourceVal = row.Cells.TryGetValue(target.ColumnKey, out var raw) ? (raw ?? "") : "";
            _cellOverrides[(target.RowId, target.ColumnKey)] = (sourceVal, newValue);
            _undoStack.Add((target.RowId, target.ColumnKey, oldValue, newValue));
            _redoStack.Clear();
            _editVersion.Value = _editVersion.Peek() + 1;
            OnCellCommit?.Invoke(new TreeTableCellEditEventArgs(row, col, oldValue, newValue));
        }

        return true;
    }

    /// <summary>Cancels the active cell edit without modifying data and restores focus to the row.</summary>
    public void CancelEdit()
    {
        if (_editingCell.Peek() is not { } target) return;
        _editingCell.Value = null;
        _editError.Value = null;
        _pendingFocusRestoreRowId = target.RowId;
        _focusedId.Value = target.RowId;
    }

    /// <summary>Undoes the most recently committed cell edit.</summary>
    public bool Undo()
    {
        if (ReadOnly || _undoStack.Count == 0) return false;
        int last = _undoStack.Count - 1;
        var entry = _undoStack[last];
        _undoStack.RemoveAt(last);
        _redoStack.Add(entry);

        var row = FindRowAnywhere(entry.RowId);
        var col = FindColumnByKey(entry.ColumnKey);
        if (row is not null)
        {
            string sourceVal = row.Cells.TryGetValue(entry.ColumnKey, out var raw) ? (raw ?? "") : "";
            _cellOverrides[(entry.RowId, entry.ColumnKey)] = (sourceVal, entry.OldValue);
            _editVersion.Value = _editVersion.Peek() + 1;
            if (col is not null)
            {
                OnCellCommit?.Invoke(new TreeTableCellEditEventArgs(row, col, entry.NewValue, entry.OldValue));
            }
        }
        return true;
    }

    /// <summary>Redoes the most recently undone cell edit.</summary>
    public bool Redo()
    {
        if (ReadOnly || _redoStack.Count == 0) return false;
        int last = _redoStack.Count - 1;
        var entry = _redoStack[last];
        _redoStack.RemoveAt(last);
        _undoStack.Add(entry);

        var row = FindRowAnywhere(entry.RowId);
        var col = FindColumnByKey(entry.ColumnKey);
        if (row is not null)
        {
            string sourceVal = row.Cells.TryGetValue(entry.ColumnKey, out var raw) ? (raw ?? "") : "";
            _cellOverrides[(entry.RowId, entry.ColumnKey)] = (sourceVal, entry.NewValue);
            _editVersion.Value = _editVersion.Peek() + 1;
            if (col is not null)
            {
                OnCellCommit?.Invoke(new TreeTableCellEditEventArgs(row, col, entry.OldValue, entry.NewValue));
            }
        }
        return true;
    }

    /// <summary>Resolves the effective cell text for (<paramref name="row"/>, <paramref name="columnKey"/>), honoring in-place edits until external row data changes.</summary>
    public string ResolveCellValue(TreeTableRow row, string columnKey)
    {
        ArgumentNullException.ThrowIfNull(row);
        string source = row.Cells.TryGetValue(columnKey, out var raw) ? (raw ?? "") : "";
        if (_cellOverrides.TryGetValue((row.Id, columnKey), out var over))
        {
            if (string.Equals(over.SourceValue, source, StringComparison.Ordinal))
            {
                return over.CurrentValue;
            }
            _cellOverrides.Remove((row.Id, columnKey));
        }
        return source;
    }

    private TreeTableColumn? FindColumnByKey(string columnKey)
    {
        var cols = Columns;
        if (cols is null) return null;
        for (int i = 0; i < cols.Count; i++)
        {
            if (string.Equals(cols[i].Key, columnKey, StringComparison.Ordinal)) return cols[i];
        }
        return null;
    }

    private bool TryBeginFirstEditableColumn(TreeTableRow row)
    {
        var cols = Columns;
        if (cols is null) return false;
        for (int i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            if ((Editable || col.Editable) && _aggregateLookup(row.Id, col.Key) is null)
            {
                return BeginEdit(row.Id, col.Key);
            }
        }
        return false;
    }

    private void ExpandSiblings(TreeTableLine line)
    {
        var lines = _projection.Lines;
        List<string>? toExpand = null;
        for (int i = 0; i < lines.Count; i++)
        {
            var candidate = lines[i];
            if (candidate.HasChildren && !candidate.Expanded && string.Equals(candidate.ParentId, line.ParentId, StringComparison.Ordinal))
            {
                toExpand ??= new List<string>();
                toExpand.Add(candidate.Row.Id);
            }
        }
        if (toExpand is null || toExpand.Count == 0)
        {
            return;
        }

        if (ExpandedIds is not null)
        {
            var merged = new HashSet<string>(ExpandedIds, StringComparer.Ordinal);
            for (int i = 0; i < toExpand.Count; i++) merged.Add(toExpand[i]);
            ExpandedIdsChanged?.Invoke(new List<string>(merged));
            return;
        }

        var nextMap = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal);
        for (int i = 0; i < toExpand.Count; i++)
        {
            nextMap[toExpand[i]] = true;
        }
        _expandedOverrides.Value = nextMap;
        _expandedVersion.Value = _expandedVersion.Peek() + 1;
        if (ExpandedIdsChanged is not null)
        {
            ExpandedIdsChanged.Invoke(_projection.CollectAllExpandedIds(null, DefaultExpandedIds, nextMap));
        }
    }

    private static TreeTableRow? FindRowById(IReadOnlyList<TreeTableRow>? rows, string id)
    {
        if (rows is null) return null;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (string.Equals(r.Id, id, StringComparison.Ordinal)) return r;
            if (r.Children is { Count: > 0 })
            {
                var found = FindRowById(r.Children, id);
                if (found is not null) return found;
            }
        }
        return null;
    }

    private static List<string> CollectDescendantLineIds(IReadOnlyList<TreeTableLine> lines, string parentId)
    {
        var list = new List<string>();
        int start = -1;
        int parentDepth = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            if (string.Equals(lines[i].Row.Id, parentId, StringComparison.Ordinal))
            {
                start = i + 1;
                parentDepth = lines[i].Depth;
                break;
            }
        }
        if (start < 0) return list;
        for (int i = start; i < lines.Count; i++)
        {
            if (lines[i].Depth <= parentDepth) break;
            list.Add(lines[i].Row.Id);
        }
        return list;
    }

    private static List<(string Id, TreeTableLine Row)> CollectDescendantLines(IReadOnlyList<TreeTableLine> lines, string parentId)
    {
        var list = new List<(string, TreeTableLine)>();
        int start = -1;
        int parentDepth = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            if (string.Equals(lines[i].Row.Id, parentId, StringComparison.Ordinal))
            {
                start = i + 1;
                parentDepth = lines[i].Depth;
                break;
            }
        }
        if (start < 0) return list;
        for (int i = start; i < lines.Count; i++)
        {
            if (lines[i].Depth <= parentDepth) break;
            list.Add((lines[i].Row.Id, lines[i]));
        }
        return list;
    }
}
