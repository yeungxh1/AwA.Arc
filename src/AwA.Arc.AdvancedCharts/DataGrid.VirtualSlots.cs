using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

public sealed partial class DataGrid
{
    private const string CellTextContainStyle = "contain: layout size; height: 18px; line-height: 18px;";
    private const string RowNumContainStyle = "contain: layout size; height: 16px; line-height: 16px;";
    private const string RowGutterStyle = "flex: 0 0 48px; width: 48px;";

    private const string RowCheckboxClass =
        "inline-flex size-[18px] shrink-0 items-center justify-center rounded-[5px] border border-border-strong bg-surface p-0 cursor-pointer " +
        "arc-press-95 outline-none data-[state=unchecked]:hover:border-muted " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:cursor-not-allowed disabled:opacity-50 " +
        "data-[state=checked]:border-control-on data-[state=checked]:bg-control-on data-[state=checked]:text-control-glyph";

    private const string RowNumMutedClass =
        "block w-full text-center text-[11px] tabular-nums select-none transition-opacity group-hover/row:opacity-0 text-muted";

    private const string RowNumInRangeClass =
        "block w-full text-center text-[11px] tabular-nums select-none transition-opacity group-hover/row:opacity-0 font-medium text-foreground";

    private const string RowNumHiddenMutedClass =
        "block w-full text-center text-[11px] tabular-nums select-none transition-opacity opacity-0 text-muted";

    private const string RowNumHiddenInRangeClass =
        "block w-full text-center text-[11px] tabular-nums select-none transition-opacity opacity-0 font-medium text-foreground";

    private const string BadgePillBase =
        "inline-flex min-h-[24px] items-center gap-1.5 rounded-pill border px-2.5 py-0.5 text-xs font-medium leading-tight whitespace-nowrap transition-colors ";

    private const string BadgePillSuccess = BadgePillBase + "bg-success-subtle border-success/25 text-success";
    private const string BadgePillAccent = BadgePillBase + "bg-accent border-transparent text-accent-foreground";
    private const string BadgePillWarning = BadgePillBase + "bg-warning-subtle border-warning/25 text-warning";
    private const string BadgePillDanger = BadgePillBase + "bg-danger-subtle border-danger/25 text-danger";
    private const string BadgePillSecondary = BadgePillBase + "bg-accent-subtle border-accent/25 text-accent";

    private const string BadgeDotBase = "size-1.5 shrink-0 rounded-pill ";
    private const string BadgeDotSuccess = BadgeDotBase + "bg-success";
    private const string BadgeDotAccent = BadgeDotBase + "bg-accent-foreground";
    private const string BadgeDotWarning = BadgeDotBase + "bg-warning";
    private const string BadgeDotDanger = BadgeDotBase + "bg-danger";
    private const string BadgeDotSecondary = BadgeDotBase + "bg-accent";

    private sealed class RowSlotState
    {
        public readonly int SlotIndex;
        public readonly string Key;
        public readonly State<int> RowIndex;
        public int BoundRowIndex;
        public bool LastRenderedSelected;

        // Cached delegates so Build() passes reference-equal callbacks (zero closure alloc & zero observer re-eval).
        public VisualBindCallback? VisualCallback;
        public Func<int>? RowNumberGetter;
        public Func<string?>? RowNumberClassGetter;
        public Action<PointerEvent>? RowClickHandler;
        public Action<PointerEvent>? GutterPointerDownHandler;
        public Action<PointerEvent>? CheckboxClickHandler;
        public Dictionary<string, CellSlotBindings>? CellBindings;

        public RowSlotState(int slotIndex, int initialRowIndex)
        {
            SlotIndex = slotIndex;
            Key = "__arc-dg-slot-" + slotIndex.ToString(CultureInfo.InvariantCulture);
            BoundRowIndex = initialRowIndex;
            RowIndex = new State<int>(initialRowIndex);
        }
    }

    private sealed class CellSlotBindings
    {
        public required Func<string?> TextGetter;
        public Func<string?>? BadgePillClassGetter;
        public Func<string?>? BadgeDotClassGetter;
        public required Action<PointerEvent> PointerDownHandler;
        public required Action<PointerEvent> PointerEnterHandler;
    }

    // Memoized displayItems + groupSubtotals (eliminates ~400KB LOH List<DisplayItem>(10_000) allocation on scroll/selection!)
    private List<DataGridRow>? _cachedDisplaySource;
    private int _cachedDisplayStartIdx = -1;
    private string? _cachedDisplayGroupBy;
    private HashSet<string>? _cachedDisplayCollapsed;
    private Dictionary<string, Dictionary<string, string>>? _cachedDisplayEdits;
    private HashSet<string>? _cachedDisplayHiddenCols;
    private List<DisplayItem>? _cachedDisplayItems;
    private Dictionary<string, Dictionary<string, (double Sum, int Count)>>? _cachedGroupSubtotals;

