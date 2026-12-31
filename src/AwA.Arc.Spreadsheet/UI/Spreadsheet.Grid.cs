using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Spreadsheet;

public sealed partial class Spreadsheet
{
    // Descriptors are immutable after reconciliation. Keep only the current
    // window and compare rendered values, since cells can change in place.
    private readonly record struct CellAppearance(double Width, double Height, double? StickyLeft,
        bool FrozenEdge, bool Lines, bool Selected, bool Active, bool FillCorner, bool Locked,
        bool Error, bool Numeric, bool HasListTrigger, bool ListOpen, string Text, SpreadsheetCellStyle? Style);

    private sealed record CachedCell(CellAppearance Appearance, Div Node);

    private sealed record CachedRow(Div Node, double Height, bool Selected, double? Top, double Width, bool FrozenBand,
        int FrozenColumns, double LeftSpacer, double RightSpacer, bool HasOpenDropdown);

    private readonly record struct HeaderWindow(int Version, double DefaultWidth, int Columns, int Frozen,
        int First, int Last, int SelectionStart, int SelectionEnd);
    private HeaderWindow _headerWindow;
    private Node? _columnHeaders;

    private Dictionary<int, CachedRow> _visibleRows = new();
    private Dictionary<int, CachedRow> _nextRows = new();
    private SpreadsheetSheet? _cachedSheet;
    private Dictionary<SpreadsheetAddress, CachedCell> _visibleCells = new();
    private Dictionary<SpreadsheetAddress, CachedCell> _nextCells = new();

    private void ClearCellCache()
    {
        _visibleCells.Clear();
        _nextCells.Clear();
        _visibleRows.Clear();
        _nextRows.Clear();
        _columnHeaders = null;
        _cachedSheet = null;
    }

