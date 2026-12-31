using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Spreadsheet;
using AwAUI;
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

    private static SpreadsheetWorkbook CreateValidationWorkbook()
    {
        var wb = new SpreadsheetWorkbook("Orders");
        SpreadsheetSheet orders = wb.ActiveSheet;
        orders.SetFreezePanes(1, 0);
        orders.SetColumnWidth(0, 112);
        orders.SetColumnWidth(1, 128);
        orders.SetColumnWidth(2, 118);
        orders.SetColumnWidth(3, 84);
        orders.SetColumnWidth(4, 96);
        orders.SetColumnWidth(5, 112);
        orders.SetColumnWidth(6, 116);

        SpreadsheetSheet options = wb.AddSheet("Options", switchTo: false);
        wb.SetCellInput(options, new SpreadsheetAddress(0, 0), "Departments", recordHistory: false);
        wb.SetCellInput(options, new SpreadsheetAddress(1, 0), "Engineering", recordHistory: false);
        wb.SetCellInput(options, new SpreadsheetAddress(2, 0), "Design", recordHistory: false);
        wb.SetCellInput(options, new SpreadsheetAddress(3, 0), "Operations", recordHistory: false);
        wb.SetCellInput(options, new SpreadsheetAddress(4, 0), "Finance", recordHistory: false);

        string[] headers = ["SKU (Len 3-10)", "Department", "Status", "Qty (1-50)", "Price (>=0)", "Target Date", "Total (<=5000)"];
        for (int c = 0; c < headers.Length; c++)
        {
            wb.SetCellInput(orders, new SpreadsheetAddress(0, c), headers[c], recordHistory: false);
        }
        wb.SetRangeStyle(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(0, 6)),
            s => s with { Bold = true, BackgroundColor = "#F1F5F9" },
            recordHistory: false);

        // Seed valid rows
        wb.SetCellInput(orders, new SpreadsheetAddress(1, 0), "ARC-101", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(1, 1), "Engineering", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(1, 2), "Approved", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(1, 3), "12", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(1, 4), "199.5", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(1, 5), "2026-06-15", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(1, 6), "=D2*E2", recordHistory: false);

        wb.SetCellInput(orders, new SpreadsheetAddress(2, 0), "ARC-204", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(2, 1), "Design", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(2, 2), "Pending", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(2, 3), "5", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(2, 4), "320", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(2, 5), "2026-09-01", recordHistory: false);
        wb.SetCellInput(orders, new SpreadsheetAddress(2, 6), "=D3*E3", recordHistory: false);

        // 1. TextLength (A2:A10): 3..10 chars, non-blank
        wb.AddDataValidation(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(1, 0), new SpreadsheetAddress(9, 0)),
            SpreadsheetDataValidation.TextLength(SpreadsheetDataValidationOperator.Between, 3, 10, allowBlank: false) with
            {
                ShowInputMessage = true,
                InputTitle = "SKU Code",
                InputMessage = "Enter a 3 to 10 character SKU code (blank not allowed).",
                ErrorTitle = "Invalid SKU",
                ErrorMessage = "SKU length must be between 3 and 10 characters and cannot be blank.",
            },
            recordHistory: false);

        // 2. List from cross-sheet range (B2:B10): =Options!A2:A5
        wb.AddDataValidation(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(1, 1), new SpreadsheetAddress(9, 1)),
            SpreadsheetDataValidation.ListFromRange("=Options!A2:A5", allowBlank: false) with
            {
                ShowInputMessage = true,
                InputTitle = "Department",
                InputMessage = "Pick a department from the Options!A2:A5 list.",
                ErrorTitle = "Unknown Department",
                ErrorMessage = "Department must match an entry in Options!A2:A5.",
            },
            recordHistory: false);

        // 3. List inline (C2:C10): Draft, Pending, Approved, Rejected
        wb.AddDataValidation(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(1, 2), new SpreadsheetAddress(9, 2)),
            SpreadsheetDataValidation.List(["Draft", "Pending", "Approved", "Rejected"]) with
            {
                ShowInputMessage = true,
                InputTitle = "Order Status",
                InputMessage = "Choose Draft, Pending, Approved, or Rejected.",
                ErrorTitle = "Invalid Status",
                ErrorMessage = "Status must be Draft, Pending, Approved, or Rejected.",
            },
            recordHistory: false);

        // 4. WholeNumber (D2:D10): integer between 1 and 50
        wb.AddDataValidation(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(1, 3), new SpreadsheetAddress(9, 3)),
            SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 50, allowBlank: false) with
            {
                ShowInputMessage = true,
                InputTitle = "Quantity",
                InputMessage = "Enter a whole number between 1 and 50.",
                ErrorTitle = "Invalid Quantity",
                ErrorMessage = "Quantity must be an integer between 1 and 50.",
            },
            recordHistory: false);

        // 5. Decimal (E2:E10): >= 0
        wb.AddDataValidation(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(1, 4), new SpreadsheetAddress(9, 4)),
            SpreadsheetDataValidation.Decimal(SpreadsheetDataValidationOperator.GreaterThanOrEqual, 0.0) with
            {
                ShowInputMessage = true,
                InputTitle = "Unit Price",
                InputMessage = "Enter a non-negative decimal price.",
                ErrorTitle = "Invalid Price",
                ErrorMessage = "Unit price must be 0 or greater.",
            },
            recordHistory: false);

        // 6. Date (F2:F10): within 2026
        wb.AddDataValidation(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(1, 5), new SpreadsheetAddress(9, 5)),
            SpreadsheetDataValidation.Date(
                SpreadsheetDataValidationOperator.Between,
                new DateTime(2026, 1, 1),
                new DateTime(2026, 12, 31)) with
            {
                ShowInputMessage = true,
                InputTitle = "Target Date",
                InputMessage = "Enter a 2026 date (YYYY-MM-DD).",
                ErrorTitle = "Date Out of Range",
                ErrorMessage = "Target date must fall between 2026-01-01 and 2026-12-31.",
            },
            recordHistory: false);

        // 7. CustomFormula (G2:G10): line total must stay <= 5000
        wb.AddDataValidation(
            orders,
            new SpreadsheetRange(new SpreadsheetAddress(1, 6), new SpreadsheetAddress(9, 6)),
            SpreadsheetDataValidation.CustomFormula("=G2<=5000") with
            {
                ShowInputMessage = true,
                InputTitle = "Budget Cap",
                InputMessage = "Computed or entered line total must not exceed 5,000.",
                ErrorTitle = "Over Budget",
                ErrorMessage = "Line total exceeds the 5,000 per-line approval cap.",
            },
            recordHistory: false);

        wb.History.Clear();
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
                new(
                    "Data validation rules",
                    "Attach List (inline or cross-sheet range), WholeNumber, Decimal, Date, TextLength, and CustomFormula rules with input prompts, in-cell dropdown pickers, Stop rejection across edits/paste/fill, undo/redo, and JSON/XLSX round-trip.",
                    _ => new SpreadsheetValidationPreview(),
                    """
                    var wb = new SpreadsheetWorkbook("Orders");
                    var sheet = wb.ActiveSheet;
                    wb.AddDataValidation(
                        sheet,
                        new SpreadsheetRange(new SpreadsheetAddress(1, 2), new SpreadsheetAddress(9, 2)),
                        SpreadsheetDataValidation.List(["Draft", "Pending", "Approved", "Rejected"]) with
                        {
                            ShowInputMessage = true,
                            InputTitle = "Order Status",
                            InputMessage = "Choose Draft, Pending, Approved, or Rejected.",
                            ErrorTitle = "Invalid Status",
                        });
                    wb.AddDataValidation(
                        sheet,
                        new SpreadsheetRange(new SpreadsheetAddress(1, 3), new SpreadsheetAddress(9, 3)),
                        SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 50, allowBlank: false));
                    """),
            ],
            [
                new("Workbook", "SpreadsheetWorkbook?", "Internal", "External workbook model backing sheets, formulas, merges, validations, and history."),
                new("OnValidationFailed", "Action<SpreadsheetDataValidationResult>?", "null", "Callback fired whenever a cell edit, paste, fill, or clear fails data validation."),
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

    private sealed partial class SpreadsheetValidationPreview : Component
    {
        private SpreadsheetWorkbook? _workbook;
        private readonly State<string> _feedback = new("Select any cell in rows 2-10 to inspect its prompt, open List dropdowns in columns B/C, or try an invalid edit.");

        private SpreadsheetWorkbook EnsureWorkbook() => _workbook ??= CreateValidationWorkbook();

        protected override Node Build()
        {
            SpreadsheetWorkbook wb = EnsureWorkbook();
            string feedback = _feedback.Value;

            var tryInvalidBtn = new AwAUI.UI.Button("Test invalid Qty (999)")
            {
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    bool ok = wb.TrySetCellInput(wb.Sheets[0], new SpreadsheetAddress(1, 3), "999", out SpreadsheetDataValidationResult res);
                    _feedback.Value = ok
                        ? "Accepted 999."
                        : $"Blocked D2=999 (preserved {wb.Sheets[0].GetRawInput(1, 3)}): {res.PrimaryViolation?.Message}";
                },
            };
            tryInvalidBtn.Attributes["type"] = "button";

            var tryValidBtn = new AwAUI.UI.Button("Apply valid Status (Approved)")
            {
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    wb.SetCellInput(wb.Sheets[0], new SpreadsheetAddress(2, 2), "Approved");
                    _feedback.Value = "Updated C3 to Approved (undoable via Ctrl+Z).";
                },
            };
            tryValidBtn.Attributes["type"] = "button";

            return new Div
            {
                Class = "flex w-full flex-col gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-2",
                                Children = [tryInvalidBtn, tryValidBtn],
                            },
                            new AwAUI.UI.Text(feedback)
                            {
                                Class = "text-xs text-secondary",
                            },
                        ],
                    },
                    new AwA.Arc.Spreadsheet.Spreadsheet
                    {
                        Class = "w-full",
                        Workbook = wb,
                        Height = 420f,
                        AriaLabel = "Data validation spreadsheet demo",
                        OnValidationFailed = res =>
                        {
                            if (res.PrimaryViolation is { } v)
                            {
                                _feedback.Value = $"Blocked {v.Address.ToA1()}: {v.Message}";
                            }
                        },
                    },
                ],
            };
        }
    }
}