    // O(1) recycled virtualized row slot pool + zero-VDOM-rebuild scroll state
    private readonly List<RowSlotState> _rowSlots = new();
    private readonly Dictionary<int, RowSlotState> _slotByRowIndex = new();
    private readonly Stack<RowSlotState> _freeSlots = new();
    private readonly State<int> _gridDataVersion = new(0);
    private List<DisplayItem>? _slotDisplayItems;
    private List<DataGridColumn>? _slotVisibleCols;
    private Dictionary<string, Dictionary<string, string>>? _slotEdits;
    private HashSet<string>? _slotSelected;
    private int _slotSelMinR = -1;
    private int _slotSelMaxR = -1;
    private int _slotVisStart;
    private int _slotVisEnd;
    private float _lastScrollTop;
    private bool _forceResetSlots = true;
    private int _pinnedEditRowIndex = -1;
    private List<DisplayItem>? _lastSyncedDisplayItems;
    private int _lastSyncedDataKey = int.MinValue;
    private bool _hasMountedRecycledSlots;
    private bool _pendingSlotSync;
    private bool _pendingDataVersionBump;
    private int _lastBodyStructHash = int.MinValue;
    private int _bodyStructVersion;
    private List<DisplayItem>? _bodyDisplayItems;
    private List<DataGridColumn>? _bodyVisibleCols;
    private Dictionary<string, float>? _bodyColWidths;
    private float[]? _bodyStickyLefts;
    private int _bodyLastPinnedIdx;
    private Dictionary<string, Dictionary<string, string>>? _bodyEdits;
    private HashSet<string>? _bodySelected;
    private (string RowId, string ColKey)? _bodyEditingCell;
    private string _bodyEditDraft = "";
    private bool _bodyEditInvalid;
    private HashSet<string>? _bodyFlashedKeys;
    private int _bodySelMinR = -1;
    private int _bodySelMaxR = -1;
    private float _bodyRowH = 40f;

    private sealed partial class DataGridRecycledRows : Component
    {
        public required DataGrid Owner { get; set; }
        public int BodyVersion { get; set; }

        protected override Node Build()
        {
            var o = Owner;
            if (o._bodyDisplayItems is null || o._bodyVisibleCols is null || o._bodyColWidths is null
                || o._bodyStickyLefts is null || o._bodyEdits is null || o._bodySelected is null || o._bodyFlashedKeys is null)
            {
                return new Fragment();
            }
            var nodes = o.BuildRecycledBodyNodes(
                o._bodyDisplayItems, o._bodyVisibleCols, o._bodyColWidths, o._bodyStickyLefts, o._bodyLastPinnedIdx,
                o._bodyEdits, o._bodySelected, o._bodyEditingCell, o._bodyEditDraft, o._bodyEditInvalid, o._bodyFlashedKeys,
                o._bodySelMinR, o._bodySelMaxR, o._bodyRowH);
            return new Fragment(nodes);
        }
    }

    private int PrepareRecycledBodyComponent(
        List<DisplayItem> displayItems,
        List<DataGridColumn> visibleCols,
        Dictionary<string, float> colWidths,
        float[] stickyLefts,
        int lastPinnedIdx,
        Dictionary<string, Dictionary<string, string>> edits,
        HashSet<string> selected,
        (string RowId, string ColKey)? editingCell,
        string editDraft,
        bool editInvalid,
        HashSet<string> flashedKeys,
        int selMinR,
        int selMaxR,
        float rowH)
    {
        _bodyDisplayItems = displayItems;
        _bodyVisibleCols = visibleCols;
        _bodyColWidths = colWidths;
        _bodyStickyLefts = stickyLefts;
        _bodyLastPinnedIdx = lastPinnedIdx;
        _bodyEdits = edits;
        _bodySelected = selected;
        _bodyEditingCell = editingCell;
        _bodyEditDraft = editDraft;
        _bodyEditInvalid = editInvalid;
        _bodyFlashedKeys = flashedKeys;
        _bodySelMinR = selMinR;
        _bodySelMaxR = selMaxR;
        _bodyRowH = rowH;

        var hc = new HashCode();
        hc.Add(_rowSlots.Count);
        hc.Add(lastPinnedIdx);
        hc.Add(rowH);
        hc.Add(Selectable);
        hc.Add(ShowRowNumbers);
        hc.Add(selMinR);
        hc.Add(selMaxR);
        hc.Add(visibleCols.Count);
        for (int c = 0; c < visibleCols.Count; c++)
        {
            var col = visibleCols[c];
            hc.Add(col.Key);
            hc.Add(col.Align);
            hc.Add(col.IsBadge);
            hc.Add(col.Numeric);
            hc.Add(col.Type);
            hc.Add(GetColWidth(col, colWidths));
            hc.Add(stickyLefts[c]);
        }
        hc.Add(selected.Count);
        if (selected.Count > 0)
        {
            hc.Add(RuntimeHelpers.GetHashCode(selected));
            hc.Add(RuntimeHelpers.GetHashCode(displayItems));
            hc.Add(_slotVisStart);
            hc.Add(_slotVisEnd);
        }
        hc.Add(editingCell.HasValue);
        if (editingCell.HasValue)
        {
            hc.Add(editingCell.Value.RowId);
            hc.Add(editingCell.Value.ColKey);
            hc.Add(editDraft);
            hc.Add(editInvalid);
            hc.Add(RuntimeHelpers.GetHashCode(edits));
        }
        hc.Add(flashedKeys.Count);
        if (flashedKeys.Count > 0)
        {
            hc.Add(RuntimeHelpers.GetHashCode(flashedKeys));
            hc.Add(RuntimeHelpers.GetHashCode(displayItems));
        }

        int hash = hc.ToHashCode();
        if (hash != _lastBodyStructHash)
        {
            _lastBodyStructHash = hash;
            _bodyStructVersion++;
        }
        return _bodyStructVersion;
    }

