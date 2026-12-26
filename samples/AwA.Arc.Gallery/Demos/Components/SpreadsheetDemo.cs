using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Spreadsheet;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class SpreadsheetDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("spreadsheet", BuildSpec);

    private static SpreadsheetWorkbook CreateSampleWorkbook()
    {
        var wb = new SpreadsheetWorkbook("Q4 Budget");
        var sh = wb.ActiveSheet;
        sh.SetFreezePanes(1, 1);
        wb.SetCellInput("A1", "Category");
        wb.SetCellInput("B1", "Planned");
        wb.SetCellInput("C1", "Actual");
        wb.SetCellInput("D1", "Variance");
        wb.SetCellInput("A2", "R&D");
        wb.SetCellInput("B2", "12000");
        wb.SetCellInput("C2", "11400");
        wb.SetCellInput("D2", "=C2-B2");
        wb.SetCellInput("A3", "Marketing");
        wb.SetCellInput("B3", "8000");
        wb.SetCellInput("C3", "8500");
        wb.SetCellInput("D3", "=C3-B3");
        wb.SetCellInput("A4", "Cloud");
        wb.SetCellInput("B4", "6500");
        wb.SetCellInput("C4", "6200");
        wb.SetCellInput("D4", "=C4-B4");
        wb.SetCellInput("A5", "Total");
        wb.SetCellInput("B5", "=SUM(B2:B4)");
        wb.SetCellInput("C5", "=SUM(C2:C4)");
        wb.SetCellInput("D5", "=SUM(D2:D4)");
        wb.MergeCells(sh, new SpreadsheetRange(new SpreadsheetAddress(6, 0), new SpreadsheetAddress(6, 3)));
        wb.SetCellInput("A7", "Double-click any cell or edit formulas in the bar above.");
        wb.AddSheet("Assumptions", switchTo: false);
        return wb;
    }

    public static ComponentPageSpec BuildSpec()
    {
        ArcSpreadsheetControls.Register();
        return new(
            [
                new(
                    "Calculable multi-sheet workbook",
                    "Excel-compatible formula engine with dependency graph, cycle detection, frozen panes, merged cells, sheet tabs, undo/redo, and zero-dependency XLSX/CSV/JSON export.",
                    _ => new SpreadsheetPreview(),
                    """
                    using AwA.Arc.Spreadsheet;

                    ArcSpreadsheetControls.Register();
                    var wb = new SpreadsheetWorkbook("Q4 Budget");
                    wb.ActiveSheet.SetFreezePanes(1, 1);
                    wb.SetCellInput("A1", "Category");
                    wb.SetCellInput("B1", "Planned");
                    wb.SetCellInput("B2", "12000");
                    wb.SetCellInput("B3", "=SUM(B2:B2)");

                    new Spreadsheet { Workbook = wb, Height = 460f };
                    """,
                    IsHero: true),
            ],
            [
                new("Workbook", "SpreadsheetWorkbook?", "Internal", "External workbook model backing sheets, formulas, merges, and history."),
                new("ViewportWidth", "double", "Auto", "Optional explicit grid viewport width."),
                new("Height", "float", "—", "Control height in logical pixels."),
                new("AriaLabel", "string", "\"Spreadsheet\"", "Accessible label for the workbook region."),
            ]);
    }

    private sealed partial class SpreadsheetPreview : Component
    {
        private SpreadsheetWorkbook? _workbook;

        protected override Node Build() => new AwA.Arc.Spreadsheet.Spreadsheet
        {
            Class = "w-full",
            Workbook = _workbook ??= CreateSampleWorkbook(),
            Height = 460f,
        };
    }
}
