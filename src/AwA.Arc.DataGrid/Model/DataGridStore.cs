using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AwA.Arc.DataGrid;

/// <summary>
/// High-performance mutable backing store for <see cref="DataGrid"/> with lazy column-major value caching,
/// cell validation, clipboard paste, smart fill handle execution, row-level change tracking, and full Undo/Redo command history.
/// </summary>
public sealed class DataGridStore
{
    private sealed class BaselineRow
    {
        public BaselineRow(string rowId, int originalIndex, DataGridRowPinSide pinSide, Dictionary<string, object?> values)
        {
            RowId = rowId;
            OriginalIndex = originalIndex;
            PinSide = pinSide;
            Values = values;
        }

        public string RowId { get; }
        public int OriginalIndex { get; set; }
        public DataGridRowPinSide PinSide { get; set; }
        public Dictionary<string, object?> Values { get; }
    }

    private readonly List<DataGridColumn> _columns = new();
    private readonly Dictionary<string, int> _colIndexByKey = new(StringComparer.Ordinal);
    private readonly List<DataGridRow> _rows = new();
    private readonly Dictionary<string, int> _rowIndexById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BaselineRow> _baselineRows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DataGridRowState> _trackedStates = new(StringComparer.Ordinal);
    private object?[]?[] _columnCache = Array.Empty<object?[]?>();
    private readonly DataGridUndoStack _undoStack = new();

    public DataGridStore()
    {
    }

    public DataGridStore(IEnumerable<DataGridColumn> columns, IEnumerable<DataGridRow>? rows = null)
    {
        SetColumns(columns);
        if (rows is not null)
        {
            SetRows(rows);
        }
    }

    /// <summary>Raised whenever columns, rows, or cell values change.</summary>
    public event Action? Changed;

    /// <summary>Raised after cell mutations with the change list and reason.</summary>
    public event Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>? CellsChanged;

    /// <summary>Raised whenever any row's tracked change state or the pending change set changes.</summary>
    public event Action<DataGridChangeSet>? ChangeSetChanged;

    public IReadOnlyList<DataGridColumn> Columns => _columns;

    public IReadOnlyList<DataGridRow> Rows => _rows;

    public int ColumnCount => _columns.Count;

    public int RowCount => _rows.Count;

    /// <summary>True when at least one row is <see cref="DataGridRowState.Added"/>, <see cref="DataGridRowState.Modified"/>, or <see cref="DataGridRowState.Deleted"/>.</summary>
    public bool HasChanges => _trackedStates.Count > 0;

    /// <summary>Monotonically incremented on any structural or data mutation.</summary>
    public int Version { get; private set; }

    /// <summary>Monotonically incremented when row or column collections change.</summary>
    public int StructureVersion { get; private set; }

    public bool CanUndo => _undoStack.CanUndo;

    public bool CanRedo => _undoStack.CanRedo;

    public int UndoCount => _undoStack.UndoCount;

    public int RedoCount => _undoStack.RedoCount;

    public int UndoLimit
    {
        get => _undoStack.Limit;
        set => _undoStack.Limit = value;
    }

    /// <summary>Optional cross-field / row-level validator invoked during <see cref="ValidateAll"/> and <see cref="ValidateRow"/>.</summary>
    public Func<DataGridRow, IReadOnlyList<DataGridCellError>>? RowValidator { get; set; }

    public int IndexOfColumn(string key)
        => _colIndexByKey.TryGetValue(key, out int idx) ? idx : -1;

    public DataGridColumn? GetColumn(string key)
        => _colIndexByKey.TryGetValue(key, out int idx) ? _columns[idx] : null;

    public int IndexOfRow(string id)
        => _rowIndexById.TryGetValue(id, out int idx) ? idx : -1;

    public DataGridRow? GetRow(string id)
        => _rowIndexById.TryGetValue(id, out int idx) ? _rows[idx] : null;

    public void SetColumns(IEnumerable<DataGridColumn> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        _columns.Clear();
        _colIndexByKey.Clear();
        foreach (DataGridColumn col in columns)
        {
            if (col is null || string.IsNullOrEmpty(col.Key)) continue;
            if (_colIndexByKey.TryAdd(col.Key, _columns.Count))
            {
                _columns.Add(col);
            }
        }
        _columnCache = new object?[]?[_columns.Count];
        bool changeSetUpdated = RecomputeTrackedStatesAfterSchemaChange();
        StructureVersion++;
        Version++;
        if (changeSetUpdated)
        {
            RaiseChangeSetChanged();
        }
        Changed?.Invoke();
    }

    /// <summary>
    /// Replaces the dataset and resets the change-tracking baseline (clearing all pending
    /// <see cref="DataGridRowState.Added"/>, <see cref="DataGridRowState.Modified"/>, and <see cref="DataGridRowState.Deleted"/> entries
    /// as well as Undo/Redo history) so remote reloads and initial loads do not produce false user modifications.
    /// </summary>
    public void SetRows(IEnumerable<DataGridRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        bool hadChanges = _trackedStates.Count > 0;
        _rows.Clear();
        _rowIndexById.Clear();
        _baselineRows.Clear();
        _trackedStates.Clear();
        foreach (DataGridRow row in rows)
        {
            if (row is null) continue;
            int idx = _rows.Count;
            if (_rowIndexById.TryAdd(row.Id, idx))
            {
                _rows.Add(row);
                _baselineRows[row.Id] = new BaselineRow(row.Id, idx, row.PinSide, CloneValues(row.Values));
            }
        }
        _columnCache = new object?[]?[_columns.Count];
        _undoStack.Clear();
        StructureVersion++;
        Version++;
        if (hadChanges)
        {
            RaiseChangeSetChanged();
        }
        Changed?.Invoke();
    }

    /// <summary>
    /// Explicitly loads a fresh baseline dataset (e.g., initial load or remote server reload), replacing all rows,
    /// resetting the change-tracking baseline without creating false user modifications, and clearing Undo/Redo history.
    /// Equivalent to <see cref="SetRows"/>.
    /// </summary>
    public void LoadRows(IEnumerable<DataGridRow> rows)
        => SetRows(rows);

    /// <summary>
    /// Returns the change-tracking state of <paramref name="rowId"/> relative to the current baseline
    /// (<see cref="DataGridRowState.Unchanged"/>, <see cref="DataGridRowState.Modified"/>,
    /// <see cref="DataGridRowState.Added"/>, or <see cref="DataGridRowState.Deleted"/>).
    /// </summary>
    public DataGridRowState GetRowState(string rowId)
        => !string.IsNullOrEmpty(rowId) && _trackedStates.TryGetValue(rowId, out DataGridRowState state)
            ? state
            : DataGridRowState.Unchanged;