    private void ClearVirtualSlotCaches()
    {
        _cachedDisplaySource = null;
        _cachedDisplayCollapsed = null;
        _cachedDisplayEdits = null;
        _cachedDisplayHiddenCols = null;
        _cachedDisplayItems = null;
        _cachedGroupSubtotals = null;
        _rowSlots.Clear();
        _slotByRowIndex.Clear();
        _freeSlots.Clear();
        _slotDisplayItems = null;
        _slotVisibleCols = null;
        _slotEdits = null;
        _slotSelected = null;
        _lastSyncedDisplayItems = null;
        _hasMountedRecycledSlots = false;
        _pendingSlotSync = false;
        _pendingDataVersionBump = false;
        _lastBodyStructHash = int.MinValue;
        _bodyDisplayItems = null;
        _bodyVisibleCols = null;
        _bodyColWidths = null;
        _bodyStickyLefts = null;
        _bodyEdits = null;
        _bodySelected = null;
        _bodyFlashedKeys = null;
        _forceResetSlots = true;
        _lastScrollTop = 0f;
        _slotVisStart = 0;
        _slotVisEnd = 0;
        _pinnedEditRowIndex = -1;
    }

    private void GetOrBuildDisplayItems(
        List<DataGridRow> activeRows,
        int startIdx,
        string? groupByCol,
        HashSet<string> collapsedGroups,
        Dictionary<string, Dictionary<string, string>> edits,
        HashSet<string> hiddenCols,
        List<DataGridColumn> visibleCols,
        out List<DisplayItem> displayItems,
        out Dictionary<string, Dictionary<string, (double Sum, int Count)>>? groupSubtotals)
    {
        bool grouped = !string.IsNullOrEmpty(groupByCol);
        if (_cachedDisplayItems is not null
            && ReferenceEquals(_cachedDisplaySource, activeRows)
            && _cachedDisplayStartIdx == startIdx
            && string.Equals(_cachedDisplayGroupBy, groupByCol, StringComparison.Ordinal)
            && (!grouped || (ReferenceEquals(_cachedDisplayCollapsed, collapsedGroups)
                && ReferenceEquals(_cachedDisplayEdits, edits)
                && ReferenceEquals(_cachedDisplayHiddenCols, hiddenCols))))
        {
            displayItems = _cachedDisplayItems;
            groupSubtotals = _cachedGroupSubtotals;
            return;
        }

        displayItems = new List<DisplayItem>(activeRows.Count);
        groupSubtotals = null;
        if (grouped)
        {
            var groups = new Dictionary<string, List<DataGridRow>>(StringComparer.Ordinal);
            var groupOrder = new List<string>();
            for (int i = 0; i < activeRows.Count; i++)
            {
                string gk = ReadCell(activeRows[i], groupByCol!, edits);
                if (string.IsNullOrEmpty(gk)) gk = "(Empty)";
                if (!groups.TryGetValue(gk, out var list))
                {
                    list = new List<DataGridRow>();
                    groups[gk] = list;
                    groupOrder.Add(gk);
                }
                list.Add(activeRows[i]);
            }

            groupSubtotals = new Dictionary<string, Dictionary<string, (double, int)>>(groupOrder.Count, StringComparer.Ordinal);
            int rowNum = startIdx + 1;
            for (int g = 0; g < groupOrder.Count; g++)
            {
                string gk = groupOrder[g];
                var gRows = groups[gk];
                var subs = new Dictionary<string, (double, int)>(StringComparer.Ordinal);
                for (int c = 0; c < visibleCols.Count; c++)
                {
                    var col = visibleCols[c];
                    if (!IsNumericCol(col)) continue;
                    double s = 0;
                    int cnt = 0;
                    for (int r = 0; r < gRows.Count; r++)
                    {
                        if (TryParseNumeric(ReadCell(gRows[r], col.Key, edits), out double nv))
                        {
                            s += nv;
                            cnt++;
                        }
                    }
                    subs[col.Key] = (s, cnt);
                }
                groupSubtotals[gk] = subs;
                displayItems.Add(new DisplayItem(true, gk, gk, gRows.Count, null, 0));
                if (!collapsedGroups.Contains(gk))
                {
                    for (int r = 0; r < gRows.Count; r++)
                    {
                        displayItems.Add(new DisplayItem(false, gk, null, 0, gRows[r], rowNum++));
                    }
                }
            }
        }
        else
        {
            for (int i = 0; i < activeRows.Count; i++)
            {
                displayItems.Add(new DisplayItem(false, null, null, 0, activeRows[i], startIdx + i + 1));
            }
        }

        _cachedDisplaySource = activeRows;
        _cachedDisplayStartIdx = startIdx;
        _cachedDisplayGroupBy = groupByCol;
        _cachedDisplayCollapsed = collapsedGroups;
        _cachedDisplayEdits = edits;
        _cachedDisplayHiddenCols = hiddenCols;
        _cachedDisplayItems = displayItems;
        _cachedGroupSubtotals = groupSubtotals;
    }

