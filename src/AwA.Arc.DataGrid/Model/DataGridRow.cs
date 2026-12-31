using System;
using System.Collections.Generic;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Row record for <see cref="DataGrid"/> and <see cref="DataGridStore"/>, supporting keyed cell values
/// and vertical row pinning (<see cref="DataGridRowPinSide.Top"/> / <see cref="DataGridRowPinSide.Bottom"/>).
/// </summary>
public sealed class DataGridRow
{
    private readonly Dictionary<string, object?> _values;

    public DataGridRow(
        string id,
        IEnumerable<KeyValuePair<string, object?>>? values = null,
        DataGridRowPinSide pinSide = DataGridRowPinSide.None)
    {
        Id = string.IsNullOrEmpty(id) ? throw new ArgumentException("Row id cannot be null or empty.", nameof(id)) : id;
        PinSide = pinSide;
        _values = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (values is not null)
        {
            foreach (KeyValuePair<string, object?> kv in values)
            {
                _values[kv.Key] = kv.Value;
            }
        }
    }

    /// <summary>Unique stable identifier for this row.</summary>
    public string Id { get; }

    /// <summary>Vertical pinning side for frozen top/bottom rows.</summary>
    public DataGridRowPinSide PinSide { get; set; }

    /// <summary>Read-only view of all cell values keyed by column key.</summary>
    public IReadOnlyDictionary<string, object?> Values => _values;

    /// <summary>Gets or sets a cell value by column key.</summary>
    public object? this[string columnKey]
    {
        get => _values.TryGetValue(columnKey, out object? value) ? value : null;
        set => _values[columnKey] = value;
    }

    public bool TryGetValue(string columnKey, out object? value)
        => _values.TryGetValue(columnKey, out value);

    public void SetValue(string columnKey, object? value)
        => _values[columnKey] = value;

    public bool ContainsKey(string columnKey)
        => _values.ContainsKey(columnKey);

    public DataGridRow Clone(string? newId = null)
        => new(newId ?? Id, _values, PinSide);

    internal void RestoreFromSnapshot(IReadOnlyDictionary<string, object?> values, DataGridRowPinSide pinSide)
    {
        _values.Clear();
        foreach (KeyValuePair<string, object?> kv in values)
        {
            _values[kv.Key] = kv.Value;
        }
        PinSide = pinSide;
    }
}