    private Node BuildGridViewport(
        SpreadsheetWorkbook wb,
        SpreadsheetSheet sheet,
        double scrollTop,
        double scrollLeft,
        double vpWidth,
        double gridHeight,
        bool editing,
        bool editingInBar,
        bool listDropdownOpen)
    {
        if (!ReferenceEquals(_cachedSheet, sheet))
        {
            ClearCellCache();
            _cachedSheet = sheet;
        }
        _nextCells.Clear();
        _nextRows.Clear();
        int rowCount = sheet.RowCount;
        int colCount = sheet.ColumnCount;
        int frozenRows = Math.Clamp(sheet.FrozenRows, 0, Math.Max(0, rowCount - 1));
        int frozenCols = Math.Clamp(sheet.FrozenColumns, 0, Math.Max(0, colCount - 1));

        double frozenColSumW = _colOffsets[frozenCols];
        double frozenRowSumH = _rowOffsets[frozenRows];
        var stickyColLeft = new double[frozenCols];
        for (int c = 0; c < frozenCols; c++) stickyColLeft[c] = RowHeaderWidth + _colOffsets[c];

        // Virtualized row window (excluding frozen rows)
        double scrollAreaH = Math.Max(1.0, gridHeight - ColumnHeaderHeight - frozenRowSumH);
        double scrollAreaW = Math.Max(1.0, vpWidth - RowHeaderWidth - frozenColSumW);

        int firstBodyRow = frozenRows;
        int lastBodyRow = rowCount - 1;
        if (frozenRows < rowCount)
        {
            double targetTop = _rowOffsets[frozenRows] + Math.Max(0.0, scrollTop);
            int visFirst = Math.Max(frozenRows, FindIndexAtOffset(_rowOffsets, rowCount, targetTop));
            int visLast = Math.Min(rowCount - 1, FindIndexAtOffset(_rowOffsets, rowCount, targetTop + scrollAreaH));
            firstBodyRow = Math.Max(frozenRows, visFirst - RowOverscan);
            lastBodyRow = Math.Min(rowCount - 1, visLast + RowOverscan);
        }

        // Virtualized column window (excluding frozen cols)
        int firstScrollCol = frozenCols;
        int lastScrollCol = colCount - 1;
        if (frozenCols < colCount)
        {
            double targetLeft = _colOffsets[frozenCols] + Math.Max(0.0, scrollLeft);
            int visFirstC = Math.Max(frozenCols, FindIndexAtOffset(_colOffsets, colCount, targetLeft));
            int visLastC = Math.Min(colCount - 1, FindIndexAtOffset(_colOffsets, colCount, targetLeft + scrollAreaW));
            firstScrollCol = Math.Max(frozenCols, visFirstC - ColOverscan);
            lastScrollCol = Math.Min(colCount - 1, visLastC + ColOverscan);
        }

        double leftSpacerW = frozenCols < colCount && firstScrollCol > frozenCols
            ? _colOffsets[firstScrollCol] - _colOffsets[frozenCols]
            : 0.0;
        double rightSpacerW = frozenCols < colCount && lastScrollCol < colCount - 1
            ? _colOffsets[colCount] - _colOffsets[lastScrollCol + 1]
            : 0.0;

        double totalW = RowHeaderWidth + _colOffsets[colCount];
        var selNorm = _selection.Range.Normalize();
        SpreadsheetAddress active = _selection.ActiveCell;

        var scrollChildren = new NodeList();

        // 1. Sticky Column Headers Row
        var headerWindow = new HeaderWindow(sheet.ColumnSizeVersion, sheet.DefaultColumnWidth, colCount, frozenCols,
            firstScrollCol, lastScrollCol, selNorm.MinColumn, selNorm.MaxColumn);
        if (_columnHeaders is null || _headerWindow != headerWindow)
        {
            _columnHeaders = BuildColumnHeaderRow(sheet, frozenCols, stickyColLeft, firstScrollCol, lastScrollCol,
                leftSpacerW, rightSpacerW, totalW, selNorm);
            _headerWindow = headerWindow;
        }
        scrollChildren.Add(_columnHeaders);

        // 2. Sticky Frozen Rows Band
        NodeList? frozenNodes = null;
        if (frozenRows > 0)
        {
            frozenNodes = new NodeList(frozenRows);
            for (int r = 0; r < frozenRows; r++)
            {
                frozenNodes.Add(BuildSheetRow(
                    wb, sheet, r, frozenCols, stickyColLeft, firstScrollCol, lastScrollCol,
                    leftSpacerW, rightSpacerW, totalW, selNorm, active, editing, editingInBar, listDropdownOpen,
                    topPx: null, isFrozenRow: true, isLastFrozenRow: r == frozenRows - 1));
            }
            var frozenBand = new Div
            {
                // Keep the row number above the scrolling row headers (z-25).
                Class = "sticky z-30 flex w-full flex-col bg-surface arc-ss-frozen-row-edge",
                Style = FormattableString.Invariant($"top: {ColumnHeaderHeight:0}px; min-width: {totalW:0.##}px;"),
                Children = frozenNodes,
            };
            frozenBand.Attributes["data-slot"] = "arc-spreadsheet-frozen-rows";
            scrollChildren.Add(frozenBand);
        }

        // 3. Virtualized Scrollable Body
        double bodyTopOffset = frozenRows < rowCount ? _rowOffsets[frozenRows] : 0.0;
        double bodyTotalH = Math.Max(0.0, _rowOffsets[rowCount] - bodyTopOffset);

        var bodyKids = new NodeList(Math.Max(0, lastBodyRow - firstBodyRow + 1));

        if (frozenRows < rowCount)
        {
            for (int r = firstBodyRow; r <= lastBodyRow; r++)
            {
                double rowTop = _rowOffsets[r] - bodyTopOffset;
                bodyKids.Add(BuildSheetRow(
                    wb, sheet, r, frozenCols, stickyColLeft, firstScrollCol, lastScrollCol,
                    leftSpacerW, rightSpacerW, totalW, selNorm, active, editing, editingInBar, listDropdownOpen,
                    topPx: rowTop, isFrozenRow: false, isLastFrozenRow: false));
            }

            // Anchors inside the materialized window already have a cell. Only
            // overlay spans that enter it from above or from the left.
            for (int m = 0; m < sheet.MergedRanges.Count; m++)
            {
                SpreadsheetMergeRange mr = sheet.MergedRanges[m];
                bool frozen = mr.StartRow < frozenRows;
                if (!frozen && (mr.EndRow < firstBodyRow || mr.StartRow > lastBodyRow)) continue;
                if (mr.StartColumn > lastScrollCol || (mr.EndColumn < firstScrollCol && mr.StartColumn >= frozenCols)) continue;
                bool columnRendered = mr.StartColumn < frozenCols || mr.StartColumn >= firstScrollCol;
                if ((frozen || mr.StartRow >= firstBodyRow) && columnRendered) continue;

                double anchorX = RowHeaderWidth + _colOffsets[mr.StartColumn];
                double anchorY = _rowOffsets[mr.StartRow] - (frozen ? 0 : bodyTopOffset);
                double mergedW = MergedWidth(mr);
                double mergedH = MergedHeight(mr);
                var overlayCell = BuildCellNode(
                    wb, sheet, mr.StartRow, mr.StartColumn, mergedW, mergedH, mr, selNorm, active,
                    editing, editingInBar, listDropdownOpen, stickyLeft: null, isLastFrozenCol: false, isOverlayAnchor: true);
                overlayCell.Style = (overlayCell.Style.Text ?? string.Empty) +
                    FormattableString.Invariant($" position: absolute; left: {anchorX:0.##}px; top: {anchorY:0.##}px; z-index: 5;");
                if (frozen) frozenNodes!.Add(overlayCell);
                else bodyKids.Add(overlayCell);
            }
        }

        var bodyDiv = new Div
        {
            Class = "relative w-full bg-surface",
            Style = FormattableString.Invariant($"height: {bodyTotalH:0.##}px; min-width: {totalW:0.##}px;"),
            OnPointerMove = e => HandleGridPointerMove(e, sheet, frozenRows, frozenCols),
            OnPointerUp = e => HandleGridPointerUp(e, wb, sheet),
            Children = bodyKids,
        };
        bodyDiv.Attributes["data-slot"] = "arc-spreadsheet-body";
        scrollChildren.Add(bodyDiv);

        int pageRows = (int)Math.Max(1, Math.Floor(scrollAreaH / Math.Max(18.0, sheet.DefaultRowHeight)));
        // Scroll the existing cells until only one spare row or column remains.
        // Using the measured axis offsets covers variable sizes and frozen panes.
        double minY = firstBodyRow > frozenRows ? _rowOffsets[firstBodyRow + 1] - frozenRowSumH : 0;
        double maxY = lastBodyRow < rowCount - 1 ? _rowOffsets[lastBodyRow] - frozenRowSumH - scrollAreaH : double.PositiveInfinity;
        double minX = firstScrollCol > frozenCols ? _colOffsets[firstScrollCol + 1] - frozenColSumW : 0;
        double maxX = lastScrollCol < colCount - 1 ? _colOffsets[lastScrollCol] - frozenColSumW - scrollAreaW : double.PositiveInfinity;
        var viewport = new Div
        {
            Ref = _viewportRef,
            TabIndex = 0,
            Class = "relative w-full overflow-auto outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant($"height: {gridHeight:0}px;"),
            OnScroll = e =>
            {
                SyncMeasuredViewportWidth();
                double nextY = Math.Max(0.0, e.Offset.Y);
                double nextX = Math.Max(0.0, e.Offset.X);
                if (nextY < minY || nextY > maxY || nextX < minX || nextX > maxX)
                    BumpRevision();
            },
            OnPointerMove = e => HandleAxisResizeMove(e, sheet),
            OnPointerUp = e => HandleGridPointerUp(e, wb, sheet),
            OnKeyDown = e => HandleGridKeyDown(e, wb, sheet, pageRows),
            Children = scrollChildren,
        };
        viewport.Attributes["role"] = "grid";
        viewport.Attributes["aria-label"] = sheet.Name;
        viewport.Attributes["aria-rowcount"] = rowCount.ToString(CultureInfo.InvariantCulture);
        viewport.Attributes["aria-colcount"] = colCount.ToString(CultureInfo.InvariantCulture);
        viewport.Attributes["data-slot"] = "arc-spreadsheet-grid";
        (_nextCells, _visibleCells) = (_visibleCells, _nextCells);
        _nextCells.Clear();
        (_nextRows, _visibleRows) = (_visibleRows, _nextRows);
        _nextRows.Clear();
        return viewport;
    }

