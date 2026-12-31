using System;
using System.Globalization;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Manages an active inline cell edit session with typed parsing, live validation, commit, and cancel.
/// </summary>
public sealed class DataGridEditSession
{
    public bool IsEditing { get; private set; }

    public string? RowId { get; private set; }

    public string? ColumnKey { get; private set; }

    public int DisplayRowIndex { get; private set; } = -1;

    public int VisibleColumnIndex { get; private set; } = -1;

    public object? OriginalValue { get; private set; }

    public object? DraftValue { get; private set; }

    public bool HasDraftValue { get; private set; }

    public string DraftText { get; private set; } = string.Empty;

    public string? InitialTypedText { get; private set; }

    public DataGridValidationResult Validation { get; private set; } = DataGridValidationResult.Ok;

    /// <summary>Starts editing a cell, optionally seeding the draft with a freshly typed character.</summary>
    public bool Begin(
        DataGridStore store,
        DataGridView view,
        int displayRowIndex,
        int visibleColumnIndex,
        string? initialDraft = null,
        CultureInfo? culture = null)
    {
        if ((uint)displayRowIndex >= (uint)view.DisplayRows.Count ||
            (uint)visibleColumnIndex >= (uint)view.VisibleColumns.Count)
        {
            return false;
        }

        DataGridColumn col = view.VisibleColumns[visibleColumnIndex];
        if (!col.Editable)
        {
            return false;
        }

        DataGridRow row = view.DisplayRows[displayRowIndex];
        object? raw = store.GetValue(row.Id, col.Key);

        IsEditing = true;
        RowId = row.Id;
        ColumnKey = col.Key;
        DisplayRowIndex = displayRowIndex;
        VisibleColumnIndex = visibleColumnIndex;
        OriginalValue = raw;
        DraftValue = raw;
        HasDraftValue = false;
        DraftText = initialDraft ?? FormatForEditing(raw, col, culture);
        InitialTypedText = initialDraft;
        Validation = DataGridValidationResult.Ok;
        return true;
    }

    public void UpdateDraft(string text)
    {
        DraftText = text ?? string.Empty;
        HasDraftValue = false;
        Validation = DataGridValidationResult.Ok;
    }

    /// <summary>Updates the active session with a structured/typed value without text-parsing roundtrips.</summary>
    public void UpdateDraftValue(object? value)
    {
        DraftValue = value;
        HasDraftValue = true;
        Validation = DataGridValidationResult.Ok;
    }

    internal void SetValidationError(DataGridValidationResult error)
    {
        Validation = error;
    }

    /// <summary>Parses and validates the current draft against the column type and validator, committing to <paramref name="store"/> if valid.</summary>
    public DataGridValidationResult Commit(DataGridStore store, CultureInfo? culture = null)
    {
        if (!IsEditing || RowId is null || ColumnKey is null)
        {
            return DataGridValidationResult.Ok;
        }

        if (HasDraftValue)
        {
            return CommitValue(store, DraftValue);
        }

        DataGridColumn? col = store.GetColumn(ColumnKey);
        if (col is null)
        {
            Cancel();
            return DataGridValidationResult.Error("Column no longer exists.");
        }

        if (!DataGridValueParser.TryParse(DraftText, col, culture, out object? parsed))
        {
            Validation = DataGridValidationResult.Error($"Invalid {col.ColumnType.ToString().ToLowerInvariant()} value.");
            return Validation;
        }

        DataGridValidationResult result = store.SetCellValue(RowId, ColumnKey, parsed, DataGridChangeReason.Edit);
        if (!result.IsValid)
        {
            Validation = result;
            return result;
        }

        Cancel();
        return DataGridValidationResult.Ok;
    }

    /// <summary>Commits an already-typed value directly (used for Select dropdown or Boolean checkbox edits).</summary>
    public DataGridValidationResult CommitValue(DataGridStore store, object? value)
    {
        if (!IsEditing || RowId is null || ColumnKey is null)
        {
            return DataGridValidationResult.Ok;
        }

        DataGridValidationResult result = store.SetCellValue(RowId, ColumnKey, value, DataGridChangeReason.Edit);
        if (!result.IsValid)
        {
            Validation = result;
            return result;
        }

        Cancel();
        return DataGridValidationResult.Ok;
    }

    public void Cancel()
    {
        IsEditing = false;
        RowId = null;
        ColumnKey = null;
        DisplayRowIndex = -1;
        VisibleColumnIndex = -1;
        OriginalValue = null;
        DraftValue = null;
        HasDraftValue = false;
        DraftText = string.Empty;
        InitialTypedText = null;
        Validation = DataGridValidationResult.Ok;
    }

    private static string FormatForEditing(object? value, DataGridColumn column, CultureInfo? culture)
    {
        if (value is null)
        {
            return string.Empty;
        }
        return value switch
        {
            decimal d => d.ToString(culture ?? CultureInfo.InvariantCulture),
            DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime dt => dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            bool b => b ? "true" : "false",
            _ => DataGridValueFormat.Format(value, column, culture),
        };
    }
}
