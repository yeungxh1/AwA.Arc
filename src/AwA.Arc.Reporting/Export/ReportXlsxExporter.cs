using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;

namespace AwA.Arc.Reporting;

/// <summary>Options controlling <see cref="ReportXlsxExporter"/> output.</summary>
public sealed class ReportXlsxExportOptions
{
    public string SheetName { get; init; } = "Report";
    public bool FreezeHeaderRow { get; init; } = true;
    public bool IncludeGroupHeaders { get; init; } = true;
}

/// <summary>
/// Zero-dependency ECMA-376 OOXML <c>.xlsx</c> exporter using <see cref="ZipArchive"/>.
/// Supports typed numeric/boolean/date/string cells, outlined group header rows, column widths,
/// frozen header row, and OOXML <c>pageSetup</c> / <c>pageMargins</c> matching <see cref="ReportPageSettings"/>.
/// <para>
/// <see cref="Export(ReportDefinition, ReportDataSource, ReportXlsxExportOptions?, CultureInfo?)"/> uses a tabular
/// data-row fallback (exporting dataset columns directly), whereas <see cref="Export(RenderedReport, ReportXlsxExportOptions?)"/>
/// exports all rendered <see cref="RenderedText"/> primitives by visual row, capturing vector
/// <see cref="ReportElementKind.Chart"/> titles/labels/values and <see cref="ReportElementKind.Custom"/> text outputs.
/// </para>
/// </summary>
public static class ReportXlsxExporter
{
    private const string Declaration = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n";
    private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    /// <summary>Exports a <see cref="ReportDefinition"/> and <see cref="ReportDataSource"/> into an <c>.xlsx</c> workbook.</summary>
    public static byte[] Export(
        ReportDefinition definition,
        ReportDataSource dataSource,
        ReportXlsxExportOptions? options = null,
        CultureInfo? culture = null)
    {
        using var ms = new MemoryStream();
        Write(ms, definition, dataSource, options, culture);
        return ms.ToArray();
    }

    public static void Write(
        Stream stream,
        ReportDefinition definition,
        ReportDataSource dataSource,
        ReportXlsxExportOptions? options = null,
        CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(dataSource);

        options ??= new ReportXlsxExportOptions();
        culture ??= CultureInfo.InvariantCulture;

        var columns = ReportCsvExporter.ResolveExportColumns(definition, dataSource);
        var groupBand = options.IncludeGroupHeaders
            ? definition.Bands.Where(static b => b.Visible && b.Kind == ReportBandKind.GroupHeader).OrderBy(static b => b.GroupLevel).FirstOrDefault()
            : null;

        var rowsXml = new List<string>();
        int currentRow = 1;
        int maxOutline = 0;

        // Header row (style 1 = bold shaded header)
        var hdr = new StringBuilder();
        for (int c = 0; c < columns.Count; c++)
        {
            hdr.Append(InlineStringCell(CellRef(c, 1), columns[c].Header, styleIndex: 1));
        }
        rowsXml.Add(RowXml(1, hdr.ToString(), outlineLevel: 0));

        if (groupBand is not null && !string.IsNullOrWhiteSpace(groupBand.GroupExpression))
        {
            maxOutline = 1;
            var groups = new Dictionary<string, List<IReportRow>>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            for (int r = 0; r < dataSource.Rows.Count; r++)
            {
                var ctx = new ReportExpressionContext
                {
                    CurrentRow = dataSource.Rows[r],
                    GroupRows = dataSource.Rows,
                    ReportRows = dataSource.Rows,
                    Parameters = dataSource.Parameters,
                    RowNumber = r + 1,
                    Culture = culture,
                };
                string gKey = ReportExpressionEvaluator.EvaluateFormatted(groupBand.GroupExpression, ctx);
                if (!groups.TryGetValue(gKey, out List<IReportRow>? list))
                {
                    list = new List<IReportRow>();
                    groups[gKey] = list;
                    order.Add(gKey);
                }
                list.Add(dataSource.Rows[r]);
            }

            foreach (string gKey in order)
            {
                currentRow++;
                rowsXml.Add(RowXml(currentRow, InlineStringCell(CellRef(0, currentRow), gKey, styleIndex: 2), outlineLevel: 0));
                List<IReportRow> gRows = groups[gKey];
                for (int r = 0; r < gRows.Count; r++)
                {
                    currentRow++;
                    rowsXml.Add(RowXml(currentRow, BuildDataRowCells(columns, gRows[r], gRows, dataSource, currentRow, r + 1, culture), outlineLevel: 1));
                }
            }
        }
        else
        {
            for (int r = 0; r < dataSource.Rows.Count; r++)
            {
                currentRow++;
                rowsXml.Add(RowXml(currentRow, BuildDataRowCells(columns, dataSource.Rows[r], dataSource.Rows, dataSource, currentRow, r + 1, culture), outlineLevel: 0));
            }
        }

        WritePackage(stream, options.SheetName, Math.Max(1, columns.Count), currentRow, maxOutline, options.FreezeHeaderRow, definition.PageSettings, rowsXml);
    }

