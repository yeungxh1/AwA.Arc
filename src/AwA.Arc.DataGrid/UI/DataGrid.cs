using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Full-featured spreadsheet-grade interactive DataGrid component for AwAUI:
/// virtualized scrolling (vertical &amp; horizontal) for 10,000+ rows, pinned left/right columns, pinned top/bottom rows,
/// banded column headers, drag-to-reorder columns and group chips, multi-column sorting, header filter popups
/// (checklist + type-aware condition operators + AND/OR), bottom active filter chips, filter history &amp; builder,
/// typed filter row, nested grouping with group footers &amp; custom/multiple aggregates, master-detail expandable rows
/// (custom/tabs/sub-table/async lazy-load), auto row height, text wrap, cell merging, conditional formatting
/// (rules/data bars/color scales/icon sets), sparklines, richer inline editors, declarative validation &amp; error summary,
/// multi-range clipboard (TSV/CSV/HTML + tile paste), full Undo/Redo, find &amp; replace (with regex &amp; highlight),
/// CSV/TSV/JSON/XLSX/HTML/PDF export with scope selector &amp; print preview, remote server-side paging mode,
/// pluggable Card/Tile/Layout views, and AOT-safe JSON layout state persistence.
/// </summary>
public sealed partial class DataGrid : Component
{
    private readonly DataGridStore _internalStore = new();
    private DataGridStore? _boundStore;
    private IReadOnlyList<DataGridColumn>? _lastColumnsProp;
    private IReadOnlyList<DataGridRow>? _lastRowsProp;

    private readonly DataGridSelection _selection = new();
    private readonly DataGridEditSession _editSession = new();
    private readonly DataGridFindController _findController = new();
    private readonly Dictionary<string, IReadOnlyList<string>> _lookupRecentKeys = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<string>> _lookupFavoriteKeys = new(StringComparer.Ordinal);