    private RowSlotState CreateRowSlot(int slotIndex, int initialRowIndex)
    {
        var s = new RowSlotState(slotIndex, initialRowIndex);
        s.VisualCallback = (ref VisualProps vp) =>
        {
            _ = _gridDataVersion.Value;
            int idx = s.RowIndex.Value;
            if (idx < 0)
            {
                vp.Opacity = 0f;
                vp.TranslateY = -10000f;
            }
            else
            {
                vp.TranslateY = idx * _renderedRowH;
            }
        };
        s.RowNumberGetter = () =>
        {
            _ = _gridDataVersion.Value;
            int idx = s.RowIndex.Value;
            var items = _slotDisplayItems;
            return idx >= 0 && items is not null && idx < items.Count ? items[idx].RowNumber : 0;
        };
        s.RowNumberClassGetter = () =>
        {
            _ = _gridDataVersion.Value;
            int idx = s.RowIndex.Value;
            bool inRange = _slotSelMinR >= 0 && idx >= _slotSelMinR && idx <= _slotSelMaxR;
            bool alwaysShowCheck = !ShowRowNumbers || (_slotSelected is { Count: > 0 });
            if (alwaysShowCheck)
            {
                return inRange ? RowNumHiddenInRangeClass : RowNumHiddenMutedClass;
            }
            return inRange ? RowNumInRangeClass : RowNumMutedClass;
        };
        s.RowClickHandler = _ =>
        {
            if (OnRowClick is { } cb && TryGetSlotRow(s, out var row))
            {
                cb(row);
            }
        };
        s.GutterPointerDownHandler = e =>
        {
            int idx = s.BoundRowIndex;
            if (idx >= 0)
            {
                BeginRowGutterDrag(e, idx, _renderedColWidths.Length);
            }
        };
        s.CheckboxClickHandler = e =>
        {
            e.StopPropagation();
            if (TryGetSlotRow(s, out var row))
            {
                bool currentlySelected = _selectedIds.Peek().Contains(row.Id);
                ToggleRowSelection(row.Id, !currentlySelected);
            }
        };
        return s;
    }

    private void FlushPendingRecycledSlotStates()
    {
        _hasMountedRecycledSlots = _rowSlots.Count > 0;
        if (_pendingSlotSync)
        {
            _pendingSlotSync = false;
            for (int i = 0; i < _rowSlots.Count; i++)
            {
                var slot = _rowSlots[i];
                if (slot.RowIndex.Peek() != slot.BoundRowIndex)
                {
                    slot.RowIndex.Value = slot.BoundRowIndex;
                }
            }
        }
        if (_pendingDataVersionBump)
        {
            _pendingDataVersionBump = false;
            _gridDataVersion.Value = _gridDataVersion.Peek() + 1;
        }
    }

    private CellSlotBindings GetOrCreateCellBindings(RowSlotState slot, string colKey, bool isBadge)
    {
        slot.CellBindings ??= new Dictionary<string, CellSlotBindings>(StringComparer.Ordinal);
        if (slot.CellBindings.TryGetValue(colKey, out var existing))
        {
            if (isBadge && existing.BadgePillClassGetter is null)
            {
                existing.BadgePillClassGetter = () => GetStatusBadgePillClass(ReadSlotCellReactive(slot, colKey));
                existing.BadgeDotClassGetter = () => GetStatusBadgeDotClass(ReadSlotCellReactive(slot, colKey));
            }
            return existing;
        }

        var created = new CellSlotBindings
        {
            TextGetter = () => ReadSlotCellReactive(slot, colKey),
            BadgePillClassGetter = isBadge ? () => GetStatusBadgePillClass(ReadSlotCellReactive(slot, colKey)) : null,
            BadgeDotClassGetter = isBadge ? () => GetStatusBadgeDotClass(ReadSlotCellReactive(slot, colKey)) : null,
            PointerDownHandler = e => HandleSlotCellPointerDown(e, slot, colKey),
            PointerEnterHandler = _ => HandleSlotCellPointerEnter(slot, colKey),
        };
        slot.CellBindings[colKey] = created;
        return created;
    }

    private bool TryGetSlotRow(RowSlotState slot, out DataGridRow row)
    {
        int idx = slot.BoundRowIndex;
        var items = _slotDisplayItems;
        if (idx >= 0 && items is not null && idx < items.Count && items[idx].Row is { } r)
        {
            row = r;
            return true;
        }
        row = null!;
        return false;
    }