    /// <summary>Exports a <see cref="RenderedReport"/> into an <c>.xlsx</c> workbook preserving print setup.</summary>
    public static byte[] Export(RenderedReport report, ReportXlsxExportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        options ??= new ReportXlsxExportOptions();

        var rowsXml = new List<string>();
        int rowIdx = 0;
        int maxCols = 1;
        foreach (RenderedPage page in report.Pages)
        {
            var lines = page.Primitives
                .OfType<RenderedText>()
                .OrderBy(static t => Math.Round(t.YMm, 1))
                .ThenBy(static t => t.XMm)
                .GroupBy(static t => Math.Round(t.YMm, 1));
            foreach (IGrouping<double, RenderedText> line in lines)
            {
                rowIdx++;
                var cells = new StringBuilder();
                int c = 0;
                foreach (RenderedText cell in line)
                {
                    int style = cell.Bold ? 2 : 0;
                    cells.Append(TypedCell(CellRef(c, rowIdx), cell.Text, style));
                    c++;
                }
                if (c > maxCols) maxCols = c;
                rowsXml.Add(RowXml(rowIdx, cells.ToString(), 0));
            }
        }

        using var ms = new MemoryStream();
        WritePackage(ms, options.SheetName, maxCols, Math.Max(1, rowIdx), 0, options.FreezeHeaderRow, report.PageSettings, rowsXml);
        return ms.ToArray();
    }

    private static string BuildDataRowCells(
        List<(string Header, string Expression, string? Format)> columns,
        IReportRow row,
        IReadOnlyList<IReportRow> groupRows,
        ReportDataSource ds,
        int excelRow,
        int rowNumber,
        CultureInfo culture)
    {
        var ctx = new ReportExpressionContext
        {
            CurrentRow = row,
            GroupRows = groupRows,
            ReportRows = ds.Rows,
            Parameters = ds.Parameters,
            RowNumber = rowNumber,
            Culture = culture,
        };
        var sb = new StringBuilder();
        for (int c = 0; c < columns.Count; c++)
        {
            object? val = ReportExpressionEvaluator.Evaluate(columns[c].Expression, ctx);
            sb.Append(TypedCell(CellRef(c, excelRow), val, styleIndex: 0));
        }
        return sb.ToString();
    }

