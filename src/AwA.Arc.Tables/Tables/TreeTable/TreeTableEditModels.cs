using System;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Context passed to <see cref="TreeTableColumn.CellTemplate"/> when rendering a custom read-mode cell.</summary>
public sealed record TreeTableCellContext(
    TreeTableRow Row,
    TreeTableColumn Column,
    string Value,
    int Depth,
    bool HasChildren,
    bool IsExpanded,
    bool IsSelected,
    bool IsAggregated,
    bool IsEditable,
    Action BeginEdit);

/// <summary>
/// Context passed to <see cref="TreeTableColumn.CellEditorTemplate"/> when a <see cref="TreeTable"/> cell is
/// actively being edited, providing the same draft / validation / commit / cancel lifecycle as <c>DataGrid</c>.
/// </summary>
public sealed record TreeTableCellEditContext(
    TreeTableRow Row,
    TreeTableColumn Column,
    string OriginalValue,
    string DraftValue,
    string? Error,
    Action<string> SetDraft,
    Func<bool> Commit,
    Action Cancel);

/// <summary>Event data raised when a <see cref="TreeTable"/> cell edit is committed, undone, or redone.</summary>
public sealed class TreeTableCellEditEventArgs(
    TreeTableRow row,
    TreeTableColumn column,
    string oldValue,
    string newValue) : EventArgs
{
    public TreeTableRow Row { get; } = row;
    public TreeTableColumn Column { get; } = column;
    public string OldValue { get; } = oldValue;
    public string NewValue { get; } = newValue;
}

/// <summary>Event data raised before committing a <see cref="TreeTable"/> cell edit; set <see cref="ErrorMessage"/> to reject.</summary>
public sealed class TreeTableCellValidatingEventArgs(
    TreeTableRow row,
    TreeTableColumn column,
    string oldValue,
    string newValue) : EventArgs
{
    public TreeTableRow Row { get; } = row;
    public TreeTableColumn Column { get; } = column;
    public string OldValue { get; } = oldValue;
    public string NewValue { get; } = newValue;

    /// <summary>Non-empty validation error message that blocks commit and displays inline feedback.</summary>
    public string? ErrorMessage { get; set; }
}
