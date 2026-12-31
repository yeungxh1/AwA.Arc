using System;

namespace AwA.Arc.Spreadsheet;

/// <summary>Navigation keys supported by <see cref="SpreadsheetSelection"/>.</summary>
public enum SpreadsheetNavKey
{
    Up,
    Down,
    Left,
    Right,
    Tab,
    ShiftTab,
    Enter,
    ShiftEnter,
    Home,
    End,
    PageUp,
    PageDown,
}

/// <summary>Tracks the active cell, selection anchor, and normalized selection range (merge-aware).</summary>
public sealed class SpreadsheetSelection
{
    public SpreadsheetAddress ActiveCell { get; private set; } = new(0, 0);
    public SpreadsheetAddress AnchorCell { get; private set; } = new(0, 0);
    public SpreadsheetRange Range { get; private set; } = new(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(0, 0));

    // Range is normalized, so its End is not the moving edge of a backwards selection.
    internal SpreadsheetAddress Extent { get; private set; }

    public void SelectCell(SpreadsheetSheet sheet, int row, int column)
    {
        int r = Math.Clamp(row, 0, sheet.RowCount - 1);
        int c = Math.Clamp(column, 0, sheet.ColumnCount - 1);
        SpreadsheetAddress anchor = sheet.ResolveAnchor(r, c);
        ActiveCell = anchor;
        AnchorCell = anchor;
        Extent = anchor;
        Range = sheet.ExpandToMerges(new SpreadsheetRange(anchor, anchor));
    }

    public void ExtendTo(SpreadsheetSheet sheet, int row, int column)
    {
        int r = Math.Clamp(row, 0, sheet.RowCount - 1);
        int c = Math.Clamp(column, 0, sheet.ColumnCount - 1);
        Extent = new SpreadsheetAddress(r, c);
        Range = sheet.ExpandToMerges(new SpreadsheetRange(AnchorCell, Extent));
    }

    public void SelectRange(SpreadsheetSheet sheet, SpreadsheetRange range)
    {
        SpreadsheetRange norm = range.Normalize();
        int minR = Math.Clamp(norm.MinRow, 0, sheet.RowCount - 1);
        int maxR = Math.Clamp(norm.MaxRow, 0, sheet.RowCount - 1);
        int minC = Math.Clamp(norm.MinColumn, 0, sheet.ColumnCount - 1);
        int maxC = Math.Clamp(norm.MaxColumn, 0, sheet.ColumnCount - 1);
        var clamped = sheet.ExpandToMerges(new SpreadsheetRange(new SpreadsheetAddress(minR, minC), new SpreadsheetAddress(maxR, maxC)));
        AnchorCell = sheet.ResolveAnchor(clamped.MinRow, clamped.MinColumn);
        ActiveCell = AnchorCell;
        Range = clamped;
        Extent = new SpreadsheetAddress(maxR, maxC);
    }

