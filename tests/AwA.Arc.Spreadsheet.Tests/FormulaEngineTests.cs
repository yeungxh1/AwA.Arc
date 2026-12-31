using AwA.Arc.Spreadsheet;

namespace AwA.Arc.Spreadsheet.Tests;

public sealed class FormulaEngineTests
{
    [Theory]
    [InlineData("$#,##0.00", "$1,234.50")]
    [InlineData("\"$\"0.000", "$1,234.500")]
    public void DollarFormat_KeepsSymbolAndPrecisionWithoutNamedCultures(string format, string expected)
    {
        Assert.Equal(expected, SpreadsheetValue.FromNumber(1234.5).ToDisplayString(format));
    }

    [Fact]
    public void Operators_Precedence_Concat_Comparisons_Percent()
    {
        var wb = new SpreadsheetWorkbook();
        wb.SetCellInput("A1", "=2+3*4^2-10/2");
        wb.SetCellInput("A2", "=(2+3)*4");
        wb.SetCellInput("A3", "=\"Hello\" & \" \" & \"World\"");
        wb.SetCellInput("A4", "=50%*200");
        wb.SetCellInput("A5", "=10>=10");
        wb.SetCellInput("A6", "=10<>10");
        wb.SetCellInput("A7", "=-5+12");
        wb.SetCellInput("A8", "=2^3^2"); // right-associative 2^(3^2)=512

        Assert.Equal(45.0, wb.GetCellValue("A1").Number, 9);
        Assert.Equal(20.0, wb.GetCellValue("A2").Number, 9);
        Assert.Equal("Hello World", wb.GetCellValue("A3").Text);
        Assert.Equal(100.0, wb.GetCellValue("A4").Number, 9);
        Assert.True(wb.GetCellValue("A5").Bool);
        Assert.False(wb.GetCellValue("A6").Bool);
        Assert.Equal(7.0, wb.GetCellValue("A7").Number, 9);
        Assert.Equal(512.0, wb.GetCellValue("A8").Number, 9);
    }

    [Fact]
    public void AggregatesAndConditionals_AllRequiredFunctions()
    {
        var wb = new SpreadsheetWorkbook();
        wb.SetCellInput("A1", "10");
        wb.SetCellInput("A2", "20");
        wb.SetCellInput("A3", "30");
        wb.SetCellInput("A4", "text");
        wb.SetCellInput("A5", "");
        wb.SetCellInput("B1", "apple");
        wb.SetCellInput("B2", "apricot");
        wb.SetCellInput("B3", "banana");

        wb.SetCellInput("C1", "=SUM(A1:A5)");
        wb.SetCellInput("C2", "=AVERAGE(A1:A5)");
        wb.SetCellInput("C3", "=AVG(A1:A3)");
        wb.SetCellInput("C4", "=MIN(A1:A5)");
        wb.SetCellInput("C5", "=MAX(A1:A5)");
        wb.SetCellInput("C6", "=COUNT(A1:A5)");
        wb.SetCellInput("C7", "=COUNTA(A1:A5)");
        wb.SetCellInput("C8", "=COUNTIF(A1:A3, \">=20\")");
        wb.SetCellInput("C9", "=COUNTIF(B1:B3, \"ap*\")");
        wb.SetCellInput("C10", "=SUMIF(B1:B3, \"ap*\", A1:A3)");

        Assert.Equal(60.0, wb.GetCellValue("C1").Number, 9);
        Assert.Equal(20.0, wb.GetCellValue("C2").Number, 9);
        Assert.Equal(20.0, wb.GetCellValue("C3").Number, 9);
        Assert.Equal(10.0, wb.GetCellValue("C4").Number, 9);
        Assert.Equal(30.0, wb.GetCellValue("C5").Number, 9);
        Assert.Equal(3.0, wb.GetCellValue("C6").Number, 9);
        Assert.Equal(4.0, wb.GetCellValue("C7").Number, 9);
        Assert.Equal(2.0, wb.GetCellValue("C8").Number, 9);
        Assert.Equal(2.0, wb.GetCellValue("C9").Number, 9);
        Assert.Equal(30.0, wb.GetCellValue("C10").Number, 9);
    }

