using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AwA.Arc.Spreadsheet;

/// <summary>AOT-safe JSON snapshot DTO for <see cref="SpreadsheetCellStyle"/>.</summary>
public sealed class SpreadsheetStyleSnapshot
{
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public bool Underline { get; set; }
    public bool Strikethrough { get; set; }
    public double? FontSize { get; set; }
    public string? TextColor { get; set; }
    public string? BackgroundColor { get; set; }
    public SpreadsheetHorizontalAlign HorizontalAlign { get; set; } = SpreadsheetHorizontalAlign.General;
    public SpreadsheetVerticalAlign VerticalAlign { get; set; } = SpreadsheetVerticalAlign.Middle;
    public bool WrapText { get; set; }
    public string? NumberFormat { get; set; }
    public bool Border { get; set; }

    public static SpreadsheetStyleSnapshot FromStyle(SpreadsheetCellStyle style) => new()
    {
        Bold = style.Bold,
        Italic = style.Italic,
        Underline = style.Underline,
        Strikethrough = style.Strikethrough,
        FontSize = style.FontSize,
        TextColor = style.TextColor,
        BackgroundColor = style.BackgroundColor,
        HorizontalAlign = style.HorizontalAlign,
        VerticalAlign = style.VerticalAlign,
        WrapText = style.WrapText,
        NumberFormat = style.NumberFormat,
        Border = style.Border,
    };

    public SpreadsheetCellStyle ToStyle() => new()
    {
        Bold = Bold,
        Italic = Italic,
        Underline = Underline,
        Strikethrough = Strikethrough,
        FontSize = FontSize,
        TextColor = TextColor,
        BackgroundColor = BackgroundColor,
        HorizontalAlign = HorizontalAlign,
        VerticalAlign = VerticalAlign,
        WrapText = WrapText,
        NumberFormat = NumberFormat,
        Border = Border,
    };
}

/// <summary>AOT-safe JSON snapshot DTO for a sparse cell entry.</summary>
public sealed class SpreadsheetCellEntrySnapshot
{
    public int Row { get; set; }
    public int Column { get; set; }
    public string RawInput { get; set; } = string.Empty;
    public SpreadsheetStyleSnapshot? Style { get; set; }
    public bool ReadOnly { get; set; }
}

/// <summary>AOT-safe JSON snapshot DTO for a merged cell region.</summary>
public sealed class SpreadsheetMergeSnapshot
{
    public int StartRow { get; set; }
    public int StartColumn { get; set; }
    public int RowSpan { get; set; } = 1;
    public int ColSpan { get; set; } = 1;
}

/// <summary>AOT-safe JSON snapshot DTO for a cell or range data validation rule.</summary>
public sealed class SpreadsheetDataValidationSnapshot
{
    public string? Id { get; set; }
    public int StartRow { get; set; }
    public int StartColumn { get; set; }
    public int EndRow { get; set; }
    public int EndColumn { get; set; }
    public int Order { get; set; }
    public SpreadsheetDataValidationType Type { get; set; }
    public SpreadsheetDataValidationOperator Operator { get; set; } = SpreadsheetDataValidationOperator.Between;
    public string? Formula1 { get; set; }
    public string? Formula2 { get; set; }
    public List<string>? ListOptions { get; set; }
    public bool AllowBlank { get; set; } = true;
    public bool ShowDropDown { get; set; } = true;
    public bool ShowInputMessage { get; set; }
    public string? InputTitle { get; set; }
    public string? InputMessage { get; set; }
    public bool ShowErrorAlert { get; set; } = true;
    public SpreadsheetDataValidationErrorStyle ErrorStyle { get; set; } = SpreadsheetDataValidationErrorStyle.Stop;
    public string? ErrorTitle { get; set; }
    public string? ErrorMessage { get; set; }

    public static SpreadsheetDataValidationSnapshot FromEntry(SpreadsheetDataValidationEntry entry)
    {
        SpreadsheetDataValidation rule = entry.Rule;
        return new SpreadsheetDataValidationSnapshot
        {
            Id = entry.Id,
            StartRow = entry.Range.MinRow,
            StartColumn = entry.Range.MinColumn,
            EndRow = entry.Range.MaxRow,
            EndColumn = entry.Range.MaxColumn,
            Order = entry.Order,
            Type = rule.Type,
            Operator = rule.Operator,
            Formula1 = rule.Formula1,
            Formula2 = rule.Formula2,
            ListOptions = rule.ListOptions is { Count: > 0 } ? new List<string>(rule.ListOptions) : null,
            AllowBlank = rule.AllowBlank,
            ShowDropDown = rule.ShowDropDown,
            ShowInputMessage = rule.ShowInputMessage,
            InputTitle = rule.InputTitle,
            InputMessage = rule.InputMessage,
            ShowErrorAlert = rule.ShowErrorAlert,
            ErrorStyle = rule.ErrorStyle,
            ErrorTitle = rule.ErrorTitle,
            ErrorMessage = rule.ErrorMessage,
        };
    }

