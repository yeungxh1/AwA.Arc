using System;
using System.Collections.Generic;

namespace AwA.Arc.Spreadsheet;

/// <summary>Base interface for undoable/redoable workbook mutations.</summary>
public interface ISpreadsheetUndoCommand
{
    string Description { get; }
    void Undo(SpreadsheetWorkbook workbook);
    void Redo(SpreadsheetWorkbook workbook);
}

/// <summary>Single cell before/after delta inside a <see cref="SpreadsheetCellBatchCommand"/>.</summary>
public readonly record struct SpreadsheetCellDelta(
    string SheetId,
    SpreadsheetAddress Address,
    SpreadsheetCellSnapshot Before,
    SpreadsheetCellSnapshot After);

/// <summary>Reversible batch of cell value/formula/style/read-only edits across one or more sheets.</summary>
public sealed class SpreadsheetCellBatchCommand : ISpreadsheetUndoCommand
{
    private readonly IReadOnlyList<SpreadsheetCellDelta> _deltas;
    private readonly SpreadsheetChangeReason _reason;

    public string Description { get; }

    public SpreadsheetCellBatchCommand(
        string description,
        IReadOnlyList<SpreadsheetCellDelta> deltas,
        SpreadsheetChangeReason reason = SpreadsheetChangeReason.Edit)
    {
        Description = description;
        _deltas = deltas;
        _reason = reason;
    }

    public void Undo(SpreadsheetWorkbook workbook)
        => workbook.ApplyCellDeltas(_deltas, undo: true, SpreadsheetChangeReason.Undo);

    public void Redo(SpreadsheetWorkbook workbook)
        => workbook.ApplyCellDeltas(_deltas, undo: false, _reason == SpreadsheetChangeReason.Edit ? SpreadsheetChangeReason.Redo : _reason);
}

/// <summary>Reversible merge/unmerge operation (including snapshots of cleared covered cells).</summary>
public sealed class SpreadsheetMergeCommand : ISpreadsheetUndoCommand
{
    private readonly string _sheetId;
    private readonly IReadOnlyList<SpreadsheetMergeRange> _removed;
    private readonly IReadOnlyList<SpreadsheetMergeRange> _added;
    private readonly IReadOnlyList<SpreadsheetCellDelta> _cellDeltas;

    public string Description { get; }

    public SpreadsheetMergeCommand(
        string description,
        string sheetId,
        IReadOnlyList<SpreadsheetMergeRange> removed,
        IReadOnlyList<SpreadsheetMergeRange> added,
        IReadOnlyList<SpreadsheetCellDelta> cellDeltas)
    {
        Description = description;
        _sheetId = sheetId;
        _removed = removed;
        _added = added;
        _cellDeltas = cellDeltas;
    }

    public void Undo(SpreadsheetWorkbook workbook)
        => workbook.ApplyMergeChange(_sheetId, _added, _removed, _cellDeltas, undo: true);

    internal bool CanRedo(SpreadsheetWorkbook workbook)
    {
        if (_added.Count == 0) return true;
        SpreadsheetSheet? sheet = workbook.GetSheetById(_sheetId);
        if (sheet is null) return false;
        for (int i = 0; i < _added.Count; i++)
        {
            if (!sheet.CanMerge(_added[i].ToRange())) return false;
        }
        return true;
    }

    public void Redo(SpreadsheetWorkbook workbook)
        => workbook.ApplyMergeChange(_sheetId, _removed, _added, _cellDeltas, undo: false);
}

/// <summary>Reversible column width or row height resize command.</summary>
public sealed class SpreadsheetResizeCommand : ISpreadsheetUndoCommand
{
    private readonly string _sheetId;
    private readonly bool _isColumn;
    private readonly int _index;
    private readonly double _before;
    private readonly double _after;

    public string Description => _isColumn ? "Resize column" : "Resize row";

    public SpreadsheetResizeCommand(string sheetId, bool isColumn, int index, double before, double after)
    {
        _sheetId = sheetId;
        _isColumn = isColumn;
        _index = index;
        _before = before;
        _after = after;
    }

