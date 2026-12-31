using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private readonly Ref<Element> _inlineInput = new();

    private bool IsActiveEditLookupPicker(DataGridStore store)
        => _editSession.IsEditing
           && _editSession.ColumnKey is { } key
           && store.GetColumn(key)?.LookupEditor is not null;

    private void BeginCellEdit(
        DataGridStore store,
        DataGridView view,
        int rowIdx,
        int colIdx,
        string? initialDraft,
        bool selectAll)
    {
        if (_editSession.IsEditing && (_editSession.DisplayRowIndex != rowIdx || _editSession.VisibleColumnIndex != colIdx))
        {
            if (IsActiveEditLookupPicker(store))
            {
                _editSession.Cancel();
            }
            else
            {
                if (!_editSession.Commit(store, EffectiveCulture).IsValid)
                {
                    BumpRevision();
                    return;
                }
                RefreshValidationStateIfNeeded(store);
            }
        }

        _selection.SelectCell(rowIdx, colIdx);
        if (_editSession.Begin(store, view, rowIdx, colIdx, initialDraft, EffectiveCulture))
        {
            OpenInlineEditor(selectAll);
        }
    }

    private void OpenInlineEditor(bool selectAll)
    {
        BumpRevision();
        Root?.RequestAfterLayout(() =>
        {
            if (!_editSession.IsEditing || _inlineInput.Current is not { IsAttached: true } el) return;
            el.Focus();
            if (el is InputElement input)
            {
                int end = input.Value.Length;
                input.SetSelectionRange(selectAll ? 0 : end, end);
            }
        });
    }

    private void CancelActiveEdit()
    {
        if (!_editSession.IsEditing) return;
        _editSession.Cancel();
        RestoreGridViewportFocus(force: false);
        BumpRevision();
    }

    private void RestoreGridViewportFocus(bool force)
    {
        if (force || ShouldRestoreViewportFocus())
        {
            _viewportRef.Current?.Focus();
        }
        Root?.RequestAfterLayout(() =>
        {
            if (!_editSession.IsEditing &&
                _viewportRef.Current is { IsAttached: true } vp &&
                (force || ShouldRestoreViewportFocus()))
            {
                vp.Focus();
            }
        });
    }

    private bool ShouldRestoreViewportFocus()
    {
        Element? focused = Root?.FocusManager.FocusedElement;
        if (focused is null || !focused.IsAttached)
        {
            return true;
        }
        if (ReferenceEquals(focused, _viewportRef.Current))
        {
            return true;
        }
        // If focus is currently on an attached element inside an editor slot that is unmounting or closing,
        // or on the lookup trigger/search/modal, restore focus to the grid viewport.
        for (Element? cur = focused; cur is not null; cur = cur.Parent as Element)
        {
            string? slot = cur.GetAttribute("data-slot");
            if (slot is "arc-datagrid-cell" or "arc-datagrid-lookup-editor" or "arc-lookup-trigger" or "arc-lookup-content" or "arc-lookup-modal")
            {
                return true;
            }
        }
        return false;
    }

    private void HandleCellPointerDown(PointerEvent e, DataGridStore store, DataGridView view, int rowIdx, int colIdx)
    {
        if (e.Button != PointerButtons.Left) return;

        // Let the mounted editor handle caret placement without restarting its draft.
        if (_editSession.IsEditing && _editSession.DisplayRowIndex == rowIdx && _editSession.VisibleColumnIndex == colIdx) return;

        // Commit any open edit in another cell first (block switching when invalid).
        // Lookup picker editors only commit on explicit selection/Confirm; outside clicks cancel without mutating.
        if (_editSession.IsEditing)
        {
            if (IsActiveEditLookupPicker(store))
            {
                _editSession.Cancel();
            }
            else
            {
                if (!_editSession.Commit(store, EffectiveCulture).IsValid)
                {
                    e.PreventDefault();
                    BumpRevision();
                    Root?.RequestAfterLayout(() =>
                    {
                        if (_editSession.IsEditing && _inlineInput.Current is { IsAttached: true } el) el.Focus();
                    });
                    return;
                }
                RefreshValidationStateIfNeeded(store);
            }
        }

        var addr = new DataGridCellAddress(rowIdx, colIdx);
        double nowMs = Root?.Clock is { } clk ? clk.Now.TotalMilliseconds : Environment.TickCount64;
        bool isDoubleClick = _lastClickAddr.HasValue && _lastClickAddr.Value == addr && (nowMs - _lastClickMs) < 360.0;
        _lastClickMs = nowMs;
        _lastClickAddr = addr;

        if (isDoubleClick)
        {
            if (_editSession.Begin(store, view, rowIdx, colIdx, initialDraft: null, EffectiveCulture))
            {
                OpenInlineEditor(selectAll: true);
            }
            return;
        }

        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        bool ctrl = ArcPlatformShortcuts.HasPrimaryModifier(e.Modifiers);

        if (shift && _selection.ActiveCell.HasValue)
        {
            _selection.ExtendTo(rowIdx, colIdx);
        }
        else
        {
            _selection.SelectCell(rowIdx, colIdx, additive: ctrl);
        }

        _draggingSelection = true;
        _lastDragCell = addr;
        _dragPointerId = e.PointerId;
        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
    }

    private void HandleCellPointerEnter(int rowIdx, int colIdx)
    {
        var next = new DataGridCellAddress(rowIdx, colIdx);
        if (_draggingFill)
        {
            if (_fillTarget == next) return;
            _fillTarget = next;
            BumpRevision();
            return;
        }
        if (_draggingSelection)
        {
            if (_lastDragCell == next) return;
            _lastDragCell = next;
            _selection.ExtendTo(rowIdx, colIdx);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }

    private void BeginFillDrag(PointerEvent e, int rowIdx, int colIdx)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        _draggingFill = true;
        _fillTarget = new DataGridCellAddress(rowIdx, colIdx);
        _lastDragCell = _fillTarget;
        _dragPointerId = e.PointerId;
        _bodyRef.Current?.SetPointerCapture(e.PointerId);
        BumpRevision();
    }

    private void HandleHeaderPointerDown(PointerEvent e, DataGridStore store, DataGridView view, DataGridColumn col, int colIdx)
    {
        if (e.Button != PointerButtons.Left) return;
        _pendingHeaderDragCol = col.Key;
        _headerDragStartX = e.Position.X;
        _headerDragStartY = e.Position.Y;
        _headerDragPointerId = e.PointerId;
        _headerDragExceeded = false;
    }

    private void HandleHeaderPointerMove(PointerEvent e, DataGridColumn col)
    {
        if (_headerDragPointerId != e.PointerId || _pendingHeaderDragCol is null) return;
        double dx = Math.Abs(e.Position.X - _headerDragStartX);
        double dy = Math.Abs(e.Position.Y - _headerDragStartY);
        if (!_headerDragExceeded && (dx > 6.0 || dy > 6.0))
        {
            _headerDragExceeded = true;
            _draggingHeaderColKey.Value = _pendingHeaderDragCol;
        }
        if (_headerDragExceeded)
        {
            _dropTargetHeaderColKey.Value = col.Key == _pendingHeaderDragCol ? null : col.Key;
        }
    }

    private void HandleHeaderPointerUp(PointerEvent e, DataGridStore store, DataGridView view, DataGridColumn col, int colIdx)
    {
        if (_headerDragPointerId != e.PointerId) return;
        bool wasDrag = _headerDragExceeded;
        string? draggedKey = _pendingHeaderDragCol;
        string? dropTarget = _dropTargetHeaderColKey.Peek();

        if (wasDrag && draggedKey is not null)
        {
            if (_draggingOverGroupPanel.Peek())
            {
                AddGroupBy(draggedKey);
            }
            else if (dropTarget is not null && !string.Equals(draggedKey, dropTarget, StringComparison.Ordinal))
            {
                MoveColumnBefore(draggedKey, dropTarget, store);
            }
            EndHeaderDrag();
            return;
        }

        EndHeaderDrag();
        bool ctrl = ArcPlatformShortcuts.HasPrimaryModifier(e.Modifiers);
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (ctrl)
        {
            _selection.SelectColumn(colIdx, view.DisplayRows.Count, extend: false, additive: true);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
            return;
        }
        if (col.Sortable)
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                _flipAnimator.CaptureBeforeReorder(_bodyRef.Current, fadeNewRows: true);
            }
            _sorts.Value = new List<DataGridSort>(DataGridSorting.ToggleSort(_sorts.Peek(), col.Key, multiSort: shift));
            _cachedViewKey = int.MinValue;
            NotifyLayoutChanged();
            OnQueryStateChanged();
        }
    }

    private void EndHeaderDrag()
    {
        _pendingHeaderDragCol = null;
        _headerDragPointerId = null;
        _headerDragExceeded = false;
        _draggingHeaderColKey.Value = null;
        _dropTargetHeaderColKey.Value = null;
        _draggingOverGroupPanel.Value = false;
    }

    private void HandleBodyPointerMove(PointerEvent e, DataGridView view, DataGridViewportLayout layout)
    {
        if ((!_draggingSelection && !_draggingFill) || _dragPointerId != e.PointerId) return;
        if (_bodyRef.Current is not { } bodyEl) return;

        double localX = e.Position.X - bodyEl.BoundingRect.X - LeadingGutterWidth;
        double localY = e.Position.Y - bodyEl.BoundingRect.Y;
        int col = layout.ColumnAtX(Math.Max(0.0, localX));
        int bodyLine = layout.RowAtY(Math.Max(0.0, localY));
        if (col < 0 || bodyLine < 0 || bodyLine >= view.BodyLines.Count) return;

        int dispRow = view.BodyLines[bodyLine].DisplayRowIndex;
        if (dispRow < 0 || dispRow >= view.DisplayRows.Count) return;

        var next = new DataGridCellAddress(dispRow, col);
        if (_draggingFill)
        {
            if (_fillTarget == next) return;
            _fillTarget = next;
            BumpRevision();
        }
        else if (_draggingSelection)
        {
            if (_lastDragCell == next) return;
            _lastDragCell = next;
            _selection.ExtendTo(dispRow, col);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }

    private void EndPointerInteractions(PointerEvent e, DataGridStore store, DataGridView view)
    {
        if (_draggingHeaderColKey.Peek() is not null)
        {
            string? key = _draggingHeaderColKey.Peek();
            if (_draggingOverGroupPanel.Peek() && key is not null)
            {
                AddGroupBy(key);
            }
            else if (_dropTargetHeaderColKey.Peek() is { } dropKey && key is not null)
            {
                MoveColumnBefore(key, dropKey, store);
            }
            EndHeaderDrag();
        }

        if (_draggingGroupChipKey.Peek() is not null)
        {
            _draggingGroupChipKey.Value = null;
        }

        if (!_draggingFill && !_draggingSelection && _dragPointerId != e.PointerId) return;

        if (_draggingFill && _fillTarget.HasValue && _selection.PrimaryRange is { } srcRange)
        {
            DataGridCellRange dstRange = DataGridFillSeries.ComputeAxisLockedBounds(srcRange, _fillTarget.Value);
            int filled = store.FillRange(view, srcRange, dstRange);
            if (filled > 0)
            {
                _selection.SelectRange(dstRange);
                _statusMessage.Value = $"Filled {filled} cell(s)";
                RefreshValidationStateIfNeeded(store);
                OnSelectionChanged?.Invoke(_selection);
            }
        }

        if (_dragPointerId == e.PointerId)
        {
            _bodyRef.Current?.ReleasePointerCapture(e.PointerId);
            _dragPointerId = null;
        }
        _draggingSelection = false;
        _draggingFill = false;
        _fillTarget = null;
        _lastDragCell = null;
        BumpRevision();
    }

    private readonly List<(Element Cell, double Offset)> _resizePinnedNeighbors = new();
    private string _resizeEdge = "left";

    private void BeginColumnResize(PointerEvent e, int index, double startWidth,
        IReadOnlyList<DataGridColumn> columns, double[] stickyLeft, double[] stickyRight)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        ClearColumnResizeOverrides();
        string colKey = columns[index].Key;
        _resizingColKey = colKey;
        _resizeStartX = e.Position.X;
        _resizeStartW = startWidth;
        _resizePendingW = startWidth;
        _hasPendingResize = false;
        _resizePointerId = e.PointerId;
        // Only pins farther from the same viewport edge depend on this width.
        var offsets = stickyLeft[index] >= 0 ? stickyLeft : stickyRight;
        _resizeEdge = offsets == stickyLeft ? "left" : "right";
        Dictionary<string, double>? neighbors = null;
        if (offsets[index] >= 0)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                if (offsets[i] > offsets[index]) (neighbors ??= new(StringComparer.Ordinal))[columns[i].Key] = offsets[i];
            }
        }
        CollectColumnElements(_rootRef.Current, colKey, neighbors);
        if (e.CurrentTarget is { } handleEl)
        {
            handleEl.SetPointerCapture(e.PointerId);
            _resizingHandleEl = handleEl;
            handleEl.SetStyleOverride("background-color", "var(--arc-accent)");
        }
    }

    private void MoveColumnResize(PointerEvent e, DataGridColumn col)
    {
        if (_resizingColKey != col.Key || _resizePointerId != e.PointerId) return;
        double nextW = col.ClampWidth(_resizeStartW + (e.Position.X - _resizeStartX));
        if (Math.Abs(nextW - _resizePendingW) < 0.5) return;
        _resizePendingW = nextW;
        _hasPendingResize = true;
        string flexVal = FormattableString.Invariant($"0 0 {nextW:0}px");
        string widthVal = FormattableString.Invariant($"{nextW:0}px");
        for (int i = 0; i < _resizingColElements.Count; i++)
        {
            var cell = _resizingColElements[i];
            if (cell.IsAttached)
            {
                cell.SetStyleOverrides([new("flex", flexVal), new("width", widthVal)]);
            }
        }
        foreach (var (cell, offset) in _resizePinnedNeighbors)
        {
            if (cell.IsAttached) cell.SetStyleOverride(_resizeEdge, FormattableString.Invariant($"{offset + nextW - _resizeStartW:0}px"));
        }
    }

    private void EndColumnResize(PointerEvent e)
    {
        if (_resizePointerId != e.PointerId) return;
        string? colKey = _resizingColKey;
        double pendingW = _resizePendingW;
        bool commit = _hasPendingResize;
        _resizingColKey = null;
        _resizePointerId = null;
        _hasPendingResize = false;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        ClearColumnResizeOverrides();
        if (commit && colKey is not null)
        {
            var next = new Dictionary<string, double>(_colWidths.Peek(), StringComparer.Ordinal)
            {
                [colKey] = pendingW,
            };
            _colWidths.Value = next;
        }
        NotifyLayoutChanged();
    }

    private void ClearColumnResizeOverrides()
    {
        if (_resizingHandleEl is { } h)
        {
            h.SetStyleOverride("background-color", null);
            _resizingHandleEl = null;
        }
        for (int i = 0; i < _resizingColElements.Count; i++)
        {
            var cell = _resizingColElements[i];
            cell.SetStyleOverride("flex", null);
            cell.SetStyleOverride("width", null);
        }
        _resizingColElements.Clear();
        foreach (var (cell, _) in _resizePinnedNeighbors) cell.SetStyleOverride(_resizeEdge, null);
        _resizePinnedNeighbors.Clear();
    }

    private void CollectColumnElements(Element? root, string colKey, Dictionary<string, double>? neighbors)
    {
        if (root is null) return;
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            string? key = cur.GetAttribute("data-col-key");
            if (key == colKey) _resizingColElements.Add(cur);
            else if (key is not null && neighbors is not null && neighbors.TryGetValue(key, out double offset))
            {
                _resizePinnedNeighbors.Add((cur, offset));
            }
            for (int i = cur.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(cur.Children[i]);
            }
        }
    }

    private void HandleGridKeyDown(KeyEvent e, DataGridStore store, DataGridView view, int pageSize)
    {
        if (e.DefaultPrevented || _editSession.IsEditing) return;

        bool ctrl = ArcPlatformShortcuts.HasPrimaryModifier(e);
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        bool alt = (e.Modifiers & KeyModifiers.Alt) != 0;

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
        if (ctrl && (e.Key == "f" || e.Key == "F"))
        {
            e.PreventDefault();
            OpenFind();
            return;
        }
        if (ctrl && (e.Key == "p" || e.Key == "P"))
        {
            e.PreventDefault();
            OpenPrintPreview();
            return;
        }
        if (ctrl && (e.Key == "a" || e.Key == "A"))
        {
            e.PreventDefault();
            _selection.SelectAll(view.DisplayRows.Count, view.VisibleColumns.Count);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
            return;
        }

        int rowCount = view.DisplayRows.Count;
        int colCount = view.VisibleColumns.Count;
        if (rowCount == 0 || colCount == 0) return;

        if (ctrl && (e.Key == "c" || e.Key == "C"))
        {
            e.PreventDefault();
            CopySelectionToClipboard(store, view, cut: false);
            return;
        }
        if (ctrl && (e.Key == "x" || e.Key == "X"))
        {
            e.PreventDefault();
            CopySelectionToClipboard(store, view, cut: true);
            return;
        }
        if (ctrl && (e.Key == "v" || e.Key == "V"))
        {
            e.PreventDefault();
            _ = PasteFromClipboardAsync(store, view);
            return;
        }
        if (ctrl && (e.Key == "d" || e.Key == "D"))
        {
            e.PreventDefault();
            if (_selection.PrimaryRange is { } range)
            {
                DataGridCellRange norm = range.Normalize();
                if (norm.RowCount > 1)
                {
                    var topRow = new DataGridCellRange(norm.MinRow, norm.MinColumn, norm.MinRow, norm.MaxColumn);
                    int filled = store.FillRange(view, topRow, norm);
                    if (filled > 0)
                    {
                        _statusMessage.Value = $"Filled down {filled} cell(s)";
                        RefreshValidationStateIfNeeded(store);
                        BumpRevision();
                    }
                }
            }
            return;
        }

        switch (e.Key)
        {
            case "ArrowUp":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Up, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowDown":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Down, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowLeft":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Left, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowRight":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Right, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Tab":
                e.PreventDefault();
                _selection.Navigate(shift ? DataGridNavigationKey.ShiftTab : DataGridNavigationKey.Tab, rowCount, colCount, pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Home":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Home, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "End":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.End, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "PageUp":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.PageUp, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "PageDown":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.PageDown, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Enter":
            case "F2":
                if (_selection.ActiveCell is { } active)
                {
                    e.PreventDefault();
                    if (_editSession.Begin(store, view, active.Row, active.Column, initialDraft: null, EffectiveCulture))
                    {
                        OpenInlineEditor(selectAll: true);
                    }
                }
                return;
            case "Delete":
            case "Backspace":
                if (_selection.Ranges.Count > 0)
                {
                    e.PreventDefault();
                    int cleared = 0;
                    for (int i = 0; i < _selection.Ranges.Count; i++)
                    {
                        cleared += store.ClearRange(view, _selection.Ranges[i], DataGridChangeReason.Clear);
                    }
                    if (cleared > 0)
                    {
                        _statusMessage.Value = $"Cleared {cleared} cell(s)";
                        RefreshValidationStateIfNeeded(store);
                        BumpRevision();
                    }
                }
                return;
            case "Escape":
                _columnsMenuOpen.Value = false;
                _groupMenuOpen.Value = false;
                _exportMenuOpen.Value = false;
                _historyMenuOpen.Value = false;
                _openFilterColKey.Value = null;
                _aggMenuTarget.Value = null;
                _conditionEditorOpen.Value = false;
                _batchEditOpen.Value = false;
                _printPreviewOpen.Value = false;
                if (_selection.ActiveCell is { } act)
                {
                    _selection.SelectCell(act.Row, act.Column);
                    BumpRevision();
                }
                return;
        }

        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) == 0
            && e.Key.Length == 1 && !char.IsControl(e.Key[0]) && _selection.ActiveCell is { } typeTarget)
        {
            if (_editSession.Begin(store, view, typeTarget.Row, typeTarget.Column, initialDraft: e.Key, EffectiveCulture))
            {
                e.PreventDefault();
                OpenInlineEditor(selectAll: false);
            }
        }
    }

    private DataGridValidationResult CommitActiveEdit(DataGridStore store, DataGridView view, DataGridNavigationKey? move)
    {
        DataGridValidationResult result = _editSession.Commit(store, EffectiveCulture);
        if (!result.IsValid)
        {
            BumpRevision();
            return result;
        }

        FinishCommittedEdit(store, view, move);
        return result;
    }

    private DataGridValidationResult CommitActiveEditValue(
        DataGridStore store,
        DataGridView view,
        object? value,
        DataGridNavigationKey? move)
    {
        DataGridValidationResult result = _editSession.CommitValue(store, value);
        if (!result.IsValid)
        {
            BumpRevision();
            return result;
        }

        FinishCommittedEdit(store, view, move);
        return result;
    }

    private void FinishCommittedEdit(DataGridStore store, DataGridView view, DataGridNavigationKey? move)
    {
        RefreshValidationStateIfNeeded(store);

        if (move is { } navKey)
        {
            _selection.Navigate(navKey, view.DisplayRows.Count, view.VisibleColumns.Count);
        }

        RestoreGridViewportFocus(force: true);
        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
    }

    private void CommitActiveEditAndMove(DataGridStore store, DataGridView view, bool moveDown, bool moveRight, bool moveLeft = false)
    {
        DataGridNavigationKey? move = moveDown
            ? DataGridNavigationKey.Enter
            : moveRight
                ? DataGridNavigationKey.Tab
                : moveLeft
                    ? DataGridNavigationKey.ShiftTab
                    : null;
        CommitActiveEdit(store, view, move);
    }

    private void CopySelectionToClipboard(DataGridStore store, DataGridView view, bool cut)
    {
        if (_selection.Ranges.Count == 0) return;

        // Multi-range copy: serialize all selected ranges cleanly
        var matrix = new List<IReadOnlyList<string>>();
        int totalCells = 0;

        if (_selection.Ranges.Count == 1)
        {
            DataGridCellRange norm = _selection.Ranges[0].Normalize();
            for (int r = norm.MinRow; r <= norm.MaxRow && r < view.DisplayRows.Count; r++)
            {
                DataGridRow row = view.DisplayRows[r];
                var line = new List<string>(norm.ColumnCount);
                for (int c = norm.MinColumn; c <= norm.MaxColumn && c < view.VisibleColumns.Count; c++)
                {
                    line.Add(store.GetFormattedValue(row.Id, view.VisibleColumns[c].Key, EffectiveCulture));
                    totalCells++;
                }
                matrix.Add(line);
            }
        }
        else
        {
            // Union bounding rectangle sorted by row/column so multi-range paste stays tabular
            var rowSet = new SortedSet<int>();
            var colSet = new SortedSet<int>();
            for (int i = 0; i < _selection.Ranges.Count; i++)
            {
                DataGridCellRange norm = _selection.Ranges[i].Normalize();
                for (int r = Math.Max(0, norm.MinRow); r <= Math.Min(view.DisplayRows.Count - 1, norm.MaxRow); r++) rowSet.Add(r);
                for (int c = Math.Max(0, norm.MinColumn); c <= Math.Min(view.VisibleColumns.Count - 1, norm.MaxColumn); c++) colSet.Add(c);
            }
            foreach (int r in rowSet)
            {
                DataGridRow row = view.DisplayRows[r];
                var line = new List<string>(colSet.Count);
                foreach (int c in colSet)
                {
                    if (_selection.ContainsCell(r, c))
                    {
                        line.Add(store.GetFormattedValue(row.Id, view.VisibleColumns[c].Key, EffectiveCulture));
                        totalCells++;
                    }
                    else
                    {
                        line.Add(string.Empty);
                    }
                }
                matrix.Add(line);
            }
        }

        string tsv = DataGridClipboardText.ToTsv(matrix);
        if (cut)
        {
            for (int i = 0; i < _selection.Ranges.Count; i++)
            {
                store.ClearRange(view, _selection.Ranges[i], DataGridChangeReason.Cut);
            }
            RefreshValidationStateIfNeeded(store);
            CopyToClipboard(tsv, $"Cut {totalCells} cell(s)");
            BumpRevision();
        }
        else
        {
            CopyToClipboard(tsv, $"Copied {totalCells} cell(s)");
        }
    }

    private async Task PasteFromClipboardAsync(DataGridStore store, DataGridView view)
    {
        if (Root?.Input.Clipboard is not { } clip) return;
        string? text = await clip.GetTextAsync().ConfigureAwait(false);
        if (string.IsNullOrEmpty(text)) return;

        DataGridCellAddress anchor = _selection.ActiveCell ?? new DataGridCellAddress(0, 0);
        int pasted = store.PasteSmart(view, anchor, text, _selection, EffectiveCulture);
        if (pasted > 0)
        {
            _statusMessage.Value = $"Pasted {pasted} cell(s)";
            RefreshValidationStateIfNeeded(store);
            BumpRevision();
        }
    }

    private void CopyToClipboard(string text, string status)
    {
        if (Root?.Input.Clipboard is { } clip)
        {
            _ = clip.SetTextAsync(text);
        }
        _statusMessage.Value = status;
    }

    /// <summary>Selects or deselects ALL filtered rows (no 500-row cap).</summary>
    public void ToggleSelectAllRows(DataGridView view, bool selectAll)
    {
        var ids = new List<string>(view.FilteredRows.Count);
        for (int i = 0; i < view.FilteredRows.Count; i++)
        {
            ids.Add(view.FilteredRows[i].Id);
        }
        _selection.SetRowsChecked(ids, selectAll);
        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
    }

    private void ToggleGroupCollapsed(string groupId)
    {
        var next = new HashSet<string>(_collapsedGroups.Peek(), StringComparer.Ordinal);
        if (!next.Remove(groupId)) next.Add(groupId);
        _collapsedGroups.Value = next;
        _cachedViewKey = int.MinValue;
    }

    private void SetColumnFilter(string colKey, string expression)
    {
        var next = new Dictionary<string, DataGridFilter>(_filters.Peek(), StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(expression))
        {
            next.Remove(colKey);
        }
        else
        {
            next[colKey] = new DataGridFilter(expression.Trim());
        }
        CommitColumnFilters(next);
    }

    private void SetColumnAggregateOverride(string colKey, DataGridAggregate kind, bool toggleMulti)
    {
        var next = new Dictionary<string, IReadOnlyList<DataGridAggregateDefinition>>(_aggregateOverrides.Peek(), StringComparer.Ordinal);
        if (kind == DataGridAggregate.None)
        {
            next[colKey] = Array.Empty<DataGridAggregateDefinition>();
        }
        else if (toggleMulti)
        {
            DataGridColumn? col = ActiveStore.GetColumn(colKey);
            IReadOnlyList<DataGridAggregateDefinition> existing = col is not null
                ? DataGridView.ResolveColumnAggregates(col, next)
                : Array.Empty<DataGridAggregateDefinition>();
            var list = new List<DataGridAggregateDefinition>(existing);
            int idx = list.FindIndex(d => d.Kind == kind);
            if (idx >= 0) list.RemoveAt(idx);
            else list.Add(new DataGridAggregateDefinition(kind));
            next[colKey] = list;
        }
        else
        {
            next[colKey] = [new DataGridAggregateDefinition(kind)];
        }
        _aggregateOverrides.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
        OnQueryStateChanged();
    }

    private void FlashChanges(IReadOnlyList<DataGridCellChange> changes)
    {
        if (changes.Count == 0) return;
        _flashTimer?.Dispose();
        var set = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < changes.Count; i++)
        {
            set.Add(changes[i].RowId + ":" + changes[i].ColumnKey);
        }
        _flashedKeys.Value = set;
        if (Root?.Clock is { } clock)
        {
            _flashTimer = clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
            {
                _flashTimer = null;
                if (IsMounted)
                {
                    _flashedKeys.Value = new HashSet<string>(StringComparer.Ordinal);
                }
            });
        }
    }
}