    public SpreadsheetDataValidation ToRule() => new()
    {
        Type = Type,
        Operator = Operator,
        Formula1 = Formula1,
        Formula2 = Formula2,
        ListOptions = ListOptions is { Count: > 0 } ? ListOptions.ToArray() : null,
        AllowBlank = AllowBlank,
        ShowDropDown = ShowDropDown,
        ShowInputMessage = ShowInputMessage,
        InputTitle = InputTitle,
        InputMessage = InputMessage,
        ShowErrorAlert = ShowErrorAlert,
        ErrorStyle = ErrorStyle,
        ErrorTitle = ErrorTitle,
        ErrorMessage = ErrorMessage,
    };
}

/// <summary>AOT-safe JSON snapshot DTO for a worksheet.</summary>
public sealed class SpreadsheetSheetSnapshot
{
    public string Name { get; set; } = "Sheet1";
    public bool ReadOnly { get; set; }
    public string? TabColor { get; set; }
    public bool GridLinesVisible { get; set; } = true;
    public int FrozenRows { get; set; }
    public int FrozenColumns { get; set; }
    public double DefaultColumnWidth { get; set; } = SpreadsheetLimits.DefaultColumnWidth;
    public double DefaultRowHeight { get; set; } = SpreadsheetLimits.DefaultRowHeight;
    public Dictionary<int, double>? ColumnWidths { get; set; }
    public Dictionary<int, double>? RowHeights { get; set; }
    public List<SpreadsheetMergeSnapshot> Merges { get; set; } = [];
    public List<SpreadsheetDataValidationSnapshot> DataValidations { get; set; } = [];
    public List<SpreadsheetCellEntrySnapshot> Cells { get; set; } = [];
}

/// <summary>AOT-safe JSON snapshot DTO for a complete <see cref="SpreadsheetWorkbook"/>.</summary>
public sealed class SpreadsheetWorkbookSnapshot
{
    public int Version { get; set; } = 1;
    public int ActiveSheetIndex { get; set; }
    public List<SpreadsheetSheetSnapshot> Sheets { get; set; } = [];
}