    [Fact]
    public void Logical_Math_Text_Date_Coalesce_Functions()
    {
        var wb = new SpreadsheetWorkbook
        {
            TodayProvider = () => new DateTime(2026, 12, 21),
        };

        // Logical
        wb.SetCellInput("A1", "=IF(5>3, \"yes\", \"no\")");
        wb.SetCellInput("A2", "=IFERROR(1/0, 99)");
        wb.SetCellInput("A3", "=AND(TRUE, 1, 2<3)");
        wb.SetCellInput("A4", "=OR(FALSE, 0, 2>1)");
        wb.SetCellInput("A5", "=NOT(FALSE)");
        wb.SetCellInput("A6", "=COALESCE(B1, B2, \"fallback\")");
        wb.SetCellInput("B2", "chosen");

        Assert.Equal("yes", wb.GetCellValue("A1").Text);
        Assert.Equal(99.0, wb.GetCellValue("A2").Number, 9);
        Assert.True(wb.GetCellValue("A3").Bool);
        Assert.True(wb.GetCellValue("A4").Bool);
        Assert.True(wb.GetCellValue("A5").Bool);
        Assert.Equal("chosen", wb.GetCellValue("A6").Text);

        // Math
        wb.SetCellInput("C1", "=ABS(-42.5)");
        wb.SetCellInput("C2", "=ROUND(3.14159, 2)");
        wb.SetCellInput("C3", "=FLOOR(3.7, 0.5)");
        wb.SetCellInput("C4", "=CEIL(3.1)");
        wb.SetCellInput("C5", "=CEILING(3.1, 0.5)");
        wb.SetCellInput("C6", "=MOD(17, 5)");
        wb.SetCellInput("C7", "=SQRT(81)");
        wb.SetCellInput("C8", "=POW(2, 10)");

        Assert.Equal(42.5, wb.GetCellValue("C1").Number, 9);
        Assert.Equal(3.14, wb.GetCellValue("C2").Number, 9);
        Assert.Equal(3.5, wb.GetCellValue("C3").Number, 9);
        Assert.Equal(4.0, wb.GetCellValue("C4").Number, 9);
        Assert.Equal(3.5, wb.GetCellValue("C5").Number, 9);
        Assert.Equal(2.0, wb.GetCellValue("C6").Number, 9);
        Assert.Equal(9.0, wb.GetCellValue("C7").Number, 9);
        Assert.Equal(1024.0, wb.GetCellValue("C8").Number, 9);

        // Text & Date
        wb.SetCellInput("D1", "=CONCAT(\"AwA\", \".\", \"Arc\")");
        wb.SetCellInput("D2", "=CONCATENATE(\"a\", \"b\", \"c\")");
        wb.SetCellInput("D3", "=LEN(\"hello\")");
        wb.SetCellInput("D4", "=UPPER(\"hello\")");
        wb.SetCellInput("D5", "=LOWER(\"WORLD\")");
        wb.SetCellInput("D6", "=TRIM(\"  many   spaces  \")");
        wb.SetCellInput("D7", "=LEFT(\"abcdef\", 3)");
        wb.SetCellInput("D8", "=RIGHT(\"abcdef\", 2)");
        wb.SetCellInput("D9", "=MID(\"abcdef\", 2, 3)");
        wb.SetCellInput("D10", "=TODAY()");

        Assert.Equal("AwA.Arc", wb.GetCellValue("D1").Text);
        Assert.Equal("abc", wb.GetCellValue("D2").Text);
        Assert.Equal(5.0, wb.GetCellValue("D3").Number, 9);
        Assert.Equal("HELLO", wb.GetCellValue("D4").Text);
        Assert.Equal("world", wb.GetCellValue("D5").Text);
        Assert.Equal("many spaces", wb.GetCellValue("D6").Text);
        Assert.Equal("abc", wb.GetCellValue("D7").Text);
        Assert.Equal("ef", wb.GetCellValue("D8").Text);
        Assert.Equal("bcd", wb.GetCellValue("D9").Text);
        Assert.Equal(SpreadsheetValueKind.Date, wb.GetCellValue("D10").Kind);
        Assert.Equal(new DateTime(2026, 12, 21), wb.GetCellValue("D10").ToDateTime().Date);
    }

