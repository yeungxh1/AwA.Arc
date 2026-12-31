using AwA.Arc.Spreadsheet;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Spreadsheet.Tests;

[Collection("SpreadsheetTheme")]
public sealed class SpreadsheetUiTests
{
    private static SpreadsheetWorkbook CreateDemoWorkbook()
    {
        var wb = new SpreadsheetWorkbook("Q4 Budget");
        SpreadsheetSheet sh = wb.ActiveSheet;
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
        wb.SetCellInput("A4", "Total");
        wb.SetCellInput("B4", "=SUM(B2:B3)");
        wb.SetCellInput("C4", "=SUM(C2:C3)");
        wb.SetCellInput("D4", "=SUM(D2:D3)");
        wb.MergeCells(sh, new SpreadsheetRange(new SpreadsheetAddress(5, 0), new SpreadsheetAddress(6, 2)));
        wb.SetCellInput("A6", "Merged Note");
        wb.AddSheet("Assumptions", switchTo: false);
        return wb;
    }

    [Fact]
    public void Spreadsheet_ReusesToolbarCommandsAgainstTheCurrentSelection()
    {
        using var host = new SpreadsheetTestHost();
        var wb = CreateDemoWorkbook();
        var grid = new Spreadsheet { Workbook = wb, ViewportWidth = 920, Height = 480 };
        host.Mount(grid);
        Element Cell(string id) => Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == id));
        Element Bold() => Assert.Single(host.FindAll(e => e.GetAttribute("aria-label")?.StartsWith("Bold (") == true));
        host.Click(Cell("B2"));
        host.Click(Cell("C2"));
        host.Click(Bold());
        Assert.Null(wb.ActiveSheet.GetStyle(1, 1));
        Assert.True(wb.ActiveSheet.GetStyle(1, 2)?.Bold);
        Assert.Equal("true", Bold().GetAttribute("aria-pressed"));
        host.Click(Cell("B2"));
        Assert.Null(Bold().GetAttribute("aria-pressed"));
        host.Click(Cell("C2"));
        grid.Undo();
        host.Frame();
        Assert.Null(Bold().GetAttribute("aria-pressed"));
        grid.Redo();
        host.Frame();
        Assert.Equal("true", Bold().GetAttribute("aria-pressed"));
        host.Click(Cell("A6"));
        Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Unmerge cells"));
    }

    [Fact]
    public void Spreadsheet_PreservesAMergeWhenItsAnchorLeavesEitherAxis()
    {
        using var host = new SpreadsheetTestHost();
        var wb = new SpreadsheetWorkbook("Merge");
        var sheet = wb.ActiveSheet;
        sheet.RowCount = 100_000;
        sheet.ColumnCount = 100;
        sheet.SetColumnWidth(3, 180);
        sheet.SetColumnWidth(12, 125);
        sheet.SetRowHeight(5, 42);
        sheet.SetRowHeight(14, 30);
        wb.MergeCells(sheet, new SpreadsheetRange(new SpreadsheetAddress(1, 1), new SpreadsheetAddress(19, 15)));
        wb.SetCellInput("B2", "Large merge");
        host.Mount(new Spreadsheet { Workbook = wb, ViewportWidth = 920, Height = 480 });
        var grid = host.FindBySlot("arc-spreadsheet-grid")!;
        foreach (var (x, y) in new[] { (960, 0), (960, 320), (0, 320), (0, 0) })
        {
            grid.ScrollController.JumpTo(x, y);
            host.Frame();
            var anchor = Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "B2"));
            Assert.Equal("Large merge", anchor.TextContent);
            Assert.Equal("15", anchor.GetAttribute("aria-colspan"));
            Assert.Equal("19", anchor.GetAttribute("aria-rowspan"));
            if (x == 0 && y == 0) continue;
            Assert.Equal(13 * sheet.DefaultColumnWidth + 180 + 125, anchor.BoundingRect.Width, 1);
            Assert.Equal(17 * sheet.DefaultRowHeight + 42 + 30, anchor.BoundingRect.Height, 1);
        }
    }

    [Fact]
    public void Spreadsheet_RefreshesAxisSizesAndDependentRowsWithoutRecreatingTheSheet()
    {
        using var host = new SpreadsheetTestHost();
        var wb = CreateDemoWorkbook();
        var sheet = wb.ActiveSheet;
        sheet.RowCount = 100_000;
        sheet.ColumnCount = 1_000;
        host.Mount(new Spreadsheet { Workbook = wb, Height = 480 });
        Element Cell(string id) => Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == id));
        var initial = Cell("B2").BoundingRect;
        sheet.SetColumnWidth(1, 150);
        sheet.SetRowHeight(1, 44);
        host.Click(Cell("C3"));
        var resized = Cell("B2").BoundingRect;
        Assert.Equal(150, resized.Width, 1);
        Assert.Equal(44, resized.Height, 1);
        wb.SetCellInput("B2", "12384");
        host.Frame();
        Assert.Equal("-984", Cell("D2").TextContent);
        Assert.Equal("20384", Cell("B4").TextContent);
        Assert.Equal(resized, Cell("B2").BoundingRect);
        sheet.SetColumnWidth(1, sheet.DefaultColumnWidth);
        sheet.SetRowHeight(1, sheet.DefaultRowHeight);
        host.Click(Cell("A1"));
        Assert.Equal(initial, Cell("B2").BoundingRect);
        sheet.DefaultColumnWidth += 6;
        sheet.DefaultRowHeight += 3;
        host.Click(Cell("B3"));
        Assert.Equal(initial.Width + 6, Cell("B2").BoundingRect.Width, 1);
        Assert.Equal(initial.Height + 3, Cell("B2").BoundingRect.Height, 1);
        wb.SwitchSheet(wb.Sheets[1].Id);
        host.Frame();
        Assert.Equal(initial.Width, Cell("B2").BoundingRect.Width, 1);
        wb.SwitchSheet(sheet.Id);
        host.Frame();
        Assert.Equal("20384", Cell("B4").TextContent);
        Assert.Equal(initial.Width + 6, Cell("B2").BoundingRect.Width, 1);
    }

    [Fact]
    public void Spreadsheet_RefreshesChangedCellsAndSelectionWhileReusingTheWindow()
    {
        using var host = new SpreadsheetTestHost();
        var wb = CreateDemoWorkbook();
        var grid = new Spreadsheet { Workbook = wb, Height = 480 };
        host.Mount(grid);
        Element Cell(string id) => Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == id));
        var b2 = Cell("B2");
        host.Click(b2);
        Assert.Equal("true", b2.GetAttribute("aria-selected"));
        wb.SetCellInput("B2", "12500");
        host.Frame();
        Assert.Equal("-1100", Cell("D2").TextContent);
        Assert.Same(b2, Cell("B2"));
        // Direct changes do not bump Workbook.Version.
        wb.ActiveSheet.GetCell(1, 1)!.ReadOnly = true;
        wb.ActiveSheet.GridLinesVisible = false;
        host.Click(Cell("C3"));
        Assert.Equal("false", b2.GetAttribute("aria-selected"));
        Assert.Equal("true", b2.GetAttribute("aria-readonly"));
        Assert.Equal("true", Cell("C3").GetAttribute("aria-selected"));
        Assert.Equal("Merged Note", Cell("A6").TextContent);
        wb.SwitchSheet(wb.Sheets[1].Id);
        host.Frame();
        Assert.Equal("", Cell("B2").TextContent);
        Assert.Null(Cell("B2").GetAttribute("aria-readonly"));
        wb.SwitchSheet(wb.Sheets[0].Id);
        host.Frame();
        Assert.Equal("12500", Cell("B2").TextContent);
        Assert.Equal("true", Cell("B2").GetAttribute("aria-readonly"));
    }

    [Fact]
    public void Spreadsheet_NameBoxRevealsAMergeAndReverseSelectionFollowsTheMovingEdge()
    {
        using var host = new SpreadsheetTestHost();
        var workbook = new SpreadsheetWorkbook("Range");
        var sheet = workbook.ActiveSheet;
        sheet.RowCount = 200;
        sheet.ColumnCount = 60;
        sheet.SetFreezePanes(1, 1);
        workbook.MergeCells(sheet, new SpreadsheetRange(new SpreadsheetAddress(90, 32), new SpreadsheetAddress(91, 34)));
        var control = new Spreadsheet { Workbook = workbook, Height = 420 };
        host.Mount(control);
        var grid = host.FindBySlot("arc-spreadsheet-grid")!;
        var name = Assert.IsType<InputElement>(host.FindBySlot("arc-spreadsheet-namebox"));
        name.Focus();
        host.Frame();
        name.SetSelectionRange(0, name.Value.Length);
        host.Root.Input.DispatchTextInput("AH92");
        host.Frame();
        host.PressKey(PhysicalKey.Enter, "Enter");
        Assert.Equal(new SpreadsheetAddress(90, 32), control.Selection.ActiveCell);
        Assert.Same(grid, host.Root.FocusManager.FocusedElement);
        var cell = Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "AG91"));
        Assert.True(cell.BoundingRect.Right <= grid.BoundingRect.Right + 1);
        Assert.True(cell.BoundingRect.Bottom <= grid.BoundingRect.Bottom + 1);
        host.PressKey(PhysicalKey.PageUp, "PageUp", KeyModifiers.Shift);
        int first = control.Selection.Range.MinRow;
        double y = grid.ScrollController.OffsetY;
        host.PressKey(PhysicalKey.PageUp, "PageUp", KeyModifiers.Shift);
        Assert.True(control.Selection.Range.MinRow < first);
        Assert.Equal(91, control.Selection.Range.MaxRow);
        Assert.True(grid.ScrollController.OffsetY < y);
        host.PressKey(PhysicalKey.F2, "F2");
        Assert.Same(host.FindBySlot("arc-spreadsheet-inline-editor"), host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void Spreadsheet_KeyboardJumpsKeepTheActiveCellVisibleAndEditable()
    {
        using var host = new SpreadsheetTestHost();
        var workbook = new SpreadsheetWorkbook("Jump");
        var sheet = workbook.ActiveSheet;
        sheet.RowCount = 200;
        sheet.ColumnCount = 60;
        sheet.SetFreezePanes(1, 1);
        sheet.SetColumnWidth(7, 170);
        sheet.SetRowHeight(11, 56);
        var control = new Spreadsheet { Workbook = workbook, Height = 420 };
        host.Mount(control);
        var grid = host.FindBySlot("arc-spreadsheet-grid")!;
        grid.Focus();
        host.PressKey(PhysicalKey.PageDown, "PageDown");
        host.PressKey(PhysicalKey.PageDown, "PageDown");
        host.PressKey(PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Control);
        var active = control.Selection.ActiveCell;
        Assert.Equal(59, active.Column);
        Assert.True(grid.ScrollController.OffsetY > 0);
        Assert.True(grid.ScrollController.OffsetX > 0);
        var cell = Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == active.ToA1()));
        Assert.True(cell.BoundingRect.Right <= grid.BoundingRect.Right + 1);
        Assert.True(cell.BoundingRect.Bottom <= grid.BoundingRect.Bottom + 1);
        host.PressKey(PhysicalKey.F2, "F2");
        var editor = Assert.IsType<InputElement>(host.FindBySlot("arc-spreadsheet-inline-editor"));
        Assert.Same(editor, host.Root.FocusManager.FocusedElement);
        Assert.True(editor.GetBoundingClientRect().Right <= cell.GetBoundingClientRect().Right);
        Assert.True(editor.GetBoundingClientRect().Width > 0);
        var name = host.FindBySlot("arc-spreadsheet-namebox")!;
        Assert.True(name.BoundingRect.Width <= 80);
        host.Root.Input.DispatchTextInput("67");
        host.Frame();
        host.PressKey(PhysicalKey.Enter, "Enter");
        Assert.Equal("67", sheet.GetRawInput(active.Row, active.Column));
        host.PressKey(PhysicalKey.Home, "Home", KeyModifiers.Control);
        Assert.Equal(new SpreadsheetAddress(0, 0), control.Selection.ActiveCell);
        Assert.Equal(0, grid.ScrollController.OffsetX);
        Assert.Equal(0, grid.ScrollController.OffsetY);
    }

    [Fact]
    public void Spreadsheet_FrozenRowNumberStaysAboveTheScrollingRowNumbers()
    {
        using var host = new SpreadsheetTestHost();
        var workbook = CreateDemoWorkbook();
        host.Mount(new Spreadsheet { Workbook = workbook, Height = 420 });
        var grid = host.FindBySlot("arc-spreadsheet-grid")!;
        grid.ScrollController.JumpTo(210, 516);
        host.Frame();
        var header = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "rowheader" &&
            e.GetAttribute("aria-rowindex") == "1"));
        var hit = host.Pipeline.HitTest(header.GetBoundingClientRect().Center);
        while (hit is not null && hit.GetAttribute("role") != "rowheader") hit = hit.Parent;
        Assert.Same(header, hit);
    }

    [Fact]
    public void ScrollingUsesOverscanAndRepositionsCellsAfterLargeJumps()
    {
        using var host = new SpreadsheetTestHost();
        var workbook = new SpreadsheetWorkbook("Scroll");
        var sheet = workbook.ActiveSheet;
        sheet.RowCount = 200;
        sheet.ColumnCount = 60;
        sheet.SetFreezePanes(1, 1);
        host.Mount(new Spreadsheet { Workbook = workbook, ViewportWidth = 920, Height = 480 });
        var grid = host.FindBySlot("arc-spreadsheet-grid")!;
        string?[] Cells() => host.FindAllBySlot("arc-spreadsheet-cell")
            .Select(cell => cell.GetAttribute("data-address")).ToArray();

        var initial = Cells();
        grid.ScrollController.JumpTo(0, 2 * sheet.DefaultRowHeight);
        host.Frame();
        Assert.True(grid.ScrollController.OffsetY > 0);
        Assert.Equal(initial, Cells());

        grid.ScrollController.JumpTo(5 * sheet.DefaultColumnWidth, 25 * sheet.DefaultRowHeight);
        host.Frame();
        var moved = Cells();
        Assert.Contains("A1", moved);
        Assert.Contains("A27", moved);
        Assert.Contains("G27", moved);
        Assert.DoesNotContain("B2", moved);

        grid.ScrollController.JumpTo(0, 0);
        host.Frame();
        Assert.Equal(initial, Cells());
    }

    [Fact]
    public void Spreadsheet_MountsWithZeroDiagnostics_AndRendersNonBlankBitmap()
    {
        using var host = new SpreadsheetTestHost(1280, 720);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var sheetControl = new Spreadsheet
        {
            Workbook = CreateDemoWorkbook(),
            ViewportWidth = 1200,
            Height = 520f,
        };
        host.Mount(sheetControl);

        Assert.Empty(diagnostics);
        Assert.NotNull(host.FindBySlot("arc-spreadsheet"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-toolbar"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-formulabar"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-namebox"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-formula-input"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-grid"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-frozen-rows"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-sheettabs"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-statusbar"));

        // Verify merged cell ARIA attributes
        Element? mergedCell = host.FindAllBySlot("arc-spreadsheet-cell")
            .FirstOrDefault(e => e.GetAttribute("data-address") == "A6");
        Assert.NotNull(mergedCell);
        Assert.Equal("2", mergedCell!.GetAttribute("aria-rowspan"));
        Assert.Equal("3", mergedCell.GetAttribute("aria-colspan"));

        // Verify sheet tabs ARIA
        List<Element> tabs = host.FindAll(e => e.GetAttribute("role") == "tab");
        Assert.Equal(2, tabs.Count);
        Assert.Equal("true", tabs[0].GetAttribute("aria-selected"));
        Assert.Equal("false", tabs[1].GetAttribute("aria-selected"));

        using Bitmap bmp = host.RenderBitmap(Color.White);
        int nonWhite = SpreadsheetTestHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(nonWhite > 5000, $"Expected rich rendered spreadsheet pixels, got {nonWhite}.");
    }

    [Fact]
    public void Spreadsheet_InlineEditTakesFocusAndReturnsItToTheGridOnEnter()
    {
        using var host = new SpreadsheetTestHost();
        var wb = CreateDemoWorkbook();
        var ctrl = new Spreadsheet { Workbook = wb, Height = 480f };
        host.Mount(ctrl);
        var cell = Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "B2"));
        host.Click(cell);
        host.Click(cell);
        var editor = Assert.IsType<InputElement>(host.FindBySlot("arc-spreadsheet-inline-editor"));
        Assert.Same(editor, host.Root.FocusManager.FocusedElement);
        host.PressKey(PhysicalKey.KeyA, "a", ArcPlatformShortcuts.PrimaryModifier());
        var formula = Assert.IsType<InputElement>(host.FindBySlot("arc-spreadsheet-formula-input"));
        foreach (char c in "12384")
        {
            host.Root.Input.DispatchTextInput(c.ToString());
            host.Frame();
            Assert.Same(editor, host.Root.FocusManager.FocusedElement);
            Assert.Equal(editor.Value, formula.Value);
        }
        host.PressKey(PhysicalKey.Enter, "Enter");
        Assert.False(ctrl.IsEditing);
        Assert.Equal("12384", wb.ActiveSheet.GetRawInput(1, 1));
        Assert.Equal(new SpreadsheetAddress(2, 1), ctrl.Selection.ActiveCell);
        Assert.Same(host.FindBySlot("arc-spreadsheet-grid"), host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void Spreadsheet_EditingByTyping_AppendsTextAndHandlesTabAndEscape()
    {
        using var host = new SpreadsheetTestHost();
        var wb = CreateDemoWorkbook();
        var ctrl = new Spreadsheet { Workbook = wb, Height = 480f };
        host.Mount(ctrl);
        var grid = host.FindBySlot("arc-spreadsheet-grid");
        Assert.NotNull(grid);
        grid.Focus();
        host.PressKey(PhysicalKey.KeyQ, "q");
        host.Root.Input.DispatchTextInput("ty");
        host.Frame();
        host.PressKey(PhysicalKey.Tab, "Tab");
        Assert.Equal("qty", wb.ActiveSheet.GetRawInput(0, 0));
        Assert.Equal(new SpreadsheetAddress(0, 1), ctrl.Selection.ActiveCell);
        Assert.Same(grid, host.Root.FocusManager.FocusedElement);

        host.PressKey(PhysicalKey.F2, "F2");
        host.Root.Input.DispatchTextInput("discard");
        host.Frame();
        host.PressKey(PhysicalKey.Escape, "Escape");
        Assert.Equal("Planned", wb.ActiveSheet.GetRawInput(0, 1));
        Assert.False(ctrl.IsEditing);
        Assert.Same(grid, host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void Spreadsheet_KeyboardNavigation_Editing_CopyPaste_FillDown_UndoRedo()
    {
        using var host = new SpreadsheetTestHost(1280, 720);
        var wb = new SpreadsheetWorkbook();
        wb.SetCellInput("A1", "10");
        wb.SetCellInput("B1", "=A1*3");
        wb.SetCellInput("A2", "20");

        var ctrl = new Spreadsheet
        {
            Workbook = wb,
            ViewportWidth = 1000,
            Height = 480f,
        };
        host.Mount(ctrl);

        SpreadsheetSheet sh = wb.ActiveSheet;
        Element? grid = host.FindBySlot("arc-spreadsheet-grid");
        Assert.NotNull(grid);
        grid!.Focus();
        host.Frame();

        host.PressKey(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(new SpreadsheetAddress(0, 1), ctrl.Selection.ActiveCell);

        // Select B1:B2 via Shift+ArrowDown and Fill Down (Ctrl+D)
        host.PressKey(PhysicalKey.ArrowDown, "ArrowDown", KeyModifiers.Shift);
        Assert.Equal(new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(1, 1)), ctrl.Selection.Range);

        host.PressKey(PhysicalKey.KeyD, "d", KeyModifiers.Control);
        Assert.Equal("=A2*3", sh.GetRawInput(1, 1));
        Assert.Equal(60.0, sh.GetValue(1, 1).Number, 9);

        // Undo Ctrl+Z
        host.PressKey(PhysicalKey.KeyZ, "z", KeyModifiers.Control);
        Assert.Equal(string.Empty, sh.GetRawInput(1, 1));

        // Redo Ctrl+Y
        host.PressKey(PhysicalKey.KeyY, "y", KeyModifiers.Control);
        Assert.Equal(60.0, sh.GetValue(1, 1).Number, 9);

        // F2 inline edit
        host.PressKey(PhysicalKey.F2, "F2");
        Assert.True(ctrl.IsEditing);
        ctrl.CancelEdit();
        Assert.False(ctrl.IsEditing);

        // Copy & Paste shifts formula references
        ctrl.Selection.SelectCell(sh, 0, 1);
        ctrl.Copy();
        ctrl.Selection.SelectCell(sh, 1, 2);
        ctrl.Paste();
        Assert.Equal("=B2*3", sh.GetRawInput(1, 2));
        Assert.Equal(180.0, sh.GetValue(1, 2).Number, 9);

        // Toggle Freeze via imperative action & verify frozen quadrant mounts
        ctrl.Selection.SelectCell(sh, 2, 1);
        ctrl.ToggleFreezeAtActive();
        host.Frame();
        Assert.Equal(2, sh.FrozenRows);
        Assert.Equal(1, sh.FrozenColumns);
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-frozen-rows"));
    }

    [Fact]
    public void Spreadsheet_ClickingSheetTabSwitchesSheet_AndExportHooksFire()
    {
        using var host = new SpreadsheetTestHost(1280, 720);
        var wb = CreateDemoWorkbook();
        byte[]? exportedXlsx = null;
        string? exportedCsv = null;
        var ctrl = new Spreadsheet
        {
            Workbook = wb,
            ViewportWidth = 1000,
            OnExportXlsx = b => exportedXlsx = b,
            OnExportCsv = c => exportedCsv = c,
        };
        host.Mount(ctrl);

        List<Element> tabs = host.FindAll(e => e.GetAttribute("role") == "tab");
        Assert.Equal(2, tabs.Count);
        host.Click(tabs[1]);
        Assert.Equal(1, wb.ActiveSheetIndex);
        Assert.Equal("Assumptions", wb.ActiveSheet.Name);

        byte[] xlsx = ctrl.ExportXlsxBytes();
        Assert.NotNull(exportedXlsx);
        Assert.Equal(xlsx.Length, exportedXlsx!.Length);

        string csv = ctrl.ExportCsv();
        Assert.NotNull(exportedCsv);
        Assert.Equal(csv, exportedCsv);
    }
}