    private Node BuildColumnHeaderRow(
        SpreadsheetSheet sheet,
        int frozenCols,
        double[] stickyColLeft,
        int firstScrollCol,
        int lastScrollCol,
        double leftSpacerW,
        double rightSpacerW,
        double totalW,
        SpreadsheetRange selNorm)
    {
        var kids = new NodeList();

        // Corner select-all button
        var corner = new Div
        {
            Class = "sticky left-0 z-40 flex shrink-0 items-center justify-center border-r border-b border-border bg-surface-muted text-[10px] text-muted cursor-pointer select-none hover:bg-surface-raised",
            Style = FormattableString.Invariant($"width: {RowHeaderWidth:0}px; height: {ColumnHeaderHeight:0}px;"),
            OnClick = _ =>
            {
                _selection.SelectAll(sheet);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
            },
        };
        corner.Attributes["role"] = "button";
        corner.Attributes["aria-label"] = "Select all cells";
        kids.Add(corner);

        // Frozen column headers
        for (int c = 0; c < frozenCols; c++)
        {
            kids.Add(BuildColumnHeaderCell(sheet, c, selNorm, stickyColLeft[c], isLastFrozenCol: c == frozenCols - 1));
        }

        if (leftSpacerW > 0.0)
        {
            kids.Add(HorizontalSpacer(leftSpacerW));
        }
        for (int c = firstScrollCol; c <= lastScrollCol; c++)
        {
            kids.Add(BuildColumnHeaderCell(sheet, c, selNorm, stickyLeft: null, isLastFrozenCol: false));
        }
        if (rightSpacerW > 0.0)
        {
            kids.Add(HorizontalSpacer(rightSpacerW));
        }

        var row = new Div
        {
            Class = "sticky top-0 z-40 flex w-full bg-surface-muted",
            Style = FormattableString.Invariant($"height: {ColumnHeaderHeight:0}px; min-width: {totalW:0.##}px;"),
            Children = kids,
        };
        row.Attributes["role"] = "row";
        row.Attributes["data-slot"] = "arc-spreadsheet-col-headers";
        return row;
    }

