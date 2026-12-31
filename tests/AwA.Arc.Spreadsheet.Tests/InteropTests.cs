using System.IO.Compression;
using AwA.Arc.Spreadsheet;

namespace AwA.Arc.Spreadsheet.Tests;

public sealed class InteropTests
{
    [Fact]
    public void Xlsx_ExportImport_RoundTrip_PreservesSheetsFormulasMergesFreezeWidthsStyles()
    {
        var wb = new SpreadsheetWorkbook("Summary");
        SpreadsheetSheet s1 = wb.ActiveSheet;
        s1.SetFreezePanes(2, 1);
        s1.SetColumnWidth(0, 175.0);
        s1.SetRowHeight(0, 40.0);

        wb.SetCellInput(s1, new SpreadsheetAddress(0, 0), "Quarterly Report");
        wb.MergeCells(s1, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(0, 2)));
        wb.SetRangeStyle(s1, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(0, 0)),
            s => s with
            {
                Bold = true,
                Italic = true,
                Underline = true,
                TextColor = "#2563EB",
                BackgroundColor = "#DBEAFE",
                HorizontalAlign = SpreadsheetHorizontalAlign.Center,
                FontSize = 14.0,
                Border = true,
            });

        wb.SetCellInput("A2", "Item");
        wb.SetCellInput("B2", "Qty");
        wb.SetCellInput("C2", "Flag");
        wb.SetCellInput("A3", "Apples");
        wb.SetCellInput("B3", "12.5");
        wb.SetCellInput("C3", "TRUE");
        wb.SetCellInput("A4", "2026-12-21");
        wb.SetCellInput("B4", "=B3*2");
        wb.SetRangeStyle(s1, new SpreadsheetRange(new SpreadsheetAddress(3, 1), new SpreadsheetAddress(3, 1)),
            s => s with { NumberFormat = "0.00" });

        SpreadsheetSheet s2 = wb.AddSheet("Sales 2026", switchTo: false);
        wb.SetCellInput(s2, new SpreadsheetAddress(0, 0), "100");
        wb.SetCellInput(s2, new SpreadsheetAddress(1, 0), "200");
        wb.SetCellInput(s1, new SpreadsheetAddress(4, 1), "=SUM('Sales 2026'!A1:A2)+B4");

        byte[] bytes = SpreadsheetXlsx.ToBytes(wb);
        Assert.NotEmpty(bytes);

        // Verify expected OOXML archive parts exist
        using (var ms = new MemoryStream(bytes))
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
        {
            Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
            Assert.NotNull(zip.GetEntry("_rels/.rels"));
            Assert.NotNull(zip.GetEntry("xl/workbook.xml"));
            Assert.NotNull(zip.GetEntry("xl/_rels/workbook.xml.rels"));
            Assert.NotNull(zip.GetEntry("xl/styles.xml"));
            Assert.NotNull(zip.GetEntry("xl/sharedStrings.xml"));
            Assert.NotNull(zip.GetEntry("xl/worksheets/sheet1.xml"));
            Assert.NotNull(zip.GetEntry("xl/worksheets/sheet2.xml"));
        }

        // Import back
        SpreadsheetWorkbook imported = SpreadsheetXlsx.FromBytes(bytes);
        Assert.Equal(2, imported.Sheets.Count);
        Assert.Equal("Summary", imported.Sheets[0].Name);
        Assert.Equal("Sales 2026", imported.Sheets[1].Name);

        SpreadsheetSheet is1 = imported.Sheets[0];
        Assert.Equal(2, is1.FrozenRows);
        Assert.Equal(1, is1.FrozenColumns);
        Assert.InRange(is1.GetColumnWidth(0), 170.0, 180.0);
        Assert.InRange(is1.GetRowHeight(0), 38.0, 42.0);
        Assert.Single(is1.MergedRanges);
        Assert.Equal(new SpreadsheetMergeRange(0, 0, 1, 3), is1.MergedRanges[0]);

        Assert.Equal("Quarterly Report", is1.GetValue(0, 0).Text);
        SpreadsheetCellStyle? st = is1.GetStyle(0, 0);
        Assert.NotNull(st);
        Assert.True(st!.Bold);
        Assert.True(st.Italic);
        Assert.True(st.Underline);
        Assert.Equal("#2563EB", st.TextColor);
        Assert.Equal("#DBEAFE", st.BackgroundColor);
        Assert.Equal(SpreadsheetHorizontalAlign.Center, st.HorizontalAlign);
        Assert.True(st.Border);

        Assert.Equal("Apples", is1.GetValue(2, 0).Text);
        Assert.Equal(12.5, is1.GetValue(2, 1).Number, 9);
        Assert.True(is1.GetValue(2, 2).Bool);
        Assert.Equal(SpreadsheetValueKind.Date, is1.GetValue(3, 0).Kind);
        Assert.Equal(new DateTime(2026, 12, 21), is1.GetValue(3, 0).ToDateTime().Date);
        Assert.Equal("=B3*2", is1.GetRawInput(3, 1));
        Assert.Equal(25.0, is1.GetValue(3, 1).Number, 9);
        Assert.Equal("0.00", is1.GetStyle(3, 1)?.NumberFormat);

        Assert.Equal("=SUM('Sales 2026'!A1:A2)+B4", is1.GetRawInput(4, 1));
        Assert.Equal(325.0, is1.GetValue(4, 1).Number, 9);
    }

    [Fact]
    public void CsvAndTsv_RoundTrip_HandlesQuotesCommasNewlines()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.SetCellInput("A1", "Name");
        wb.SetCellInput("B1", "Notes");
        wb.SetCellInput("C1", "Value");
        wb.SetCellInput("A2", "Acme, Inc.");
        wb.SetCellInput("B2", "Line1\n\"Quoted\"");
        wb.SetCellInput("C2", "42");
        wb.SetCellInput("C3", "=C2*2");

        string csv = SpreadsheetDelimitedCodec.ExportCsv(sh);
        var wb2 = new SpreadsheetWorkbook();
        SpreadsheetDelimitedCodec.ImportCsv(wb2, wb2.ActiveSheet, csv);
        Assert.Equal("Acme, Inc.", wb2.ActiveSheet.GetValue(1, 0).Text);
        Assert.Equal("Line1\n\"Quoted\"", wb2.ActiveSheet.GetValue(1, 1).Text);
        Assert.Equal(42.0, wb2.ActiveSheet.GetValue(1, 2).Number, 9);
        Assert.Equal(84.0, wb2.ActiveSheet.GetValue(2, 2).Number, 9);

        string tsv = SpreadsheetDelimitedCodec.ExportTsv(sh, includeFormulas: true);
        var wb3 = new SpreadsheetWorkbook();
        SpreadsheetDelimitedCodec.ImportTsv(wb3, wb3.ActiveSheet, tsv);
        Assert.Equal("=C2*2", wb3.ActiveSheet.GetRawInput(2, 2));
        Assert.Equal(84.0, wb3.ActiveSheet.GetValue(2, 2).Number, 9);
    }

    [Fact]
    public void JsonSnapshot_AotSafe_RoundTrip()
    {
        var wb = new SpreadsheetWorkbook("Main");
        wb.ActiveSheet.SetFreezePanes(1, 2);
        wb.ActiveSheet.SetColumnWidth(1, 150.0);
        wb.ActiveSheet.SetRowHeight(0, 36.0);
        wb.SetCellInput("A1", "10");
        wb.SetCellInput("B1", "=A1*5");
        wb.MergeCells(wb.ActiveSheet, new SpreadsheetRange(new SpreadsheetAddress(2, 0), new SpreadsheetAddress(3, 1)));
        wb.SetRangeStyle(wb.ActiveSheet, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(0, 0)),
            s => s with { Bold = true, TextColor = "#059669" });
        wb.AddSheet("Second", switchTo: true);
        wb.SetCellInput("A1", "=Main!B1+7");

        string json = wb.ToJson();
        Assert.NotEmpty(json);

        SpreadsheetWorkbook? restored = SpreadsheetWorkbook.FromJson(json);
        Assert.NotNull(restored);
        Assert.Equal(2, restored!.Sheets.Count);
        Assert.Equal(1, restored.ActiveSheetIndex);
        Assert.Equal(1, restored.Sheets[0].FrozenRows);
        Assert.Equal(2, restored.Sheets[0].FrozenColumns);
        Assert.Equal(150.0, restored.Sheets[0].GetColumnWidth(1), 2);
        Assert.Equal(36.0, restored.Sheets[0].GetRowHeight(0), 2);
        Assert.Single(restored.Sheets[0].MergedRanges);
        Assert.True(restored.Sheets[0].GetStyle(0, 0)?.Bold);
        Assert.Equal(57.0, restored.ActiveSheet.GetValue(0, 0).Number, 9);
    }

    [Fact]
    public void Xlsx_DefaultDimensionsRoundTripThroughModelAndControl()
    {
        var wb = new SpreadsheetWorkbook();
        wb.ActiveSheet.DefaultColumnWidth = 140;
        wb.ActiveSheet.DefaultRowHeight = 34;
        wb.ActiveSheet.SetColumnWidth(1, 175);
        wb.ActiveSheet.SetRowHeight(1, 48);
        var bytes = SpreadsheetXlsx.ToBytes(wb);
        var control = new Spreadsheet();
        control.ActiveSheet.SetColumnWidth(5, 200);
        control.ActiveSheet.SetRowHeight(5, 60);
        control.ImportXlsxBytes(bytes);
        foreach (var sheet in new[] { SpreadsheetXlsx.FromBytes(bytes).ActiveSheet, control.ActiveSheet })
        {
            Assert.Equal(140, sheet.GetColumnWidth(5));
            Assert.Equal(34, sheet.GetRowHeight(5));
            Assert.Equal(175, sheet.GetColumnWidth(1));
            Assert.Equal(48, sheet.GetRowHeight(1));
        }
    }
}
