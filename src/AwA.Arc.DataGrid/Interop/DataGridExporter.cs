using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Exports filtered, selected, or full grid data to CSV, TSV, AOT-safe JSON, OOXML <c>.xlsx</c>, HTML, and PDF.
/// </summary>
public static class DataGridExporter
{
    public static string ExportToCsv(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        bool includeHeaders = true,
        bool neutralizeFormulas = true,
        CultureInfo? culture = null)
    {
        List<List<string>> matrix = BuildTextMatrix(store, view, scope, selection, includeHeaders, culture);
        return DataGridClipboardText.ToCsv(matrix, neutralizeFormulas);
    }

    public static string ExportToTsv(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        bool includeHeaders = true,
        CultureInfo? culture = null)
    {
        List<List<string>> matrix = BuildTextMatrix(store, view, scope, selection, includeHeaders, culture);
        return DataGridClipboardText.ToTsv(matrix);
    }

    /// <summary>Exports rows as an AOT-safe JSON array of objects using <see cref="Utf8JsonWriter"/> (zero reflection).</summary>
    public static string ExportToJson(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        bool indented = false)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);

        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = indented }))
        {
            writer.WriteStartArray();
            for (int r = 0; r < rows.Count; r++)
            {
                DataGridRow row = rows[r];
                writer.WriteStartObject();
                writer.WriteString("id", row.Id);
                for (int c = 0; c < cols.Count; c++)
                {
                    DataGridColumn col = cols[c];
                    object? val = store.GetValue(row.Id, col.Key);
                    writer.WritePropertyName(col.Key);
                    WriteJsonValue(writer, val);
                }
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    /// <summary>Exports rows to an OOXML <c>.xlsx</c> workbook byte array.</summary>
    public static byte[] ExportToXlsx(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        DataGridXlsxOptions? options = null)
    {
        using var ms = new MemoryStream();
        WriteXlsx(ms, store, view, scope, selection, options);
        return ms.ToArray();
    }

    /// <summary>Writes an OOXML <c>.xlsx</c> workbook directly to <paramref name="stream"/>.</summary>
    public static void WriteXlsx(
        Stream stream,
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        DataGridXlsxOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);

        var xlsxCols = new DataGridXlsxColumn[cols.Count];
        for (int c = 0; c < cols.Count; c++)
        {
            DataGridColumn col = cols[c];
            DataGridAggregate agg = col.Aggregate != DataGridAggregate.None
                ? col.Aggregate
                : DataGridAggregates.DefaultFor(col.ColumnType);
            xlsxCols[c] = new DataGridXlsxColumn(col.Header, col.CellFormat, agg, col.Width);
        }

        IReadOnlyList<DataGridExportNode> nodes;
        if (scope == DataGridExportScope.Filtered && view.IsGrouped && view.Groups is { Count: > 0 })
        {
            nodes = BuildGroupExportNodes(store, cols, view.Groups);
        }
        else
        {
            var flat = new DataGridExportNode[rows.Count];
            for (int r = 0; r < rows.Count; r++)
            {
                var rowVals = new object?[cols.Count];
                for (int c = 0; c < cols.Count; c++)
                {
                    rowVals[c] = store.GetValue(rows[r].Id, cols[c].Key);
                }
                flat[r] = DataGridExportNode.Row(rowVals);
            }
            nodes = flat;
        }

        DataGridXlsxOptions resolvedOptions = options ?? new DataGridXlsxOptions
        {
            FreezeColumns = scope == DataGridExportScope.Selected ? 0 : view.LeftPinnedColumns.Count,
        };
        DataGridXlsx.Write(stream, xlsxCols, nodes, resolvedOptions);
    }

    private static List<List<string>> BuildTextMatrix(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope,
        DataGridSelection? selection,
        bool includeHeaders,
        CultureInfo? culture)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);
        var matrix = new List<List<string>>(rows.Count + (includeHeaders ? 1 : 0));

        if (includeHeaders)
        {
            var headerRow = new List<string>(cols.Count);
            for (int c = 0; c < cols.Count; c++) headerRow.Add(cols[c].Header);
            matrix.Add(headerRow);
        }

        for (int r = 0; r < rows.Count; r++)
        {
            DataGridRow row = rows[r];
            var line = new List<string>(cols.Count);
            for (int c = 0; c < cols.Count; c++)
            {
                object? val = store.GetValue(row.Id, cols[c].Key);
                string cell = culture is not null
                    ? DataGridValueFormat.Format(val, cols[c], row, culture)
                    : DataGridClipboardText.RawValue(val);
                line.Add(cell);
            }
            matrix.Add(line);
        }
        return matrix;
    }

    /// <summary>Exports rows as a standalone printable HTML document with print styles.</summary>
    public static string ExportToHtml(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        DataGridPrintOptions? printOptions = null,
        CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);
        culture ??= CultureInfo.InvariantCulture;
        printOptions ??= new DataGridPrintOptions { Scope = scope };

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);
        var sb = new StringBuilder(4096);
        string title = HtmlEscape(printOptions.Title);
        string orientation = printOptions.Orientation == DataGridPageOrientation.Landscape ? "landscape" : "portrait";
        string pageSize = printOptions.PageSize.ToString();

        sb.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\">");
        sb.Append("<title>").Append(title).Append("</title>");
        sb.Append("<style>");
        sb.Append(CultureInfo.InvariantCulture, $"@page{{size:{pageSize} {orientation};margin:{printOptions.MarginPoints:0.##}pt;}}");
        sb.Append("body{font-family:system-ui,-apple-system,sans-serif;font-size:12px;color:#111827;margin:16px;}");
        sb.Append("h1{font-size:16px;margin:0 0 12px 0;}");
        sb.Append("table{width:100%;border-collapse:collapse;table-layout:auto;}");
        sb.Append("th,td{padding:6px 8px;text-align:left;");
        if (printOptions.ShowGridLines) sb.Append("border:1px solid #d1d5db;");
        sb.Append("}th{background:#f3f4f6;font-weight:600;}");
        sb.Append("tr:nth-child(even) td{background:#f9fafb;}");
        sb.Append(".num{text-align:right;font-variant-numeric:tabular-nums;}");
        sb.Append(".ctr{text-align:center;}");
        sb.Append("tfoot td{background:#eef2f7;font-weight:600;}");
        sb.Append("@media print{body{margin:0;}thead{display:table-header-group;}}");
        sb.Append("</style></head><body>");
        if (!string.IsNullOrWhiteSpace(printOptions.Title))
        {
            sb.Append("<h1>").Append(title).Append("</h1>");
        }
        sb.Append("<table><thead><tr>");
        for (int c = 0; c < cols.Count; c++)
        {
            string cls = AlignCssClass(cols[c].EffectiveAlign);
            sb.Append("<th").Append(cls).Append('>').Append(HtmlEscape(cols[c].Header)).Append("</th>");
        }
        sb.Append("</tr></thead><tbody>");
        for (int r = 0; r < rows.Count; r++)
        {
            DataGridRow row = rows[r];
            sb.Append("<tr>");
            for (int c = 0; c < cols.Count; c++)
            {
                string cls = AlignCssClass(cols[c].EffectiveAlign);
                string formatted = store.GetFormattedValue(row.Id, cols[c].Key, culture);
                sb.Append("<td").Append(cls).Append('>').Append(HtmlEscape(formatted)).Append("</td>");
            }
            sb.Append("</tr>");
        }
        sb.Append("</tbody>");
        if (printOptions.ShowTotals && view.Totals.Count > 0 && rows.Count > 0)
        {
            sb.Append("<tfoot><tr>");
            for (int c = 0; c < cols.Count; c++)
            {
                DataGridColumn col = cols[c];
                string cls = AlignCssClass(col.EffectiveAlign);
                string cellText = string.Empty;
                if (view.Totals.TryGetValue(col.Key, out decimal? aggVal) && aggVal.HasValue && scope != DataGridExportScope.Selected)
                {
                    DataGridAggregate aggKind = col.Aggregate != DataGridAggregate.None
                        ? col.Aggregate
                        : DataGridAggregates.DefaultFor(col.ColumnType);
                    cellText = DataGridValueFormat.FormatAggregate(aggVal.Value, col, aggKind, culture);
                }
                else if (c == 0)
                {
                    cellText = FormattableString.Invariant($"Total ({rows.Count})");
                }
                sb.Append("<td").Append(cls).Append('>').Append(HtmlEscape(cellText)).Append("</td>");
            }
            sb.Append("</tr></tfoot>");
        }
        sb.Append("</table></body></html>");
        return sb.ToString();
    }

    /// <summary>Exports rows to a zero-dependency printable PDF 1.4 byte array.</summary>
    public static byte[] ExportToPdf(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        DataGridPrintOptions? printOptions = null,
        CultureInfo? culture = null)
    {
        using var ms = new MemoryStream();
        WritePdf(ms, store, view, scope, selection, printOptions, culture);
        return ms.ToArray();
    }

    /// <summary>Writes a zero-dependency printable PDF 1.4 document to <paramref name="stream"/>.</summary>
    public static void WritePdf(
        Stream stream,
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        DataGridPrintOptions? printOptions = null,
        CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);
        var opts = printOptions ?? new DataGridPrintOptions { Scope = scope };
        IReadOnlyDictionary<string, decimal?>? totals = scope == DataGridExportScope.Selected ? null : view.Totals;
        DataGridPdfWriter.Write(stream, cols, rows, store, opts, totals, culture);
    }

    /// <summary>Resolves the columns and rows for a given <see cref="DataGridExportScope"/> (also used by print preview).</summary>
    public static (IReadOnlyList<DataGridColumn> Columns, IReadOnlyList<DataGridRow> Rows) ResolveScope(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope,
        DataGridSelection? selection)
    {
        if (scope == DataGridExportScope.All)
        {
            return (store.Columns, store.Rows);
        }

        if (scope == DataGridExportScope.Selected && selection is not null)
        {
            if (selection.SelectedRowIds.Count > 0)
            {
                var selectedRows = new List<DataGridRow>();
                for (int r = 0; r < view.FilteredRows.Count; r++)
                {
                    if (selection.SelectedRowIds.Contains(view.FilteredRows[r].Id))
                    {
                        selectedRows.Add(view.FilteredRows[r]);
                    }
                }
                return (view.VisibleColumns, selectedRows);
            }

            if (selection.PrimaryRange is { } range)
            {
                DataGridCellRange norm = range.Normalize();
                var cols = new List<DataGridColumn>();
                for (int c = Math.Max(0, norm.MinColumn); c <= Math.Min(view.VisibleColumns.Count - 1, norm.MaxColumn); c++)
                {
                    cols.Add(view.VisibleColumns[c]);
                }
                var rows = new List<DataGridRow>();
                for (int r = Math.Max(0, norm.MinRow); r <= Math.Min(view.DisplayRows.Count - 1, norm.MaxRow); r++)
                {
                    rows.Add(view.DisplayRows[r]);
                }
                return (cols, rows);
            }
        }

        return (view.VisibleColumns, view.FilteredRows);
    }

    private static DataGridExportNode[] BuildGroupExportNodes(
        DataGridStore store,
        IReadOnlyList<DataGridColumn> cols,
        IReadOnlyList<DataGridGroupNode> groups)
    {
        var result = new DataGridExportNode[groups.Count];
        for (int g = 0; g < groups.Count; g++)
        {
            DataGridGroupNode node = groups[g];
            DataGridExportNode[] children;
            if (node.Children is { Count: > 0 } subGroups)
            {
                children = BuildGroupExportNodes(store, cols, subGroups);
            }
            else
            {
                children = new DataGridExportNode[node.SourceIndices.Length];
                for (int i = 0; i < node.SourceIndices.Length; i++)
                {
                    DataGridRow row = store.Rows[node.SourceIndices[i]];
                    var vals = new object?[cols.Count];
                    for (int c = 0; c < cols.Count; c++) vals[c] = store.GetValue(row.Id, cols[c].Key);
                    children[i] = DataGridExportNode.Row(vals);
                }
            }
            result[g] = DataGridExportNode.Group(node.DisplayLabel, children);
        }
        return result;
    }

    private static void WriteJsonValue(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                break;
            case string s:
                writer.WriteStringValue(s);
                break;
            case decimal d:
                writer.WriteNumberValue(d);
                break;
            case int i:
                writer.WriteNumberValue(i);
                break;
            case long l:
                writer.WriteNumberValue(l);
                break;
            case double dbl when double.IsFinite(dbl):
                writer.WriteNumberValue(dbl);
                break;
            case float f when float.IsFinite(f):
                writer.WriteNumberValue(f);
                break;
            case bool b:
                writer.WriteBooleanValue(b);
                break;
            case DateOnly day:
                writer.WriteStringValue(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                break;
            case DateTime dt:
                writer.WriteStringValue(dt.ToString("O", CultureInfo.InvariantCulture));
                break;
            default:
                writer.WriteStringValue(value.ToString());
                break;
        }
    }

    private static string AlignCssClass(DataGridAlign align) => align switch
    {
        DataGridAlign.Right => " class=\"num\"",
        DataGridAlign.Center => " class=\"ctr\"",
        _ => string.Empty,
    };

    private static string HtmlEscape(string text)
        => text.Replace("&", "&amp;", StringComparison.Ordinal)
               .Replace("<", "&lt;", StringComparison.Ordinal)
               .Replace(">", "&gt;", StringComparison.Ordinal)
               .Replace("\"", "&quot;", StringComparison.Ordinal);
}