    private string ReadSlotCellReactive(RowSlotState slot, string colKey)
    {
        _ = _gridDataVersion.Value;
        int idx = slot.RowIndex.Value;
        var items = _slotDisplayItems;
        var edits = _slotEdits;
        if (idx < 0 || items is null || idx >= items.Count || items[idx].Row is not { } row)
        {
            return "";
        }
        return edits is not null ? ReadCell(row, colKey, edits) : (row.Cells.TryGetValue(colKey, out var raw) ? raw : "");
    }

    private void HandleSlotCellPointerDown(PointerEvent e, RowSlotState slot, string colKey)
    {
        int rowIdx = slot.BoundRowIndex;
        var items = _slotDisplayItems;
        var cols = _slotVisibleCols;
        var edits = _slotEdits;
        if (rowIdx < 0 || items is null || rowIdx >= items.Count || items[rowIdx].Row is not { } row || cols is null)
        {
            return;
        }
        int colIdx = FindVisibleColumnIndex(cols, colKey);
        if (colIdx < 0) return;
        var col = cols[colIdx];
        string val = edits is not null ? ReadCell(row, col.Key, edits) : (row.Cells.TryGetValue(col.Key, out var raw) ? raw : "");
        HandleCellPointerDown(e, row, col, rowIdx, colIdx, val);
    }

    private void HandleSlotCellPointerEnter(RowSlotState slot, string colKey)
    {
        if (!_draggingFill && !_selectingRange) return;
        int rowIdx = slot.BoundRowIndex;
        var cols = _slotVisibleCols;
        if (rowIdx < 0 || cols is null) return;
        int colIdx = FindVisibleColumnIndex(cols, colKey);
        if (colIdx >= 0)
        {
            HandleCellPointerEnter(rowIdx, colIdx);
        }
    }