    private Node BuildColumnHeaderCell(SpreadsheetSheet sheet, int col, SpreadsheetRange selNorm, double? stickyLeft, bool isLastFrozenCol)
    {
        double w = sheet.GetColumnWidth(col);
        bool selected = col >= selNorm.MinColumn && col <= selNorm.MaxColumn;
        string letters = SpreadsheetAddress.ColumnToLetters(col);

        var resizeHandle = new Div
        {
            Class = "arc-ss-resize-col absolute right-0 top-0 bottom-0 w-1.5 hover:bg-accent/50",
            OnPointerDown = e => BeginColumnResize(e, sheet, col),
        };
        resizeHandle.Attributes["aria-hidden"] = "true";

        string bgCls = selected ? "bg-accent-subtle text-accent font-semibold" : "bg-surface-muted text-secondary font-medium";
        string stickyCls = stickyLeft.HasValue ? "sticky z-35 " : "relative ";
        string freezeEdge = isLastFrozenCol ? "arc-ss-frozen-col-edge " : string.Empty;
        string style = FormattableString.Invariant($"flex: 0 0 {w:0.##}px; width: {w:0.##}px; height: {ColumnHeaderHeight:0}px;") +
                       (stickyLeft.HasValue ? FormattableString.Invariant($" left: {stickyLeft.Value:0.##}px;") : string.Empty);

        var cell = new Div
        {
            Class = $"{stickyCls}{freezeEdge}flex shrink-0 items-center justify-center border-r border-b border-border text-[11px] select-none cursor-pointer hover:bg-surface-raised {bgCls}",
            Style = style,
            OnClick = _ =>
            {
                _selection.SelectRange(sheet, new SpreadsheetRange(new SpreadsheetAddress(0, col), new SpreadsheetAddress(sheet.RowCount - 1, col)));
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
            },
            Children = [new UIText(letters), resizeHandle],
        };
        cell.Attributes["role"] = "columnheader";
        cell.Attributes["aria-colindex"] = (col + 1).ToString(CultureInfo.InvariantCulture);
        return cell;
    }