/// <summary>AOT-safe JSON workbook serializer backed by <see cref="SpreadsheetJsonContext"/>.</summary>
public static class SpreadsheetJson
{
    public static SpreadsheetWorkbookSnapshot Capture(SpreadsheetWorkbook workbook)
    {
        ArgumentNullException.ThrowIfNull(workbook);
        var snap = new SpreadsheetWorkbookSnapshot
        {
            Version = 1,
            ActiveSheetIndex = workbook.ActiveSheetIndex,
        };

        for (int s = 0; s < workbook.Sheets.Count; s++)
        {
            SpreadsheetSheet sheet = workbook.Sheets[s];
            var ss = new SpreadsheetSheetSnapshot
            {
                Name = sheet.Name,
                ReadOnly = sheet.ReadOnly,
                TabColor = sheet.TabColor,
                GridLinesVisible = sheet.GridLinesVisible,
                FrozenRows = sheet.FrozenRows,
                FrozenColumns = sheet.FrozenColumns,
                DefaultColumnWidth = sheet.DefaultColumnWidth,
                DefaultRowHeight = sheet.DefaultRowHeight,
            };

            if (sheet.ColumnWidths.Count > 0)
            {
                ss.ColumnWidths = new Dictionary<int, double>(sheet.ColumnWidths);
            }
            if (sheet.RowHeights.Count > 0)
            {
                ss.RowHeights = new Dictionary<int, double>(sheet.RowHeights);
            }
            for (int m = 0; m < sheet.MergedRanges.Count; m++)
            {
                SpreadsheetMergeRange mr = sheet.MergedRanges[m];
                ss.Merges.Add(new SpreadsheetMergeSnapshot
                {
                    StartRow = mr.StartRow,
                    StartColumn = mr.StartColumn,
                    RowSpan = mr.RowSpan,
                    ColSpan = mr.ColSpan,
                });
            }
            for (int v = 0; v < sheet.DataValidations.Count; v++)
            {
                ss.DataValidations.Add(SpreadsheetDataValidationSnapshot.FromEntry(sheet.DataValidations[v]));
            }
            foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in sheet.EnumerateCells())
            {
                SpreadsheetCell cell = pair.Value;
                if (cell.IsEmpty) continue;
                ss.Cells.Add(new SpreadsheetCellEntrySnapshot
                {
                    Row = pair.Key.Row,
                    Column = pair.Key.Column,
                    RawInput = cell.RawInput,
                    Style = cell.Style is { IsDefault: false } st ? SpreadsheetStyleSnapshot.FromStyle(st) : null,
                    ReadOnly = cell.ReadOnly,
                });
            }
            snap.Sheets.Add(ss);
        }
        return snap;
    }

    public static SpreadsheetWorkbook Restore(SpreadsheetWorkbookSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Sheets.Count == 0)
        {
            return new SpreadsheetWorkbook();
        }

        var wb = SpreadsheetWorkbook.CreateEmptyForImport();
        for (int s = 0; s < snapshot.Sheets.Count; s++)
        {
            SpreadsheetSheetSnapshot ss = snapshot.Sheets[s];
            SpreadsheetSheet sheet = wb.AddSheet(ss.Name, switchTo: false);
            sheet.ReadOnly = ss.ReadOnly;
            sheet.TabColor = ss.TabColor;
            sheet.GridLinesVisible = ss.GridLinesVisible;
            sheet.DefaultColumnWidth = ss.DefaultColumnWidth > 0 ? ss.DefaultColumnWidth : SpreadsheetLimits.DefaultColumnWidth;
            sheet.DefaultRowHeight = ss.DefaultRowHeight > 0 ? ss.DefaultRowHeight : SpreadsheetLimits.DefaultRowHeight;
            sheet.SetFreezePanes(ss.FrozenRows, ss.FrozenColumns);

            if (ss.ColumnWidths is not null)
            {
                foreach (KeyValuePair<int, double> kv in ss.ColumnWidths)
                {
                    sheet.SetColumnWidth(kv.Key, kv.Value);
                }
            }
            if (ss.RowHeights is not null)
            {
                foreach (KeyValuePair<int, double> kv in ss.RowHeights)
                {
                    sheet.SetRowHeight(kv.Key, kv.Value);
                }
            }
            for (int m = 0; m < ss.Merges.Count; m++)
            {
                SpreadsheetMergeSnapshot ms = ss.Merges[m];
                sheet.AddMergeInternal(new SpreadsheetMergeRange(ms.StartRow, ms.StartColumn, ms.RowSpan, ms.ColSpan));
            }
            for (int v = 0; v < ss.DataValidations.Count; v++)
            {
                SpreadsheetDataValidationSnapshot dv = ss.DataValidations[v];
                var range = new SpreadsheetRange(new SpreadsheetAddress(dv.StartRow, dv.StartColumn), new SpreadsheetAddress(dv.EndRow, dv.EndColumn)).Normalize();
                if (!range.Start.IsValid || !range.End.IsValid) continue;
                string id = !string.IsNullOrWhiteSpace(dv.Id) ? dv.Id.Trim() : wb.NextValidationId(sheet);
                int order = dv.Order > 0 ? dv.Order : wb.NextValidationOrder();
                var entry = new SpreadsheetDataValidationEntry(id, range, dv.ToRule(), order);
                sheet.AddDataValidationInternal(entry);
                wb.SyncValidationSequences(entry.Id, entry.Order);
            }
            for (int i = 0; i < ss.Cells.Count; i++)
            {
                SpreadsheetCellEntrySnapshot ce = ss.Cells[i];
                var addr = new SpreadsheetAddress(ce.Row, ce.Column);
                if (!addr.IsValid) continue;
                SpreadsheetCellStyle? style = ce.Style?.ToStyle();
                sheet.SetCellSnapshotInternal(addr, new SpreadsheetCellSnapshot(ce.RawInput, style, ce.ReadOnly));
            }
        }

        wb.ActiveSheetIndex = Math.Clamp(snapshot.ActiveSheetIndex, 0, wb.Sheets.Count - 1);
        wb.RecalculateAll();
        return wb;
    }

    public static string ToJson(SpreadsheetWorkbook workbook)
        => JsonSerializer.Serialize(Capture(workbook), SpreadsheetJsonContext.Default.SpreadsheetWorkbookSnapshot);

    public static SpreadsheetWorkbook? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            SpreadsheetWorkbookSnapshot? snap = JsonSerializer.Deserialize(json, SpreadsheetJsonContext.Default.SpreadsheetWorkbookSnapshot);
            return snap is null ? null : Restore(snap);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Source-generated System.Text.Json context for AOT-safe spreadsheet snapshot serialization.</summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    WriteIndented = false)]
[JsonSerializable(typeof(SpreadsheetWorkbookSnapshot))]
[JsonSerializable(typeof(SpreadsheetSheetSnapshot))]
[JsonSerializable(typeof(SpreadsheetCellEntrySnapshot))]
[JsonSerializable(typeof(SpreadsheetMergeSnapshot))]
[JsonSerializable(typeof(SpreadsheetDataValidationSnapshot))]
[JsonSerializable(typeof(SpreadsheetStyleSnapshot))]
[JsonSerializable(typeof(List<SpreadsheetDataValidationSnapshot>))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(Dictionary<int, double>))]
public sealed partial class SpreadsheetJsonContext : JsonSerializerContext;