    [Fact]
    public void LookupFunctions_VLookup_HLookup_Index_Match()
    {
        var wb = new SpreadsheetWorkbook();
        // Vertical lookup table A1:C4
        wb.SetCellInput("A1", "SKU"); wb.SetCellInput("B1", "Item"); wb.SetCellInput("C1", "Price");
        wb.SetCellInput("A2", "100"); wb.SetCellInput("B2", "Widget"); wb.SetCellInput("C2", "12.5");
        wb.SetCellInput("A3", "200"); wb.SetCellInput("B3", "Gadget"); wb.SetCellInput("C3", "25");
        wb.SetCellInput("A4", "300"); wb.SetCellInput("B4", "Gizmo"); wb.SetCellInput("C4", "40");

        wb.SetCellInput("E1", "=VLOOKUP(200, A2:C4, 2, FALSE)");
        wb.SetCellInput("E2", "=VLOOKUP(250, A2:C4, 3, TRUE)");
        wb.SetCellInput("E3", "=VLOOKUP(999, A2:C4, 2, FALSE)");
        wb.SetCellInput("E4", "=HLOOKUP(\"Item\", A1:C4, 3, FALSE)");
        wb.SetCellInput("E5", "=INDEX(A2:C4, 3, 2)");
        wb.SetCellInput("E6", "=MATCH(\"Gadget\", B2:B4, 0)");
        wb.SetCellInput("E7", "=MATCH(250, A2:A4, 1)");
        wb.SetCellInput("E8", "=INDEX(B2:B4, MATCH(300, A2:A4, 0))");

        Assert.Equal("Gadget", wb.GetCellValue("E1").Text);
        Assert.Equal(25.0, wb.GetCellValue("E2").Number, 9);
        Assert.Equal(SpreadsheetErrorKind.NA, wb.GetCellValue("E3").Error.Kind);
        Assert.Equal("Gadget", wb.GetCellValue("E4").Text);
        Assert.Equal("Gizmo", wb.GetCellValue("E5").Text);
        Assert.Equal(2.0, wb.GetCellValue("E6").Number, 9);
        Assert.Equal(2.0, wb.GetCellValue("E7").Number, 9);
        Assert.Equal("Gizmo", wb.GetCellValue("E8").Text);
    }

    [Fact]
    public void CrossSheetAndQuotedSheetRefs_AndSheetRenameAndDelete()
    {
        var wb = new SpreadsheetWorkbook("Summary");
        SpreadsheetSheet sales = wb.AddSheet("Sales 2026", switchTo: false);
        wb.SetCellInput(sales, new SpreadsheetAddress(0, 0), "100");
        wb.SetCellInput(sales, new SpreadsheetAddress(1, 0), "250");
        wb.SetCellInput(sales, new SpreadsheetAddress(2, 0), "150");

        wb.SetCellInput("Summary!A1", "=SUM('Sales 2026'!A1:A3)");
        wb.SetCellInput("Summary!A2", "='Sales 2026'!A2 * 2");
        Assert.Equal(500.0, wb.GetCellValue("Summary!A1").Number, 9);
        Assert.Equal(500.0, wb.GetCellValue("Summary!A2").Number, 9);

        // Editing Sales 2026!A2 propagates incrementally to Summary
        wb.SetCellInput(sales, new SpreadsheetAddress(1, 0), "300");
        Assert.Equal(550.0, wb.GetCellValue("Summary!A1").Number, 9);
        Assert.Equal(600.0, wb.GetCellValue("Summary!A2").Number, 9);

        // Renaming sheet rewrites cross-sheet formula references
        Assert.True(wb.RenameSheet(sales, "Q4Sales", out _));
        Assert.Equal("=SUM(Q4Sales!A1:A3)", wb.ActiveSheet.GetRawInput(0, 0));
        Assert.Equal(550.0, wb.GetCellValue("Summary!A1").Number, 9);

        // Deleting sheet turns references into #REF!
        Assert.True(wb.DeleteSheet(sales));
        Assert.Equal(SpreadsheetErrorKind.Ref, wb.GetCellValue("Summary!A1").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Ref, wb.GetCellValue("Summary!A2").Error.Kind);
    }

