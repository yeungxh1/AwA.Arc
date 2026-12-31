using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Spreadsheet.Tests;

[Collection("SpreadsheetTheme")]
public sealed class SpreadsheetViewportTests
{
    [Fact]
    public void ImportXlsx_RemovingCustomRowHeightResetsFollowingOffsets()
    {
        using var host = new SpreadsheetTestHost();
        var control = new Spreadsheet { Height = 420 };
        control.ActiveSheet.SetRowHeight(0, 100);
        host.Mount(control);

        Element Cell(string id) => Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == id));
        float RowStep() => Cell("A2").BoundingRect.Top - Cell("A1").BoundingRect.Top;
        Assert.Equal(100, RowStep(), 1);

        var fresh = new SpreadsheetWorkbook("New");
        fresh.SetCellInput("A1", "New");
        control.ImportXlsxBytes(SpreadsheetXlsx.ToBytes(fresh));
        host.Frame();

        Assert.Equal(26, control.ActiveSheet.GetRowHeight(0), 1);
        Assert.Equal(26, Cell("A1").BoundingRect.Height, 1);
        Assert.Equal(26, RowStep(), 1);
    }

    [Fact]
    public void ShiftRight_ExtendsBeyondMergedCellOnFirstPress()
    {
        var workbook = new SpreadsheetWorkbook();
        var sheet = workbook.ActiveSheet;
        workbook.MergeCells(sheet, new SpreadsheetRange(new(1, 1), new(1, 3)));
        var selection = new SpreadsheetSelection();
        selection.SelectCell(sheet, 1, 1);
        selection.Navigate(sheet, SpreadsheetNavKey.Right, extend: true);
        Assert.Equal("B2:E2", selection.Range.ToA1());
        selection.Navigate(sheet, SpreadsheetNavKey.Left, extend: true);
        Assert.Equal("B2:D2", selection.Range.ToA1());
        selection.Navigate(sheet, SpreadsheetNavKey.Left, extend: true);
        Assert.Equal("A2:D2", selection.Range.ToA1());
    }

    [Fact]
    public void FrozenRow_HorizontalScrollKeepsIntersectingMerge()
    {
        using var host = new SpreadsheetTestHost();
        var workbook = new SpreadsheetWorkbook();
        var sheet = workbook.ActiveSheet;
        sheet.ColumnCount = 100;
        sheet.SetFreezePanes(1, 1);
        workbook.MergeCells(sheet, new SpreadsheetRange(new(0, 1), new(0, 19)));
        workbook.SetCellInput("B1", "Header");
        host.Mount(new Spreadsheet { Workbook = workbook, Height = 480 });
        var grid = host.FindBySlot("arc-spreadsheet-grid")!;
        Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "B1"));

        grid.ScrollController.JumpTo(960, 0);
        host.Frame();
        Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "B1"));
    }

    [Fact]
    public void NameBox_RevealsTargetOnLargerSheet()
    {
        using var host = new SpreadsheetTestHost();
        var workbook = new SpreadsheetWorkbook();
        workbook.ActiveSheet.RowCount = 20;
        workbook.ActiveSheet.ColumnCount = 12;
        var sheet = workbook.AddSheet("Big", switchTo: false);
        sheet.RowCount = 1000;
        sheet.ColumnCount = 100;
        var control = new Spreadsheet { Workbook = workbook, Height = 420 };
        host.Mount(control);

        var name = Assert.IsType<InputElement>(host.FindBySlot("arc-spreadsheet-namebox"));
        name.Focus();
        host.Frame();
        name.SetSelectionRange(0, name.Value.Length);
        host.Root.Input.DispatchTextInput("Big!AZ900");
        host.Frame();
        host.PressKey(PhysicalKey.Enter, "Enter");

        Assert.Same(sheet, workbook.ActiveSheet);
        Assert.Equal("AZ900", control.Selection.ActiveCell.ToA1());
        Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "AZ900"));
    }
}