    /// <summary>
    /// Returns an immutable snapshot of all pending row changes (<see cref="DataGridRowState.Added"/>,
    /// <see cref="DataGridRowState.Modified"/>, and <see cref="DataGridRowState.Deleted"/>) with normalized
    /// original and current values.
    /// </summary>
    public DataGridChangeSet GetChanges()
    {
        if (_trackedStates.Count == 0)
        {
            return DataGridChangeSet.Empty;
        }

        var ordered = new List<(int Bucket, int Order, DataGridRowChange Change)>(_trackedStates.Count);
        foreach (KeyValuePair<string, DataGridRowState> kv in _trackedStates)
        {
            string rowId = kv.Key;
            DataGridRowState state = kv.Value;
            switch (state)
            {
                case DataGridRowState.Added:
                    if (_rowIndexById.TryGetValue(rowId, out int addedIdx))
                    {
                        DataGridRow addedRow = _rows[addedIdx];
                        ordered.Add((
                            0,
                            addedIdx,
                            new DataGridRowChange(
                                rowId,
                                DataGridRowState.Added,
                                originalValues: null,
                                currentValues: BuildNormalizedValueSnapshot(addedRow.Values),
                                modifiedColumns: null)));
                    }
                    break;

                case DataGridRowState.Modified:
                    if (_rowIndexById.TryGetValue(rowId, out int modIdx) &&
                        _baselineRows.TryGetValue(rowId, out BaselineRow? modBase))
                    {
                        DataGridRow modRow = _rows[modIdx];
                        List<string> modCols = ComputeModifiedColumns(modRow, modBase);
                        ordered.Add((
                            0,
                            modIdx,
                            new DataGridRowChange(
                                rowId,
                                DataGridRowState.Modified,
                                originalValues: BuildNormalizedValueSnapshot(modBase.Values),
                                currentValues: BuildNormalizedValueSnapshot(modRow.Values),
                                modifiedColumns: modCols)));
                    }
                    break;

                case DataGridRowState.Deleted:
                    if (_baselineRows.TryGetValue(rowId, out BaselineRow? delBase))
                    {
                        ordered.Add((
                            1,
                            delBase.OriginalIndex,
                            new DataGridRowChange(
                                rowId,
                                DataGridRowState.Deleted,
                                originalValues: BuildNormalizedValueSnapshot(delBase.Values),
                                currentValues: null,
                                modifiedColumns: null)));
                    }
                    break;
            }
        }

        if (ordered.Count == 0)
        {
            return DataGridChangeSet.Empty;
        }

        ordered.Sort(static (a, b) =>
        {
            int cmp = a.Bucket.CompareTo(b.Bucket);
            if (cmp != 0) return cmp;
            cmp = a.Order.CompareTo(b.Order);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.Change.RowId, b.Change.RowId);
        });