    [Fact]
    public void IncrementalRecalculation_OnlyUpdatesDirtyDependents()
    {
        var wb = new SpreadsheetWorkbook();
        wb.SetCellInput("A1", "10");
        wb.SetCellInput("A2", "=A1*2");
        wb.SetCellInput("A3", "=A2+5");

        wb.SetCellInput("Z1", "100");
        wb.SetCellInput("Z2", "=Z1+1");
        wb.SetCellInput("Z3", "=Z2*3");

        // Edit A1 -> only A2 and A3 recalculate (Z2, Z3 untouched!)
        wb.SetCellInput("A1", "20");
        Assert.Equal(45.0, wb.GetCellValue("A3").Number, 9);
        Assert.Equal(2, wb.LastRecalculatedCount);
        Assert.Contains(new SpreadsheetSheetCellRef("Sheet1", 1, 0), wb.LastRecalculatedCells);
        Assert.Contains(new SpreadsheetSheetCellRef("Sheet1", 2, 0), wb.LastRecalculatedCells);
        Assert.DoesNotContain(new SpreadsheetSheetCellRef("Sheet1", 1, 25), wb.LastRecalculatedCells);
    }

    [Fact]
    public void CircularReferenceDetection_Self_Indirect_CrossSheet_Recovery_AndErrors()
    {
        var wb = new SpreadsheetWorkbook("Sheet1");
        SpreadsheetSheet s2 = wb.AddSheet("Sheet2", switchTo: false);

        // Self-cycle
        wb.SetCellInput("A1", "=A1+1");
        Assert.Equal(SpreadsheetErrorKind.Circular, wb.GetCellValue("A1").Error.Kind);

        // 3-node cross-sheet cycle
        wb.SetCellInput("B1", "=C1+1");
        wb.SetCellInput("C1", "=Sheet2!A1+1");
        wb.SetCellInput(s2, new SpreadsheetAddress(0, 0), "=Sheet1!B1+1");
        wb.SetCellInput("D1", "=B1*2");
        wb.SetCellInput("E1", "=IFERROR(B1, 42)");

        Assert.Equal(SpreadsheetErrorKind.Circular, wb.GetCellValue("Sheet1!B1").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Circular, wb.GetCellValue("Sheet1!C1").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Circular, wb.GetCellValue("Sheet2!A1").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Circular, wb.GetCellValue("Sheet1!D1").Error.Kind);
        Assert.Equal(42.0, wb.GetCellValue("Sheet1!E1").Number, 9);

        // Break cycle -> recovers cleanly
        wb.SetCellInput(s2, new SpreadsheetAddress(0, 0), "10");
        Assert.Equal(12.0, wb.GetCellValue("Sheet1!B1").Number, 9);
        Assert.Equal(24.0, wb.GetCellValue("Sheet1!D1").Number, 9);
        Assert.Equal(12.0, wb.GetCellValue("Sheet1!E1").Number, 9);

        // Standard errors
        wb.SetCellInput("F1", "=1/0");
        wb.SetCellInput("F2", "=UNKNOWNFUNC(1)");
        wb.SetCellInput("F3", "=\"abc\"+1");
        wb.SetCellInput("F4", "=MissingSheet!A1");
        wb.SetCellInput("F5", "=SQRT(-1)");

        Assert.Equal(SpreadsheetErrorKind.Div0, wb.GetCellValue("F1").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Name, wb.GetCellValue("F2").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Value, wb.GetCellValue("F3").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Ref, wb.GetCellValue("F4").Error.Kind);
        Assert.Equal(SpreadsheetErrorKind.Num, wb.GetCellValue("F5").Error.Kind);
    }

    [Fact]
    public void DeepFormulaChain_EvaluatesWithoutStackOverflow()
    {
        var wb = new SpreadsheetWorkbook();
        wb.SetCellInput("A1", "1");
        for (int r = 1; r < 600; r++)
        {
            wb.SetCellInput(wb.ActiveSheet, new SpreadsheetAddress(r, 0), $"=A{r}+1", recordHistory: false);
        }
        wb.RecalculateAll();
        Assert.Equal(600.0, wb.ActiveSheet.GetValue(599, 0).Number, 9);
    }
}