    private Node BuildSheetRow(
        SpreadsheetWorkbook wb,
        SpreadsheetSheet sheet,
        int row,
        int frozenCols,
        double[] stickyColLeft,
        int firstScrollCol,
        int lastScrollCol,
        double leftSpacerW,
        double rightSpacerW,
        double totalW,
        SpreadsheetRange selNorm,
        SpreadsheetAddress active,
        bool editing,
        bool editingInBar,
        bool listDropdownOpen,
        double? topPx,
        bool isFrozenRow,
        bool isLastFrozenRow)
    {
        double h = sheet.GetRowHeight(row);
        bool rowSelected = row >= selNorm.MinRow && row <= selNorm.MaxRow;
        bool frozenBand = isFrozenRow && !isLastFrozenRow;
        bool rowHasOpenDropdown = listDropdownOpen && active.Row == row && !editing;
        _visibleRows.TryGetValue(row, out var cached);
        var kids = new NodeList(1 + frozenCols + Math.Max(0, lastScrollCol - firstScrollCol + 1)
            + (leftSpacerW > 0 ? 1 : 0) + (rightSpacerW > 0 ? 1 : 0));
        kids.Add(cached is not null && cached.Height == h && cached.Selected == rowSelected
            ? cached.Node.Children[0] : BuildRowHeader(sheet, row, h, rowSelected));

        void AddCol(int col, double? stickyLeft, bool lastFrozen)
        {
            SpreadsheetMergeRange? merge = sheet.GetMergedRangeAt(row, col);
            double cw = sheet.GetColumnWidth(col);
            if (merge.HasValue && !merge.Value.IsAnchor(row, col))
            {
                // Covered by merge: emit empty spacer slot so flex alignment stays exact
                var emptySlot = new Div
                {
                    Class = stickyLeft.HasValue ? "sticky shrink-0 pointer-events-none" : "shrink-0 pointer-events-none",
                    Style = FormattableString.Invariant($"flex: 0 0 {cw:0.##}px; width: {cw:0.##}px; height: {h:0.##}px;") +
                            (stickyLeft.HasValue ? FormattableString.Invariant($" left: {stickyLeft.Value:0.##}px;") : string.Empty),
                };
                emptySlot.Attributes["aria-hidden"] = "true";
                kids.Add(emptySlot);
                return;
            }

            kids.Add(BuildCellNode(
                wb, sheet, row, col, cw, h, merge, selNorm, active, editing, editingInBar, listDropdownOpen,
                stickyLeft, lastFrozen, isOverlayAnchor: false));
        }

        for (int c = 0; c < frozenCols; c++)
        {
            AddCol(c, stickyColLeft[c], c == frozenCols - 1);
        }

        if (leftSpacerW > 0.0)
        {
            kids.Add(cached is not null && cached.FrozenColumns == frozenCols && cached.LeftSpacer == leftSpacerW
                ? cached.Node.Children[1 + frozenCols] : HorizontalSpacer(leftSpacerW));
        }
        for (int c = firstScrollCol; c <= lastScrollCol; c++)
        {
            AddCol(c, stickyLeft: null, lastFrozen: false);
        }
        if (rightSpacerW > 0.0)
        {
            kids.Add(cached is not null && cached.RightSpacer == rightSpacerW
                ? cached.Node.Children[^1] : HorizontalSpacer(rightSpacerW));
        }

        // Compare the actual descriptors, including focus, fill handles and selection.
        // A new editor, merged range or changed cell prevents reusing the old row.
        if (cached is not null && cached.Top == topPx && cached.Width == totalW &&
            cached.FrozenBand == frozenBand && cached.HasOpenDropdown == rowHasOpenDropdown &&
            cached.Node.Children.Count == kids.Count)
        {
            var old = cached.Node.Children;
            int i = 0;
            while (i < kids.Count && ReferenceEquals(old[i], kids[i])) i++;
            if (i == kids.Count)
            {
                _nextRows.Add(row, cached);
                return cached.Node;
            }
        }

        string posCls = topPx.HasValue ? "absolute left-0 right-0 flex overflow-visible" : "relative flex w-full overflow-visible";
        if (rowHasOpenDropdown) posCls += " z-40";
        string style = topPx.HasValue
            ? FormattableString.Invariant($"top: {topPx.Value:0.##}px; height: {h:0.##}px; min-width: {totalW:0.##}px;")
            : FormattableString.Invariant($"height: {h:0.##}px; min-width: {totalW:0.##}px;");
        if (frozenBand)
        {
            style += " background-color: var(--arc-surface);";
        }

        var rowNode = new Div
        {
            IntKey = row,
            Class = posCls,
            Style = style,
            Children = kids,
        };
        rowNode.Attributes["role"] = "row";
        rowNode.Attributes["aria-rowindex"] = (row + 1).ToString(CultureInfo.InvariantCulture);
        _nextRows.Add(row, new CachedRow(rowNode, h, rowSelected, topPx, totalW, frozenBand,
            frozenCols, leftSpacerW, rightSpacerW, rowHasOpenDropdown));
        return rowNode;
    }

    private Div BuildRowHeader(SpreadsheetSheet sheet, int row, double h, bool rowSelected)
    {
        // Sticky Row Header
        var rowResize = new Div
        {
            Class = "arc-ss-resize-row absolute bottom-0 left-0 right-0 h-1 hover:bg-accent/50",
            OnPointerDown = e => BeginRowResize(e, sheet, row),
        };
        rowResize.Attributes["aria-hidden"] = "true";

        var rowHeader = new Div
        {
            Class = $"sticky left-0 z-25 flex shrink-0 items-center justify-center border-r border-b border-border text-[11px] tabular-nums select-none cursor-pointer hover:bg-surface-raised {(rowSelected ? "bg-accent-subtle text-accent font-semibold" : "bg-surface-muted text-secondary font-medium")}",
            Style = FormattableString.Invariant($"width: {RowHeaderWidth:0}px; height: {h:0.##}px;"),
            OnClick = _ =>
            {
                _selection.SelectRange(sheet, new SpreadsheetRange(new SpreadsheetAddress(row, 0), new SpreadsheetAddress(row, sheet.ColumnCount - 1)));
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
            },
            Children = [new UIText((row + 1).ToString(CultureInfo.InvariantCulture)), rowResize],
        };
        rowHeader.Attributes["role"] = "rowheader";
        rowHeader.Attributes["aria-rowindex"] = (row + 1).ToString(CultureInfo.InvariantCulture);
        return rowHeader;
    }