    public void SelectAll(SpreadsheetSheet sheet)
    {
        AnchorCell = new SpreadsheetAddress(0, 0);
        ActiveCell = new SpreadsheetAddress(0, 0);
        Range = new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(sheet.RowCount - 1, sheet.ColumnCount - 1));
        Extent = Range.End;
    }

    public void Clamp(SpreadsheetSheet sheet)
    {
        int r = Math.Clamp(ActiveCell.Row, 0, Math.Max(0, sheet.RowCount - 1));
        int c = Math.Clamp(ActiveCell.Column, 0, Math.Max(0, sheet.ColumnCount - 1));
        SpreadsheetAddress anchor = sheet.ResolveAnchor(r, c);
        ActiveCell = anchor;

        int ar = Math.Clamp(AnchorCell.Row, 0, Math.Max(0, sheet.RowCount - 1));
        int ac = Math.Clamp(AnchorCell.Column, 0, Math.Max(0, sheet.ColumnCount - 1));
        AnchorCell = sheet.ResolveAnchor(ar, ac);

        int minR = Math.Clamp(Range.MinRow, 0, Math.Max(0, sheet.RowCount - 1));
        int maxR = Math.Clamp(Range.MaxRow, 0, Math.Max(0, sheet.RowCount - 1));
        int minC = Math.Clamp(Range.MinColumn, 0, Math.Max(0, sheet.ColumnCount - 1));
        int maxC = Math.Clamp(Range.MaxColumn, 0, Math.Max(0, sheet.ColumnCount - 1));
        Extent = new SpreadsheetAddress(Math.Clamp(Extent.Row, minR, maxR), Math.Clamp(Extent.Column, minC, maxC));
        Range = sheet.ExpandToMerges(new SpreadsheetRange(new SpreadsheetAddress(minR, minC), new SpreadsheetAddress(maxR, maxC)));
    }

    public string FormatAddress(SpreadsheetSheet sheet)
    {
        SpreadsheetMergeRange? merge = sheet.GetMergedRangeAt(ActiveCell);
        if (Range.IsSingleCell || (merge.HasValue && Range.Equals(merge.Value.ToRange())))
        {
            return ActiveCell.ToA1();
        }
        return Range.ToA1();
    }

    public void Navigate(SpreadsheetSheet sheet, SpreadsheetNavKey key, bool extend = false, bool ctrl = false, int pageSize = 15)
    {
        int maxRow = sheet.RowCount - 1;
        int maxCol = sheet.ColumnCount - 1;
        SpreadsheetAddress cur = extend ? Extent : ActiveCell;
        // Move past the entire merge at the moving edge, including on reverse selections.
        SpreadsheetMergeRange? merge = sheet.GetMergedRangeAt(cur);

        int nextRow = cur.Row;
        int nextCol = cur.Column;

        switch (key)
        {
            case SpreadsheetNavKey.Up:
                if (ctrl) nextRow = 0;
                else nextRow = Math.Max(0, (merge?.StartRow ?? cur.Row) - 1);
                break;

            case SpreadsheetNavKey.Down:
            case SpreadsheetNavKey.Enter:
                if (ctrl && key == SpreadsheetNavKey.Down) nextRow = maxRow;
                else nextRow = Math.Min(maxRow, (merge?.EndRow ?? cur.Row) + 1);
                break;

            case SpreadsheetNavKey.ShiftEnter:
                nextRow = Math.Max(0, (merge?.StartRow ?? cur.Row) - 1);
                break;

            case SpreadsheetNavKey.Left:
            case SpreadsheetNavKey.ShiftTab:
                if (ctrl && key == SpreadsheetNavKey.Left) nextCol = 0;
                else nextCol = Math.Max(0, (merge?.StartColumn ?? cur.Column) - 1);
                break;

            case SpreadsheetNavKey.Right:
            case SpreadsheetNavKey.Tab:
                if (ctrl && key == SpreadsheetNavKey.Right) nextCol = maxCol;
                else nextCol = Math.Min(maxCol, (merge?.EndColumn ?? cur.Column) + 1);
                break;

            case SpreadsheetNavKey.Home:
                nextCol = 0;
                if (ctrl) nextRow = 0;
                break;

            case SpreadsheetNavKey.End:
                SpreadsheetRange? used = sheet.GetUsedRange();
                if (ctrl)
                {
                    nextRow = used?.MaxRow ?? 0;
                    nextCol = used?.MaxColumn ?? 0;
                }
                else
                {
                    nextCol = used?.MaxColumn ?? Math.Min(maxCol, cur.Column);
                }
                break;

            case SpreadsheetNavKey.PageUp:
                nextRow = Math.Max(0, cur.Row - Math.Max(1, pageSize));
                break;

            case SpreadsheetNavKey.PageDown:
                nextRow = Math.Min(maxRow, cur.Row + Math.Max(1, pageSize));
                break;
        }

        if (extend && key is SpreadsheetNavKey.Up or SpreadsheetNavKey.Down or SpreadsheetNavKey.Left or SpreadsheetNavKey.Right or SpreadsheetNavKey.Home or SpreadsheetNavKey.End or SpreadsheetNavKey.PageUp or SpreadsheetNavKey.PageDown)
        {
            ExtendTo(sheet, nextRow, nextCol);
        }
        else
        {
            SelectCell(sheet, nextRow, nextCol);
        }
    }
}