    public void Undo(SpreadsheetWorkbook workbook)
        => workbook.ApplyResize(_sheetId, _isColumn, _index, _before, SpreadsheetChangeReason.Undo);

    public void Redo(SpreadsheetWorkbook workbook)
        => workbook.ApplyResize(_sheetId, _isColumn, _index, _after, SpreadsheetChangeReason.Redo);
}

/// <summary>Reversible freeze panes toggle/update command.</summary>
public sealed class SpreadsheetFreezeCommand : ISpreadsheetUndoCommand
{
    private readonly string _sheetId;
    private readonly int _beforeRows;
    private readonly int _beforeCols;
    private readonly int _afterRows;
    private readonly int _afterCols;

    public string Description => "Freeze panes";

    public SpreadsheetFreezeCommand(string sheetId, int beforeRows, int beforeCols, int afterRows, int afterCols)
    {
        _sheetId = sheetId;
        _beforeRows = beforeRows;
        _beforeCols = beforeCols;
        _afterRows = afterRows;
        _afterCols = afterCols;
    }

    public void Undo(SpreadsheetWorkbook workbook)
        => workbook.ApplyFreeze(_sheetId, _beforeRows, _beforeCols, SpreadsheetChangeReason.Undo);

    public void Redo(SpreadsheetWorkbook workbook)
        => workbook.ApplyFreeze(_sheetId, _afterRows, _afterCols, SpreadsheetChangeReason.Redo);
}

/// <summary>Reversible add/remove/clear data validation rule command.</summary>
public sealed class SpreadsheetDataValidationCommand : ISpreadsheetUndoCommand
{
    private readonly string _sheetId;
    private readonly IReadOnlyList<SpreadsheetDataValidationEntry> _removed;
    private readonly IReadOnlyList<SpreadsheetDataValidationEntry> _added;

    public string Description { get; }

    public SpreadsheetDataValidationCommand(
        string description,
        string sheetId,
        IReadOnlyList<SpreadsheetDataValidationEntry> removed,
        IReadOnlyList<SpreadsheetDataValidationEntry> added)
    {
        Description = description;
        _sheetId = sheetId;
        _removed = removed;
        _added = added;
    }

    public void Undo(SpreadsheetWorkbook workbook)
        => workbook.ApplyDataValidationChange(_sheetId, _added, _removed, SpreadsheetChangeReason.Undo);

    public void Redo(SpreadsheetWorkbook workbook)
        => workbook.ApplyDataValidationChange(_sheetId, _removed, _added, SpreadsheetChangeReason.Redo);
}

/// <summary>Bounded Undo/Redo command history stack for <see cref="SpreadsheetWorkbook"/>.</summary>
public sealed class SpreadsheetHistory
{
    private readonly List<ISpreadsheetUndoCommand> _undo = new();
    private readonly List<ISpreadsheetUndoCommand> _redo = new();

    public int MaxEntries { get; }
    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public string? NextUndoDescription => _undo.Count > 0 ? _undo[^1].Description : null;
    public string? NextRedoDescription => _redo.Count > 0 ? _redo[^1].Description : null;

    public SpreadsheetHistory(int maxEntries = 200)
    {
        MaxEntries = Math.Max(1, maxEntries);
    }

    public void Record(ISpreadsheetUndoCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _undo.Add(command);
        _redo.Clear();
        if (_undo.Count > MaxEntries)
        {
            _undo.RemoveAt(0);
        }
    }

    public bool Undo(SpreadsheetWorkbook workbook)
    {
        if (_undo.Count == 0) return false;
        ISpreadsheetUndoCommand cmd = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        cmd.Undo(workbook);
        _redo.Add(cmd);
        return true;
    }

    public bool Redo(SpreadsheetWorkbook workbook)
    {
        if (_redo.Count == 0) return false;
        ISpreadsheetUndoCommand cmd = _redo[^1];
        // Cell protection can change after Undo without invalidating the redo stack.
        if (cmd is SpreadsheetMergeCommand merge && !merge.CanRedo(workbook)) return false;
        _redo.RemoveAt(_redo.Count - 1);
        cmd.Redo(workbook);
        _undo.Add(cmd);
        return true;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }
}