    private Div BuildCellNode(
        SpreadsheetWorkbook wb,
        SpreadsheetSheet sheet,
        int row,
        int col,
        double slotWidth,
        double slotHeight,
        SpreadsheetMergeRange? merge,
        SpreadsheetRange selNorm,
        SpreadsheetAddress active,
        bool editing,
        bool editingInBar,
        bool listDropdownOpen,
        double? stickyLeft,
        bool isLastFrozenCol,
        bool isOverlayAnchor)
    {
        var addr = new SpreadsheetAddress(row, col);
        SpreadsheetCell? cell = sheet.GetCell(addr);
        SpreadsheetCellStyle? st = cell?.Style;
        bool isActive = active.Row == row && active.Column == col;
        bool isInSelection = merge.HasValue ? merge.Value.Intersects(selNorm) : selNorm.Contains(row, col);
        bool isError = cell is { Value.IsError: true };
        bool isLocked = ReadOnly || sheet.IsCellReadOnly(row, col);
        bool showInlineEditor = isActive && editing && !editingInBar && !isLocked;
        SpreadsheetDataValidationEntry? listRule = isActive && !isLocked && !showInlineEditor
            ? sheet.GetPrimaryListValidation(addr)
            : null;
        bool hasListTrigger = listRule is not null;
        bool showListPopover = hasListTrigger && listDropdownOpen;

        double renderW = merge.HasValue ? MergedWidth(merge.Value) : slotWidth;
        double renderH = merge.HasValue ? MergedHeight(merge.Value) : slotHeight;
        bool isFillCorner = !editing && !isLocked && (merge.HasValue
            ? merge.Value.EndRow == selNorm.MaxRow && merge.Value.EndColumn == selNorm.MaxColumn
            : row == selNorm.MaxRow && col == selNorm.MaxColumn);

        string display = cell?.ToDisplayString(EffectiveCulture) ?? string.Empty;
        bool numeric = cell is { Value.IsNumeric: true };
        // Merged overlays are positioned by the caller. Never cache those
        // mutable descriptors or keep a live editor/open dropdown after it changes.
        bool cacheable = !merge.HasValue && !showInlineEditor && !showListPopover;
        var appearance = new CellAppearance(slotWidth, slotHeight, stickyLeft, isLastFrozenCol,
            sheet.GridLinesVisible, isInSelection, isActive, isFillCorner, isLocked,
            isError, numeric, hasListTrigger, showListPopover, display, st);
        if (cacheable && _visibleCells.TryGetValue(addr, out var cached) && cached.Appearance == appearance)
        {
            _nextCells.Add(addr, cached);
            return cached.Node;
        }

        SpreadsheetHorizontalAlign hAlign = st?.HorizontalAlign ?? SpreadsheetHorizontalAlign.General;
        if (hAlign == SpreadsheetHorizontalAlign.General)
        {
            hAlign = numeric ? SpreadsheetHorizontalAlign.Right : SpreadsheetHorizontalAlign.Left;
        }
        string justifyCls = hAlign switch
        {
            SpreadsheetHorizontalAlign.Center => "justify-center text-center",
            SpreadsheetHorizontalAlign.Right => "justify-end text-right",
            _ => "justify-start text-left",
        };
        string itemsCls = st?.VerticalAlign switch
        {
            SpreadsheetVerticalAlign.Top => "items-start",
            SpreadsheetVerticalAlign.Bottom => "items-end",
            _ => "items-center",
        };

        var styleParts = new System.Text.StringBuilder();
        if (!isOverlayAnchor)
        {
            styleParts.Append(CultureInfo.InvariantCulture, $"flex: 0 0 {slotWidth:0.##}px; width: {slotWidth:0.##}px; height: {slotHeight:0.##}px;");
            if (stickyLeft.HasValue)
            {
                styleParts.Append(CultureInfo.InvariantCulture, $" left: {stickyLeft.Value:0.##}px;");
            }
        }
        else
        {
            styleParts.Append(CultureInfo.InvariantCulture, $"width: {renderW:0.##}px; height: {renderH:0.##}px;");
        }

        if (st?.BackgroundColor is { } bg)
        {
            styleParts.Append($" background-color: {bg};");
        }
        if (st?.TextColor is { } fg)
        {
            styleParts.Append($" color: {fg};");
        }
        if (st?.FontSize is { } fz)
        {
            styleParts.Append(CultureInfo.InvariantCulture, $" font-size: {fz:0.#}px;");
        }

        string textCls = string.Empty;
        if (st?.Bold == true) textCls += " font-bold";
        if (st?.Italic == true) textCls += " italic";
        if (st?.Underline == true) textCls += " underline";
        if (st?.Strikethrough == true) textCls += " line-through";
        if (isError) textCls += " text-danger font-medium";

        string bgCls = isError
            ? "bg-danger-subtle/40"
            : (isInSelection && !isActive ? "bg-accent-subtle/60" : "bg-surface");
        string activeCls = isActive ? (showListPopover ? "arc-ss-cell-active z-50" : "arc-ss-cell-active z-10") : string.Empty;
        string borderCls = sheet.GridLinesVisible ? "border-r border-b border-border-subtle" : string.Empty;
        string frozenCls = stickyLeft.HasValue ? "sticky z-15" : "relative";
        string freezeEdge = isLastFrozenCol ? "arc-ss-frozen-col-edge" : string.Empty;

        var contentKids = new NodeList();
        if (showInlineEditor)
        {
            contentKids.Add(new SpreadsheetEditView { Content = () => BuildInlineEditor(addr) });
        }
        else if (hasListTrigger)
        {
            contentKids.Add(new UIText(display)
            {
                Class = $"flex-1 min-w-0 text-xs leading-tight {(st?.WrapText == true ? "whitespace-pre-wrap break-words" : "truncate")} tabular-nums{textCls}",
            });

            var triggerBtn = new UIButton
            {
                Class = "arc-ss-btn ml-1 inline-flex size-4 shrink-0 items-center justify-center rounded-control border border-border-subtle bg-surface-muted text-secondary hover:bg-accent-subtle hover:text-accent cursor-pointer",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = e =>
                {
                    e.StopPropagation();
                    _listDropdownOpen.Value = !_listDropdownOpen.Peek();
                },
                Children = [ArcSpreadsheetParts.Glyph(ArcIcons.ChevronDown, "size-2.5")],
            };
            triggerBtn.Attributes["type"] = "button";
            triggerBtn.Attributes["aria-label"] = $"Open list for {addr.ToA1()}";
            triggerBtn.Attributes["aria-expanded"] = showListPopover ? "true" : "false";
            triggerBtn.Attributes["data-slot"] = "arc-spreadsheet-list-trigger";
            contentKids.Add(triggerBtn);
        }
        else
        {
            contentKids.Add(new UIText(display)
            {
                Class = $"text-xs leading-tight {(st?.WrapText == true ? "whitespace-pre-wrap break-words" : "truncate")} tabular-nums{textCls}",
            });
        }

        if (isFillCorner)
        {
            var handle = new Div
            {
                Class = "arc-ss-fill-handle absolute -bottom-[3px] -right-[3px] size-2 bg-accent border border-surface z-20",
                OnPointerDown = e => BeginFillDrag(e, row, col),
            };
            handle.Attributes["aria-hidden"] = "true";
            handle.Attributes["data-slot"] = "arc-spreadsheet-fill-handle";
            contentKids.Add(handle);
        }

        Node outerContent;
        if (merge.HasValue && !isOverlayAnchor)
        {
            var spanBox = new Div
            {
                Class = $"absolute left-0 top-0 flex px-1.5 overflow-hidden {justifyCls} {itemsCls} {bgCls} {borderCls} {activeCls}",
                Style = FormattableString.Invariant($"width: {renderW:0.##}px; height: {renderH:0.##}px; z-index: {(isActive ? 12 : 4)};") +
                        (st?.BackgroundColor is { } mbg ? $" background-color: {mbg};" : string.Empty) +
                        (st?.TextColor is { } mfg ? $" color: {mfg};" : string.Empty),
                Children = contentKids,
            };
            outerContent = spanBox;
        }
        else
        {
            outerContent = new Div
            {
                Class = $"flex h-full w-full px-1.5 overflow-hidden {justifyCls} {itemsCls}",
                Children = contentKids,
            };
        }

        var cellChildren = new NodeList { outerContent };
        if (showListPopover && listRule is not null)
        {
            cellChildren.Add(BuildListDropdownPopover(wb, sheet, addr, listRule.Rule, display));
        }

        var cellDiv = new Div
        {
            Class = $"arc-ss-cell {frozenCls} {freezeEdge} shrink-0 overflow-visible {borderCls} {bgCls} {activeCls}",
            Style = styleParts.ToString(),
            OnPointerDown = e => HandleCellPointerDown(e, wb, sheet, row, col),
            OnPointerEnter = _ => HandleCellPointerEnter(sheet, row, col),
            Children = cellChildren,
        };
        cellDiv.Attributes["role"] = "gridcell";
        cellDiv.Attributes["data-slot"] = "arc-spreadsheet-cell";
        cellDiv.Attributes["data-address"] = addr.ToA1();
        cellDiv.Attributes["aria-rowindex"] = (row + 1).ToString(CultureInfo.InvariantCulture);
        cellDiv.Attributes["aria-colindex"] = (col + 1).ToString(CultureInfo.InvariantCulture);
        cellDiv.Attributes["aria-selected"] = isInSelection ? "true" : "false";
        if (isLocked) cellDiv.Attributes["aria-readonly"] = "true";
        if (merge.HasValue)
        {
            cellDiv.Attributes["aria-rowspan"] = merge.Value.RowSpan.ToString(CultureInfo.InvariantCulture);
            cellDiv.Attributes["aria-colspan"] = merge.Value.ColSpan.ToString(CultureInfo.InvariantCulture);
        }
        if (!isOverlayAnchor) cellDiv.IntKey = col;
        if (cacheable) _nextCells.Add(addr, new CachedCell(appearance, cellDiv));
        return cellDiv;
    }