    private static string TypedCell(string reference, object? value, int styleIndex)
    {
        switch (value)
        {
            case null:
            case string { Length: 0 }:
                return string.Empty;
            case bool b:
                return $"<c r=\"{reference}\" t=\"b\"{(styleIndex > 0 ? $" s=\"{styleIndex}\"" : string.Empty)}><v>{(b ? 1 : 0)}</v></c>";
            case DateOnly d:
            {
                int serial = d.DayNumber - new DateOnly(1899, 12, 30).DayNumber;
                return $"<c r=\"{reference}\" s=\"3\"><v>{serial.ToString(CultureInfo.InvariantCulture)}</v></c>";
            }
            case DateTime dt:
            {
                double serial = dt.ToOADate();
                return $"<c r=\"{reference}\" s=\"3\"><v>{serial.ToString(CultureInfo.InvariantCulture)}</v></c>";
            }
            case DateTimeOffset dto:
            {
                double serial = dto.DateTime.ToOADate();
                return $"<c r=\"{reference}\" s=\"3\"><v>{serial.ToString(CultureInfo.InvariantCulture)}</v></c>";
            }
            case decimal dec:
                return NumericCell(reference, dec, styleIndex);
            case int i:
                return NumericCell(reference, i, styleIndex);
            case long l:
                return NumericCell(reference, l, styleIndex);
            case double dbl when double.IsFinite(dbl):
                return $"<c r=\"{reference}\"{(styleIndex > 0 ? $" s=\"{styleIndex}\"" : string.Empty)}><v>{dbl.ToString(CultureInfo.InvariantCulture)}</v></c>";
            case float flt when float.IsFinite(flt):
                return $"<c r=\"{reference}\"{(styleIndex > 0 ? $" s=\"{styleIndex}\"" : string.Empty)}><v>{flt.ToString(CultureInfo.InvariantCulture)}</v></c>";
            default:
                return InlineStringCell(reference, value.ToString() ?? string.Empty, styleIndex);
        }
    }

    private static string NumericCell(string reference, decimal value, int styleIndex)
        => $"<c r=\"{reference}\"{(styleIndex > 0 ? $" s=\"{styleIndex}\"" : string.Empty)}><v>{value.ToString(CultureInfo.InvariantCulture)}</v></c>";

    private static string InlineStringCell(string reference, string text, int styleIndex)
        => $"<c r=\"{reference}\" t=\"inlineStr\"{(styleIndex > 0 ? $" s=\"{styleIndex}\"" : string.Empty)}><is><t xml:space=\"preserve\">{EscapeXml(text)}</t></is></c>";

    private static string RowXml(int index, string cells, int outlineLevel)
        => $"<row r=\"{index}\"{(outlineLevel > 0 ? $" outlineLevel=\"{Math.Min(7, outlineLevel)}\"" : string.Empty)}>{cells}</row>";

    private static void WritePackage(
        Stream stream,
        string rawSheetName,
        int columnCount,
        int rowCount,
        int maxOutline,
        bool freezeHeaderRow,
        ReportPageSettings pageSettings,
        List<string> rowsXml)
    {
        string sheetName = SanitizeSheetName(rawSheetName);
        string dim = $"A1:{ColumnLetters(Math.Max(0, columnCount - 1))}{Math.Max(1, rowCount)}";

        var colsXml = new StringBuilder("<cols>");
        for (int c = 0; c < columnCount; c++)
        {
            colsXml.Append(CultureInfo.InvariantCulture, $"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"18\" customWidth=\"1\"/>");
        }
        colsXml.Append("</cols>");

        string paneXml = freezeHeaderRow
            ? "<pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/><selection pane=\"bottomLeft\" activeCell=\"A2\" sqref=\"A2\"/>"
            : string.Empty;

        string orient = pageSettings.Orientation == ReportOrientation.Landscape ? "landscape" : "portrait";
        int paperCode = pageSettings.GetOoxmlPaperSizeCode();
        double mLeft = ReportUnits.MmToInches(Math.Max(0, pageSettings.Margins.LeftMm));
        double mRight = ReportUnits.MmToInches(Math.Max(0, pageSettings.Margins.RightMm));
        double mTop = ReportUnits.MmToInches(Math.Max(0, pageSettings.Margins.TopMm));
        double mBottom = ReportUnits.MmToInches(Math.Max(0, pageSettings.Margins.BottomMm));

        string sheetXml = Declaration +
            $"<worksheet xmlns=\"{MainNs}\" xmlns:r=\"{RelNs}\">" +
            "<sheetPr><outlinePr summaryBelow=\"0\"/></sheetPr>" +
            $"<dimension ref=\"{dim}\"/>" +
            $"<sheetViews><sheetView workbookViewId=\"0\">{paneXml}</sheetView></sheetViews>" +
            $"<sheetFormatPr defaultRowHeight=\"15\"{(maxOutline > 0 ? $" outlineLevelRow=\"{Math.Min(7, maxOutline)}\"" : string.Empty)}/>" +
            colsXml +
            "<sheetData>" + string.Concat(rowsXml) + "</sheetData>" +
            string.Format(CultureInfo.InvariantCulture,
                "<pageMargins left=\"{0:0.###}\" right=\"{1:0.###}\" top=\"{2:0.###}\" bottom=\"{3:0.###}\" header=\"0.2\" footer=\"0.2\"/>",
                mLeft, mRight, mTop, mBottom) +
            string.Format(CultureInfo.InvariantCulture,
                "<pageSetup paperSize=\"{0}\" orientation=\"{1}\" fitToWidth=\"1\" fitToHeight=\"0\"/>",
                paperCode, orient) +
            "</worksheet>";

        const string stylesXml = Declaration +
            "<styleSheet xmlns=\"" + MainNs + "\">" +
            "<fonts count=\"2\">" +
            "<font><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
            "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
            "</fonts>" +
            "<fills count=\"3\">" +
            "<fill><patternFill patternType=\"none\"/></fill>" +
            "<fill><patternFill patternType=\"gray125\"/></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFEEF2F7\"/></patternFill></fill>" +
            "</fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"4\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
            "<xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "</cellXfs>" +
            "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
            "</styleSheet>";

        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        AddEntry(zip, "[Content_Types].xml", Declaration +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
            "</Types>");
        AddEntry(zip, "_rels/.rels", Declaration +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"" + RelNs + "/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        AddEntry(zip, "xl/workbook.xml", Declaration +
            $"<workbook xmlns=\"{MainNs}\" xmlns:r=\"{RelNs}\"><sheets><sheet name=\"{EscapeXml(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
        AddEntry(zip, "xl/_rels/workbook.xml.rels", Declaration +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"" + RelNs + "/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"" + RelNs + "/styles\" Target=\"styles.xml\"/></Relationships>");
        AddEntry(zip, "xl/worksheets/sheet1.xml", sheetXml);
        AddEntry(zip, "xl/styles.xml", stylesXml);
    }

    private static string CellRef(int colIndex, int rowNumber)
        => ColumnLetters(colIndex) + rowNumber.ToString(CultureInfo.InvariantCulture);

    private static string ColumnLetters(int colIndex)
    {
        int n = colIndex + 1;
        var sb = new StringBuilder(3);
        while (n > 0)
        {
            n--;
            sb.Insert(0, (char)('A' + (n % 26)));
            n /= 26;
        }
        return sb.ToString();
    }

    private static string SanitizeSheetName(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (char ch in name)
        {
            sb.Append(ch is ':' or '\\' or '/' or '?' or '*' or '[' or ']' ? ' ' : ch);
        }
        string clean = sb.ToString().Trim();
        if (clean.Length > 31) clean = clean[..31].Trim();
        return clean.Length == 0 ? "Report" : clean;
    }

    private static string EscapeXml(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char ch in text)
        {
            if ((ch < 0x20 && ch is not ('\t' or '\n' or '\r')) || ch is '\uFFFE' or '\uFFFF') continue;
            sb.Append(ch);
        }
        return SecurityElement.Escape(sb.ToString()) ?? string.Empty;
    }

    private static void AddEntry(ZipArchive zip, string name, string content)
    {
        ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using Stream s = entry.Open();
        byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content);
        s.Write(bytes);
    }
}