    // Core query/view state
    private readonly State<string> _searchQuery = new(string.Empty);
    private readonly State<bool> _searchRegex = new(false);
    private readonly State<List<DataGridSort>> _sorts = new(static () => new List<DataGridSort>());
    private readonly State<Dictionary<string, DataGridFilter>> _filters = new(static () => new Dictionary<string, DataGridFilter>(StringComparer.Ordinal));
    private readonly State<DataGridFilterGroup> _filterGroup = new(static () => new DataGridFilterGroup());
    private readonly State<List<DataGridFilterPreset>> _filterHistory = new(static () => new List<DataGridFilterPreset>());
    private readonly State<List<string>> _groupBy = new(static () => new List<string>());
    private readonly State<HashSet<string>> _collapsedGroups = new(static () => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<bool> _showGroupFooters = new(false);
    private readonly State<bool> _groupPanelOpen = new(false);
    private readonly State<Dictionary<string, IReadOnlyList<DataGridAggregateDefinition>>> _aggregateOverrides =
        new(static () => new Dictionary<string, IReadOnlyList<DataGridAggregateDefinition>>(StringComparer.Ordinal));
    private State<HashSet<string>> _hiddenCols = new(static () => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<List<string>> _columnOrder = new(static () => new List<string>());
    private readonly State<Dictionary<string, DataGridPinSide>> _pinOverrides = new(static () => new Dictionary<string, DataGridPinSide>(StringComparer.Ordinal));
    private readonly State<Dictionary<string, double>> _colWidths = new(static () => new Dictionary<string, double>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _wrapOverrides = new(static () => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<bool?> _autoRowHeightOverride = new((bool?)null);
    private State<DataGridDensity> _density = new(DataGridDensity.Standard);
    private State<DataGridViewMode> _viewMode = new(DataGridViewMode.Table);
    private State<DataGridFilterRowMode> _filterRowMode = new(DataGridFilterRowMode.Live);

    // Filter popup, condition editor & history UI state
    private readonly State<bool> _filterRowOpen = new(false);
    private readonly State<Dictionary<string, string>> _pendingFilterRowDrafts = new(static () => new Dictionary<string, string>(StringComparer.Ordinal));
    private readonly State<string?> _openFilterColKey = new((string?)null);
    private readonly State<int> _headerFilterTab = new(0);
    private readonly State<string> _headerFilterValueSearch = new(string.Empty);
    private readonly State<HashSet<string>> _headerFilterDraftValues = new(static () => new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    private readonly State<DataGridFilterOperator> _headerCondOp1 = new(DataGridFilterOperator.Contains);
    private readonly State<string> _headerCondVal1 = new(string.Empty);
    private readonly State<string> _headerCondVal1To = new(string.Empty);
    private readonly State<DataGridFilterCombinator> _headerCondCombinator = new(DataGridFilterCombinator.And);
    private readonly State<bool> _headerCondUseSecond = new(false);
    private readonly State<DataGridFilterOperator> _headerCondOp2 = new(DataGridFilterOperator.Contains);
    private readonly State<string> _headerCondVal2 = new(string.Empty);
    private readonly State<string> _headerCondVal2To = new(string.Empty);
    private readonly State<bool> _conditionEditorOpen = new(false);
    private readonly State<DataGridFilterGroup> _conditionEditorDraft = new(static () => new DataGridFilterGroup());
    private readonly State<bool> _historyMenuOpen = new(false);

    // Menus & dialogs
    private readonly State<bool> _columnsMenuOpen = new(false);
    private readonly State<string> _columnChooserSearch = new(string.Empty);
    private readonly State<bool> _groupMenuOpen = new(false);
    private readonly State<bool> _exportMenuOpen = new(false);
    private readonly State<DataGridExportScope> _exportScope = new(DataGridExportScope.Filtered);
    private readonly State<string?> _aggMenuTarget = new((string?)null);
    private readonly State<bool> _printPreviewOpen = new(false);
    private readonly State<DataGridPrintOptions> _printOptionsDraft = new(static () => new DataGridPrintOptions());
    private readonly State<int> _printPreviewPage = new(0);

    // Editing, validation & batch edit
    private readonly State<bool> _addingRow = new(false);
    private readonly State<Dictionary<string, string>> _newRowDraft = new(static () => new Dictionary<string, string>(StringComparer.Ordinal));
    private readonly State<string?> _newRowError = new((string?)null);
    private readonly State<bool> _batchEditOpen = new(false);
    private readonly State<string> _batchEditColKey = new(string.Empty);
    private readonly State<string> _batchEditValue = new(string.Empty);
    private readonly State<IReadOnlyList<DataGridCellError>> _validationErrors = new(static () => Array.Empty<DataGridCellError>());
    private readonly State<bool> _validationSummaryVisible = new(false);

    // Master-detail state
    private readonly State<HashSet<string>> _expandedDetailIds = new(static () => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<Dictionary<string, string>> _activeDetailTabByRow = new(static () => new Dictionary<string, string>(StringComparer.Ordinal));
    private readonly Dictionary<string, DetailAsyncState> _detailAsyncStates = new(StringComparer.Ordinal);

    // Conditional formatting toggles
    private readonly State<Dictionary<string, bool>> _conditionalEnabledOverrides = new(static () => new Dictionary<string, bool>(StringComparer.Ordinal));

    // Find bar state
    private readonly State<bool> _findOpen = new(false);
    private readonly State<string> _findQuery = new(string.Empty);
    private readonly State<string> _replaceDraft = new(string.Empty);
    private readonly State<bool> _findMatchCase = new(false);
    private readonly State<bool> _findMatchWholeCell = new(false);
    private readonly State<bool> _findRegex = new(false);

    // Virtualization & viewport measurement
    private readonly State<float> _scrollTop = new(0f);
    private readonly State<float> _scrollLeft = new(0f);
    private readonly State<double> _measuredViewportWidth = new(0.0);
    private readonly State<int> _revision = new(0);
    private readonly State<string?> _statusMessage = new((string?)null);
    private readonly State<HashSet<string>> _flashedKeys = new(static () => new HashSet<string>(StringComparer.Ordinal));

    // Drag-to-reorder headers & group chips
    private readonly State<string?> _draggingHeaderColKey = new((string?)null);
    private readonly State<string?> _dropTargetHeaderColKey = new((string?)null);
    private readonly State<bool> _draggingOverGroupPanel = new(false);
    private readonly State<string?> _draggingGroupChipKey = new((string?)null);

    // Remote paging state
    private readonly State<DataGridLoadState> _remoteLoadState = new(DataGridLoadState.Idle);
    private readonly State<string?> _remoteError = new((string?)null);
    private readonly State<int> _remotePageIndex = new(0);
    private readonly State<int> _remoteTotalCount = new(0);
    private IReadOnlyDictionary<string, decimal?>? _remoteTotals;
    private IReadOnlyDictionary<string, IReadOnlyList<DataGridAggregateResult>>? _remoteAllTotals;

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly RowFlipAnimator _flipAnimator = new();
    private readonly List<Element> _resizingColElements = new();
    private IDisposable? _flashTimer;
    private bool _initialized;
    private bool _syncingStoreInBuild;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    // Pointer interaction states
    private bool _draggingSelection;
    private bool _draggingFill;
    private DataGridCellAddress? _fillTarget;
    private DataGridCellAddress? _lastDragCell;
    private long? _dragPointerId;
    private string? _resizingColKey;
    private Element? _resizingHandleEl;
    private double _resizeStartX;
    private double _resizeStartW;
    private double _resizePendingW;
    private bool _hasPendingResize;
    private long? _resizePointerId;
    private double _lastClickMs = -1000.0;
    private DataGridCellAddress? _lastClickAddr;
    private string? _pendingHeaderDragCol;
    private double _headerDragStartX;
    private double _headerDragStartY;
    private long? _headerDragPointerId;
    private bool _headerDragExceeded;

    // Cached view & layout
    private DataGridView _currentView = DataGridView.Empty;
    private DataGridViewportLayout _currentLayout = DataGridViewportLayout.Empty;
    private (int FirstCenter, int LastCenter, double LeftSpacer, double RightSpacer) _lastCenterWindow = (0, -1, 0.0, 0.0);
    private int _cachedViewKey = int.MinValue;
    private DataGridConditionalFormatEngine _currentCondEngine = new(null, new DataGridStore(), Array.Empty<int>());

    /// <summary>Optional external <see cref="DataGridStore"/> to bind directly.</summary>
    public DataGridStore? Store { get; set; }

    /// <summary>Column definitions used when <see cref="Store"/> is not provided.</summary>
    public IReadOnlyList<DataGridColumn>? Columns { get; set; }

    /// <summary>Row records used when <see cref="Store"/> is not provided.</summary>
    public IReadOnlyList<DataGridRow>? Rows { get; set; }

    public string? Title { get; set; }

    public bool ShowToolbar { get; set; } = true;

    public bool ShowRowNumbers { get; set; } = true;

    public bool ShowCheckboxes { get; set; } = true;

    public bool ShowTotals { get; set; } = true;

    public bool ShowStatusBar { get; set; } = true;

    /// <summary>When true, always displays the drag-and-drop group panel strip.</summary>
    public bool ShowGroupPanel { get; set; }

    /// <summary>When true, renders summary footer rows under each expanded group.</summary>
    public bool ShowGroupFooters { get; set; }

    /// <summary>When true, displays the view-mode switcher (Table/Card/Tile/Layout) in the toolbar.</summary>
    public bool ShowViewSwitcher { get; set; } = true;

    public bool Striped { get; set; }

    public float Height { get; set; } = 460f;

    /// <summary>Optional explicit viewport width in pixels for deterministic horizontal column virtualization.</summary>
    public double ViewportWidth { get; set; }

    public DataGridDensity DefaultDensity { get; set; } = DataGridDensity.Standard;

    public DataGridViewMode DefaultViewMode { get; set; } = DataGridViewMode.Table;

    public DataGridFilterRowMode DefaultFilterRowMode { get; set; } = DataGridFilterRowMode.Live;

    public bool AutoRowHeight { get; set; }

    public bool AllowAddRow { get; set; }

    public Func<DataGridStore, DataGridRow>? NewRowFactory { get; set; }

    public bool ShowValidationErrors { get; set; }

    public string SearchPlaceholder { get; set; } = "Search...";

    public CultureInfo? Culture { get; set; }

    /// <summary>Optional multi-level banded column header groups.</summary>
    public IReadOnlyList<DataGridColumnGroup>? ColumnGroups { get; set; }

    /// <summary>Optional conditional formatting rules (styles, data bars, color scales, icon sets).</summary>
    public IReadOnlyList<DataGridConditionalFormatRule>? ConditionalFormatRules { get; set; }

    // Master-detail hooks
    public Func<DataGridRow, Node>? DetailRowBuilder { get; set; }

    public IReadOnlyList<DataGridDetailTab>? DetailTabs { get; set; }

    public Func<DataGridRow, CancellationToken, Task<Node>>? DetailAsyncLoader { get; set; }

    public float DetailRowHeight { get; set; } = 160f;

    // Remote / local load state hooks
    public IDataGridRemoteSource? RemoteSource { get; set; }

    public int PageSize { get; set; } = 50;

    public bool IsLoading { get; set; }

    public string? ErrorMessage { get; set; }

    public Action? OnRetry { get; set; }

    // View mode templates
    public Func<DataGridRow, DataGridView, Node>? CardTemplate { get; set; }

    public Func<DataGridRow, DataGridView, Node>? TileTemplate { get; set; }

    public Func<DataGridRow, DataGridView, Node>? LayoutTemplate { get; set; }

    // Print options
    public DataGridPrintOptions? PrintOptions { get; set; }

    public Action<DataGridPrintOptions>? OnPrintRequested { get; set; }

    // Events
    public Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>? OnCellsChanged { get; set; }

    public Action<DataGridChangeSet>? OnChangeSetChanged { get; set; }

    public Action<DataGridSelection>? OnSelectionChanged { get; set; }

    public Action<DataGridExportFormat, string>? OnExportText { get; set; }

    public Action<byte[]>? OnExportXlsx { get; set; }

    public Action<byte[]>? OnExportPdf { get; set; }

    public Action<DataGridRow>? OnRowClick { get; set; }

    public Action<DataGridLayoutState>? OnLayoutChanged { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>The active store backing this grid (either <see cref="Store"/> or an internal store).</summary>
    public DataGridStore ActiveStore => Store ?? _internalStore;

    /// <summary>Current selection state.</summary>
    public DataGridSelection Selection => _selection;

    /// <summary>Current find controller.</summary>
    public DataGridFindController FindController => _findController;

    /// <summary>Current materialized view.</summary>
    public DataGridView CurrentView => _currentView;

    /// <summary>Current viewport layout metrics (for diagnostics and tests).</summary>
    public DataGridViewportLayout CurrentLayout => _currentLayout;

    /// <summary>Last computed center-column virtualization window.</summary>
    public (int FirstCenter, int LastCenter, double LeftSpacer, double RightSpacer) LastCenterColumnWindow => _lastCenterWindow;

    public bool CanUndo => ActiveStore.CanUndo;

    public bool CanRedo => ActiveStore.CanRedo;

    /// <summary>True when <see cref="ActiveStore"/> has any pending Added, Modified, or Deleted rows.</summary>
    public bool HasChanges => ActiveStore.HasChanges;

    public DataGridViewMode ViewMode => _viewMode.Peek();

    private bool HasAnyActiveFilter =>
        !string.IsNullOrWhiteSpace(_searchQuery.Peek()) ||
        _filters.Peek().Count > 0 ||
        _filterGroup.Peek().IsActive;

    private bool EffectiveAutoRowHeight => _autoRowHeightOverride.Peek() ?? AutoRowHeight;

    private double EffectiveViewportWidth
    {
        get
        {
            if (ViewportWidth > 0.0 && double.IsFinite(ViewportWidth))
            {
                return ViewportWidth;
            }
            double measured = _measuredViewportWidth.Peek();
            return measured > 0.0 && double.IsFinite(measured) ? measured : double.PositiveInfinity;
        }
    }

    public void SetViewMode(DataGridViewMode mode)
    {
        _viewMode.Value = mode;
        NotifyLayoutChanged();
    }

    public void ExpandAllGroups()
    {
        _collapsedGroups.Value = new HashSet<string>(StringComparer.Ordinal);
        _cachedViewKey = int.MinValue;
    }

    public void CollapseAllGroups()
    {
        IReadOnlyList<string> ids = _currentView.GetAllGroupIds();
        _collapsedGroups.Value = new HashSet<string>(ids, StringComparer.Ordinal);
        _cachedViewKey = int.MinValue;
    }

    public void SetConditionalRuleEnabled(string ruleId, bool enabled)
    {
        if (ConditionalFormatRules is not null)
        {
            for (int i = 0; i < ConditionalFormatRules.Count; i++)
            {
                if (string.Equals(ConditionalFormatRules[i].Id, ruleId, StringComparison.Ordinal))
                {
                    ConditionalFormatRules[i].Enabled = enabled;
                }
            }
        }
        var next = new Dictionary<string, bool>(_conditionalEnabledOverrides.Peek(), StringComparer.Ordinal)
        {
            [ruleId] = enabled,
        };
        _conditionalEnabledOverrides.Value = next;
        NotifyLayoutChanged();
    }

    public void Undo()
    {
        DataGridCommand? cmd = ActiveStore.Undo();
        if (cmd is not null)
        {
            if (cmd.SelectionRange.HasValue)
            {
                _selection.SelectRange(cmd.SelectionRange.Value);
            }
            FlashChanges(cmd.CellChanges);
            RefreshValidationStateIfNeeded(ActiveStore);
            _statusMessage.Value = "Undid: " + cmd.Description;
            BumpRevision();
        }
    }

    public void Redo()
    {
        DataGridCommand? cmd = ActiveStore.Redo();
        if (cmd is not null)
        {
            if (cmd.SelectionRange.HasValue)
            {
                _selection.SelectRange(cmd.SelectionRange.Value);
            }
            FlashChanges(cmd.CellChanges);
            RefreshValidationStateIfNeeded(ActiveStore);
            _statusMessage.Value = "Redid: " + cmd.Description;
            BumpRevision();
        }
    }

    /// <summary>Returns the current change-tracking state of <paramref name="rowId"/> in <see cref="ActiveStore"/>.</summary>
    public DataGridRowState GetRowState(string rowId) => ActiveStore.GetRowState(rowId);

    /// <summary>Returns an immutable snapshot of all pending row changes in <see cref="ActiveStore"/>.</summary>
    public DataGridChangeSet GetChanges() => ActiveStore.GetChanges();

    /// <summary>
    /// Replaces the dataset in <see cref="ActiveStore"/> and resets the change-tracking baseline without creating
    /// false user modifications, canceling any active inline edit and synchronizing selection and validation state.
    /// </summary>
    public void LoadRows(IEnumerable<DataGridRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        CancelEditAndRestoreFocusIfNeeded(rowIds: null);
        DataGridStore store = ActiveStore;
        store.LoadRows(rows);
        _selection.ClearCheckedRows();
        if (_expandedDetailIds.Peek().Count > 0)
        {
            _expandedDetailIds.Value = new HashSet<string>(StringComparer.Ordinal);
        }
        RefreshValidationAfterChangeTracking(store);
        _cachedViewKey = int.MinValue;
        if (store.RowCount == 0)
        {
            _selection.Clear();
        }
        else
        {
            _selection.Clamp(store.RowCount, Math.Max(1, _currentView.VisibleColumns.Count > 0 ? _currentView.VisibleColumns.Count : store.ColumnCount));
        }
        if (IsMounted && !_syncingStoreInBuild)
        {
            BumpRevision();
        }
    }

    /// <summary>Accepts all pending changes in <see cref="ActiveStore"/>, promoting the current state to the new baseline.</summary>
    public void AcceptChanges()
    {
        ActiveStore.AcceptChanges();
        if (IsMounted && !_syncingStoreInBuild)
        {
            BumpRevision();
        }
    }

    /// <summary>Accepts pending changes for the specified <paramref name="rowIds"/> only.</summary>
    public void AcceptChanges(IEnumerable<string> rowIds)
    {
        ActiveStore.AcceptChanges(rowIds);
        if (IsMounted && !_syncingStoreInBuild)
        {
            BumpRevision();
        }
    }

    /// <summary>
    /// Rejects all pending changes in <see cref="ActiveStore"/> (reverting Modified rows, removing Added rows,
    /// and restoring Deleted rows) while keeping inline editing, focus, selection, and validation coherent.
    /// </summary>
    public void RejectChanges()
    {
        DataGridStore store = ActiveStore;
        if (!store.HasChanges && !_editSession.IsEditing)
        {
            return;
        }

        CancelEditAndRestoreFocusIfNeeded(rowIds: null);
        store.RejectChanges();
        SyncUiStateAfterReject(store);
    }

    /// <summary>
    /// Rejects pending changes only for the specified <paramref name="rowIds"/> while keeping inline editing,
    /// focus, selection, and validation coherent.
    /// </summary>
    public void RejectChanges(IEnumerable<string> rowIds)
    {
        ArgumentNullException.ThrowIfNull(rowIds);
        var targetIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in rowIds)
        {
            if (!string.IsNullOrEmpty(id))
            {
                targetIds.Add(id);
            }
        }
        if (targetIds.Count == 0)
        {
            return;
        }

        DataGridStore store = ActiveStore;
        CancelEditAndRestoreFocusIfNeeded(targetIds);
        store.RejectChanges(targetIds);
        SyncUiStateAfterReject(store);
    }

    public void OpenFind()
    {
        _findController.IsOpen = true;
        _findOpen.Value = true;
    }

    public void CloseFind()
    {
        _findController.IsOpen = false;
        _findOpen.Value = false;
    }

    /// <summary>Captures the complete grid layout and query state into an AOT-serializable <see cref="DataGridLayoutState"/>.</summary>
    public DataGridLayoutState GetLayoutState()
    {
        DataGridStore store = ActiveStore;
        var pinOverrides = _pinOverrides.Peek();
        var leftPins = new List<string>();
        var rightPins = new List<string>();
        for (int i = 0; i < store.ColumnCount; i++)
        {
            DataGridColumn col = store.Columns[i];
            DataGridPinSide side = pinOverrides.TryGetValue(col.Key, out DataGridPinSide ov) ? ov : col.PinSide;
            if (side == DataGridPinSide.Left) leftPins.Add(col.Key);
            else if (side == DataGridPinSide.Right) rightPins.Add(col.Key);
        }

        var filterStates = new Dictionary<string, DataGridFilterState>(StringComparer.Ordinal);
        foreach (var kv in _filters.Peek())
        {
            List<DataGridFilterRuleState>? ruleStates = null;
            if (kv.Value.Rules is { Count: > 0 } rules)
            {
                ruleStates = new List<DataGridFilterRuleState>(rules.Count);
                for (int i = 0; i < rules.Count; i++)
                {
                    ruleStates.Add(new DataGridFilterRuleState
                    {
                        ColumnKey = rules[i].ColumnKey,
                        Operator = rules[i].Operator,
                        Value = rules[i].Value,
                        ValueTo = rules[i].ValueTo,
                        Enabled = rules[i].Enabled,
                    });
                }
            }
            filterStates[kv.Key] = new DataGridFilterState
            {
                Expression = kv.Value.Expression,
                Values = kv.Value.Values is { Count: > 0 } vals ? new List<string>(vals) : null,
                Combinator = kv.Value.Combinator,
                Rules = ruleStates,
            };
        }

        var aggStates = new Dictionary<string, List<DataGridAggregateState>>(StringComparer.Ordinal);
        foreach (var kv in _aggregateOverrides.Peek())
        {
            var list = new List<DataGridAggregateState>(kv.Value.Count);
            for (int i = 0; i < kv.Value.Count; i++)
            {
                list.Add(new DataGridAggregateState { Kind = kv.Value[i].Kind, Label = kv.Value[i].Label });
            }
            aggStates[kv.Key] = list;
        }

        var condMap = new Dictionary<string, bool>(_conditionalEnabledOverrides.Peek(), StringComparer.Ordinal);
        if (ConditionalFormatRules is not null)
        {
            for (int i = 0; i < ConditionalFormatRules.Count; i++)
            {
                condMap.TryAdd(ConditionalFormatRules[i].Id, ConditionalFormatRules[i].Enabled);
            }
        }

        DataGridFilterGroup grp = _filterGroup.Peek();

        return new DataGridLayoutState
        {
            Version = 2,
            ColumnOrder = _columnOrder.Peek().Count > 0 ? new List<string>(_columnOrder.Peek()) : store.Columns.Select(static c => c.Key).ToList(),
            ColumnWidths = new Dictionary<string, double>(_colWidths.Peek(), StringComparer.Ordinal),
            HiddenColumns = _hiddenCols.Peek().ToList(),
            LeftPinnedColumns = leftPins,
            RightPinnedColumns = rightPins,
            SortDescriptions = new List<DataGridSort>(_sorts.Peek()),
            Filters = filterStates,
            FilterGroup = grp.IsActive ? DataGridFilterGroupState.FromGroup(grp) : null,
            FilterRowMode = _filterRowMode.Peek(),
            GroupBy = new List<string>(_groupBy.Peek()),
            ShowGroupFooters = _showGroupFooters.Peek() || ShowGroupFooters,
            AggregateOverrides = aggStates.Count > 0 ? aggStates : null,
            ConditionalRuleEnabled = condMap.Count > 0 ? condMap : null,
            WrapTextColumns = _wrapOverrides.Peek().Count > 0 ? _wrapOverrides.Peek().ToList() : null,
            AutoRowHeight = EffectiveAutoRowHeight,
            ViewMode = _viewMode.Peek(),
            Density = _density.Peek(),
        };
    }

    /// <summary>Applies a previously persisted <see cref="DataGridLayoutState"/> to this grid.</summary>
    public void SetLayoutState(DataGridLayoutState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.ColumnOrder is not null)
        {
            _columnOrder.Value = new List<string>(state.ColumnOrder);
        }
        if (state.ColumnWidths is not null)
        {
            _colWidths.Value = new Dictionary<string, double>(state.ColumnWidths, StringComparer.Ordinal);
        }
        if (state.HiddenColumns is not null)
        {
            _hiddenCols.Value = new HashSet<string>(state.HiddenColumns, StringComparer.Ordinal);
        }

        var pins = new Dictionary<string, DataGridPinSide>(StringComparer.Ordinal);
        if (state.LeftPinnedColumns is not null)
        {
            foreach (string key in state.LeftPinnedColumns) pins[key] = DataGridPinSide.Left;
        }
        if (state.RightPinnedColumns is not null)
        {
            foreach (string key in state.RightPinnedColumns) pins[key] = DataGridPinSide.Right;
        }
        if (state.LeftPinnedColumns is not null || state.RightPinnedColumns is not null)
        {
            foreach (DataGridColumn col in ActiveStore.Columns)
            {
                pins.TryAdd(col.Key, DataGridPinSide.None);
            }
            _pinOverrides.Value = pins;
        }

        _sorts.Value = new List<DataGridSort>(state.SortDescriptions ?? []);

        var nextFilters = new Dictionary<string, DataGridFilter>(StringComparer.Ordinal);
        if (state.Filters is not null)
        {
            foreach (var kv in state.Filters)
            {
                List<DataGridFilterRule>? rules = null;
                if (kv.Value.Rules is { Count: > 0 } ruleStates)
                {
                    rules = new List<DataGridFilterRule>(ruleStates.Count);
                    for (int i = 0; i < ruleStates.Count; i++)
                    {
                        DataGridFilterRuleState rs = ruleStates[i];
                        rules.Add(new DataGridFilterRule
                        {
                            ColumnKey = rs.ColumnKey,
                            Operator = rs.Operator,
                            Value = rs.Value,
                            ValueTo = rs.ValueTo,
                            Enabled = rs.Enabled,
                        });
                    }
                }
                nextFilters[kv.Key] = new DataGridFilter(kv.Value.Expression, kv.Value.Values)
                {
                    Combinator = kv.Value.Combinator,
                    Rules = rules,
                };
            }
        }
        _filters.Value = nextFilters;
        _filterGroup.Value = state.FilterGroup is not null ? state.FilterGroup.ToGroup() : new DataGridFilterGroup();
        _filterRowMode.Value = state.FilterRowMode;
        _groupBy.Value = new List<string>(state.GroupBy ?? []);
        _showGroupFooters.Value = state.ShowGroupFooters;

        if (state.AggregateOverrides is not null)
        {
            var nextAggs = new Dictionary<string, IReadOnlyList<DataGridAggregateDefinition>>(StringComparer.Ordinal);
            foreach (var kv in state.AggregateOverrides)
            {
                var defs = new List<DataGridAggregateDefinition>(kv.Value.Count);
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    defs.Add(new DataGridAggregateDefinition(kv.Value[i].Kind, kv.Value[i].Label));
                }
                nextAggs[kv.Key] = defs;
            }
            _aggregateOverrides.Value = nextAggs;
        }

        if (state.ConditionalRuleEnabled is not null)
        {
            _conditionalEnabledOverrides.Value = new Dictionary<string, bool>(state.ConditionalRuleEnabled, StringComparer.Ordinal);
            if (ConditionalFormatRules is not null)
            {
                for (int i = 0; i < ConditionalFormatRules.Count; i++)
                {
                    if (state.ConditionalRuleEnabled.TryGetValue(ConditionalFormatRules[i].Id, out bool en))
                    {
                        ConditionalFormatRules[i].Enabled = en;
                    }
                }
            }
        }

        if (state.WrapTextColumns is not null)
        {
            _wrapOverrides.Value = new HashSet<string>(state.WrapTextColumns, StringComparer.Ordinal);
        }
        _autoRowHeightOverride.Value = state.AutoRowHeight;
        _viewMode.Value = state.ViewMode;
        _density.Value = state.Density;
        _cachedViewKey = int.MinValue;
        BumpRevision();
    }

    public string ExportCsv(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToCsv(ActiveStore, _currentView, scope, _selection, includeHeaders: true, neutralizeFormulas: true, EffectiveCulture);

    public string ExportTsv(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToTsv(ActiveStore, _currentView, scope, _selection, includeHeaders: true, EffectiveCulture);

    public string ExportJson(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToJson(ActiveStore, _currentView, scope, _selection, indented: true);

    public byte[] ExportXlsx(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToXlsx(ActiveStore, _currentView, scope, _selection);

    public string ExportHtml(DataGridExportScope scope = DataGridExportScope.Filtered, DataGridPrintOptions? printOptions = null)
        => DataGridExporter.ExportToHtml(ActiveStore, _currentView, scope, _selection, printOptions, EffectiveCulture);

    public byte[] ExportPdf(DataGridExportScope scope = DataGridExportScope.Filtered, DataGridPrintOptions? printOptions = null)
        => DataGridExporter.ExportToPdf(ActiveStore, _currentView, scope, _selection, printOptions, EffectiveCulture);

    protected override void OnMount()
    {
        if (ViewportWidth <= 0.0)
        {
            TryScheduleViewportMeasure();
        }
        if (RemoteSource is not null && !ReferenceEquals(_lastRemoteSource, RemoteSource))
        {
            _lastRemoteSource = RemoteSource;
            _ = LoadRemotePageAsync(0);
        }
    }

    protected override void OnUnmount()
    {
        ClearColumnResizeOverrides();
        CancelAllDetailLoads();
        CancelRemoteLoad();
        _flashTimer?.Dispose();
        _flashTimer = null;
        if (_boundStore is not null)
        {
            _boundStore.Changed -= HandleStoreChanged;
            _boundStore.CellsChanged -= HandleStoreCellsChanged;
            _boundStore.ChangeSetChanged -= HandleStoreChangeSetChanged;
            _boundStore = null;
        }
        _flipAnimator.Dispose();
    }

    private void TryScheduleViewportMeasure()
    {
        if (Root?.Clock is { } clock)
        {
            clock.Schedule(TimeSpan.Zero, () =>
            {
                if (!IsMounted) return;
                SyncMeasuredViewportWidth();
            });
        }
    }

    private void SyncMeasuredViewportWidth()
    {
        if (ViewportWidth > 0.0) return;
        Element? el = _viewportRef.Current ?? _rootRef.Current;
        if (el is null) return;
        Rect r = el.BoundingRect;
        if (!r.IsFinite || r.Width <= 0f) r = el.GetBoundingClientRect();
        if (r.IsFinite && r.Width > 0f && Math.Abs(r.Width - _measuredViewportWidth.Peek()) >= 2.0)
        {
            _measuredViewportWidth.Value = r.Width;
        }
    }

    private CultureInfo EffectiveCulture => Culture ?? CultureInfo.InvariantCulture;

    private void SyncStoreBinding()
    {
        DataGridStore target = ActiveStore;
        if (!ReferenceEquals(_boundStore, target))
        {
            if (_boundStore is not null)
            {
                _boundStore.Changed -= HandleStoreChanged;
                _boundStore.CellsChanged -= HandleStoreCellsChanged;
                _boundStore.ChangeSetChanged -= HandleStoreChangeSetChanged;
            }
            _boundStore = target;
            _boundStore.Changed += HandleStoreChanged;
            _boundStore.CellsChanged += HandleStoreCellsChanged;
            _boundStore.ChangeSetChanged += HandleStoreChangeSetChanged;
            _cachedViewKey = int.MinValue;
        }

        if (Store is null)
        {
            if (Columns is not null && !ReferenceEquals(_lastColumnsProp, Columns))
            {
                _lastColumnsProp = Columns;
                _internalStore.SetColumns(Columns);
            }
            if (Rows is not null && !ReferenceEquals(_lastRowsProp, Rows))
            {
                _lastRowsProp = Rows;
                _internalStore.SetRows(Rows);
            }
        }
    }

    private void HandleStoreChanged()
    {
        _cachedViewKey = int.MinValue;
        DataGridStore store = ActiveStore;
        if (_editSession.IsEditing && (_editSession.RowId is null || store.IndexOfRow(_editSession.RowId) < 0))
        {
            _editSession.Cancel();
            RestoreViewportFocus();
        }
        if (IsMounted && !_syncingStoreInBuild)
        {
            RefreshValidationAfterChangeTracking(store);
            BumpRevision();
        }
    }

    private void HandleStoreCellsChanged(IReadOnlyList<DataGridCellChange> changes, DataGridChangeReason reason)
    {
        OnCellsChanged?.Invoke(changes, reason);
    }

    private void HandleStoreChangeSetChanged(DataGridChangeSet changeSet)
    {
        OnChangeSetChanged?.Invoke(changeSet);
        if (IsMounted && !_syncingStoreInBuild)
        {
            BumpRevision();
        }
    }

    private void RestoreViewportFocus()
    {
        _viewportRef.Current?.Focus();
        Root?.RequestAfterLayout(() =>
        {
            if (IsMounted && !_editSession.IsEditing)
            {
                _viewportRef.Current?.Focus();
            }
        });
    }

    private void CancelEditAndRestoreFocusIfNeeded(HashSet<string>? rowIds)
    {
        if (!_editSession.IsEditing)
        {
            return;
        }

        if (rowIds is null || (_editSession.RowId is { } editRowId && rowIds.Contains(editRowId)))
        {
            _editSession.Cancel();
            RestoreViewportFocus();
        }
    }

    private void SyncUiStateAfterReject(DataGridStore store)
    {
        if (_editSession.IsEditing && (_editSession.RowId is null || store.IndexOfRow(_editSession.RowId) < 0))
        {
            _editSession.Cancel();
            RestoreViewportFocus();
        }

        if (_selection.SelectedRowIds.Count > 0)
        {
            List<string>? removedChecked = null;
            foreach (string id in _selection.SelectedRowIds)
            {
                if (store.IndexOfRow(id) < 0)
                {
                    (removedChecked ??= new List<string>()).Add(id);
                }
            }
            if (removedChecked is not null)
            {
                _selection.SetRowsChecked(removedChecked, isChecked: false);
            }
        }

        HashSet<string> expanded = _expandedDetailIds.Peek();
        if (expanded.Count > 0)
        {
            HashSet<string>? nextExpanded = null;
            foreach (string id in expanded)
            {
                if (store.IndexOfRow(id) < 0)
                {
                    nextExpanded ??= new HashSet<string>(expanded, StringComparer.Ordinal);
                    nextExpanded.Remove(id);
                }
            }
            if (nextExpanded is not null)
            {
                _expandedDetailIds.Value = nextExpanded;
            }
        }

        RefreshValidationAfterChangeTracking(store);

        _cachedViewKey = int.MinValue;
        if (store.RowCount == 0)
        {
            _selection.Clear();
        }
        else
        {
            _selection.Clamp(store.RowCount, Math.Max(1, _currentView.VisibleColumns.Count > 0 ? _currentView.VisibleColumns.Count : store.ColumnCount));
        }

        if (IsMounted && !_syncingStoreInBuild)
        {
            BumpRevision();
        }
    }

    private void RefreshValidationAfterChangeTracking(DataGridStore store)
    {
        if (ShowValidationErrors || _validationSummaryVisible.Peek() || _validationErrors.Peek().Count > 0)
        {
            IReadOnlyList<DataGridCellError> errors = store.ValidateAll();
            _validationErrors.Value = errors;
            _validationSummaryVisible.Value = errors.Count > 0;
        }
    }

    private void BumpRevision() => _revision.Value = _revision.Peek() + 1;

    private void NotifyLayoutChanged() => OnLayoutChanged?.Invoke(GetLayoutState());

    private double GetColumnWidth(DataGridColumn col, Dictionary<string, double> widthOverrides)
        => widthOverrides.TryGetValue(col.Key, out double w) ? col.ClampWidth(w) : col.ClampWidth(col.Width);

    private bool IsColumnWrapped(DataGridColumn col, HashSet<string> wrapOverrides)
        => col.WrapText || wrapOverrides.Contains(col.Key);

    private double EstimateRowHeight(DataGridStore store, DataGridRow row, IReadOnlyList<DataGridColumn> cols, Dictionary<string, double> colWidths, HashSet<string> wrapOverrides, double baseHeight)
    {
        if (!EffectiveAutoRowHeight) return baseHeight;
        int maxLines = 1;
        for (int c = 0; c < cols.Count; c++)
        {
            DataGridColumn col = cols[c];
            if (!IsColumnWrapped(col, wrapOverrides) && col.ColumnType != DataGridColumnType.MultilineText) continue;
            string text = store.GetFormattedValue(row.Id, col.Key, EffectiveCulture);
            if (string.IsNullOrEmpty(text)) continue;

            double colW = Math.Max(40.0, GetColumnWidth(col, colWidths) - 24.0);
            int charsPerLine = Math.Max(8, (int)Math.Floor(colW / 6.8));
            int lines = 0;
            int start = 0;
            while (start <= text.Length)
            {
                int nl = text.IndexOf('\n', start);
                int segLen = (nl < 0 ? text.Length : nl) - start;
                lines += Math.Max(1, (int)Math.Ceiling(Math.Max(1, segLen) / (double)charsPerLine));
                if (nl < 0) break;
                start = nl + 1;
            }
            if (col.MaxLines.HasValue) lines = Math.Min(lines, Math.Max(1, col.MaxLines.Value));
            if (lines > maxLines) maxLines = lines;
        }
        return maxLines <= 1 ? baseHeight : Math.Max(baseHeight, 14.0 + maxLines * 17.0);
    }

    protected override Node Build()
    {
        _buildCount++;
        _syncingStoreInBuild = true;
        try
        {
            SyncStoreBinding();
        }
        finally
        {
            _syncingStoreInBuild = false;
        }
        DataGridStore store = ActiveStore;

        if (!_initialized)
        {
            _initialized = true;
            _density = new(DefaultDensity);
            _viewMode = new(DefaultViewMode);
            _filterRowMode = new(DefaultFilterRowMode);
            var initialHidden = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < store.ColumnCount; i++)
            {
                if (store.Columns[i].Hidden) initialHidden.Add(store.Columns[i].Key);
            }
            _hiddenCols = new(initialHidden);
            if (store.RowCount > 0 && store.ColumnCount > 0 && !_selection.HasSelection)
            {
                _selection.SelectCell(0, 0);
            }
        }

        // Subscribe to reactive states (NO state writes inside Build!)
        string searchQuery = _searchQuery.Value;
        bool searchRegex = _searchRegex.Value;
        List<DataGridSort> sorts = _sorts.Value;
        Dictionary<string, DataGridFilter> filters = _filters.Value;
        DataGridFilterGroup filterGroup = _filterGroup.Value;
        List<string> groupBy = _groupBy.Value;
        HashSet<string> collapsedGroups = _collapsedGroups.Value;
        bool showGroupFooters = _showGroupFooters.Value || ShowGroupFooters;
        bool groupPanelOpen = _groupPanelOpen.Value || ShowGroupPanel;
        var aggOverrides = _aggregateOverrides.Value;
        HashSet<string> hiddenCols = _hiddenCols.Value;
        List<string> colOrder = _columnOrder.Value;
        Dictionary<string, DataGridPinSide> pinOverrides = _pinOverrides.Value;
        Dictionary<string, double> colWidths = _colWidths.Value;
        HashSet<string> wrapOverrides = _wrapOverrides.Value;
        _ = _autoRowHeightOverride.Value;
        DataGridDensity density = _density.Value;
        DataGridViewMode viewMode = _viewMode.Value;
        DataGridFilterRowMode filterRowMode = _filterRowMode.Value;
        bool filterRowOpen = _filterRowOpen.Value;
        bool colsMenuOpen = _columnsMenuOpen.Value;
        bool groupMenuOpen = _groupMenuOpen.Value;
        bool exportMenuOpen = _exportMenuOpen.Value;
        bool historyMenuOpen = _historyMenuOpen.Value;
        bool condEditorOpen = _conditionEditorOpen.Value;
        bool findOpen = _findOpen.Value;
        string findQuery = _findQuery.Value;
        string replaceDraft = _replaceDraft.Value;
        bool findMatchCase = _findMatchCase.Value;
        bool findMatchWhole = _findMatchWholeCell.Value;
        bool findRegex = _findRegex.Value;
        bool addingRow = _addingRow.Value;
        bool batchEditOpen = _batchEditOpen.Value;
        bool printPreviewOpen = _printPreviewOpen.Value;
        var expandedDetails = _expandedDetailIds.Value;
        _ = _activeDetailTabByRow.Value;
        var condEnabledOverrides = _conditionalEnabledOverrides.Value;
        IReadOnlyList<DataGridCellError> validationErrors = _validationErrors.Value;
        bool showValSummary = _validationSummaryVisible.Value || ShowValidationErrors;
        float scrollTop = _scrollTop.Value;
        float scrollLeft = _scrollLeft.Value;
        double measuredVpW = _measuredViewportWidth.Value;
        _ = _revision.Value;
        string? statusMsg = _statusMessage.Value;
        HashSet<string> flashedKeys = _flashedKeys.Value;
        DataGridLoadState remoteState = _remoteLoadState.Value;
        string? remoteErr = _remoteError.Value;
        _ = _draggingHeaderColKey.Value;
        _ = _dropTargetHeaderColKey.Value;
        _ = _draggingOverGroupPanel.Value;
        _ = _openFilterColKey.Value;
        _ = _aggMenuTarget.Value;

        // Build or reuse memoized DataGridView
        int viewKey = HashCode.Combine(
            store.Version,
            searchQuery,
            searchRegex,
            sorts.Count,
            filters.Count,
            filterGroup.ActiveRuleCount,
            filterGroup.Combinator,
            groupBy.Count);
        viewKey = HashCode.Combine(
            viewKey,
            collapsedGroups.Count,
            hiddenCols.Count,
            pinOverrides.Count,
            colOrder.Count,
            showGroupFooters,
            aggOverrides.Count,
            EffectiveCulture.Name);

        if (_cachedViewKey != viewKey || _currentView.StoreVersion != store.Version)
        {
            var query = new DataGridViewQuery
            {
                Sorts = sorts,
                Filters = filters,
                FilterGroup = filterGroup.IsActive ? filterGroup : null,
                SearchQuery = searchQuery,
                SearchRegex = searchRegex,
                GroupBy = groupBy,
                CollapsedGroups = collapsedGroups,
                ShowGroupFooters = showGroupFooters,
                AggregateOverrides = aggOverrides.Count > 0 ? aggOverrides : null,
                HiddenColumns = hiddenCols,
                ColumnOrder = colOrder.Count > 0 ? colOrder : null,
                PinOverrides = pinOverrides.Count > 0 ? pinOverrides : null,
                Culture = EffectiveCulture,
            };
            _currentView = DataGridView.Build(store, query);
            _cachedViewKey = viewKey;
            _selection.Clamp(_currentView.DisplayRows.Count, _currentView.VisibleColumns.Count);
        }

        DataGridView view = _currentView;

        // Sync conditional formatting engine
        if (ConditionalFormatRules is { Count: > 0 } condRules)
        {
            var effectiveRules = new List<DataGridConditionalFormatRule>(condRules.Count);
            for (int i = 0; i < condRules.Count; i++)
            {
                DataGridConditionalFormatRule r = condRules[i];
                if (condEnabledOverrides.TryGetValue(r.Id, out bool ov))
                {
                    r.Enabled = ov;
                }
                if (r.Enabled) effectiveRules.Add(r);
            }
            _currentCondEngine = new DataGridConditionalFormatEngine(effectiveRules, store, view.FilteredSourceIndices, EffectiveCulture);
        }
        else
        {
            _currentCondEngine = new DataGridConditionalFormatEngine(null, store, Array.Empty<int>(), EffectiveCulture);
        }

        // Sync find matches when find bar is open
        if (findOpen)
        {
            _findController.IsOpen = true;
            _findController.Query = findQuery;
            _findController.MatchCase = findMatchCase;
            _findController.MatchWholeCell = findMatchWhole;
            _findController.UseRegex = findRegex;
            _findController.Search(store, view, EffectiveCulture);
        }

        double baseRowHeight = DataGridViewportLayout.RowHeightFor(density);
        double viewHeight = Math.Max(180.0, Height);
        double vpWidth = ViewportWidth > 0.0 && double.IsFinite(ViewportWidth)
            ? ViewportWidth
            : (measuredVpW > 0.0 && double.IsFinite(measuredVpW) ? measuredVpW : double.PositiveInfinity);

        var widthsArr = new double[view.VisibleColumns.Count];
        for (int c = 0; c < view.VisibleColumns.Count; c++)
        {
            widthsArr[c] = GetColumnWidth(view.VisibleColumns[c], colWidths);
        }

        bool needVariableHeights = EffectiveAutoRowHeight || (HasMasterDetail && expandedDetails.Count > 0);
        if (needVariableHeights && view.BodyLines.Count > 0)
        {
            var lineHeights = new double[view.BodyLines.Count];
            for (int i = 0; i < view.BodyLines.Count; i++)
            {
                DataGridViewLine line = view.BodyLines[i];
                if (line.IsGroupHeader || line.IsGroupFooter || line.Row is null)
                {
                    lineHeights[i] = baseRowHeight;
                }
                else
                {
                    double rh = EstimateRowHeight(store, line.Row, view.VisibleColumns, colWidths, wrapOverrides, baseRowHeight);
                    if (HasMasterDetail && expandedDetails.Contains(line.Row.Id))
                    {
                        rh += Math.Max(60.0, DetailRowHeight);
                    }
                    lineHeights[i] = rh;
                }
            }
            _currentLayout = DataGridViewportLayout.ComputeVariable(
                lineHeights,
                baseRowHeight,
                scrollTop,
                viewHeight,
                widthsArr,
                scrollLeft,
                vpWidth,
                overscanRows: 6,
                overscanColumns: 2);
        }
        else
        {
            _currentLayout = DataGridViewportLayout.Compute(
                totalRowCount: view.BodyLines.Count,
                rowHeight: baseRowHeight,
                scrollTop: scrollTop,
                viewportHeight: viewHeight,
                columnWidths: widthsArr,
                scrollLeft: scrollLeft,
                viewportWidth: vpWidth,
                overscanRows: 6,
                overscanColumns: 2);
        }

        // Build lookup map of validation errors for cell badges
        Dictionary<string, string>? errorByCell = null;
        if (validationErrors.Count > 0)
        {
            errorByCell = new Dictionary<string, string>(validationErrors.Count, StringComparer.Ordinal);
            for (int i = 0; i < validationErrors.Count; i++)
            {
                errorByCell.TryAdd(validationErrors[i].RowId + ":" + validationErrors[i].ColumnKey, validationErrors[i].Message);
            }
        }

        var rootChildren = new NodeList();

        if (ShowToolbar)
        {
            rootChildren.Add(BuildToolbar(
                store, view, searchQuery, filters, filterGroup, groupBy, hiddenCols, pinOverrides,
                density, viewMode, filterRowOpen, colsMenuOpen, groupMenuOpen, exportMenuOpen,
                historyMenuOpen, findOpen, showGroupFooters));
        }

        bool showGroupPanel = groupPanelOpen || groupBy.Count > 0;
        if (showGroupPanel)
        {
            rootChildren.Add(BuildGroupPanel(store, groupBy, view.IsGrouped, showGroupFooters));
        }

        if (findOpen)
        {
            rootChildren.Add(BuildFindBar(store, view, findQuery, replaceDraft, findMatchCase, findMatchWhole, findRegex));
        }

        if (addingRow)
        {
            rootChildren.Add(BuildInlineNewRowStrip(store, view));
        }

        if (ShowCheckboxes && _selection.SelectedRowIds.Count > 0)
        {
            rootChildren.Add(BuildSelectionActionBar(store, view));
        }

        // Main viewport (unified Loading / Error+Retry / Empty states for both local and remote modes)
        bool loading = IsLoading || (RemoteSource is not null && remoteState == DataGridLoadState.Loading);
        string? loadError = !string.IsNullOrEmpty(ErrorMessage)
            ? ErrorMessage
            : (RemoteSource is not null && remoteState == DataGridLoadState.Error ? remoteErr : null);

        if (loading)
        {
            rootChildren.Add(BuildLoadingOverlay());
        }
        else if (!string.IsNullOrEmpty(loadError))
        {
            rootChildren.Add(BuildErrorStateOverlay(loadError, () =>
            {
                if (RemoteSource is not null) _ = ReloadRemoteAsync();
                else OnRetry?.Invoke();
            }));
        }
        else if (viewMode == DataGridViewMode.Table)
        {
            rootChildren.Add(BuildViewport(
                store, view, _currentLayout, sorts, filters, filterRowOpen, filterRowMode, colWidths,
                wrapOverrides, pinOverrides, collapsedGroups, flashedKeys, expandedDetails,
                errorByCell, _currentCondEngine, searchQuery, findOpen ? findQuery : null, viewHeight, vpWidth));
        }
        else
        {
            rootChildren.Add(BuildAlternateViewViewport(
                store, view, viewMode, _currentCondEngine, searchQuery, findOpen ? findQuery : null, viewHeight));
        }

        // Bottom active filter chips panel (auto-hides when no filter is active)
        if (BuildActiveFilterPanel(store, filters, filterGroup, searchQuery) is { } activeFilterPanel)
        {
            rootChildren.Add(activeFilterPanel);
        }

        // Validation error summary panel
        if (showValSummary && BuildValidationErrorSummaryPanel(store, view, validationErrors) is { } valSummary)
        {
            rootChildren.Add(valSummary);
        }

        if (ShowStatusBar)
        {
            rootChildren.Add(BuildStatusBar(store, view, statusMsg));
        }

        // A transient drop zone must not displace the header under the pointer.
        if (!showGroupPanel && _draggingHeaderColKey.Value is not null)
        {
            rootChildren.Add(new Div
            {
                Class = "absolute inset-x-0 bottom-0 z-40 bg-surface",
                Children = [BuildGroupPanel(store, groupBy, view.IsGrouped, showGroupFooters)],
            });
        }

        // Modal overlays
        if (condEditorOpen)
        {
            rootChildren.Add(BuildConditionEditorDialog(store));
        }
        if (batchEditOpen)
        {
            rootChildren.Add(BuildBatchEditDialog(store));
        }
        if (printPreviewOpen)
        {
            rootChildren.Add(BuildPrintPreviewOverlay(store, view));
        }

        var root = new Div
        {
            Ref = _rootRef,
            Class = "relative flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting",
            Children = rootChildren,
        };
        return ArcDataGridParts.Style(root, "arc-datagrid", root.Class.Text, Class, Rest);
    }

    private Node BuildStatusBar(DataGridStore store, DataGridView view, string? statusMsg)
    {
        var leftItems = new NodeList();
        string addr = _selection.FormatAddress();
        if (addr.Length > 0)
        {
            leftItems.Add(new Span(addr)
            {
                Class = "font-mono text-xs font-medium text-foreground tabular-nums",
            });

            if (_selection.PrimaryRange is { } range)
            {
                DataGridCellRange norm = range.Normalize();
                int cellCount = 0;
                int numCount = 0;
                decimal sum = 0m;
                for (int r = norm.MinRow; r <= norm.MaxRow && r < view.DisplayRows.Count; r++)
                {
                    DataGridRow row = view.DisplayRows[r];
                    for (int c = norm.MinColumn; c <= norm.MaxColumn && c < view.VisibleColumns.Count; c++)
                    {
                        cellCount++;
                        object? val = store.GetValue(row.Id, view.VisibleColumns[c].Key);
                        if (val is decimal d)
                        {
                            sum += d;
                            numCount++;
                        }
                    }
                }
                string stats = numCount > 0
                    ? FormattableString.Invariant($"Count {cellCount}  ·  Sum {sum:N2}  ·  Avg {sum / numCount:N2}")
                    : FormattableString.Invariant($"Count {cellCount}");
                leftItems.Add(new UIText(stats)
                {
                    Class = "text-xs text-muted tabular-nums pl-2",
                });
            }
        }
        else
        {
            leftItems.Add(new UIText(FormattableString.Invariant($"{view.FilteredRows.Count:N0} rows"))
            {
                Class = "text-xs text-muted tabular-nums",
            });
        }

        if (RemoteSource is not null)
        {
            leftItems.Add(BuildRemotePaginationControls());
        }

        var rightItems = new NodeList();
        if (!string.IsNullOrEmpty(statusMsg))
        {
            rightItems.Add(new UIText(statusMsg)
            {
                Class = "text-xs text-secondary truncate max-w-[300px]",
            });
        }
        if (store.UndoCount > 0)
        {
            var undoTag = new UIButton($"Undo ({store.UndoCount})")
            {
                Class = "h-6 rounded-control border-0 bg-transparent px-1.5 text-[11px] font-medium text-accent hover:bg-accent-subtle cursor-pointer",
                OnClick = _ => Undo(),
            };
            undoTag.Attributes["type"] = "button";
            rightItems.Add(undoTag);
        }

        var bar = new Div
        {
            Class = "flex flex-wrap min-h-8 items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/35 px-3 py-1",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-1 min-w-0", Children = leftItems },
                new Div { Class = "flex items-center gap-2 shrink-0", Children = rightItems },
            ],
        };
        bar.Attributes["data-slot"] = "arc-datagrid-statusbar";
        return bar;
    }
}