    private Node BuildInlineEditor(SpreadsheetAddress addr)
    {
        var editor = new UIInput
        {
            Ref = _inlineEditorRef,
            Value = _editDraft.Value,
            Class = "h-full w-full min-w-0 bg-surface px-1.5 font-mono text-xs text-foreground outline-none",
            OnInput = e => _editDraft.Value = e.Value,
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    CommitEdit(moveDown: (e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) == 0);
                    _viewportRef.Current?.Focus();
                }
                else if (e.Key == "Tab")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    CommitEdit(moveRight: (e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) == 0,
                               moveLeft: (e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) != 0);
                    _viewportRef.Current?.Focus();
                }
                else if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    CancelEdit();
                    _viewportRef.Current?.Focus();
                }
            },
            OnBlur = _ => CommitEdit(),
        };
        editor.Attributes["aria-label"] = $"Edit {addr.ToA1()}";
        editor.Attributes["data-slot"] = "arc-spreadsheet-inline-editor";
        return editor;
    }

    private Node BuildListDropdownPopover(
        SpreadsheetWorkbook wb,
        SpreadsheetSheet sheet,
        SpreadsheetAddress addr,
        SpreadsheetDataValidation rule,
        string currentDisplay)
    {
        IReadOnlyList<string> options = wb.ResolveDataValidationListOptions(sheet, rule);
        var listKids = new NodeList(Math.Max(1, options.Count));
        if (options.Count == 0)
        {
            listKids.Add(new UIText("No options") { Class = "px-2 py-1 text-[11px] text-muted" });
        }
        else
        {
            for (int i = 0; i < options.Count; i++)
            {
                string opt = options[i];
                bool selected = string.Equals(opt, currentDisplay, StringComparison.OrdinalIgnoreCase);
                var item = new UIButton(opt)
                {
                    Class = selected
                        ? "flex h-6 w-full items-center rounded-control border-0 bg-accent-subtle px-2 text-left text-xs font-medium text-accent cursor-pointer"
                        : "flex h-6 w-full items-center rounded-control border-0 bg-transparent px-2 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        _listDropdownOpen.Value = false;
                        wb.TrySetCellInput(sheet, addr, opt, out SpreadsheetDataValidationResult validation);
                        if (validation.IsValid) _validationAlert.Value = null;
                        _viewportRef.Current?.Focus();
                    },
                };
                item.Attributes["type"] = "button";
                item.Attributes["role"] = "option";
                item.Attributes["aria-selected"] = selected ? "true" : "false";
                item.Attributes["data-slot"] = "arc-spreadsheet-list-option";
                listKids.Add(item);
            }
        }

        var popover = new Div
        {
            Class = "absolute left-0 top-full z-50 mt-0.5 flex min-w-[140px] max-h-[180px] flex-col gap-0.5 overflow-y-auto rounded-panel border border-border bg-surface p-1 shadow-floating",
            OnPointerDown = e => e.StopPropagation(),
            Children = listKids,
        };
        popover.Attributes["role"] = "listbox";
        popover.Attributes["aria-label"] = $"Allowed values for {addr.ToA1()}";
        popover.Attributes["data-slot"] = "arc-spreadsheet-list-dropdown";
        return popover;
    }

    private static Node HorizontalSpacer(double width)
    {
        var spacer = new Div
        {
            Class = "shrink-0 pointer-events-none",
            Style = FormattableString.Invariant($"flex: 0 0 {width:0.##}px; width: {width:0.##}px;"),
        };
        spacer.Attributes["aria-hidden"] = "true";
        return spacer;
    }
}
