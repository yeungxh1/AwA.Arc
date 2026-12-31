using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Immutable AOT-safe snapshot describing a single row's pending change relative to the store's baseline.
/// </summary>
public sealed record DataGridRowChange
{
    private static readonly IReadOnlyDictionary<string, object?> s_emptyValues =
        new ReadOnlyDictionary<string, object?>(new Dictionary<string, object?>(StringComparer.Ordinal));

    public DataGridRowChange(
        string rowId,
        DataGridRowState state,
        IReadOnlyDictionary<string, object?>? originalValues = null,
        IReadOnlyDictionary<string, object?>? currentValues = null,
        IReadOnlyList<string>? modifiedColumns = null)
    {
        RowId = string.IsNullOrEmpty(rowId)
            ? throw new ArgumentException("Row id cannot be null or empty.", nameof(rowId))
            : rowId;
        State = state;
        OriginalValues = originalValues ?? s_emptyValues;
        CurrentValues = currentValues ?? s_emptyValues;
        ModifiedColumns = modifiedColumns ?? Array.Empty<string>();
    }

    /// <summary>Unique stable identifier of the changed row.</summary>
    public string RowId { get; }

    /// <summary>Row change state (<see cref="DataGridRowState.Added"/>, <see cref="DataGridRowState.Modified"/>, or <see cref="DataGridRowState.Deleted"/>).</summary>
    public DataGridRowState State { get; }

    /// <summary>
    /// Normalized baseline cell values for <see cref="DataGridRowState.Modified"/> and
    /// <see cref="DataGridRowState.Deleted"/> rows; empty for <see cref="DataGridRowState.Added"/> rows.
    /// </summary>
    public IReadOnlyDictionary<string, object?> OriginalValues { get; }

    /// <summary>
    /// Normalized current cell values for <see cref="DataGridRowState.Added"/> and
    /// <see cref="DataGridRowState.Modified"/> rows; empty for <see cref="DataGridRowState.Deleted"/> rows.
    /// </summary>
    public IReadOnlyDictionary<string, object?> CurrentValues { get; }

    /// <summary>
    /// Column keys whose normalized current value differs from <see cref="OriginalValues"/>.
    /// Populated for <see cref="DataGridRowState.Modified"/> rows; empty for <see cref="DataGridRowState.Added"/> and <see cref="DataGridRowState.Deleted"/> rows.
    /// </summary>
    public IReadOnlyList<string> ModifiedColumns { get; }
}

/// <summary>
/// Immutable AOT-safe snapshot of all pending row-level changes (<see cref="DataGridRowState.Added"/>,
/// <see cref="DataGridRowState.Modified"/>, and <see cref="DataGridRowState.Deleted"/>) in a <see cref="DataGridStore"/>.
/// </summary>
public sealed class DataGridChangeSet
{
    private readonly Dictionary<string, DataGridRowChange> _byRowId;

    /// <summary>Shared empty change-set instance.</summary>
    public static DataGridChangeSet Empty { get; } = new(Array.Empty<DataGridRowChange>());

    public DataGridChangeSet(IReadOnlyList<DataGridRowChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        var all = new List<DataGridRowChange>(changes.Count);
        var added = new List<DataGridRowChange>();
        var modified = new List<DataGridRowChange>();
        var deleted = new List<DataGridRowChange>();
        _byRowId = new Dictionary<string, DataGridRowChange>(changes.Count, StringComparer.Ordinal);

        for (int i = 0; i < changes.Count; i++)
        {
            DataGridRowChange ch = changes[i];
            if (ch is null || ch.State == DataGridRowState.Unchanged) continue;
            if (!_byRowId.TryAdd(ch.RowId, ch)) continue;
            all.Add(ch);
            switch (ch.State)
            {
                case DataGridRowState.Added:
                    added.Add(ch);
                    break;
                case DataGridRowState.Modified:
                    modified.Add(ch);
                    break;
                case DataGridRowState.Deleted:
                    deleted.Add(ch);
                    break;
            }
        }

        Changes = all;
        Added = added;
        Modified = modified;
        Deleted = deleted;
    }

    /// <summary>All pending row changes (<see cref="Added"/>, <see cref="Modified"/>, and <see cref="Deleted"/>).</summary>
    public IReadOnlyList<DataGridRowChange> Changes { get; }

    /// <summary>Rows inserted since the last baseline load or acceptance.</summary>
    public IReadOnlyList<DataGridRowChange> Added { get; }

    /// <summary>Baseline rows whose current cell values differ from their baseline values.</summary>
    public IReadOnlyList<DataGridRowChange> Modified { get; }

    /// <summary>Baseline rows removed since the last baseline load or acceptance.</summary>
    public IReadOnlyList<DataGridRowChange> Deleted { get; }

    /// <summary>Total number of pending changed rows.</summary>
    public int Count => Changes.Count;

    /// <summary>True when at least one row is Added, Modified, or Deleted.</summary>
    public bool HasChanges => Changes.Count > 0;

    /// <summary>True when there are no pending changes.</summary>
    public bool IsEmpty => Changes.Count == 0;

    /// <summary>Attempts to retrieve the pending change for <paramref name="rowId"/>.</summary>
    public bool TryGetChange(string rowId, out DataGridRowChange? change)
    {
        if (string.IsNullOrEmpty(rowId))
        {
            change = null;
            return false;
        }
        return _byRowId.TryGetValue(rowId, out change);
    }

    /// <summary>Returns the pending change for <paramref name="rowId"/>, or <c>null</c> when unchanged.</summary>
    public DataGridRowChange? GetChange(string rowId)
        => TryGetChange(rowId, out DataGridRowChange? change) ? change : null;
}