        var changes = new List<DataGridRowChange>(ordered.Count);
        for (int i = 0; i < ordered.Count; i++)
        {
            changes.Add(ordered[i].Change);
        }
        return new DataGridChangeSet(changes);
    }

    /// <summary>
    /// Accepts all pending changes, promoting <see cref="DataGridRowState.Added"/> and
    /// <see cref="DataGridRowState.Modified"/> rows to <see cref="DataGridRowState.Unchanged"/> with their
    /// current values as the new baseline and clearing <see cref="DataGridRowState.Deleted"/> rows from the delta.
    /// Does not clear the Undo/Redo stack.
    /// </summary>
    public void AcceptChanges()
    {
        if (_trackedStates.Count == 0)
        {
            return;
        }

        _baselineRows.Clear();
        for (int i = 0; i < _rows.Count; i++)
        {
            DataGridRow row = _rows[i];
            _baselineRows[row.Id] = new BaselineRow(row.Id, i, row.PinSide, CloneValues(row.Values));
        }
        _trackedStates.Clear();
        RaiseChangeSetChanged();
    }

    /// <summary>
    /// Accepts pending changes only for the specified <paramref name="rowIds"/>, promoting those
    /// <see cref="DataGridRowState.Added"/> / <see cref="DataGridRowState.Modified"/> rows to the baseline and
    /// clearing specified <see cref="DataGridRowState.Deleted"/> rows from the delta while leaving all other
    /// pending row changes intact. Does not clear the Undo/Redo stack.
    /// </summary>
    public void AcceptChanges(IEnumerable<string> rowIds)
    {
        ArgumentNullException.ThrowIfNull(rowIds);
        if (_trackedStates.Count == 0)
        {
            return;
        }

        bool changed = false;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string rowId in rowIds)
        {
            if (string.IsNullOrEmpty(rowId) || !seen.Add(rowId)) continue;
            if (!_trackedStates.TryGetValue(rowId, out DataGridRowState state)) continue;

            switch (state)
            {
                case DataGridRowState.Deleted:
                    _baselineRows.Remove(rowId);
                    _trackedStates.Remove(rowId);
                    changed = true;
                    break;

                case DataGridRowState.Added:
                case DataGridRowState.Modified:
                    if (_rowIndexById.TryGetValue(rowId, out int idx))
                    {
                        DataGridRow row = _rows[idx];
                        _baselineRows[rowId] = new BaselineRow(rowId, idx, row.PinSide, CloneValues(row.Values));
                        _trackedStates.Remove(rowId);
                        changed = true;
                    }
                    break;
            }
        }

        if (changed)
        {
            RaiseChangeSetChanged();
        }
    }

    /// <summary>
    /// Rejects all pending changes, reverting <see cref="DataGridRowState.Modified"/> rows to baseline values,
    /// removing <see cref="DataGridRowState.Added"/> rows, and restoring <see cref="DataGridRowState.Deleted"/> rows
    /// with their baseline values. Independent from the Undo/Redo stack.
    /// </summary>
    public void RejectChanges()
        => RejectChangesCore(filterIds: null);

    /// <summary>
    /// Rejects pending changes only for the specified <paramref name="rowIds"/>, reverting matching
    /// <see cref="DataGridRowState.Modified"/> rows, removing matching <see cref="DataGridRowState.Added"/> rows,
    /// and restoring matching <see cref="DataGridRowState.Deleted"/> rows while leaving other changes untouched.
    /// </summary>
    public void RejectChanges(IEnumerable<string> rowIds)
    {
        ArgumentNullException.ThrowIfNull(rowIds);
        var filter = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in rowIds)
        {
            if (!string.IsNullOrEmpty(id))
            {
                filter.Add(id);
            }
        }
        if (filter.Count == 0)
        {
            return;
        }
        RejectChangesCore(filter);
    }

    /// <summary>Returns the lazily populated normalized column array for O(1) per-row reads during filter/sort/group.</summary>
    public object?[] GetNormalizedColumn(int columnIndex)
    {
        if ((uint)columnIndex >= (uint)_columns.Count)
        {
            return Array.Empty<object?>();
        }
        if (_columnCache[columnIndex] is { } cached && cached.Length == _rows.Count)
        {
            return cached;
        }
        DataGridColumn col = _columns[columnIndex];
        var arr = new object?[_rows.Count];
        for (int r = 0; r < _rows.Count; r++)
        {
            arr[r] = DataGridValueParser.Normalize(_rows[r][col.Key], col.ColumnType);
        }
        _columnCache[columnIndex] = arr;
        return arr;
    }

    public object? GetValue(int rowIndex, int columnIndex)
    {
        if ((uint)rowIndex >= (uint)_rows.Count || (uint)columnIndex >= (uint)_columns.Count)
        {
            return null;
        }
        return GetNormalizedColumn(columnIndex)[rowIndex];
    }

    public object? GetValue(string rowId, string columnKey)
    {
        int r = IndexOfRow(rowId);
        int c = IndexOfColumn(columnKey);
        return r >= 0 && c >= 0 ? GetValue(r, c) : null;
    }

    public string GetFormattedValue(int rowIndex, int columnIndex, CultureInfo? culture = null)
    {
        if ((uint)rowIndex >= (uint)_rows.Count || (uint)columnIndex >= (uint)_columns.Count)
        {
            return string.Empty;
        }
        return DataGridValueFormat.Format(GetValue(rowIndex, columnIndex), _columns[columnIndex], _rows[rowIndex], culture);
    }

    public string GetFormattedValue(string rowId, string columnKey, CultureInfo? culture = null)
    {
        int r = IndexOfRow(rowId);
        int c = IndexOfColumn(columnKey);
        return r >= 0 && c >= 0 ? GetFormattedValue(r, c, culture) : string.Empty;
    }

    /// <summary>Validates a candidate value against a column's type rules and optional <see cref="DataGridColumn.Validator"/>.</summary>
    public DataGridValidationResult ValidateCell(string columnKey, object? value)
    {
        DataGridColumn? col = GetColumn(columnKey);
        if (col is null)
        {
            return DataGridValidationResult.Error($"Unknown column '{columnKey}'.");
        }
        if (col.ColumnType == DataGridColumnType.Select &&
            value is string s &&
            s.Length > 0 &&
            col.SelectOptions is { Count: > 0 } opts)
        {
            bool found = false;
            for (int i = 0; i < opts.Count; i++)
            {
                if (string.Equals(opts[i], s, StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                return DataGridValidationResult.Error($"Value '{s}' is not a valid option for {col.Header}.");
            }
        }
        if (col.ValidationRules is { Count: > 0 } rules)
        {
            for (int i = 0; i < rules.Count; i++)
            {
                DataGridValidationResult ruleRes = rules[i].Validate(value);
                if (!ruleRes.IsValid)
                {
                    return ruleRes;
                }
            }
        }
        if (col.Validator is { } validator)
        {
            return validator(value);
        }
        return DataGridValidationResult.Ok;
    }

    /// <summary>Validates a single row against column rules and <see cref="RowValidator"/>.</summary>
    public IReadOnlyList<DataGridCellError> ValidateRow(DataGridRow row)
    {
        var errors = new List<DataGridCellError>();
        if (row is null) return errors;
        for (int c = 0; c < _columns.Count; c++)
        {
            DataGridColumn col = _columns[c];
            if (col.Validator is null && col.ValidationRules is not { Count: > 0 } && col.ColumnType != DataGridColumnType.Select)
            {
                continue;
            }
            object? normalized = DataGridValueParser.Normalize(row[col.Key], col.ColumnType);
            DataGridValidationResult res = ValidateCell(col.Key, normalized);
            if (!res.IsValid)
            {
                errors.Add(new DataGridCellError(row.Id, col.Key, res.ErrorMessage ?? "Invalid value"));
            }
        }
        if (RowValidator is { } rv)
        {
            IReadOnlyList<DataGridCellError>? rowErrs = rv(row);
            if (rowErrs is { Count: > 0 })
            {
                errors.AddRange(rowErrs);
            }
        }
        return errors;
    }

    /// <summary>Validates every cell in the store (including declarative rules and <see cref="RowValidator"/>) and returns all validation errors.</summary>
    public IReadOnlyList<DataGridCellError> ValidateAll()
    {
        var errors = new List<DataGridCellError>();
        for (int c = 0; c < _columns.Count; c++)
        {
            DataGridColumn col = _columns[c];
            if (col.Validator is null && col.ValidationRules is not { Count: > 0 } && col.ColumnType != DataGridColumnType.Select)
            {
                continue;
            }
            object?[] values = GetNormalizedColumn(c);
            for (int r = 0; r < _rows.Count; r++)
            {
                DataGridValidationResult result = ValidateCell(col.Key, values[r]);
                if (!result.IsValid)
                {
                    errors.Add(new DataGridCellError(_rows[r].Id, col.Key, result.ErrorMessage ?? "Invalid value"));
                }
            }
        }
        if (RowValidator is { } rv)
        {
            for (int r = 0; r < _rows.Count; r++)
            {
                IReadOnlyList<DataGridCellError>? rowErrs = rv(_rows[r]);
                if (rowErrs is { Count: > 0 })
                {
                    errors.AddRange(rowErrs);
                }
            }
        }
        return errors;
    }

    /// <summary>
    /// Updates a single cell with validation and records an undo command.
    /// Returns the validation result; when invalid, the cell is not modified.
    /// </summary>
    public DataGridValidationResult SetCellValue(
        string rowId,
        string columnKey,
        object? newValue,
        DataGridChangeReason reason = DataGridChangeReason.Edit,
        bool recordUndo = true)
    {
        int r = IndexOfRow(rowId);
        int c = IndexOfColumn(columnKey);
        if (r < 0 || c < 0)
        {
            return DataGridValidationResult.Error("Cell not found.");
        }

        DataGridColumn col = _columns[c];
        if (!col.Editable && reason is DataGridChangeReason.Edit or DataGridChangeReason.Paste or DataGridChangeReason.Fill or DataGridChangeReason.Clear or DataGridChangeReason.Cut)
        {
            return DataGridValidationResult.Error($"Column '{col.Header}' is read-only.");
        }

        object? normalized = DataGridValueParser.Normalize(newValue, col.ColumnType);
        DataGridValidationResult validation = ValidateCell(columnKey, normalized);
        if (!validation.IsValid)
        {
            return validation;
        }

        object? oldValue = GetValue(r, c);
        if (Equals(oldValue, normalized))
        {
            return DataGridValidationResult.Ok;
        }

        WriteCellRaw(r, c, normalized);
        var change = new DataGridCellChange(rowId, columnKey, oldValue, normalized);
        if (recordUndo)
        {
            _undoStack.Push(new DataGridCommand($"Edit {col.Header}", reason, [change]));
        }

        RecomputeRowState(rowId);
        Version++;
        CellsChanged?.Invoke([change], reason);
        RaiseChangeSetChanged();
        Changed?.Invoke();
        return DataGridValidationResult.Ok;
    }

    /// <summary>Applies a batch of cell changes as a single atomic Undo step.</summary>
    public int ApplyCellChanges(
        IReadOnlyList<(string RowId, string ColumnKey, object? NewValue)> updates,
        DataGridChangeReason reason = DataGridChangeReason.Edit,
        string? description = null,
        DataGridCellRange? selectionRange = null,
        bool recordUndo = true)
    {
        if (updates is null || updates.Count == 0)
        {
            return 0;
        }

        var applied = new List<DataGridCellChange>(updates.Count);
        for (int i = 0; i < updates.Count; i++)
        {
            var (rowId, colKey, rawVal) = updates[i];
            int r = IndexOfRow(rowId);
            int c = IndexOfColumn(colKey);
            if (r < 0 || c < 0) continue;

            DataGridColumn col = _columns[c];
            if (!col.Editable) continue;

            object? normalized = DataGridValueParser.Normalize(rawVal, col.ColumnType);
            if (!ValidateCell(colKey, normalized).IsValid) continue;

            object? prev = GetValue(r, c);
            if (Equals(prev, normalized)) continue;

            WriteCellRaw(r, c, normalized);
            applied.Add(new DataGridCellChange(rowId, colKey, prev, normalized));
        }

        if (applied.Count == 0)
        {
            return 0;
        }

        if (recordUndo)
        {
            _undoStack.Push(new DataGridCommand(
                description ?? $"{reason} {applied.Count} cells",
                reason,
                applied,
                selectionRange: selectionRange));
        }

        var affectedRows = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < applied.Count; i++)
        {
            if (affectedRows.Add(applied[i].RowId))
            {
                RecomputeRowState(applied[i].RowId);
            }
        }

        Version++;
        CellsChanged?.Invoke(applied, reason);
        RaiseChangeSetChanged();
        Changed?.Invoke();
        return applied.Count;
    }

    /// <summary>
    /// Validates every cell update upfront (row/column existence, editability, value normalization,
    /// column validation rules, and optional <see cref="RowValidator"/>) and applies all changes together
    /// as a single atomic Undo/Redo command. If any update fails validation, no cells are mutated.
    /// </summary>
    public DataGridValidationResult SetCellsAtomic(
        IReadOnlyList<(string RowId, string ColumnKey, object? NewValue)> updates,
        DataGridChangeReason reason = DataGridChangeReason.Edit,
        string? description = null,
        DataGridCellRange? selectionRange = null,
        bool recordUndo = true)
    {
        if (updates is null || updates.Count == 0)
        {
            return DataGridValidationResult.Ok;
        }

        bool enforceEditable = reason is DataGridChangeReason.Edit or DataGridChangeReason.Paste
            or DataGridChangeReason.Fill or DataGridChangeReason.Clear or DataGridChangeReason.Cut;

        var staged = new List<(int RowIndex, int ColIndex, string RowId, string ColKey, object? Normalized)>(updates.Count);
        var indexByCell = new Dictionary<(int RowIndex, int ColIndex), int>(updates.Count);

        for (int i = 0; i < updates.Count; i++)
        {
            var (rowId, colKey, rawVal) = updates[i];
            int r = IndexOfRow(rowId);
            if (r < 0)
            {
                return DataGridValidationResult.Error($"Row '{rowId}' not found.");
            }
            int c = IndexOfColumn(colKey);
            if (c < 0)
            {
                return DataGridValidationResult.Error($"Unknown column '{colKey}'.");
            }

            DataGridColumn col = _columns[c];
            if (enforceEditable && !col.Editable)
            {
                return DataGridValidationResult.Error($"Column '{col.Header}' is read-only.");
            }

            object? normalized = DataGridValueParser.Normalize(rawVal, col.ColumnType);
            DataGridValidationResult validation = ValidateCell(colKey, normalized);
            if (!validation.IsValid)
            {
                return validation;
            }

            var cellKey = (r, c);
            if (indexByCell.TryGetValue(cellKey, out int existingIdx))
            {
                staged[existingIdx] = (r, c, rowId, colKey, normalized);
            }
            else
            {
                indexByCell[cellKey] = staged.Count;
                staged.Add((r, c, rowId, colKey, normalized));
            }
        }

        if (RowValidator is { } rowValidator)
        {
            var candidateRows = new Dictionary<int, DataGridRow>();
            for (int i = 0; i < staged.Count; i++)
            {
                var item = staged[i];
                if (!candidateRows.TryGetValue(item.RowIndex, out DataGridRow? candidate))
                {
                    candidate = _rows[item.RowIndex].Clone();
                    candidateRows[item.RowIndex] = candidate;
                }
                candidate[item.ColKey] = item.Normalized;
            }

            foreach (DataGridRow candidate in candidateRows.Values)
            {
                IReadOnlyList<DataGridCellError>? rowErrors = rowValidator(candidate);
                if (rowErrors is { Count: > 0 })
                {
                    return DataGridValidationResult.Error(rowErrors[0].Message);
                }
            }
        }

        var applied = new List<DataGridCellChange>(staged.Count);
        for (int i = 0; i < staged.Count; i++)
        {
            var item = staged[i];
            object? prev = GetValue(item.RowIndex, item.ColIndex);
            if (Equals(prev, item.Normalized))
            {
                continue;
            }

            WriteCellRaw(item.RowIndex, item.ColIndex, item.Normalized);
            applied.Add(new DataGridCellChange(item.RowId, item.ColKey, prev, item.Normalized));
        }

        if (applied.Count == 0)
        {
            return DataGridValidationResult.Ok;
        }

        if (recordUndo)
        {
            _undoStack.Push(new DataGridCommand(
                description ?? $"{reason} {applied.Count} cells",
                reason,
                applied,
                selectionRange: selectionRange));
        }

        var affectedRows = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < applied.Count; i++)
        {
            if (affectedRows.Add(applied[i].RowId))
            {
                RecomputeRowState(applied[i].RowId);
            }
        }

        Version++;
        CellsChanged?.Invoke(applied, reason);
        RaiseChangeSetChanged();
        Changed?.Invoke();
        return DataGridValidationResult.Ok;
    }

    /// <summary>Clears all editable cells within <paramref name="range"/> in <paramref name="view"/> as one undo step.</summary>
    public int ClearRange(DataGridView view, DataGridCellRange range, DataGridChangeReason reason = DataGridChangeReason.Clear)
    {
        DataGridCellRange norm = range.Normalize();
        var updates = new List<(string, string, object?)>();
        for (int r = norm.MinRow; r <= norm.MaxRow && r < view.DisplayRows.Count; r++)
        {
            DataGridRow row = view.DisplayRows[r];
            for (int c = norm.MinColumn; c <= norm.MaxColumn && c < view.VisibleColumns.Count; c++)
            {
                DataGridColumn col = view.VisibleColumns[c];
                if (!col.Editable) continue;
                updates.Add((row.Id, col.Key, null));
            }
        }
        return ApplyCellChanges(updates, reason, $"Cleared {updates.Count} cells", norm);
    }

    /// <summary>
    /// Extends values from <paramref name="sourceRange"/> to <paramref name="targetRange"/> using
    /// <see cref="DataGridFillSeries"/> and records a single atomic undo step.
    /// </summary>
    public int FillRange(DataGridView view, DataGridCellRange sourceRange, DataGridCellRange targetRange)
    {
        DataGridCellRange src = sourceRange.Normalize();
        DataGridCellRange dst = targetRange.Normalize();
        if (src == dst || view.DisplayRows.Count == 0 || view.VisibleColumns.Count == 0)
        {
            return 0;
        }

        var updates = new List<(string, string, object?)>();
        bool horizontal = dst.MinRow == src.MinRow && dst.MaxRow == src.MaxRow &&
                          (dst.MinColumn < src.MinColumn || dst.MaxColumn > src.MaxColumn);

        if (horizontal)
        {
            for (int r = src.MinRow; r <= src.MaxRow && r < view.DisplayRows.Count; r++)
            {
                DataGridRow row = view.DisplayRows[r];
                var seed = new List<object?>();
                for (int c = src.MinColumn; c <= src.MaxColumn && c < view.VisibleColumns.Count; c++)
                {
                    seed.Add(GetValue(row.Id, view.VisibleColumns[c].Key));
                }
                if (seed.Count == 0) continue;

                if (dst.MaxColumn > src.MaxColumn)
                {
                    int count = Math.Min(dst.MaxColumn, view.VisibleColumns.Count - 1) - src.MaxColumn;
                    if (count > 0)
                    {
                        IReadOnlyList<object?> extended = DataGridFillSeries.Extend(seed, count, forward: true);
                        for (int i = 0; i < count; i++)
                        {
                            DataGridColumn targetCol = view.VisibleColumns[src.MaxColumn + 1 + i];
                            if (targetCol.Editable)
                            {
                                updates.Add((row.Id, targetCol.Key, extended[i]));
                            }
                        }
                    }
                }

                if (dst.MinColumn < src.MinColumn)
                {
                    int count = src.MinColumn - Math.Max(0, dst.MinColumn);
                    if (count > 0)
                    {
                        IReadOnlyList<object?> extended = DataGridFillSeries.Extend(seed, count, forward: false);
                        for (int i = 0; i < count; i++)
                        {
                            DataGridColumn targetCol = view.VisibleColumns[src.MinColumn - 1 - i];
                            if (targetCol.Editable)
                            {
                                updates.Add((row.Id, targetCol.Key, extended[i]));
                            }
                        }
                    }
                }
            }
        }
        else
        {
            for (int c = src.MinColumn; c <= src.MaxColumn && c < view.VisibleColumns.Count; c++)
            {
                DataGridColumn col = view.VisibleColumns[c];
                if (!col.Editable) continue;

                var seed = new List<object?>();
                for (int r = src.MinRow; r <= src.MaxRow && r < view.DisplayRows.Count; r++)
                {
                    seed.Add(GetValue(view.DisplayRows[r].Id, col.Key));
                }
                if (seed.Count == 0) continue;

                if (dst.MaxRow > src.MaxRow)
                {
                    int count = Math.Min(dst.MaxRow, view.DisplayRows.Count - 1) - src.MaxRow;
                    if (count > 0)
                    {
                        IReadOnlyList<object?> extended = DataGridFillSeries.Extend(seed, count, forward: true, col.ColumnType);
                        for (int i = 0; i < count; i++)
                        {
                            DataGridRow targetRow = view.DisplayRows[src.MaxRow + 1 + i];
                            updates.Add((targetRow.Id, col.Key, extended[i]));
                        }
                    }
                }

                if (dst.MinRow < src.MinRow)
                {
                    int count = src.MinRow - Math.Max(0, dst.MinRow);
                    if (count > 0)
                    {
                        IReadOnlyList<object?> extended = DataGridFillSeries.Extend(seed, count, forward: false, col.ColumnType);
                        for (int i = 0; i < count; i++)
                        {
                            DataGridRow targetRow = view.DisplayRows[src.MinRow - 1 - i];
                            updates.Add((targetRow.Id, col.Key, extended[i]));
                        }
                    }
                }
            }
        }

        return ApplyCellChanges(updates, DataGridChangeReason.Fill, $"Filled {updates.Count} cells", dst);
    }

    /// <summary>Pastes a rectangular text matrix starting at <paramref name="anchor"/> in <paramref name="view"/>.</summary>
    public int PasteMatrix(
        DataGridView view,
        DataGridCellAddress anchor,
        IReadOnlyList<IReadOnlyList<string>> matrix,
        CultureInfo? culture = null)
    {
        if (matrix is null || matrix.Count == 0 || view.DisplayRows.Count == 0 || view.VisibleColumns.Count == 0)
        {
            return 0;
        }

        var updates = new List<(string, string, object?)>();
        int maxR = anchor.Row;
        int maxC = anchor.Column;

        for (int r = 0; r < matrix.Count; r++)
        {
            int targetRowIdx = anchor.Row + r;
            if (targetRowIdx < 0 || targetRowIdx >= view.DisplayRows.Count) break;
            DataGridRow row = view.DisplayRows[targetRowIdx];
            IReadOnlyList<string> srcRow = matrix[r];
            for (int c = 0; c < srcRow.Count; c++)
            {
                int targetColIdx = anchor.Column + c;
                if (targetColIdx < 0 || targetColIdx >= view.VisibleColumns.Count) break;
                DataGridColumn col = view.VisibleColumns[targetColIdx];
                if (!col.Editable) continue;

                if (DataGridValueParser.TryParse(srcRow[c], col, culture, out object? parsed))
                {
                    updates.Add((row.Id, col.Key, parsed));
                    if (targetRowIdx > maxR) maxR = targetRowIdx;
                    if (targetColIdx > maxC) maxC = targetColIdx;
                }
            }
        }

        return ApplyCellChanges(
            updates,
            DataGridChangeReason.Paste,
            $"Pasted {updates.Count} cells",
            new DataGridCellRange(anchor.Row, anchor.Column, maxR, maxC));
    }

    /// <summary>Parses TSV clipboard text and pastes it starting at <paramref name="anchor"/>.</summary>
    public int PasteTsv(DataGridView view, DataGridCellAddress anchor, string tsvText, CultureInfo? culture = null, int maxCells = 100_000)
    {
        List<List<string>> matrix = DataGridClipboardText.ParseTsv(tsvText, maxCells);
        return PasteMatrix(view, anchor, matrix, culture);
    }

    /// <summary>Parses RFC-4180 CSV clipboard text and pastes it starting at <paramref name="anchor"/>.</summary>
    public int PasteCsv(DataGridView view, DataGridCellAddress anchor, string csvText, CultureInfo? culture = null, int maxCells = 100_000)
    {
        List<List<string>> matrix = DataGridClipboardText.ParseCsv(csvText, maxCells);
        return PasteMatrix(view, anchor, matrix, culture);
    }

    /// <summary>Parses HTML table clipboard text and pastes it starting at <paramref name="anchor"/>.</summary>
    public int PasteHtml(DataGridView view, DataGridCellAddress anchor, string html, CultureInfo? culture = null, int maxCells = 100_000)
    {
        List<List<string>>? matrix = DataGridClipboardText.ParseHtmlTable(html, maxCells);
        return matrix is null ? 0 : PasteMatrix(view, anchor, matrix, culture);
    }

    /// <summary>
    /// Auto-detects clipboard format (HTML table, TSV, or CSV) and pastes it.
    /// When the clipboard holds a single cell and <paramref name="selection"/> spans multiple cells,
    /// tiles that value across every editable cell in the selected range(s) as one atomic Undo step.
    /// </summary>
    public int PasteSmart(
        DataGridView view,
        DataGridCellAddress anchor,
        string clipboardText,
        DataGridSelection? selection = null,
        CultureInfo? culture = null,
        int maxCells = 100_000)
    {
        if (string.IsNullOrEmpty(clipboardText) || view.DisplayRows.Count == 0 || view.VisibleColumns.Count == 0)
        {
            return 0;
        }

        List<List<string>> matrix = DataGridClipboardText.ParseSmart(clipboardText, maxCells);
        if (matrix.Count == 0)
        {
            return 0;
        }

        bool isSingleCell = matrix.Count == 1 && matrix[0].Count == 1;
        if (isSingleCell && selection is { Ranges.Count: > 0 })
        {
            IReadOnlyList<DataGridCellAddress> targets = selection.GetSelectedCells(view.DisplayRows.Count, view.VisibleColumns.Count);
            if (targets.Count > 1)
            {
                string singleText = matrix[0][0];
                var updates = new List<(string, string, object?)>(targets.Count);
                for (int i = 0; i < targets.Count; i++)
                {
                    DataGridCellAddress addr = targets[i];
                    DataGridColumn col = view.VisibleColumns[addr.Column];
                    if (!col.Editable) continue;
                    if (DataGridValueParser.TryParse(singleText, col, culture, out object? parsed))
                    {
                        updates.Add((view.DisplayRows[addr.Row].Id, col.Key, parsed));
                    }
                }
                return ApplyCellChanges(updates, DataGridChangeReason.Paste, $"Pasted value into {updates.Count} cells", selection.PrimaryRange);
            }
        }

        return PasteMatrix(view, anchor, matrix, culture);
    }

    /// <summary>Adds a new row at the end of the store and records an undo command.</summary>
    public void AddRow(DataGridRow row, bool recordUndo = true)
        => InsertRow(_rows.Count, row, recordUndo);

    /// <summary>Inserts a row at <paramref name="index"/> and records an undo command.</summary>
    public void InsertRow(int index, DataGridRow row, bool recordUndo = true)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (_rowIndexById.ContainsKey(row.Id))
        {
            throw new ArgumentException($"A row with id '{row.Id}' already exists.", nameof(row));
        }

        int clamped = Math.Clamp(index, 0, _rows.Count);
        _rows.Insert(clamped, row);
        RebuildRowIndexAndInvalidateCache();

        if (recordUndo)
        {
            _undoStack.Push(new DataGridCommand(
                "Add row",
                DataGridChangeReason.RowAdd,
                addedRows: [new DataGridRowMutation(clamped, row)]));
        }

        RecomputeRowState(row.Id);
        StructureVersion++;
        Version++;
        RaiseChangeSetChanged();
        Changed?.Invoke();
    }

    /// <summary>Removes a row by ID and records an undo command.</summary>
    public bool RemoveRow(string rowId, bool recordUndo = true)
        => RemoveRows([rowId], recordUndo) > 0;

    /// <summary>Removes multiple rows by ID as a single atomic undo command.</summary>
    public int RemoveRows(IEnumerable<string> rowIds, bool recordUndo = true)
    {
        ArgumentNullException.ThrowIfNull(rowIds);
        var toDelete = new List<DataGridRowMutation>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in rowIds)
        {
            if (seen.Add(id) && _rowIndexById.TryGetValue(id, out int idx))
            {
                toDelete.Add(new DataGridRowMutation(idx, _rows[idx]));
            }
        }
        if (toDelete.Count == 0)
        {
            return 0;
        }

        // Remove in descending index order so indices stay valid.
        toDelete.Sort(static (a, b) => b.Index.CompareTo(a.Index));
        for (int i = 0; i < toDelete.Count; i++)
        {
            _rows.RemoveAt(toDelete[i].Index);
        }
        // Store in ascending index order for clean restoration on Undo.
        toDelete.Reverse();
        RebuildRowIndexAndInvalidateCache();

        if (recordUndo)
        {
            _undoStack.Push(new DataGridCommand(
                $"Delete {toDelete.Count} row(s)",
                DataGridChangeReason.RowDelete,
                deletedRows: toDelete));
        }

        for (int i = 0; i < toDelete.Count; i++)
        {
            RecomputeRowState(toDelete[i].Row.Id);
        }

        StructureVersion++;
        Version++;
        RaiseChangeSetChanged();
        Changed?.Invoke();
        return toDelete.Count;
    }

    /// <summary>Undoes the last command. Returns the undone command or null when the undo stack is empty.</summary>
    public DataGridCommand? Undo()
    {
        DataGridCommand? cmd = _undoStack.PopUndo();
        if (cmd is null)
        {
            return null;
        }

        bool structureChanged = false;
        HashSet<string>? affectedRows = null;

        // Undo added rows (remove them in reverse order)
        if (cmd.AddedRows.Count > 0)
        {
            for (int i = cmd.AddedRows.Count - 1; i >= 0; i--)
            {
                string id = cmd.AddedRows[i].Row.Id;
                if (_rowIndexById.TryGetValue(id, out int idx))
                {
                    _rows.RemoveAt(idx);
                    RebuildRowIndex();
                    (affectedRows ??= new HashSet<string>(StringComparer.Ordinal)).Add(id);
                    structureChanged = true;
                }
            }
        }

        // Undo deleted rows (re-insert in ascending index order)
        if (cmd.DeletedRows.Count > 0)
        {
            for (int i = 0; i < cmd.DeletedRows.Count; i++)
            {
                DataGridRowMutation mut = cmd.DeletedRows[i];
                if (!_rowIndexById.ContainsKey(mut.Row.Id))
                {
                    int insertAt = Math.Clamp(mut.Index, 0, _rows.Count);
                    _rows.Insert(insertAt, mut.Row);
                    RebuildRowIndex();
                    (affectedRows ??= new HashSet<string>(StringComparer.Ordinal)).Add(mut.Row.Id);
                    structureChanged = true;
                }
            }
        }

        if (structureChanged)
        {
            _columnCache = new object?[]?[_columns.Count];
            StructureVersion++;
        }

        // Undo cell edits (apply OldValue in reverse order)
        List<DataGridCellChange>? reverted = null;
        if (cmd.CellChanges.Count > 0)
        {
            reverted = new List<DataGridCellChange>(cmd.CellChanges.Count);
            for (int i = cmd.CellChanges.Count - 1; i >= 0; i--)
            {
                DataGridCellChange ch = cmd.CellChanges[i];
                int r = IndexOfRow(ch.RowId);
                int c = IndexOfColumn(ch.ColumnKey);
                if (r >= 0 && c >= 0)
                {
                    WriteCellRaw(r, c, ch.OldValue);
                    reverted.Add(new DataGridCellChange(ch.RowId, ch.ColumnKey, ch.NewValue, ch.OldValue));
                    (affectedRows ??= new HashSet<string>(StringComparer.Ordinal)).Add(ch.RowId);
                }
            }
        }

        bool changeSetUpdated = RecomputeAffectedRows(affectedRows);

        Version++;
        if (reverted is { Count: > 0 })
        {
            CellsChanged?.Invoke(reverted, DataGridChangeReason.Undo);
        }
        if (changeSetUpdated)
        {
            RaiseChangeSetChanged();
        }
        Changed?.Invoke();
        return cmd;
    }

    /// <summary>Redoes the last undone command. Returns the redone command or null when the redo stack is empty.</summary>
    public DataGridCommand? Redo()
    {
        DataGridCommand? cmd = _undoStack.PopRedo();
        if (cmd is null)
        {
            return null;
        }

        bool structureChanged = false;
        HashSet<string>? affectedRows = null;

        // Redo added rows
        if (cmd.AddedRows.Count > 0)
        {
            for (int i = 0; i < cmd.AddedRows.Count; i++)
            {
                DataGridRowMutation mut = cmd.AddedRows[i];
                if (!_rowIndexById.ContainsKey(mut.Row.Id))
                {
                    int insertAt = Math.Clamp(mut.Index, 0, _rows.Count);
                    _rows.Insert(insertAt, mut.Row);
                    RebuildRowIndex();
                    (affectedRows ??= new HashSet<string>(StringComparer.Ordinal)).Add(mut.Row.Id);
                    structureChanged = true;
                }
            }
        }

        // Redo deleted rows
        if (cmd.DeletedRows.Count > 0)
        {
            for (int i = cmd.DeletedRows.Count - 1; i >= 0; i--)
            {
                string id = cmd.DeletedRows[i].Row.Id;
                if (_rowIndexById.TryGetValue(id, out int idx))
                {
                    _rows.RemoveAt(idx);
                    RebuildRowIndex();
                    (affectedRows ??= new HashSet<string>(StringComparer.Ordinal)).Add(id);
                    structureChanged = true;
                }
            }
        }

        if (structureChanged)
        {
            _columnCache = new object?[]?[_columns.Count];
            StructureVersion++;
        }

        // Redo cell edits
        List<DataGridCellChange>? reapplied = null;
        if (cmd.CellChanges.Count > 0)
        {
            reapplied = new List<DataGridCellChange>(cmd.CellChanges.Count);
            for (int i = 0; i < cmd.CellChanges.Count; i++)
            {
                DataGridCellChange ch = cmd.CellChanges[i];
                int r = IndexOfRow(ch.RowId);
                int c = IndexOfColumn(ch.ColumnKey);
                if (r >= 0 && c >= 0)
                {
                    WriteCellRaw(r, c, ch.NewValue);
                    reapplied.Add(ch);
                    (affectedRows ??= new HashSet<string>(StringComparer.Ordinal)).Add(ch.RowId);
                }
            }
        }

        bool changeSetUpdated = RecomputeAffectedRows(affectedRows);

        Version++;
        if (reapplied is { Count: > 0 })
        {
            CellsChanged?.Invoke(reapplied, DataGridChangeReason.Redo);
        }
        if (changeSetUpdated)
        {
            RaiseChangeSetChanged();
        }
        Changed?.Invoke();
        return cmd;
    }

    public void ClearHistory() => _undoStack.Clear();

    private void WriteCellRaw(int rowIndex, int columnIndex, object? normalizedValue)
    {
        DataGridColumn col = _columns[columnIndex];
        _rows[rowIndex][col.Key] = normalizedValue;
        if (_columnCache[columnIndex] is { } cached && rowIndex < cached.Length)
        {
            cached[rowIndex] = normalizedValue;
        }
    }

    private void RebuildRowIndex()
    {
        _rowIndexById.Clear();
        for (int i = 0; i < _rows.Count; i++)
        {
            _rowIndexById[_rows[i].Id] = i;
        }
    }

    private void RebuildRowIndexAndInvalidateCache()
    {
        RebuildRowIndex();
        _columnCache = new object?[]?[_columns.Count];
    }

    private void RejectChangesCore(HashSet<string>? filterIds)
    {
        if (_trackedStates.Count == 0)
        {
            return;
        }

        List<(int Index, string RowId)>? addedToRemove = null;
        List<string>? modifiedToRevert = null;
        List<BaselineRow>? deletedToRestore = null;

        foreach (KeyValuePair<string, DataGridRowState> kv in _trackedStates)
        {
            if (filterIds is not null && !filterIds.Contains(kv.Key))
            {
                continue;
            }

            switch (kv.Value)
            {
                case DataGridRowState.Added:
                    if (_rowIndexById.TryGetValue(kv.Key, out int addIdx))
                    {
                        (addedToRemove ??= new List<(int, string)>()).Add((addIdx, kv.Key));
                    }
                    break;

                case DataGridRowState.Modified:
                    if (_rowIndexById.ContainsKey(kv.Key) && _baselineRows.ContainsKey(kv.Key))
                    {
                        (modifiedToRevert ??= new List<string>()).Add(kv.Key);
                    }
                    break;

                case DataGridRowState.Deleted:
                    if (_baselineRows.TryGetValue(kv.Key, out BaselineRow? delBase) && !_rowIndexById.ContainsKey(kv.Key))
                    {
                        (deletedToRestore ??= new List<BaselineRow>()).Add(delBase);
                    }
                    break;
            }
        }

        if (addedToRemove is null && modifiedToRevert is null && deletedToRestore is null)
        {
            return;
        }

        bool structureChanged = addedToRemove is not null || deletedToRestore is not null;
        List<DataGridCellChange>? revertedCells = null;

        // 1. Revert modified rows back to baseline values and PinSide
        if (modifiedToRevert is not null)
        {
            for (int i = 0; i < modifiedToRevert.Count; i++)
            {
                string rowId = modifiedToRevert[i];
                int rowIndex = _rowIndexById[rowId];
                DataGridRow row = _rows[rowIndex];
                BaselineRow baseline = _baselineRows[rowId];

                List<string> diffCols = ComputeModifiedColumns(row, baseline);
                for (int k = 0; k < diffCols.Count; k++)
                {
                    string colKey = diffCols[k];
                    object? curVal = NormalizeForColumn(row[colKey], colKey);
                    baseline.Values.TryGetValue(colKey, out object? baseRaw);
                    object? baseVal = NormalizeForColumn(baseRaw, colKey);
                    (revertedCells ??= new List<DataGridCellChange>()).Add(
                        new DataGridCellChange(rowId, colKey, curVal, baseVal));
                }

                row.RestoreFromSnapshot(baseline.Values, baseline.PinSide);

                if (!structureChanged)
                {
                    for (int c = 0; c < _columns.Count; c++)
                    {
                        if (_columnCache[c] is { } cached && rowIndex < cached.Length)
                        {
                            DataGridColumn col = _columns[c];
                            baseline.Values.TryGetValue(col.Key, out object? baseRaw);
                            cached[rowIndex] = DataGridValueParser.Normalize(baseRaw, col.ColumnType);
                        }
                    }
                }

                _trackedStates.Remove(rowId);
            }
        }

        // 2. Remove Added rows in descending index order
        if (addedToRemove is not null)
        {
            addedToRemove.Sort(static (a, b) => b.Index.CompareTo(a.Index));
            for (int i = 0; i < addedToRemove.Count; i++)
            {
                _rows.RemoveAt(addedToRemove[i].Index);
                _trackedStates.Remove(addedToRemove[i].RowId);
            }
        }

        // 3. Restore Deleted rows in ascending original index order
        if (deletedToRestore is not null)
        {
            deletedToRestore.Sort(static (a, b) =>
            {
                int cmp = a.OriginalIndex.CompareTo(b.OriginalIndex);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.RowId, b.RowId);
            });
            for (int i = 0; i < deletedToRestore.Count; i++)
            {
                BaselineRow baseline = deletedToRestore[i];
                int insertAt = Math.Clamp(baseline.OriginalIndex, 0, _rows.Count);
                _rows.Insert(insertAt, new DataGridRow(baseline.RowId, baseline.Values, baseline.PinSide));
                _trackedStates.Remove(baseline.RowId);
            }
        }

        if (structureChanged)
        {
            RebuildRowIndexAndInvalidateCache();
            StructureVersion++;
        }

        Version++;
        if (revertedCells is { Count: > 0 })
        {
            CellsChanged?.Invoke(revertedCells, DataGridChangeReason.Reject);
        }
        RaiseChangeSetChanged();
        Changed?.Invoke();
    }

    private void RecomputeRowState(string rowId)
    {
        bool inBaseline = _baselineRows.TryGetValue(rowId, out BaselineRow? baseline);
        bool inRows = _rowIndexById.TryGetValue(rowId, out int rowIndex);

        if (!inBaseline)
        {
            if (inRows)
            {
                _trackedStates[rowId] = DataGridRowState.Added;
            }
            else
            {
                _trackedStates.Remove(rowId);
            }
            return;
        }

        if (!inRows)
        {
            _trackedStates[rowId] = DataGridRowState.Deleted;
            return;
        }

        if (HasRowDifferencesFromBaseline(_rows[rowIndex], baseline!))
        {
            _trackedStates[rowId] = DataGridRowState.Modified;
        }
        else
        {
            _trackedStates.Remove(rowId);
        }
    }

    private bool RecomputeAffectedRows(HashSet<string>? affectedRows)
    {
        if (affectedRows is null || affectedRows.Count == 0)
        {
            return false;
        }

        bool anyTrackedBeforeOrAfter = false;
        foreach (string rowId in affectedRows)
        {
            bool wasTracked = _trackedStates.ContainsKey(rowId);
            RecomputeRowState(rowId);
            bool isTracked = _trackedStates.ContainsKey(rowId);
            if (wasTracked || isTracked)
            {
                anyTrackedBeforeOrAfter = true;
            }
        }
        return anyTrackedBeforeOrAfter;
    }

    private bool RecomputeTrackedStatesAfterSchemaChange()
    {
        if (_trackedStates.Count == 0)
        {
            return false;
        }

        var keys = new List<string>(_trackedStates.Keys);
        bool anyChanged = false;
        for (int i = 0; i < keys.Count; i++)
        {
            string rowId = keys[i];
            DataGridRowState before = _trackedStates[rowId];
            RecomputeRowState(rowId);
            DataGridRowState after = GetRowState(rowId);
            if (before != after)
            {
                anyChanged = true;
            }
        }
        return anyChanged;
    }

    private bool HasRowDifferencesFromBaseline(DataGridRow currentRow, BaselineRow baseline)
    {
        for (int c = 0; c < _columns.Count; c++)
        {
            DataGridColumn col = _columns[c];
            baseline.Values.TryGetValue(col.Key, out object? baseRaw);
            currentRow.TryGetValue(col.Key, out object? curRaw);
            object? baseNorm = DataGridValueParser.Normalize(baseRaw, col.ColumnType);
            object? curNorm = DataGridValueParser.Normalize(curRaw, col.ColumnType);
            if (!Equals(baseNorm, curNorm))
            {
                return true;
            }
        }

        foreach (KeyValuePair<string, object?> kv in baseline.Values)
        {
            if (_colIndexByKey.ContainsKey(kv.Key)) continue;
            currentRow.TryGetValue(kv.Key, out object? curVal);
            if (!Equals(kv.Value, curVal))
            {
                return true;
            }
        }

        foreach (KeyValuePair<string, object?> kv in currentRow.Values)
        {
            if (_colIndexByKey.ContainsKey(kv.Key) || baseline.Values.ContainsKey(kv.Key)) continue;
            if (kv.Value is not null)
            {
                return true;
            }
        }

        return false;
    }

    private List<string> ComputeModifiedColumns(DataGridRow currentRow, BaselineRow baseline)
    {
        var modified = new List<string>();
        var checkedKeys = new HashSet<string>(StringComparer.Ordinal);

        for (int c = 0; c < _columns.Count; c++)
        {
            DataGridColumn col = _columns[c];
            checkedKeys.Add(col.Key);
            baseline.Values.TryGetValue(col.Key, out object? baseRaw);
            currentRow.TryGetValue(col.Key, out object? curRaw);
            object? baseNorm = DataGridValueParser.Normalize(baseRaw, col.ColumnType);
            object? curNorm = DataGridValueParser.Normalize(curRaw, col.ColumnType);
            if (!Equals(baseNorm, curNorm))
            {
                modified.Add(col.Key);
            }
        }

        foreach (KeyValuePair<string, object?> kv in baseline.Values)
        {
            if (!checkedKeys.Add(kv.Key)) continue;
            currentRow.TryGetValue(kv.Key, out object? curVal);
            if (!Equals(kv.Value, curVal))
            {
                modified.Add(kv.Key);
            }
        }

        foreach (KeyValuePair<string, object?> kv in currentRow.Values)
        {
            if (!checkedKeys.Add(kv.Key)) continue;
            if (kv.Value is not null)
            {
                modified.Add(kv.Key);
            }
        }

        return modified;
    }

    private IReadOnlyDictionary<string, object?> BuildNormalizedValueSnapshot(IReadOnlyDictionary<string, object?> rawValues)
    {
        var map = new Dictionary<string, object?>(_columns.Count + rawValues.Count, StringComparer.Ordinal);
        for (int c = 0; c < _columns.Count; c++)
        {
            DataGridColumn col = _columns[c];
            rawValues.TryGetValue(col.Key, out object? raw);
            map[col.Key] = DataGridValueParser.Normalize(raw, col.ColumnType);
        }
        foreach (KeyValuePair<string, object?> kv in rawValues)
        {
            if (!map.ContainsKey(kv.Key))
            {
                map[kv.Key] = kv.Value;
            }
        }
        return new ReadOnlyDictionary<string, object?>(map);
    }

    private object? NormalizeForColumn(object? raw, string columnKey)
        => _colIndexByKey.TryGetValue(columnKey, out int idx)
            ? DataGridValueParser.Normalize(raw, _columns[idx].ColumnType)
            : raw;

    private static Dictionary<string, object?> CloneValues(IReadOnlyDictionary<string, object?> source)
    {
        var copy = new Dictionary<string, object?>(source.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, object?> kv in source)
        {
            copy[kv.Key] = kv.Value;
        }
        return copy;
    }

    private void RaiseChangeSetChanged()
    {
        if (ChangeSetChanged is { } handler)
        {
            handler(GetChanges());
        }
    }
}
