using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIImage = AwAUI.UI.Image;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private double GutterWidth => ShowCheckboxes || ShowRowNumbers ? 52.0 : 0.0;

    private double DetailToggleWidth => HasMasterDetail ? 28.0 : 0.0;

    private double LeadingGutterWidth => GutterWidth + DetailToggleWidth;

    private Node BuildViewport(
        DataGridStore store,
        DataGridView view,
        DataGridViewportLayout layout,
        List<DataGridSort> sorts,
        Dictionary<string, DataGridFilter> filters,
        bool filterRowOpen,
        DataGridFilterRowMode filterRowMode,
        Dictionary<string, double> colWidths,
        HashSet<string> wrapOverrides,
        Dictionary<string, DataGridPinSide> pinOverrides,
        HashSet<string> collapsedGroups,
        HashSet<string> flashedKeys,
        HashSet<string> expandedDetails,
        Dictionary<string, string>? errorByCell,
        DataGridConditionalFormatEngine condEngine,
        string? searchQuery,
        string? findQuery,
        double viewHeight,
        double vpWidth)
    {
        IReadOnlyList<DataGridColumn> visibleCols = view.VisibleColumns;
        double gutterW = GutterWidth;
        double detailW = DetailToggleWidth;
        double leadingW = gutterW + detailW;
        double totalW = leadingW + layout.TotalContentWidth;

        // Precompute sticky left & right offsets for pinned columns
        int leftPinCount = view.LeftPinnedColumns.Count;
        int rightPinCount = view.RightPinnedColumns.Count;
        int rightPinStart = visibleCols.Count - rightPinCount;

        var stickyLeft = new double[visibleCols.Count];
        var stickyRight = new double[visibleCols.Count];
        Array.Fill(stickyLeft, -1.0);
        Array.Fill(stickyRight, -1.0);

        double leftCursor = leadingW;
        for (int c = 0; c < leftPinCount; c++)
        {
            stickyLeft[c] = leftCursor;
            leftCursor += layout.ColumnWidths[c];
        }

        double rightCursor = 0.0;
        for (int c = visibleCols.Count - 1; c >= rightPinStart; c--)
        {
            stickyRight[c] = rightCursor;
            rightCursor += layout.ColumnWidths[c];
        }

        // Compute horizontal virtualization window for center scrollable columns (preserving sticky pinned columns!)
        double availForCols = double.IsFinite(vpWidth) ? Math.Max(1.0, vpWidth - leadingW) : double.PositiveInfinity;
        var centerWin = layout.ComputeCenterWindow(leftPinCount, rightPinCount, _scrollLeft.Peek(), availForCols, overscanColumns: 2);
        _lastCenterWindow = centerWin;
        int visCenterStart = leftPinCount + centerWin.FirstCenterOffset;
        int visCenterEnd = centerWin.LastCenterOffset >= centerWin.FirstCenterOffset
            ? leftPinCount + centerWin.LastCenterOffset
            : leftPinCount - 1;

        // Precompute cell merge spans for any column with MergeSameValue or MergePredicate
        Dictionary<string, DataGridCellMergeSpan[]>? mergeMaps = null;
        for (int c = 0; c < visibleCols.Count; c++)
        {
            DataGridColumn col = visibleCols[c];
            if (col.MergeSameValue || col.MergePredicate is not null)
            {
                DataGridCellMergeSpan[]? spans = DataGridCellMerge.ComputeForColumn(store, view, col);
                if (spans is not null)
                {
                    mergeMaps ??= new Dictionary<string, DataGridCellMergeSpan[]>(StringComparer.Ordinal);
                    mergeMaps[col.Key] = spans;
                }
            }
        }

        var scrollKids = new NodeList();

        // 1. Sticky Banded Headers + Column Header Row + Optional Filter Row
        scrollKids.Add(BuildHeaderSection(
            store, view, layout, sorts, filters, filterRowOpen, filterRowMode,
            gutterW, detailW, leadingW, totalW, stickyLeft, stickyRight, leftPinCount, rightPinStart,
            visCenterStart, visCenterEnd, centerWin.LeftSpacerWidth, centerWin.RightSpacerWidth));

        // 2. Pinned Top Rows band
        if (view.TopPinnedRows.Count > 0)
        {
            var topNodes = new NodeList(view.TopPinnedRows.Count);
            for (int i = 0; i < view.TopPinnedRows.Count; i++)
            {
                topNodes.Add(BuildDataRow(
                    store, view, view.TopPinnedRows[i], displayRowIndex: i, rowNumber: i + 1, bodyLineIdx: -1,
                    layout, gutterW, detailW, stickyLeft, stickyRight, leftPinCount, rightPinStart,
                    visCenterStart, visCenterEnd, centerWin.LeftSpacerWidth, centerWin.RightSpacerWidth,
                    flashedKeys, wrapOverrides, expandedDetails, errorByCell, mergeMaps, condEngine,
                    searchQuery, findQuery, topPx: null, rowHeightPx: layout.RowHeight, isPinnedBand: true));
            }
            var topBand = new Div
            {
                Class = "sticky top-[36px] z-20 flex w-full flex-col border-b-2 border-border bg-surface",
                Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
                Children = topNodes,
            };
            topBand.Attributes["data-slot"] = "arc-datagrid-pinned-top";
            scrollKids.Add(topBand);
        }

        // 3. Virtualized Scrollable Body
        scrollKids.Add(BuildVirtualizedBody(
            store, view, layout, gutterW, detailW, leadingW, totalW, stickyLeft, stickyRight,
            leftPinCount, rightPinStart, visCenterStart, visCenterEnd, centerWin.LeftSpacerWidth, centerWin.RightSpacerWidth,
            collapsedGroups, flashedKeys, wrapOverrides, expandedDetails, errorByCell, mergeMaps, condEngine,
            searchQuery, findQuery));

        // 4. Pinned Bottom Rows band
        if (view.BottomPinnedRows.Count > 0)
        {
            int bottomStartDisplayIdx = view.DisplayRows.Count - view.BottomPinnedRows.Count;
            var bottomNodes = new NodeList(view.BottomPinnedRows.Count);
            for (int i = 0; i < view.BottomPinnedRows.Count; i++)
            {
                bottomNodes.Add(BuildDataRow(
                    store, view, view.BottomPinnedRows[i], displayRowIndex: bottomStartDisplayIdx + i,
                    rowNumber: bottomStartDisplayIdx + i + 1, bodyLineIdx: -1,
                    layout, gutterW, detailW, stickyLeft, stickyRight, leftPinCount, rightPinStart,
                    visCenterStart, visCenterEnd, centerWin.LeftSpacerWidth, centerWin.RightSpacerWidth,
                    flashedKeys, wrapOverrides, expandedDetails, errorByCell, mergeMaps, condEngine,
                    searchQuery, findQuery, topPx: null, rowHeightPx: layout.RowHeight, isPinnedBand: true));
            }
            var bottomBand = new Div
            {
                Class = "sticky bottom-[36px] z-20 flex w-full flex-col border-t-2 border-border bg-surface",
                Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
                Children = bottomNodes,
            };
            bottomBand.Attributes["data-slot"] = "arc-datagrid-pinned-bottom";
            scrollKids.Add(bottomBand);
        }

        // 5. Sticky Totals Footer Row
        if (ShowTotals && view.FilteredRows.Count > 0)
        {
            scrollKids.Add(BuildTotalsRow(
                view, layout, gutterW, detailW, totalW, stickyLeft, stickyRight,
                leftPinCount, rightPinStart, visCenterStart, visCenterEnd, centerWin.LeftSpacerWidth, centerWin.RightSpacerWidth));
        }

        string viewportStyle = FormattableString.Invariant($"max-height: {viewHeight:0}px;");

        var viewport = new Div
        {
            Key = "__dg-viewport",
            Ref = _viewportRef,
            TabIndex = 0,
            Class = "relative w-full overflow-auto outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
            Style = viewportStyle,
            OnScroll = e =>
            {
                SyncMeasuredViewportWidth();
                // Vertical virtualization rebuild only when approaching overscan edge
                double rowH = layout.RowHeight;
                if (rowH > 0.0 && view.BodyLines.Count > 0)
                {
                    double bufferPx = rowH * 2.0;
                    double renderedTop = layout.RowTop(layout.FirstVisibleRow);
                    double renderedBottom = layout.RowTop(layout.LastVisibleRow) + layout.RowHeightAt(layout.LastVisibleRow);
                    bool nearTop = layout.FirstVisibleRow > 0 && e.Offset.Y < renderedTop + bufferPx;
                    bool nearBottom = layout.LastVisibleRow < view.BodyLines.Count - 1 && (e.Offset.Y + viewHeight) > renderedBottom - bufferPx;
                    if (nearTop || nearBottom || Math.Abs(e.Offset.Y - _scrollTop.Peek()) > viewHeight * 0.5)
                    {
                        _scrollTop.Value = e.Offset.Y;
                    }
                }

                // Horizontal column virtualization rebuild when approaching rendered center-column window edge
                if (double.IsFinite(availForCols) && view.CenterColumns.Count > 0)
                {
                    double curX = _scrollLeft.Peek();
                    double nextX = Math.Max(0.0, e.Offset.X);
                    if (Math.Abs(nextX - curX) >= 48.0 ||
                        (centerWin.LeftSpacerWidth > 0 && nextX < centerWin.LeftSpacerWidth + 60.0) ||
                        (centerWin.RightSpacerWidth > 0 && nextX + availForCols > (layout.TotalContentWidth - centerWin.RightSpacerWidth - 60.0)))
                    {
                        _scrollLeft.Value = (float)nextX;
                    }
                }
            },
            OnPointerUp = e => EndPointerInteractions(e, store, view),
            OnKeyDown = e => HandleGridKeyDown(e, store, view, (int)Math.Max(1, Math.Floor(viewHeight / layout.RowHeight))),
            Children = scrollKids,
        };
        viewport.Attributes["role"] = "grid";
        viewport.Attributes["aria-rowcount"] = view.DisplayRows.Count.ToString(CultureInfo.InvariantCulture);
        viewport.Attributes["aria-colcount"] = visibleCols.Count.ToString(CultureInfo.InvariantCulture);
        return viewport;
    }

    private void AppendVisibleColumnRange(
        int leftPinCount,
        int rightPinStart,
        int totalCols,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW,
        NodeList target,
        Func<int, Node> buildCol)
    {
        for (int c = 0; c < leftPinCount; c++)
        {
            target.Add(buildCol(c));
        }
        if (leftSpacerW > 0.0)
        {
            var spacer = new Div
            {
                Key = "__dg-hspacer-l",
                Class = "shrink-0 pointer-events-none",
                Style = FormattableString.Invariant($"flex: 0 0 {leftSpacerW:0.##}px; width: {leftSpacerW:0.##}px;"),
            };
            spacer.Attributes["aria-hidden"] = "true";
            target.Add(spacer);
        }
        for (int c = visCenterStart; c <= visCenterEnd && c < rightPinStart; c++)
        {
            target.Add(buildCol(c));
        }
        if (rightSpacerW > 0.0)
        {
            var spacer = new Div
            {
                Key = "__dg-hspacer-r",
                Class = "shrink-0 pointer-events-none",
                Style = FormattableString.Invariant($"flex: 0 0 {rightSpacerW:0.##}px; width: {rightSpacerW:0.##}px;"),
            };
            spacer.Attributes["aria-hidden"] = "true";
            target.Add(spacer);
        }
        for (int c = rightPinStart; c < totalCols; c++)
        {
            target.Add(buildCol(c));
        }
    }

    private Node BuildHeaderSection(
        DataGridStore store,
        DataGridView view,
        DataGridViewportLayout layout,
        List<DataGridSort> sorts,
        Dictionary<string, DataGridFilter> filters,
        bool filterRowOpen,
        DataGridFilterRowMode filterRowMode,
        double gutterW,
        double detailW,
        double leadingW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW)
    {
        IReadOnlyList<DataGridColumn> visibleCols = view.VisibleColumns;
        var headerSectionKids = new NodeList();

        // 0. Optional banded / multi-level column header rows
        if (BuildBandHeaderRows(view, layout, leadingW, totalW, visCenterStart, visCenterEnd, leftPinCount, rightPinStart, leftSpacerW, rightSpacerW) is { Count: > 0 } bandRows)
        {
            for (int i = 0; i < bandRows.Count; i++) headerSectionKids.Add(bandRows[i]);
        }

        // 1. Main column header row
        var headerCells = new NodeList(visibleCols.Count + 2);
        if (gutterW > 0)
        {
            int checkedInView = 0;
            for (int i = 0; i < view.FilteredRows.Count; i++)
            {
                if (_selection.SelectedRowIds.Contains(view.FilteredRows[i].Id)) checkedInView++;
            }
            bool allChecked = view.FilteredRows.Count > 0 && checkedInView >= view.FilteredRows.Count;
            bool indeterminate = checkedInView > 0 && checkedInView < view.FilteredRows.Count;

            var gutterHeadKids = new NodeList();
            if (ShowCheckboxes)
            {
                gutterHeadKids.Add(new Div
                {
                    Class = "inline-flex items-center justify-center",
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = e => e.StopPropagation(),
                    Children =
                    [
                        new Checkbox
                        {
                            Checked = allChecked,
                            Indeterminate = indeterminate,
                            CheckedChanged = check => ToggleSelectAllRows(view, check),
                        },
                    ],
                });
            }
            else
            {
                gutterHeadKids.Add(new Span("#") { Class = "text-[11px] font-medium text-muted" });
            }

            headerCells.Add(new Div
            {
                Class = "sticky left-0 z-30 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface-muted/85 cursor-pointer",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                OnClick = _ =>
                {
                    _selection.SelectAll(view.DisplayRows.Count, visibleCols.Count);
                    OnSelectionChanged?.Invoke(_selection);
                    BumpRevision();
                },
                Children = gutterHeadKids,
            });
        }
        if (detailW > 0)
        {
            headerCells.Add(new Div
            {
                Class = "sticky z-30 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface-muted/85",
                Style = FormattableString.Invariant($"flex: 0 0 {detailW:0}px; width: {detailW:0}px; left: {gutterW:0}px;"),
            });
        }

        string? openFilterCol = _openFilterColKey.Peek();
        string? dragCol = _draggingHeaderColKey.Peek();
        string? dropTarget = _dropTargetHeaderColKey.Peek();

        AppendVisibleColumnRange(leftPinCount, rightPinStart, visibleCols.Count, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW, headerCells, c =>
        {
            int colIdx = c;
            DataGridColumn col = visibleCols[c];
            double colW = layout.ColumnWidths[c];

            int sortIndex = -1;
            DataGridSortDirection sortDir = DataGridSortDirection.None;
            for (int s = 0; s < sorts.Count; s++)
            {
                if (string.Equals(sorts[s].Key, col.Key, StringComparison.Ordinal))
                {
                    sortIndex = s;
                    sortDir = sorts[s].Direction;
                    break;
                }
            }

            var motion = ArcThemeManager.Peek().MotionLevel;
            bool isSorted = sortDir != DataGridSortDirection.None;
            bool sortDesc = sortDir == DataGridSortDirection.Descending;
            bool isFiltered = filters.ContainsKey(col.Key);
            bool isDropTarget = string.Equals(dropTarget, col.Key, StringComparison.Ordinal) && !string.Equals(dragCol, col.Key, StringComparison.Ordinal);

            var titleKids = new NodeList(4);
            var headerLabel = new UIText(col.Header)
            {
                Class = ArcDataGridParts.Cn("truncate text-xs font-semibold", isSorted ? "text-foreground" : "text-secondary"),
            };

            if (col.Sortable)
            {
                string deg = sortDesc ? "180deg" : "0deg";
                string scale = isSorted ? "1" : "0.8";
                string glyphStyle = motion == ArcMotionLevel.Off
                    ? $"transform: rotate({deg}) scale({scale});"
                    : motion == ArcMotionLevel.Reduced
                        ? $"transform: rotate({deg}) scale({scale}); transition: opacity 120ms ease;"
                        : $"transform: rotate({deg}) scale({scale}); transition: transform 467ms var(--ease-arc-snappy), opacity 160ms var(--ease-arc-standard);";

                var sortGlyph = new Span
                {
                    Key = "__dg-sort-glyph",
                    Class = ArcDataGridParts.Cn(
                        "inline-flex size-3.5 shrink-0 items-center justify-center pointer-events-none",
                        isSorted ? "opacity-100 text-foreground" : "opacity-0 text-muted group-hover/hdr:opacity-35"),
                    Style = glyphStyle,
                    Children = [ArcDataGridParts.Glyph(ArcIcons.ArrowUp, "size-3 shrink-0 pointer-events-none")],
                };
                sortGlyph.Attributes["aria-hidden"] = "true";
                sortGlyph.Attributes["data-slot"] = "arc-datagrid-sort-icon";
                sortGlyph.Attributes["data-direction"] = !isSorted ? "none" : (sortDesc ? "desc" : "asc");

                if (col.EffectiveAlign == DataGridAlign.Right)
                {
                    if (isSorted && sorts.Count > 1)
                    {
                        titleKids.Add(new Span((sortIndex + 1).ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "text-[10px] font-semibold text-accent tabular-nums",
                        });
                    }
                    titleKids.Add(sortGlyph);
                    titleKids.Add(headerLabel);
                }
                else
                {
                    titleKids.Add(headerLabel);
                    titleKids.Add(sortGlyph);
                    if (isSorted && sorts.Count > 1)
                    {
                        titleKids.Add(new Span((sortIndex + 1).ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "text-[10px] font-semibold text-accent tabular-nums",
                        });
                    }
                }
            }
            else
            {
                titleKids.Add(headerLabel);
            }

            var headerBtn = new UIButton
            {
                Class = ArcDataGridParts.Cn(
                    "group/hdr flex h-full flex-1 min-w-0 items-center gap-1 border-0 bg-transparent px-2.5 cursor-pointer outline-none",
                    AlignClass(col.EffectiveAlign)),
                OnPointerDown = e => HandleHeaderPointerDown(e, store, view, col, colIdx),
                OnPointerUp = e => HandleHeaderPointerUp(e, store, view, col, colIdx),
                Children = titleKids,
            };
            headerBtn.Attributes["type"] = "button";

            var cellKids = new NodeList { headerBtn };

            // Header filter popup trigger icon + anchored portal popover
            if (col.Filterable)
            {
                bool isFilterPopupOpen = string.Equals(openFilterCol, col.Key, StringComparison.Ordinal);
                var fltBtn = new UIButton
                {
                    Class = ArcDataGridParts.Cn(
                        "mr-1.5 inline-flex size-5 shrink-0 items-center justify-center rounded-[4px] border-0 cursor-pointer",
                        isFiltered || isFilterPopupOpen
                            ? "bg-accent-subtle text-accent"
                            : "bg-transparent text-muted/60 hover:bg-surface-muted hover:text-foreground"),
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = e => e.StopPropagation(),
                    Children = [ArcDataGridParts.Glyph(ArcIcons.Filter, "size-3 pointer-events-none")],
                };
                fltBtn.Attributes["type"] = "button";
                fltBtn.Attributes["aria-label"] = "Filter " + col.Header;
                fltBtn.Attributes["data-slot"] = "arc-datagrid-header-filter-btn";
                cellKids.Add(BuildAnchoredPopover(
                    key: "hflt-" + col.Key,
                    open: isFilterPopupOpen,
                    onOpenChange: open =>
                    {
                        if (open)
                        {
                            OpenHeaderFilterPopup(col, filters, forceOpen: true);
                        }
                        else if (string.Equals(_openFilterColKey.Peek(), col.Key, StringComparison.Ordinal))
                        {
                            CloseHeaderFilterPopup();
                        }
                    },
                    trigger: fltBtn,
                    contentItemsFactory: () => BuildHeaderFilterPopupItems(store, col, filters),
                    contentClass: "z-50 flex w-[268px] max-w-[calc(100vw-16px)] flex-col gap-2 rounded-panel border border-border bg-surface-raised p-2.5 shadow-floating outline-none",
                    side: Side.Bottom,
                    align: PopperAlign.Start,
                    contentSlot: "arc-datagrid-filter-popup",
                    contentRole: "dialog",
                    contentAriaLabel: "Filter options for " + col.Header));
            }

            // Resize handle
            var resizeHandle = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 w-1.5 cursor-col-resize hover:bg-accent/60 transition-colors",
                OnPointerDown = e => BeginColumnResize(e, colIdx, colW, visibleCols, stickyLeft, stickyRight),
                OnPointerMove = e => MoveColumnResize(e, col),
                OnPointerUp = e => EndColumnResize(e),
                OnPointerCancel = e => EndColumnResize(e),
            };
            resizeHandle.Attributes["data-slot"] = "arc-datagrid-resize-handle";
            cellKids.Add(resizeHandle);

            var cell = new Div
            {
                Key = "hdr-" + col.Key,
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: true),
                    "flex h-9 shrink-0 items-center border-r border-border-subtle/60 select-none",
                    isDropTarget ? "border-l-2 border-l-accent" : null),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                OnPointerMove = e => HandleHeaderPointerMove(e, col),
                OnPointerLeave = _ =>
                {
                    if (_dropTargetHeaderColKey.Peek() == col.Key) _dropTargetHeaderColKey.Value = null;
                },
                Children = cellKids,
            };
            cell.Attributes["role"] = "columnheader";
            cell.Attributes["data-col-key"] = col.Key;
            return cell;
        });

        headerSectionKids.Add(new Div
        {
            Class = "flex w-full items-stretch border-b border-border bg-surface-muted/85",
            Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
            Children = headerCells,
        });

        // 2. Typed filter row
        if (filterRowOpen)
        {
            headerSectionKids.Add(BuildTypedFilterRow(
                view, layout, filters, filterRowMode, gutterW, detailW, totalW,
                stickyLeft, stickyRight, leftPinCount, rightPinStart,
                visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW));
        }

        var stickyHeader = new Div
        {
            Class = "sticky top-0 z-30 flex w-full flex-col",
            Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
            Children = headerSectionKids,
        };
        stickyHeader.Attributes["data-slot"] = "arc-datagrid-header";
        return stickyHeader;
    }

    private List<Node>? BuildBandHeaderRows(
        DataGridView view,
        DataGridViewportLayout layout,
        double leadingW,
        double totalW,
        int visCenterStart,
        int visCenterEnd,
        int leftPinCount,
        int rightPinStart,
        double leftSpacerW,
        double rightSpacerW)
    {
        // Resolve band path per column from ColumnGroups or Column.Band
        var colBands = new string?[view.VisibleColumns.Count];
        bool anyBand = false;
        var explicitMap = new Dictionary<string, string>(StringComparer.Ordinal);
        if (ColumnGroups is { Count: > 0 } groups)
        {
            void WalkGroup(IReadOnlyList<DataGridColumnGroup> list, string prefix)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    DataGridColumnGroup g = list[i];
                    string path = string.IsNullOrEmpty(prefix) ? g.Header : prefix + "/" + g.Header;
                    for (int k = 0; k < g.ColumnKeys.Count; k++)
                    {
                        explicitMap[g.ColumnKeys[k]] = path;
                    }
                    if (g.Children is { Count: > 0 } kids)
                    {
                        WalkGroup(kids, path);
                    }
                }
            }
            WalkGroup(groups, string.Empty);
        }

        int maxDepth = 0;
        for (int c = 0; c < view.VisibleColumns.Count; c++)
        {
            DataGridColumn col = view.VisibleColumns[c];
            string? band = explicitMap.TryGetValue(col.Key, out string? mapped) ? mapped : col.Band;
            if (!string.IsNullOrWhiteSpace(band))
            {
                colBands[c] = band;
                anyBand = true;
                int depth = band.Split('/').Length;
                if (depth > maxDepth) maxDepth = depth;
            }
        }
        if (!anyBand || maxDepth == 0) return null;

        var rows = new List<Node>(maxDepth);
        for (int level = 0; level < maxDepth; level++)
        {
            var bandCells = new NodeList();
            if (leadingW > 0)
            {
                bandCells.Add(new Div
                {
                    Class = "sticky left-0 z-30 shrink-0 border-r border-border-subtle bg-surface-muted/95",
                    Style = FormattableString.Invariant($"flex: 0 0 {leadingW:0}px; width: {leadingW:0}px;"),
                });
            }

            void EmitRuns(int start, int end)
            {
                int i = start;
                while (i <= end)
                {
                    string seg = GetBandSegment(colBands[i], level);
                    double widthSum = layout.ColumnWidths[i];
                    int j = i + 1;
                    while (j <= end && string.Equals(GetBandSegment(colBands[j], level), seg, StringComparison.Ordinal))
                    {
                        widthSum += layout.ColumnWidths[j];
                        j++;
                    }
                    bandCells.Add(new Div
                    {
                        Key = $"band-{level}-{i}",
                        Class = ArcDataGridParts.Cn(
                            "flex h-7 shrink-0 items-center justify-center border-r border-border-subtle px-2 text-[11px] font-semibold",
                            seg.Length > 0 ? "bg-surface-muted text-foreground" : "bg-surface-muted/50 text-transparent"),
                        Style = FormattableString.Invariant($"flex: 0 0 {widthSum:0.##}px; width: {widthSum:0.##}px;"),
                        Children = [new UIText(seg) { Class = "truncate" }],
                    });
                    i = j;
                }
            }

            if (leftPinCount > 0) EmitRuns(0, leftPinCount - 1);
            if (leftSpacerW > 0)
            {
                bandCells.Add(new Div
                {
                    Class = "shrink-0",
                    Style = FormattableString.Invariant($"flex: 0 0 {leftSpacerW:0.##}px; width: {leftSpacerW:0.##}px;"),
                });
            }
            if (visCenterEnd >= visCenterStart) EmitRuns(visCenterStart, Math.Min(visCenterEnd, rightPinStart - 1));
            if (rightSpacerW > 0)
            {
                bandCells.Add(new Div
                {
                    Class = "shrink-0",
                    Style = FormattableString.Invariant($"flex: 0 0 {rightSpacerW:0.##}px; width: {rightSpacerW:0.##}px;"),
                });
            }
            if (rightPinStart < view.VisibleColumns.Count) EmitRuns(rightPinStart, view.VisibleColumns.Count - 1);

            var rowDiv = new Div
            {
                Key = "band-row-" + level,
                Class = "flex w-full items-stretch border-b border-border-subtle bg-surface-muted/90",
                Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
                Children = bandCells,
            };
            rowDiv.Attributes["data-slot"] = "arc-datagrid-band-header";
            rows.Add(rowDiv);
        }
        return rows;
    }

    private static string GetBandSegment(string? band, int level)
    {
        if (string.IsNullOrWhiteSpace(band)) return string.Empty;
        string[] parts = band.Split('/');
        return level < parts.Length ? parts[level].Trim() : string.Empty;
    }

    private Node BuildTypedFilterRow(
        DataGridView view,
        DataGridViewportLayout layout,
        Dictionary<string, DataGridFilter> filters,
        DataGridFilterRowMode mode,
        double gutterW,
        double detailW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW)
    {
        IReadOnlyList<DataGridColumn> visibleCols = view.VisibleColumns;
        var pendingDrafts = _pendingFilterRowDrafts.Value;
        var filterCells = new NodeList(visibleCols.Count + 2);

        if (gutterW > 0)
        {
            var modeToggle = new UIButton(mode == DataGridFilterRowMode.Live ? "Live" : "↵")
            {
                Class = "h-5 rounded-[3px] border border-border-subtle bg-surface-muted/60 px-1 text-[9px] font-semibold text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _filterRowMode.Value = _filterRowMode.Peek() == DataGridFilterRowMode.Live
                    ? DataGridFilterRowMode.Enter
                    : DataGridFilterRowMode.Live,
            };
            modeToggle.Attributes["type"] = "button";
            modeToggle.Attributes["title"] = mode == DataGridFilterRowMode.Live ? "Live filter mode (click for Enter mode)" : "Enter-to-apply filter mode (click for Live mode)";
            modeToggle.Attributes["aria-label"] = "Toggle filter row apply mode";
            filterCells.Add(new Div
            {
                Class = "sticky left-0 z-30 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                Children = [modeToggle],
            });
        }
        if (detailW > 0)
        {
            filterCells.Add(new Div
            {
                Class = "sticky z-30 shrink-0 border-r border-border-subtle bg-surface",
                Style = FormattableString.Invariant($"flex: 0 0 {detailW:0}px; width: {detailW:0}px; left: {gutterW:0}px;"),
            });
        }

        AppendVisibleColumnRange(leftPinCount, rightPinStart, visibleCols.Count, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW, filterCells, c =>
        {
            DataGridColumn col = visibleCols[c];
            double colW = layout.ColumnWidths[c];
            string committedExpr = filters.TryGetValue(col.Key, out DataGridFilter? f) ? (f.Expression ?? string.Empty) : string.Empty;
            string currentText = mode == DataGridFilterRowMode.Enter && pendingDrafts.TryGetValue(col.Key, out string? draft)
                ? draft
                : committedExpr;
            bool hasFilter = filters.ContainsKey(col.Key) || !string.IsNullOrEmpty(currentText);
            bool invalid = col.Filterable && DataGridFilterExpression.IsInvalid(col.ColumnType, currentText, EffectiveCulture);

            Node filterContent;
            if (!col.Filterable)
            {
                filterContent = new Span(string.Empty);
            }
            else if (col.ColumnType == DataGridColumnType.Boolean)
            {
                string nextVal = currentText switch
                {
                    "" => "true",
                    "true" => "false",
                    "false" => "=empty",
                    _ => "",
                };
                string lbl = currentText switch
                {
                    "true" => "Yes",
                    "false" => "No",
                    "=empty" => "(Empty)",
                    _ => "All",
                };
                var boolBtn = new UIButton(lbl)
                {
                    Class = ArcDataGridParts.Cn(
                        "h-6 flex-1 rounded-[4px] border px-1.5 text-[11px] font-medium cursor-pointer",
                        currentText.Length > 0 ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-muted"),
                    OnClick = _ => SetColumnFilter(col.Key, nextVal),
                };
                boolBtn.Attributes["type"] = "button";
                boolBtn.Attributes["aria-label"] = "Filter " + col.Header;
                filterContent = boolBtn;
            }
            else if (col.ColumnType == DataGridColumnType.Select && col.SelectOptions is { Count: > 0 } opts)
            {
                string selLabel = currentText.TrimStart('=');
                if (selLabel.Length == 0) selLabel = "All";
                var selBtn = new UIButton(selLabel)
                {
                    Class = ArcDataGridParts.Cn(
                        "h-6 flex-1 min-w-0 rounded-[4px] border px-1.5 text-left text-[11px] truncate cursor-pointer",
                        currentText.Length > 0 ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-muted"),
                    OnClick = _ =>
                    {
                        string cur = currentText.TrimStart('=');
                        int curIdx = -1;
                        for (int i = 0; i < opts.Count; i++)
                        {
                            if (string.Equals(opts[i], cur, StringComparison.OrdinalIgnoreCase)) { curIdx = i; break; }
                        }
                        string next = curIdx == opts.Count - 1 ? string.Empty : "=" + opts[curIdx + 1];
                        SetColumnFilter(col.Key, next);
                    },
                };
                selBtn.Attributes["type"] = "button";
                selBtn.Attributes["aria-label"] = "Filter " + col.Header;
                filterContent = selBtn;
            }
            else
            {
                string placeholder = col.ColumnType switch
                {
                    DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent => ">100, 10..20",
                    DataGridColumnType.Date or DataGridColumnType.DateTime => "2026-01..",
                    _ => "Filter...",
                };
                var finput = new UIInput
                {
                    Value = currentText,
                    InputType = col.ColumnType == DataGridColumnType.Date ? "date" : null,
                    Placeholder = placeholder,
                    Class = ArcDataGridParts.Cn(
                        "h-6 w-full min-w-0 flex-1 rounded-[4px] border bg-surface px-1.5 text-[11px] text-foreground placeholder:text-muted outline-none",
                        invalid ? "border-danger text-danger" : "border-border-subtle focus:border-accent"),
                    OnInput = e =>
                    {
                        if (mode == DataGridFilterRowMode.Live)
                        {
                            SetColumnFilter(col.Key, e.Value);
                        }
                        else
                        {
                            var nextDrafts = new Dictionary<string, string>(_pendingFilterRowDrafts.Peek(), StringComparer.Ordinal)
                            {
                                [col.Key] = e.Value,
                            };
                            _pendingFilterRowDrafts.Value = nextDrafts;
                        }
                    },
                    OnSubmit = e =>
                    {
                        if (mode == DataGridFilterRowMode.Enter)
                        {
                            var nextDrafts = new Dictionary<string, string>(_pendingFilterRowDrafts.Peek(), StringComparer.Ordinal);
                            nextDrafts.Remove(col.Key);
                            _pendingFilterRowDrafts.Value = nextDrafts;
                            SetColumnFilter(col.Key, e.Value);
                        }
                    },
                };
                finput.Attributes["aria-label"] = "Filter " + col.Header;
                filterContent = finput;
            }

            var innerKids = new NodeList { filterContent };
            if (col.Filterable && hasFilter)
            {
                var clr = new UIButton("×")
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded border-0 bg-transparent text-xs text-muted hover:text-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        var nextDrafts = new Dictionary<string, string>(_pendingFilterRowDrafts.Peek(), StringComparer.Ordinal);
                        nextDrafts.Remove(col.Key);
                        _pendingFilterRowDrafts.Value = nextDrafts;
                        ClearColumnFilter(col.Key);
                    },
                };
                clr.Attributes["type"] = "button";
                clr.Attributes["aria-label"] = "Clear filter " + col.Header;
                innerKids.Add(clr);
            }

            return new Div
            {
                Key = "flt-" + col.Key,
                Attributes = { ["data-col-key"] = col.Key },
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    "flex h-8 shrink-0 items-center gap-0.5 border-r border-border-subtle/60 bg-surface px-1.5"),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                Children = innerKids,
            };
        });

        return new Div
        {
            Class = "flex w-full items-stretch border-b border-border bg-surface",
            Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
            Children = filterCells,
        };
    }

    private Node BuildVirtualizedBody(
        DataGridStore store,
        DataGridView view,
        DataGridViewportLayout layout,
        double gutterW,
        double detailW,
        double leadingW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW,
        HashSet<string> collapsedGroups,
        HashSet<string> flashedKeys,
        HashSet<string> wrapOverrides,
        HashSet<string> expandedDetails,
        Dictionary<string, string>? errorByCell,
        Dictionary<string, DataGridCellMergeSpan[]>? mergeMaps,
        DataGridConditionalFormatEngine condEngine,
        string? searchQuery,
        string? findQuery)
    {
        if (view.BodyLines.Count == 0 && view.TopPinnedRows.Count == 0 && view.BottomPinnedRows.Count == 0)
        {
            return BuildEmptyStateOverlay(HasAnyActiveFilter);
        }

        var motion = ArcThemeManager.Peek().MotionLevel;
        _flipAnimator.BeginBuild(isAbsolutePositioned: true);
        var bodyNodes = new NodeList(Math.Max(4, layout.VisibleRowCount + 4));

        for (int lineIdx = layout.FirstVisibleRow; lineIdx <= layout.LastVisibleRow && lineIdx < view.BodyLines.Count; lineIdx++)
        {
            DataGridViewLine line = view.BodyLines[lineIdx];
            double topPx = layout.RowTop(lineIdx);
            double lineH = layout.RowHeightAt(lineIdx);

            if (line.IsGroupHeader && line.Group is { } group)
            {
                bodyNodes.Add(BuildGroupHeaderRow(
                    view, group, layout, gutterW, detailW, totalW, stickyLeft, stickyRight,
                    leftPinCount, rightPinStart, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW,
                    collapsedGroups.Contains(group.Id), topPx, lineH));
            }
            else if (line.IsGroupFooter && line.Group is { } fGroup)
            {
                bodyNodes.Add(BuildGroupFooterRow(
                    view, fGroup, layout, gutterW, detailW, totalW, stickyLeft, stickyRight,
                    leftPinCount, rightPinStart, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW,
                    topPx, lineH));
            }
            else if (line.Row is { } row)
            {
                bool hasDetail = HasMasterDetail && expandedDetails.Contains(row.Id);
                double dataRowH = hasDetail ? Math.Max(layout.RowHeight, lineH - Math.Max(60.0, DetailRowHeight)) : lineH;
                _flipAnimator.RegisterRow(row.Id, topPx);
                bodyNodes.Add(BuildDataRow(
                    store, view, row, line.DisplayRowIndex, line.RowNumber, lineIdx,
                    layout, gutterW, detailW, stickyLeft, stickyRight, leftPinCount, rightPinStart,
                    visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW,
                    flashedKeys, wrapOverrides, expandedDetails, errorByCell, mergeMaps, condEngine,
                    searchQuery, findQuery, topPx, dataRowH, isPinnedBand: false, rowRef: _flipAnimator.GetRowRef(row.Id)));

                if (hasDetail)
                {
                    bodyNodes.Add(BuildDetailPanel(row, totalW, topPx + dataRowH, Math.Max(60.0, DetailRowHeight)));
                }
            }
        }

        _flipAnimator.EndBuild(Root, _bodyRef.Current, motion);

        // Fill preview dashed overlay & draggable fill handle corner square
        int topPinCount = view.TopPinnedRows.Count;
        if (!layout.HasVariableRowHeights && _selection.PrimaryRange is { } primary && view.BodyLines.Count > 0 && view.VisibleColumns.Count > 0)
        {
            DataGridCellRange norm = primary.Normalize();
            int bodyMinR = norm.MinRow - topPinCount;
            int bodyMaxR = norm.MaxRow - topPinCount;
            if (!view.IsGrouped && bodyMinR >= 0 && bodyMaxR < view.BodyLines.Count && norm.MaxColumn < layout.ColumnWidths.Count)
            {
                if (_draggingFill && _fillTarget.HasValue)
                {
                    DataGridCellRange fillBounds = DataGridFillSeries.ComputeAxisLockedBounds(norm, _fillTarget.Value).Normalize();
                    int fMinR = Math.Clamp(fillBounds.MinRow - topPinCount, 0, view.BodyLines.Count - 1);
                    int fMaxR = Math.Clamp(fillBounds.MaxRow - topPinCount, 0, view.BodyLines.Count - 1);
                    int fMinC = Math.Clamp(fillBounds.MinColumn, 0, layout.ColumnWidths.Count - 1);
                    int fMaxC = Math.Clamp(fillBounds.MaxColumn, 0, layout.ColumnWidths.Count - 1);
                    double fx = leadingW + layout.ColumnLefts[fMinC];
                    double fy = fMinR * layout.RowHeight;
                    double fw = (layout.ColumnLefts[fMaxC] + layout.ColumnWidths[fMaxC]) - layout.ColumnLefts[fMinC];
                    double fh = (fMaxR - fMinR + 1) * layout.RowHeight;

                    bodyNodes.Add(new Div
                    {
                        Key = "__dg-fill-preview",
                        Class = "pointer-events-none absolute top-0 left-0 z-[24] rounded-[2px] border-[1.5px] border-dashed border-accent bg-accent-subtle/30",
                        Style = FormattableString.Invariant($"transform: translate3d({fx:0.##}px, {fy:0.##}px, 0); width: {fw:0.##}px; height: {fh:0.##}px;"),
                    });
                }

                if (!_editSession.IsEditing && view.VisibleColumns[norm.MaxColumn].Editable)
                {
                    double hx = leadingW + layout.ColumnLefts[norm.MaxColumn] + layout.ColumnWidths[norm.MaxColumn] - 7.0;
                    double hy = (bodyMaxR + 1) * layout.RowHeight - 7.0;
                    var fillHandle = new Div
                    {
                        Key = "__dg-fill-handle",
                        Class = "absolute z-[28] flex size-[14px] items-center justify-center cursor-crosshair",
                        Style = FormattableString.Invariant($"left: {hx:0.##}px; top: {hy:0.##}px;"),
                        OnPointerDown = e => BeginFillDrag(e, norm.MaxRow, norm.MaxColumn),
                        Children =
                        [
                            new Div { Class = "pointer-events-none size-[8px] rounded-[1.5px] border-[1.5px] border-surface bg-accent shadow-sm" },
                        ],
                    };
                    fillHandle.Attributes["data-slot"] = "arc-datagrid-fill-handle";
                    bodyNodes.Add(fillHandle);
                }
            }
        }

        return new Div
        {
            Ref = _bodyRef,
            Class = "relative w-full",
            Style = FormattableString.Invariant($"height: {layout.TotalContentHeight:0}px; min-width: {totalW:0}px;"),
            OnPointerMove = e => HandleBodyPointerMove(e, view, layout),
            OnPointerUp = e => EndPointerInteractions(e, store, view),
            OnPointerCancel = e => EndPointerInteractions(e, store, view),
            Children = bodyNodes,
        };
    }

    private Node BuildGroupHeaderRow(
        DataGridView view,
        DataGridGroupNode group,
        DataGridViewportLayout layout,
        double gutterW,
        double detailW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW,
        bool isCollapsed,
        double topPx,
        double rowH)
    {
        var cells = new NodeList(view.VisibleColumns.Count + 2);
        if (gutterW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky left-0 z-10 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface-muted/65",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
            });
        }
        if (detailW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky z-10 shrink-0 border-r border-border-subtle bg-surface-muted/65",
                Style = FormattableString.Invariant($"flex: 0 0 {detailW:0}px; width: {detailW:0}px; left: {gutterW:0}px;"),
            });
        }

        AppendVisibleColumnRange(leftPinCount, rightPinStart, view.VisibleColumns.Count, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW, cells, c =>
        {
            DataGridColumn col = view.VisibleColumns[c];
            double colW = layout.ColumnWidths[c];
            Node inner;
            if (c == 0)
            {
                int indentPx = group.Level * 14;
                var toggleBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-1.5 border-0 bg-transparent text-left text-xs font-semibold text-foreground cursor-pointer",
                    Style = indentPx > 0 ? FormattableString.Invariant($"padding-left: {indentPx}px;") : string.Empty,
                    OnClick = _ => ToggleGroupCollapsed(group.Id),
                    Children =
                    [
                        ArcDataGridParts.Glyph(isCollapsed ? ArcIcons.ChevronRight : ArcIcons.ChevronDown, "size-3.5 text-muted shrink-0"),
                        new UIText(group.DisplayLabel) { Class = "truncate" },
                        new Span(group.RowCount.ToString("N0", CultureInfo.InvariantCulture))
                        {
                            Class = "rounded-pill bg-surface px-1.5 py-0.5 text-[10px] font-medium text-muted tabular-nums",
                        },
                    ],
                };
                toggleBtn.Attributes["type"] = "button";
                inner = toggleBtn;
            }
            else if (group.AllAggregates.TryGetValue(col.Key, out var aggList) && aggList.Count > 0)
            {
                var aggTexts = new NodeList(aggList.Count);
                for (int i = 0; i < aggList.Count; i++)
                {
                    aggTexts.Add(new UIText(aggList[i].Format(col, EffectiveCulture))
                    {
                        Class = "truncate text-xs font-medium text-secondary tabular-nums",
                    });
                }
                inner = aggList.Count == 1
                    ? aggTexts[0]
                    : new Div { Class = "flex flex-col items-end leading-tight", Children = aggTexts };
            }
            else
            {
                inner = new Span(string.Empty);
            }

            return new Div
            {
                Key = "gc-" + col.Key,
                Attributes = { ["data-col-key"] = col.Key },
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    "flex shrink-0 items-center bg-surface-muted/65 px-3",
                    AlignClass(col.EffectiveAlign)),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                Children = [inner],
            };
        });

        var rowDiv = new Div
        {
            Key = "grp-row-" + group.Id,
            Class = "absolute inset-x-0 top-0 flex items-stretch border-b border-border-subtle bg-surface-muted/65",
            Style = FormattableString.Invariant($"height: {rowH:0}px; min-width: {totalW:0}px; transform: translateY({topPx:0.##}px);"),
            Children = cells,
        };
        rowDiv.Attributes["data-slot"] = "arc-datagrid-group-row";
        return rowDiv;
    }

    private Node BuildGroupFooterRow(
        DataGridView view,
        DataGridGroupNode group,
        DataGridViewportLayout layout,
        double gutterW,
        double detailW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW,
        double topPx,
        double rowH)
    {
        var cells = new NodeList(view.VisibleColumns.Count + 2);
        if (gutterW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky left-0 z-10 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface-muted/45",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                Children = [new Span("Σ") { Class = "text-[11px] text-muted" }],
            });
        }
        if (detailW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky z-10 shrink-0 border-r border-border-subtle bg-surface-muted/45",
                Style = FormattableString.Invariant($"flex: 0 0 {detailW:0}px; width: {detailW:0}px; left: {gutterW:0}px;"),
            });
        }

        string? openAggTarget = _aggMenuTarget.Peek();
        AppendVisibleColumnRange(leftPinCount, rightPinStart, view.VisibleColumns.Count, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW, cells, c =>
        {
            DataGridColumn col = view.VisibleColumns[c];
            double colW = layout.ColumnWidths[c];
            Node inner;
            if (group.AllAggregates.TryGetValue(col.Key, out var aggList) && aggList.Count > 0)
            {
                var parts = new NodeList(aggList.Count);
                for (int i = 0; i < aggList.Count; i++)
                {
                    parts.Add(new UIText($"{aggList[i].Label}: {aggList[i].Format(col, EffectiveCulture)}")
                    {
                        Class = "truncate text-[11px] font-medium text-foreground tabular-nums",
                    });
                }
                inner = new Div { Class = "flex flex-col items-end leading-tight", Children = parts };
            }
            else if (c == 0)
            {
                inner = new UIText($"{group.DisplayLabel} subtotal ({group.RowCount})") { Class = "truncate text-[11px] font-medium text-muted" };
            }
            else
            {
                inner = new Span(string.Empty);
            }

            string targetId = "grp:" + group.Id + ":" + col.Key;
            bool menuOpen = string.Equals(openAggTarget, targetId, StringComparison.Ordinal);

            var groupFooterCell = new Div
            {
                Attributes = { ["data-col-key"] = col.Key },
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    "flex shrink-0 items-center bg-surface-muted/45 px-3 cursor-pointer hover:bg-surface-muted/70",
                    AlignClass(col.EffectiveAlign)),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                Children = [inner],
            };
            return BuildAnchoredPopover(
                key: "gfc-" + col.Key,
                open: menuOpen,
                onOpenChange: open =>
                {
                    if (open)
                    {
                        _aggMenuTarget.Value = targetId;
                        _columnsMenuOpen.Value = false;
                        _groupMenuOpen.Value = false;
                        _exportMenuOpen.Value = false;
                        _historyMenuOpen.Value = false;
                        _openFilterColKey.Value = null;
                    }
                    else if (string.Equals(_aggMenuTarget.Peek(), targetId, StringComparison.Ordinal))
                    {
                        _aggMenuTarget.Value = null;
                    }
                },
                trigger: groupFooterCell,
                contentItemsFactory: () => BuildAggregateSelectorMenuItems(col),
                contentClass: "z-50 flex min-w-[140px] max-w-[calc(100vw-16px)] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating outline-none",
                side: Side.Top,
                align: PopperAlign.End,
                contentSlot: "arc-datagrid-aggregate-menu");
        });

        var rowDiv = new Div
        {
            Key = "grp-ftr-" + group.Id,
            Class = "absolute inset-x-0 top-0 flex items-stretch border-b border-border bg-surface-muted/45",
            Style = FormattableString.Invariant($"height: {rowH:0}px; min-width: {totalW:0}px; transform: translateY({topPx:0.##}px);"),
            Children = cells,
        };
        rowDiv.Attributes["data-slot"] = "arc-datagrid-group-footer";
        return rowDiv;
    }

    private Node BuildDataRow(
        DataGridStore store,
        DataGridView view,
        DataGridRow row,
        int displayRowIndex,
        int rowNumber,
        int bodyLineIdx,
        DataGridViewportLayout layout,
        double gutterW,
        double detailW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW,
        HashSet<string> flashedKeys,
        HashSet<string> wrapOverrides,
        HashSet<string> expandedDetails,
        Dictionary<string, string>? errorByCell,
        Dictionary<string, DataGridCellMergeSpan[]>? mergeMaps,
        DataGridConditionalFormatEngine condEngine,
        string? searchQuery,
        string? findQuery,
        double? topPx,
        double rowHeightPx,
        bool isPinnedBand,
        Ref<Element>? rowRef = null)
    {
        bool isChecked = _selection.SelectedRowIds.Contains(row.Id);
        IReadOnlyList<DataGridColumn> visibleCols = view.VisibleColumns;
        var rowCells = new NodeList(visibleCols.Count + 2);

        if (gutterW > 0)
        {
            var gKids = new NodeList();
            if (ShowCheckboxes)
            {
                gKids.Add(new Div
                {
                    Class = "inline-flex items-center justify-center",
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = e => e.StopPropagation(),
                    Children =
                    [
                        new Checkbox
                        {
                            Checked = isChecked,
                            CheckedChanged = chk =>
                            {
                                _selection.SetRowChecked(row.Id, chk);
                                OnSelectionChanged?.Invoke(_selection);
                                BumpRevision();
                            },
                        },
                    ],
                });
            }
            if (ShowRowNumbers)
            {
                gKids.Add(new Span(rowNumber.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "text-[11px] text-muted tabular-nums",
                });
            }

            rowCells.Add(new Div
            {
                Class = ArcDataGridParts.Cn(
                    "sticky left-0 z-10 flex shrink-0 items-center justify-center gap-1 border-r border-border-subtle cursor-pointer",
                    isChecked ? "bg-accent-subtle/40" : "bg-surface"),
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                OnPointerDown = e =>
                {
                    if (e.Button != PointerButtons.Left) return;
                    bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
                    bool ctrl = ArcPlatformShortcuts.HasPrimaryModifier(e.Modifiers);
                    _selection.SelectRow(displayRowIndex, visibleCols.Count, extend: shift, additive: ctrl);
                    OnSelectionChanged?.Invoke(_selection);
                    BumpRevision();
                },
                Children = gKids,
            });
        }

        if (detailW > 0)
        {
            bool isExpanded = expandedDetails.Contains(row.Id);
            var toggleBtn = new UIButton
            {
                Class = "inline-flex size-5 items-center justify-center rounded border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = e =>
                {
                    e.StopPropagation();
                    ToggleDetail(row.Id);
                },
                Children = [ArcDataGridParts.Glyph(isExpanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3.5 pointer-events-none")],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-label"] = isExpanded ? "Collapse row details" : "Expand row details";
            toggleBtn.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
            toggleBtn.Attributes["data-slot"] = "arc-datagrid-detail-toggle";

            rowCells.Add(new Div
            {
                Class = "sticky z-10 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface",
                Style = FormattableString.Invariant($"flex: 0 0 {detailW:0}px; width: {detailW:0}px; left: {gutterW:0}px;"),
                Children = [toggleBtn],
            });
        }

        string? rowCondStyle = condEngine.EvaluateRowStyle(store, row);

        AppendVisibleColumnRange(leftPinCount, rightPinStart, visibleCols.Count, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW, rowCells, c =>
        {
            int colIdx = c;
            DataGridColumn col = visibleCols[c];
            double colW = layout.ColumnWidths[c];
            object? val = store.GetValue(row.Id, col.Key);
            string formatted = DataGridValueFormat.Format(val, col, row, EffectiveCulture);

            bool mergedHidden = false;
            if (bodyLineIdx >= 0 && mergeMaps is not null && mergeMaps.TryGetValue(col.Key, out var spanArr) && bodyLineIdx < spanArr.Length)
            {
                mergedHidden = spanArr[bodyLineIdx].IsHiddenByMerge;
            }

            bool isSelected = _selection.ContainsCell(displayRowIndex, colIdx);
            bool isActive = _selection.ActiveCell is { } act && act.Row == displayRowIndex && act.Column == colIdx;
            bool isEditing = _editSession.IsEditing &&
                             string.Equals(_editSession.RowId, row.Id, StringComparison.Ordinal) &&
                             string.Equals(_editSession.ColumnKey, col.Key, StringComparison.Ordinal);
            bool isFlashed = flashedKeys.Contains(row.Id + ":" + col.Key);
            bool isFindCurrent = _findController.IsOpen && _findController.IsCurrentMatch(displayRowIndex, colIdx);
            bool isFindMatch = !isFindCurrent && _findController.IsOpen && _findController.IsMatch(displayRowIndex, colIdx);
            string? cellErr = null;
            bool hasError = errorByCell is not null && errorByCell.TryGetValue(row.Id + ":" + col.Key, out cellErr);

            DataGridConditionalCellResult cond = condEngine.EvaluateCell(col, row, val);
            bool wrap = IsColumnWrapped(col, wrapOverrides);

            Node cellContent;
            if (mergedHidden && !isEditing)
            {
                cellContent = new Span(string.Empty);
            }
            else if (isEditing)
            {
                cellContent = BuildRichCellEditor(store, view, row, col, displayRowIndex, colIdx, val);
            }
            else
            {
                Node? customContent = null;
                if (col.CellTemplate is { } cellTemplate)
                {
                    var renderCtx = new DataGridCellRenderContext
                    {
                        Row = row,
                        Column = col,
                        Store = store,
                        DisplayRowIndex = displayRowIndex,
                        VisibleColumnIndex = colIdx,
                        Value = val,
                        FormattedValue = formatted,
                        IsSelected = isSelected,
                        IsActive = isActive,
                        IsEditing = false,
                        HasError = hasError,
                        ErrorMessage = cellErr,
                        Culture = EffectiveCulture,
                        BeginEdit = () => BeginCellEdit(store, view, displayRowIndex, colIdx, initialDraft: null, selectAll: true),
                        SetValue = nextValue =>
                        {
                            DataGridValidationResult res = store.SetCellValue(row.Id, col.Key, nextValue, DataGridChangeReason.Edit);
                            if (res.IsValid)
                            {
                                RefreshValidationStateIfNeeded(store);
                            }
                            BumpRevision();
                            return res;
                        },
                    };
                    customContent = cellTemplate(renderCtx);
                }

                Node core = customContent ?? BuildTypedCellContent(store, row, col, val, formatted, c == 0, wrap, cond, searchQuery, findQuery);
                cellContent = hasError
                    ? new Div
                    {
                        Class = "flex w-full min-w-0 items-center justify-between gap-1",
                        Children =
                        [
                            new Div { Class = "min-w-0 flex-1 overflow-hidden", Children = [core] },
                            WrapErrorBadge(cellErr ?? "Invalid"),
                        ],
                    }
                    : core;
            }

            string bgClass = isEditing
                ? "z-30 bg-surface"
                : isFindCurrent
                    ? "bg-warning-subtle"
                    : isFindMatch
                        ? "bg-warning-subtle/45"
                        : isFlashed
                            ? "arc-dg-cell-flash"
                            : isSelected
                                ? "bg-accent-subtle/25"
                                : string.Empty;

            string cellStyle = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]);
            if (cond.InlineStyle is not null && !isEditing && !mergedHidden)
            {
                cellStyle += " " + cond.InlineStyle;
            }

            var cellDiv = new Div
            {
                Key = col.Key,
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    isEditing
                        ? "flex shrink-0 items-center overflow-visible border-r border-border-subtle/40 px-3 cursor-cell select-none"
                        : "flex shrink-0 items-center overflow-hidden border-r border-border-subtle/40 px-3 cursor-cell select-none",
                    AlignClass(col.EffectiveAlign),
                    ArcDataGridParts.Cn(
                        bgClass,
                        isActive && !isEditing ? "ring-2 ring-inset ring-accent z-20" : null,
                        hasError && !isEditing ? "ring-1 ring-inset ring-danger/70" : null)),
                Style = cellStyle,
                OnPointerDown = e => HandleCellPointerDown(e, store, view, displayRowIndex, colIdx),
                OnPointerEnter = _ => HandleCellPointerEnter(displayRowIndex, colIdx),
                Children = [cellContent],
            };
            cellDiv.Attributes["role"] = "gridcell";
            cellDiv.Attributes["data-slot"] = "arc-datagrid-cell";
            cellDiv.Attributes["data-col-key"] = col.Key;
            if (hasError) cellDiv.Attributes["aria-invalid"] = "true";
            if (mergedHidden) cellDiv.Attributes["data-merged"] = "hidden";
            return cellDiv;
        });

        bool isEditingRow = _editSession.IsEditing && string.Equals(_editSession.RowId, row.Id, StringComparison.Ordinal);
        string stripeClass = Striped && (displayRowIndex % 2 == 1) ? "bg-surface-muted/25" : "bg-surface";
        string rowPosClass = topPx.HasValue
            ? "arc-dg-row absolute inset-x-0 top-0 flex items-stretch border-b border-border-subtle"
            : "arc-dg-row flex items-stretch border-b border-border-subtle";

        string rowStyle = topPx.HasValue
            ? FormattableString.Invariant($"height: {rowHeightPx:0}px; transform: translateY({topPx.Value:0.##}px);")
            : FormattableString.Invariant($"height: {rowHeightPx:0}px;");
        if (rowCondStyle is not null) rowStyle += " " + rowCondStyle;

        var rowEl = new Div
        {
            Key = row.Id,
            Ref = rowRef,
            Class = ArcDataGridParts.Cn(
                rowPosClass,
                isEditingRow ? (topPx.HasValue ? "z-40" : "relative z-40") : null,
                isChecked ? "bg-accent-subtle/30" : (isPinnedBand ? "bg-surface-muted/35" : stripeClass),
                "hover:bg-surface-muted/40"),
            Style = rowStyle,
            OnClick = _ => OnRowClick?.Invoke(row),
            Children = rowCells,
        };
        rowEl.Attributes["role"] = "row";
        rowEl.Attributes["data-slot"] = "arc-datagrid-row";
        DataGridRowState rowState = store.GetRowState(row.Id);
        if (rowState != DataGridRowState.Unchanged)
        {
            rowEl.Attributes["data-row-state"] = rowState switch
            {
                DataGridRowState.Added => "added",
                DataGridRowState.Modified => "modified",
                DataGridRowState.Deleted => "deleted",
                _ => "unchanged",
            };
        }
        return rowEl;
    }

    private Node WrapErrorBadge(string message)
    {
        var badge = new Span
        {
            Class = "inline-flex size-4 shrink-0 items-center justify-center text-danger",
            Children = [ArcDataGridParts.Glyph(ArcIcons.CircleAlert, "size-3.5 pointer-events-none")],
        };
        badge.Attributes["title"] = message;
        badge.Attributes["aria-label"] = "Validation error: " + message;
        badge.Attributes["data-slot"] = "arc-datagrid-cell-error";
        return badge;
    }

    private Node BuildTypedCellContent(
        DataGridStore store,
        DataGridRow row,
        DataGridColumn col,
        object? value,
        string formatted,
        bool isFirstCol,
        bool wrapText,
        DataGridConditionalCellResult cond,
        string? searchQuery,
        string? findQuery)
    {
        if (col.ColumnType == DataGridColumnType.Boolean)
        {
            bool flag = value is bool b && b;
            return new Div
            {
                Class = "inline-flex items-center justify-center",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = e => e.StopPropagation(),
                Children =
                [
                    new Checkbox
                    {
                        Checked = flag,
                        Disabled = !col.Editable,
                        CheckedChanged = next =>
                        {
                            if (col.Editable)
                            {
                                store.SetCellValue(row.Id, col.Key, next, DataGridChangeReason.Edit);
                                RefreshValidationStateIfNeeded(store);
                                BumpRevision();
                            }
                        },
                    },
                ],
            };
        }

        if (col.ColumnType == DataGridColumnType.Image)
        {
            double sz = Math.Clamp(col.ImageSize, 16.0, 48.0);
            if (value is string src && src.Length > 0)
            {
                return new UIImage
                {
                    Source = src,
                    Alt = col.Header,
                    Class = "rounded-[4px] object-cover border border-border-subtle",
                    Style = FormattableString.Invariant($"width: {sz:0}px; height: {sz:0}px;"),
                };
            }
            return ArcDataGridParts.Glyph(ArcIcons.Image, "size-4 text-muted/60");
        }

        if (col.ColumnType == DataGridColumnType.Sparkline)
        {
            return BuildSparklineNode(col, value);
        }

        if (col.ColumnType == DataGridColumnType.Badge)
        {
            return BuildStatusBadge(formatted);
        }

        string textClass = ArcDataGridParts.Cn(
            wrapText ? "whitespace-pre-wrap break-words text-xs leading-snug" : "truncate text-xs",
            isFirstCol ? "font-medium text-foreground" : "text-secondary",
            col.IsNumeric ? "tabular-nums font-medium text-foreground" : null);

        Node textNode = cond.HideValue
            ? new Span(string.Empty)
            : BuildHighlightedTextNode(formatted, textClass, findQuery, _findMatchCase.Value, _findRegex.Value, searchQuery);

        // Conditional IconSet prefix
        if (cond.IconSet.HasValue)
        {
            Node iconNode = BuildConditionalIcon(cond.IconSet.Value, cond.IconLevel);
            textNode = new Div
            {
                Class = "inline-flex min-w-0 items-center gap-1",
                Children = [iconNode, textNode],
            };
        }

        // Conditional DataBar background bar
        if (cond.DataBarFraction.HasValue)
        {
            double pct = Math.Clamp(cond.DataBarFraction.Value * 100.0, 0.0, 100.0);
            string barColor = cond.DataBarColorCss ?? "var(--arc-accent-subtle)";
            var barEl = new Div
            {
                Class = "pointer-events-none absolute inset-y-1 left-1 rounded-[2px]",
                Style = FormattableString.Invariant($"width: calc({pct:0.#}% - 8px); background-color: {barColor};"),
            };
            barEl.Attributes["data-slot"] = "arc-datagrid-databar";
            return new Div
            {
                Class = ArcDataGridParts.Cn("relative flex h-full w-full items-center", AlignClass(col.EffectiveAlign)),
                Children =
                [
                    barEl,
                    new Div { Class = "relative z-10 min-w-0", Children = [textNode] },
                ],
            };
        }

        return textNode;
    }

    private static Node BuildSparklineNode(DataGridColumn col, object? value)
    {
        double[] series = DataGridSparklineSvg.ExtractSeries(value);
        if (series.Length == 0)
        {
            return new Span("—") { Class = "text-[11px] text-muted" };
        }
        string color = !string.IsNullOrEmpty(col.SparklineColor) ? col.SparklineColor! : "var(--arc-accent)";
        SvgDocument? doc = DataGridSparklineSvg.Build(series, col.SparklineMode, width: 88, height: 22, strokeColor: color);
        if (doc is null) return new Span("—") { Class = "text-[11px] text-muted" };
        var svg = new AwAUI.UI.Svg(doc) { Class = "h-[22px] w-[88px] shrink-0" };
        svg.Attributes["data-slot"] = "arc-datagrid-sparkline";
        svg.Attributes["aria-label"] = $"Sparkline ({series.Length} points)";
        return svg;
    }

    private static Node BuildConditionalIcon(DataGridConditionalIconSet iconSet, int level)
    {
        (SvgDocument doc, string colorClass) = (iconSet, Math.Clamp(level, 0, 2)) switch
        {
            (DataGridConditionalIconSet.Arrows, 2) => (ArcIcons.ArrowUp, "text-success"),
            (DataGridConditionalIconSet.Arrows, 1) => (ArcIcons.ArrowRight, "text-warning"),
            (DataGridConditionalIconSet.Arrows, _) => (ArcIcons.ArrowDown, "text-danger"),
            (DataGridConditionalIconSet.Trend, 2) => (ArcIcons.TrendingUp, "text-success"),
            (DataGridConditionalIconSet.Trend, 1) => (ArcIcons.Minus, "text-warning"),
            (DataGridConditionalIconSet.Trend, _) => (ArcIcons.TrendingDown, "text-danger"),
            (DataGridConditionalIconSet.Checks, 2) => (ArcIcons.CircleCheck, "text-success"),
            (DataGridConditionalIconSet.Checks, 1) => (ArcIcons.CircleAlert, "text-warning"),
            (DataGridConditionalIconSet.Checks, _) => (ArcIcons.CircleX, "text-danger"),
            (_, 2) => (ArcIcons.CircleDot, "text-success"),
            (_, 1) => (ArcIcons.CircleDot, "text-warning"),
            _ => (ArcIcons.CircleDot, "text-danger"),
        };
        var icon = ArcDataGridParts.Glyph(doc, "size-3 shrink-0 " + colorClass);
        icon.Attributes["data-slot"] = "arc-datagrid-cond-icon";
        return icon;
    }

    private static Node BuildHighlightedTextNode(
        string text,
        string className,
        string? findQuery,
        bool findMatchCase,
        bool findUseRegex,
        string? searchQuery)
    {
        string? activeQuery = !string.IsNullOrEmpty(findQuery)
            ? findQuery
            : (!string.IsNullOrWhiteSpace(searchQuery) ? searchQuery!.Trim() : null);

        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(activeQuery))
        {
            return new UIText(text) { Class = className };
        }

        bool useRegex = !string.IsNullOrEmpty(findQuery) && findUseRegex;
        bool matchCase = !string.IsNullOrEmpty(findQuery) && findMatchCase;
        List<(string Text, bool Highlighted)> segments = DataGridSearchHighlighter.SplitSegments(text, activeQuery, matchCase, useRegex);
        if (segments.Count == 1 && !segments[0].Highlighted)
        {
            return new UIText(text) { Class = className };
        }

        var kids = new NodeList(segments.Count);
        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.Highlighted)
            {
                var mark = new Span(seg.Text)
                {
                    Class = "rounded-[2px] bg-warning-subtle px-0.5 text-foreground",
                };
                mark.Attributes["data-slot"] = "arc-datagrid-highlight";
                kids.Add(mark);
            }
            else
            {
                kids.Add(new Span(seg.Text));
            }
        }
        return new Span { Class = className, Children = kids };
    }

    private Node BuildTotalsRow(
        DataGridView view,
        DataGridViewportLayout layout,
        double gutterW,
        double detailW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        int visCenterStart,
        int visCenterEnd,
        double leftSpacerW,
        double rightSpacerW)
    {
        string? openAggTarget = _aggMenuTarget.Peek();
        var cells = new NodeList(view.VisibleColumns.Count + 2);
        if (gutterW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky left-0 z-30 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                Children = [new Span("Σ") { Class = "text-xs font-semibold text-muted" }],
            });
        }
        if (detailW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky z-30 shrink-0 border-r border-border-subtle bg-surface",
                Style = FormattableString.Invariant($"flex: 0 0 {detailW:0}px; width: {detailW:0}px; left: {gutterW:0}px;"),
            });
        }

        AppendVisibleColumnRange(leftPinCount, rightPinStart, view.VisibleColumns.Count, visCenterStart, visCenterEnd, leftSpacerW, rightSpacerW, cells, c =>
        {
            DataGridColumn col = view.VisibleColumns[c];
            double colW = layout.ColumnWidths[c];
            IReadOnlyList<DataGridAggregateResult>? results =
                _remoteAllTotals is not null && _remoteAllTotals.TryGetValue(col.Key, out var rAll)
                    ? rAll
                    : (view.AllTotals.TryGetValue(col.Key, out var localAll) ? localAll : null);

            Node content;
            if (results is { Count: > 0 })
            {
                var lines = new NodeList(results.Count);
                for (int i = 0; i < results.Count; i++)
                {
                    DataGridAggregateResult ar = results[i];
                    lines.Add(new Div
                    {
                        Class = "inline-flex items-center gap-1 text-[11px] font-medium tabular-nums text-foreground",
                        Children =
                        [
                            new Span(ar.Label) { Class = "text-[10px] font-normal text-muted" },
                            i == 0
                                ? new ArcRollingDigits { Text = ar.Format(col, EffectiveCulture) }
                                : new UIText(ar.Format(col, EffectiveCulture)),
                        ],
                    });
                }
                content = results.Count == 1
                    ? lines[0]
                    : new Div { Class = "flex flex-col items-end leading-tight", Children = lines };
            }
            else if (c == 0)
            {
                int rowTotal = RemoteSource is not null ? _remoteTotalCount.Value : view.FilteredRows.Count;
                content = new Div
                {
                    Class = "inline-flex items-center gap-1 text-xs font-medium text-muted tabular-nums",
                    Children =
                    [
                        new ArcRollingDigits { Text = rowTotal.ToString("N0", CultureInfo.InvariantCulture) },
                        new UIText("rows"),
                    ],
                };
            }
            else
            {
                content = new Span(string.Empty);
            }

            string targetId = "tot:" + col.Key;
            bool menuOpen = string.Equals(openAggTarget, targetId, StringComparison.Ordinal);

            var totCell = new Div
            {
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    "flex min-h-9 shrink-0 items-center overflow-hidden bg-surface px-3 cursor-pointer hover:bg-surface-muted/50",
                    AlignClass(col.EffectiveAlign)),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                Children = [content],
            };
            totCell.Attributes["data-col-key"] = col.Key;
            return BuildAnchoredPopover(
                key: "tot-" + col.Key,
                open: menuOpen,
                onOpenChange: open =>
                {
                    if (open)
                    {
                        _aggMenuTarget.Value = targetId;
                        _columnsMenuOpen.Value = false;
                        _groupMenuOpen.Value = false;
                        _exportMenuOpen.Value = false;
                        _historyMenuOpen.Value = false;
                        _openFilterColKey.Value = null;
                    }
                    else if (string.Equals(_aggMenuTarget.Peek(), targetId, StringComparison.Ordinal))
                    {
                        _aggMenuTarget.Value = null;
                    }
                },
                trigger: totCell,
                contentItemsFactory: () => BuildAggregateSelectorMenuItems(col),
                contentClass: "z-50 flex min-w-[140px] max-w-[calc(100vw-16px)] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating outline-none",
                side: Side.Top,
                align: PopperAlign.End,
                contentSlot: "arc-datagrid-aggregate-menu");
        });

        var row = new Div
        {
            Class = "sticky bottom-0 z-20 flex w-full items-stretch border-t border-border bg-surface",
            Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
            Children = cells,
        };
        row.Attributes["data-slot"] = "arc-datagrid-totals";
        return row;
    }

    private NodeList BuildAggregateSelectorMenuItems(DataGridColumn col)
    {
        DataGridAggregate[] kinds =
        [
            DataGridAggregate.None,
            DataGridAggregate.Sum,
            DataGridAggregate.Avg,
            DataGridAggregate.Min,
            DataGridAggregate.Max,
            DataGridAggregate.Count,
        ];
        IReadOnlyList<DataGridAggregateDefinition> current = DataGridView.ResolveColumnAggregates(col, _aggregateOverrides.Peek());
        var activeKinds = new HashSet<DataGridAggregate>(current.Select(static d => d.Kind));

        var items = new NodeList(kinds.Length);
        for (int i = 0; i < kinds.Length; i++)
        {
            DataGridAggregate k = kinds[i];
            bool active = k == DataGridAggregate.None ? activeKinds.Count == 0 : activeKinds.Contains(k);
            var btn = new UIButton
            {
                Key = "aggopt-" + k,
                Class = ArcDataGridParts.Cn(
                    "flex w-full items-center justify-between gap-2 rounded-[4px] border-0 px-2 py-1 text-left text-xs cursor-pointer",
                    active ? "bg-accent-subtle text-accent font-medium" : "bg-transparent text-foreground hover:bg-surface-muted"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    bool multi = ArcPlatformShortcuts.HasPrimaryModifier(e.Modifiers) || (e.Modifiers & KeyModifiers.Shift) != 0;
                    SetColumnAggregateOverride(col.Key, k, toggleMulti: multi);
                    if (!multi) _aggMenuTarget.Value = null;
                },
                Children =
                [
                    new UIText(k == DataGridAggregate.None ? "None" : k.ToString()),
                    active ? ArcDataGridParts.Glyph(ArcIcons.Check, "size-3 text-accent") : new Span(string.Empty),
                ],
            };
            btn.Attributes["type"] = "button";
            items.Add(btn);
        }

        return items;
    }

    private static string AlignClass(DataGridAlign align) => align switch
    {
        DataGridAlign.Right => "justify-end text-right",
        DataGridAlign.Center => "justify-center text-center",
        _ => "justify-start text-left",
    };

    private static string BuildStickyColStyle(double colW, double leftOffset, double rightOffset)
    {
        if (leftOffset >= 0.0)
        {
            return FormattableString.Invariant($"flex: 0 0 {colW:0}px; width: {colW:0}px; left: {leftOffset:0}px;");
        }
        if (rightOffset >= 0.0)
        {
            return FormattableString.Invariant($"flex: 0 0 {colW:0}px; width: {colW:0}px; right: {rightOffset:0}px;");
        }
        return FormattableString.Invariant($"flex: 0 0 {colW:0}px; width: {colW:0}px;");
    }

    private static string BuildStickyColClass(
        int colIdx,
        double leftOffset,
        double rightOffset,
        int leftPinCount,
        int rightPinStart,
        bool isHeader)
    {
        string z = isHeader ? "z-30 bg-surface-muted/95" : "z-10 bg-surface";
        if (leftOffset >= 0.0)
        {
            string edge = colIdx == leftPinCount - 1 ? "border-r border-border arc-dg-pin-left-edge" : string.Empty;
            return ArcDataGridParts.Cn("sticky", z, edge);
        }
        if (rightOffset >= 0.0)
        {
            string edge = colIdx == rightPinStart ? "border-l border-border arc-dg-pin-right-edge" : string.Empty;
            return ArcDataGridParts.Cn("sticky", z, edge);
        }
        return "relative";
    }

    private static Node BuildStatusBadge(string value)
    {
        BadgeVariant variant = BadgeVariant.Secondary;
        if (value.Equals("active", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("healthy", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("paid", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("done", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("live", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Success;
        }
        else if (value.Equals("committed", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("in progress", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Accent;
        }
        else if (value.Equals("pending", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("review", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("warning", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Warning;
        }
        else if (value.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("blocked", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("error", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Danger;
        }

        return new Badge { Variant = variant, ShowDot = true, Children = [new UIText(value)] };
    }
}