    private static int FindVisibleColumnIndex(List<DataGridColumn> cols, string colKey)
    {
        for (int i = 0; i < cols.Count; i++)
        {
            if (string.Equals(cols[i].Key, colKey, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void SyncRecycledSlotsForBuild(
        List<DisplayItem> displayItems,
        List<DataGridColumn> visibleCols,
        Dictionary<string, Dictionary<string, string>> edits,
        HashSet<string> selected,
        int selMinR,
        int selMaxR,
        float scrollTop,
        float viewH,
        float rowH,
        (string RowId, string ColKey)? editingCell)
    {
        int totalDisplay = displayItems.Count;
        int poolSize = Math.Min(totalDisplay, (int)MathF.Ceiling(viewH / rowH) + 1 + 12);

        _slotDisplayItems = displayItems;
        _slotVisibleCols = visibleCols;
        _slotEdits = edits;
        _slotSelected = selected;
        _slotSelMinR = selMinR;
        _slotSelMaxR = selMaxR;

        _pinnedEditRowIndex = -1;
        if (editingCell.HasValue)
        {
            string editRowId = editingCell.Value.RowId;
            // Check currently mounted slots first (O(24)) before scanning full list
            for (int i = 0; i < _rowSlots.Count; i++)
            {
                int bi = _rowSlots[i].BoundRowIndex;
                if (bi >= 0 && bi < totalDisplay && displayItems[bi].Row is { } er && string.Equals(er.Id, editRowId, StringComparison.Ordinal))
                {
                    _pinnedEditRowIndex = bi;
                    break;
                }
            }
        }

        int targetStart = Math.Max(0, (int)MathF.Floor(scrollTop / rowH) - 6);
        int targetEnd = Math.Min(totalDisplay, targetStart + poolSize);
        if (targetEnd == totalDisplay)
        {
            targetStart = Math.Max(0, totalDisplay - poolSize);
        }

        bool needFullReassign = _forceResetSlots
            || _rowSlots.Count != poolSize
            || !ReferenceEquals(_lastSyncedDisplayItems, displayItems)
            || (_slotByRowIndex.Count != poolSize);

        if (_rowSlots.Count > poolSize)
        {
            _rowSlots.RemoveRange(poolSize, _rowSlots.Count - poolSize);
            needFullReassign = true;
        }
        else if (_rowSlots.Count < poolSize)
        {
            for (int i = _rowSlots.Count; i < poolSize; i++)
            {
                _rowSlots.Add(CreateRowSlot(i, targetStart + i));
            }
            needFullReassign = true;
        }

        if (needFullReassign)
        {
            _slotByRowIndex.Clear();
            _freeSlots.Clear();
            for (int i = 0; i < poolSize; i++)
            {
                int r = targetStart + i;
                var slot = _rowSlots[i];
                slot.BoundRowIndex = r;
                if (slot.RowIndex.Peek() != r)
                {
                    _pendingSlotSync = true;
                }
                _slotByRowIndex[r] = slot;
            }
            _slotVisStart = targetStart;
            _slotVisEnd = targetStart + poolSize;
            _forceResetSlots = false;
            _lastSyncedDisplayItems = displayItems;
        }
        else
        {
            ReassignSlotsToRange(targetStart, targetStart + poolSize, checkVisualDiff: false, writeStatesImmediately: false);
        }

        int dataKey = HashCode.Combine(
            RuntimeHelpers.GetHashCode(displayItems),
            RuntimeHelpers.GetHashCode(edits),
            RuntimeHelpers.GetHashCode(selected),
            selMinR,
            selMaxR,
            rowH,
            poolSize);
        if (_lastSyncedDataKey != dataKey)
        {
            _lastSyncedDataKey = dataKey;
            if (_hasMountedRecycledSlots)
            {
                _pendingDataVersionBump = true;
            }
        }
    }

    private bool ReassignSlotsToRange(int nextStart, int nextEnd, bool checkVisualDiff, bool writeStatesImmediately = true)
    {
        int poolSize = _rowSlots.Count;
        if (poolSize == 0) return false;

        _freeSlots.Clear();
        for (int i = 0; i < poolSize; i++)
        {
            var slot = _rowSlots[i];
            int idx = slot.BoundRowIndex;
            if (idx >= 0 && (idx < nextStart || idx >= nextEnd) && idx != _pinnedEditRowIndex)
            {
                _slotByRowIndex.Remove(idx);
                slot.BoundRowIndex = -1;
                _freeSlots.Push(slot);
            }
            else if (idx < 0)
            {
                _freeSlots.Push(slot);
            }
        }

        bool needRebuild = false;
        var items = _slotDisplayItems;
        var selected = _slotSelected;
        bool hasSelected = selected is { Count: > 0 };
        bool hasFlashed = _flashedKeys.Peek().Count > 0;

        for (int r = nextStart; r < nextEnd; r++)
        {
            if (_slotByRowIndex.ContainsKey(r))
            {
                continue;
            }
            if (_freeSlots.Count == 0)
            {
                break;
            }
            var slot = _freeSlots.Pop();
            if (checkVisualDiff && (hasSelected || hasFlashed))
            {
                bool nowSelected = hasSelected && items is not null && r < items.Count && items[r].Row is { } nr && selected!.Contains(nr.Id);
                if (nowSelected != slot.LastRenderedSelected || hasFlashed)
                {
                    needRebuild = true;
                }
            }
            slot.BoundRowIndex = r;
            _slotByRowIndex[r] = slot;
            if (writeStatesImmediately)
            {
                slot.RowIndex.Value = r;
            }
            else if (slot.RowIndex.Peek() != r)
            {
                _pendingSlotSync = true;
            }
        }

        _slotVisStart = nextStart;
        _slotVisEnd = nextEnd;
        return needRebuild;
    }

    private void UpdateRecycledSlotsForScroll(float scrollTop, float viewH, float rowH, int totalDisplay)
    {
        _lastScrollTop = scrollTop;
        int poolSize = _rowSlots.Count;
        if (poolSize == 0 || totalDisplay == 0 || rowH <= 0f)
        {
            return;
        }

        float bufferPx = rowH * 2f;
        float renderedTop = _slotVisStart * rowH;
        float renderedBottom = _slotVisEnd * rowH;
        bool nearTop = _slotVisStart > 0 && scrollTop < renderedTop + bufferPx;
        bool nearBottom = _slotVisEnd < totalDisplay && (scrollTop + viewH) > renderedBottom - bufferPx;
        if (!nearTop && !nearBottom)
        {
            return;
        }

        int nextStart = Math.Max(0, (int)MathF.Floor(scrollTop / rowH) - 6);
        int nextEnd = Math.Min(totalDisplay, nextStart + poolSize);
        if (nextEnd == totalDisplay)
        {
            nextStart = Math.Max(0, totalDisplay - poolSize);
        }

        bool needRebuild = ReassignSlotsToRange(nextStart, nextEnd, checkVisualDiff: true);
        if (needRebuild)
        {
            _scrollTop.Value = scrollTop;
        }
    }

    private NodeList BuildRecycledBodyNodes(
        List<DisplayItem> displayItems,
        List<DataGridColumn> visibleCols,
        Dictionary<string, float> colWidths,
        float[] stickyLefts,
        int lastPinnedIdx,
        Dictionary<string, Dictionary<string, string>> edits,
        HashSet<string> selected,
        (string RowId, string ColKey)? editingCell,
        string editDraft,
        bool editInvalid,
        HashSet<string> flashedKeys,
        int selMinR,
        int selMaxR,
        float rowH)
    {
        string rowHeightClass = rowH <= 32.5f ? "h-8" : (rowH >= 47.5f ? "h-12" : "h-10");
        string normalRowClass = "group/row arc-grid-row absolute inset-x-0 top-0 flex items-stretch border-b border-border-subtle hover:bg-surface-muted/35 " + rowHeightClass;
        string selectedRowClass = "group/row arc-grid-row absolute inset-x-0 top-0 flex items-stretch border-b border-border-subtle bg-accent-subtle/35 " + rowHeightClass;

        int colCount = visibleCols.Count;
        var colCellClasses = new string[colCount];
        var colCellStyles = new string[colCount];
        var colTextClasses = new string[colCount];
        var colAlignClasses = new string[colCount];

        for (int c = 0; c < colCount; c++)
        {
            var col = visibleCols[c];
            float colW = GetColWidth(col, colWidths);
            bool isStickyPin = stickyLefts[c] >= 0f;
            string alignClass = col.Align switch
            {
                DataGridAlign.Right => "justify-end text-right",
                DataGridAlign.Center => "justify-center text-center",
                _ => "justify-start text-left",
            };
            colAlignClasses[c] = alignClass;
            colCellClasses[c] = AdvChartParts.Cn(
                isStickyPin
                    ? "sticky z-10 flex min-w-0 items-center overflow-hidden bg-surface px-3 cursor-cell select-none"
                    : "relative flex min-w-0 items-center overflow-hidden px-3 cursor-cell select-none",
                c == lastPinnedIdx ? "border-r border-border" : null,
                alignClass);
            colCellStyles[c] = isStickyPin
                ? FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px; left: {stickyLefts[c]:0.##}px;")
                : FormattableString.Invariant($"flex: {colW:0} 0 {colW:0}px;");

            string textAlign = col.Align switch
            {
                DataGridAlign.Right => "text-right",
                DataGridAlign.Center => "text-center",
                _ => "text-left",
            };
            colTextClasses[c] = AdvChartParts.Cn(
                "block w-full truncate text-xs",
                textAlign,
                c == 0 ? "font-medium text-foreground" : "text-secondary",
                IsNumericCol(col) ? "tabular-nums font-medium text-foreground" : null);
        }

        int poolSize = _rowSlots.Count;
        var bodyNodes = new NodeList(poolSize + 4);
        bool hasAnySelected = selected.Count > 0;
        bool hasAnyFlashed = flashedKeys.Count > 0;

        for (int s = 0; s < poolSize; s++)
        {
            var slot = _rowSlots[s];
            int rowIdx = slot.BoundRowIndex;
            DataGridRow? row = (rowIdx >= 0 && rowIdx < displayItems.Count) ? displayItems[rowIdx].Row : null;
            bool isSel = hasAnySelected && row is not null && selected.Contains(row.Id);
            slot.LastRenderedSelected = isSel;
            bool rowInRange = selMinR >= 0 && rowIdx >= selMinR && rowIdx <= selMaxR;
            bool isEditingRow = editingCell.HasValue && row is not null && string.Equals(editingCell.Value.RowId, row.Id, StringComparison.Ordinal);

            var rowCells = new NodeList(colCount + 1);

            if (Selectable)
            {
                bool alwaysShowCheck = !ShowRowNumbers || hasAnySelected || isSel;
                var gutterKids = new NodeList(2);
                if (ShowRowNumbers)
                {
                    var rowNumText = UIText.BindFormatted(slot.RowNumberGetter!, provider: CultureInfo.InvariantCulture);
                    rowNumText.BindClass = slot.RowNumberClassGetter;
                    rowNumText.Style = RowNumContainStyle;
                    gutterKids.Add(rowNumText);
                }

                var checkBtn = new UIButton
                {
                    Role = Role.CheckBox,
                    Class = RowCheckboxClass,
                    OnClick = slot.CheckboxClickHandler,
                };
                checkBtn.Attributes["type"] = "button";
                checkBtn.Attributes["data-slot"] = "arc-checkbox";
                checkBtn.Attributes["data-state"] = isSel ? "checked" : "unchecked";
                checkBtn.Attributes["aria-checked"] = isSel ? "true" : "false";
                if (isSel)
                {
                    var indicator = new Span
                    {
                        Class = "inline-flex items-center justify-center pointer-events-none",
                        Children = [AdvChartParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")],
                    };
                    indicator.Attributes["data-slot"] = "arc-checkbox-indicator";
                    indicator.Attributes["data-state"] = "checked";
                    indicator.Attributes["aria-hidden"] = "true";
                    checkBtn.Children.Add(indicator);
                }

                gutterKids.Add(new Div
                {
                    Class = alwaysShowCheck
                        ? "absolute inset-0 flex items-center justify-center transition-opacity opacity-100"
                        : "absolute inset-0 flex items-center justify-center transition-opacity opacity-0 group-hover/row:opacity-100",
                    Children = [checkBtn],
                });

                var gutterCell = new Div
                {
                    Class = isSel
                        ? "sticky left-0 z-10 flex shrink-0 items-center justify-center cursor-pointer transition-colors bg-accent-subtle/35"
                        : "sticky left-0 z-10 flex shrink-0 items-center justify-center cursor-pointer transition-colors bg-surface",
                    Style = RowGutterStyle,
                    OnPointerDown = slot.GutterPointerDownHandler,
                    Children = gutterKids,
                };
                if (rowInRange) gutterCell.Attributes["data-in-range"] = "true";
                rowCells.Add(gutterCell);
            }

            for (int c = 0; c < colCount; c++)
            {
                var col = visibleCols[c];
                bool isEditing = isEditingRow && string.Equals(editingCell!.Value.ColKey, col.Key, StringComparison.Ordinal);
                bool isFlashed = hasAnyFlashed && row is not null && flashedKeys.Contains(row.Id + ":" + col.Key);
                var cellBindings = GetOrCreateCellBindings(slot, col.Key, col.IsBadge);

                Node cellChild;
                if (isEditing && row is not null)
                {
                    string val = ReadCell(row, col.Key, edits);
                    if (col.Type == DataGridColumnType.Select && col.Options is { Count: > 0 } opts)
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
                        cellChild = new Div
                        {
                            Class = "absolute top-full left-0 z-40 mt-0.5 flex min-w-[136px] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating animate-arc-menu-in",
                            OnPointerDown = e => e.StopPropagation(),
                            Children = optBtns,
                        };
                    }
                    else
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
                        cellChild = editor;
                    }
                }
                else if (col.IsBadge)
                {
                    var dot = new Div { BindClass = cellBindings.BadgeDotClassGetter };
                    dot.Attributes["aria-hidden"] = "true";
                    var label = new UIText { BindContent = cellBindings.TextGetter };
                    var badgeDiv = new Div
                    {
                        BindClass = cellBindings.BadgePillClassGetter,
                        Children = [dot, label],
                    };
                    badgeDiv.Attributes["data-slot"] = "arc-badge";
                    cellChild = badgeDiv;
                }
                else
                {
                    cellChild = new UIText
                    {
                        Class = colTextClasses[c],
                        Style = CellTextContainStyle,
                        BindContent = cellBindings.TextGetter,
                    };
                }

                string cellClass = isEditing
                    ? AdvChartParts.Cn(
                        stickyLefts[c] >= 0f
                            ? "sticky z-30 flex min-w-0 items-center bg-surface px-3 cursor-cell select-none"
                            : "relative z-30 flex min-w-0 items-center bg-surface px-3 cursor-cell select-none",
                        c == lastPinnedIdx ? "border-r border-border" : null,
                        colAlignClasses[c])
                    : (isFlashed ? colCellClasses[c] + " arc-grid-cell-flash" : colCellClasses[c]);

                var cellDiv = new Div
                {
                    Key = col.Key,
                    Class = cellClass,
                    Style = colCellStyles[c],
                    OnPointerDown = cellBindings.PointerDownHandler,
                    OnPointerEnter = cellBindings.PointerEnterHandler,
                    Children = [cellChild],
                };
                cellDiv.Attributes["data-slot"] = "arc-datagrid-cell";
                cellDiv.Attributes["data-col-key"] = col.Key;
                rowCells.Add(cellDiv);
            }

            string rowClass = isEditingRow
                ? (isSel ? selectedRowClass + " z-40" : normalRowClass + " z-40")
                : (isSel ? selectedRowClass : normalRowClass);

            var rowEl = new Div
            {
                Key = slot.Key,
                Class = rowClass,
                BindVisual = slot.VisualCallback,
                OnClick = slot.RowClickHandler,
                Children = rowCells,
            };
            rowEl.Attributes["data-slot"] = "arc-datagrid-row";
            rowEl.Attributes["data-selected"] = isSel ? "true" : "false";
            bodyNodes.Add(rowEl);
        }

        return bodyNodes;
    }

    private static BadgeVariant ClassifyStatusBadge(string value)
    {
        if (value.Equals("active", StringComparison.OrdinalIgnoreCase)
            || value.Equals("healthy", StringComparison.OrdinalIgnoreCase)
            || value.Equals("paid", StringComparison.OrdinalIgnoreCase)
            || value.Equals("live", StringComparison.OrdinalIgnoreCase)
            || value.Equals("closed won", StringComparison.OrdinalIgnoreCase))
        {
            return BadgeVariant.Success;
        }
        if (value.Equals("committed", StringComparison.OrdinalIgnoreCase))
        {
            return BadgeVariant.Accent;
        }
        if (value.Equals("pending", StringComparison.OrdinalIgnoreCase)
            || value.Equals("degraded", StringComparison.OrdinalIgnoreCase)
            || value.Equals("review", StringComparison.OrdinalIgnoreCase)
            || value.Equals("proposal", StringComparison.OrdinalIgnoreCase)
            || value.Equals("negotiation", StringComparison.OrdinalIgnoreCase))
        {
            return BadgeVariant.Warning;
        }
        if (value.Equals("failed", StringComparison.OrdinalIgnoreCase)
            || value.Equals("blocked", StringComparison.OrdinalIgnoreCase)
            || value.Equals("paused", StringComparison.OrdinalIgnoreCase)
            || value.Equals("error", StringComparison.OrdinalIgnoreCase))
        {
            return BadgeVariant.Danger;
        }
        return BadgeVariant.Secondary;
    }

    private static string GetStatusBadgePillClass(string value) => ClassifyStatusBadge(value) switch
    {
        BadgeVariant.Success => BadgePillSuccess,
        BadgeVariant.Accent => BadgePillAccent,
        BadgeVariant.Warning => BadgePillWarning,
        BadgeVariant.Danger => BadgePillDanger,
        _ => BadgePillSecondary,
    };

    private static string GetStatusBadgeDotClass(string value) => ClassifyStatusBadge(value) switch
    {
        BadgeVariant.Success => BadgeDotSuccess,
        BadgeVariant.Accent => BadgeDotAccent,
        BadgeVariant.Warning => BadgeDotWarning,
        BadgeVariant.Danger => BadgeDotDanger,
        _ => BadgeDotSecondary,
    };
}
