using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Renders a single realized <see cref="TreeTableLine"/> row with fixed <c>RowHeight</c>,
/// crisp vertical tree indent guide hairlines, rotating chevron, tri-state checkbox,
/// and OKLCH-tinted stripe/selection/hover surfaces.
/// Mirrors <c>TKCode.Arc/Tables/TreeTable/TreeTableRow.cs</c>.
/// </summary>
internal static class TreeTableRowRenderer
{
    public static Div BuildRow(
        TreeTableLine line,
        IReadOnlyList<TreeTableColumn> columns,
        bool selectable,
        bool readOnly,
        TreeTableCheckState checkState,
        TreeNodeLoadState loadState,
        Func<string, string, string?>? aggregateLookup,
        bool isFocused,
        bool isHovered,
        bool striped,
        bool showGuides,
        string? activeBranchId,
        TreeTablePalette palette,
        ArcMotionLevel motionLevel,
        Action<string, bool> onSetExpanded,
        Action<string> onToggleSelection,
        Action<TreeTableRow> onRowClick,
        Action<KeyEvent, int> onRowKeyDown,
        Ref<Element>? rowRef = null,
        bool isExiting = false,
        Action<string, Ref<Element>>? onRegisterGuideRef = null,
        bool tableEditable = false,
        Func<TreeTableRow, string, string>? resolveCellValue = null,
        (string RowId, string ColumnKey)? editingCell = null,
        string? editDraft = null,
        string? editError = null,
        Action<string, string>? onBeginEdit = null,
        Action<string>? onSetDraft = null,
        Func<bool>? onCommitEdit = null,
        Action? onCancelEdit = null)
    {
        var row = line.Row;
        int depth = line.Depth;
        bool hasChildren = line.HasChildren;
        bool isExpanded = line.Expanded;
        bool isSelected = checkState == TreeTableCheckState.Checked;
        bool isMixed = checkState == TreeTableCheckState.Indeterminate;
        bool isOddStripe = striped && (line.VisibleIndex & 1) == 1;
        int rowIndex = line.VisibleIndex;
        bool checkDisabled = row.Disabled || readOnly;

        var rowCells = new NodeList(columns.Count + (selectable ? 1 : 0));

        if (selectable)
        {
            string rowId = row.Id;
            var cb = new UIButton
            {
                Disabled = checkDisabled,
                Class = ArcParts.Cn(
                    "inline-flex size-4 items-center justify-center rounded border outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    readOnly && !row.Disabled ? "cursor-default opacity-60" : "cursor-pointer disabled:opacity-40",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                    isSelected || isMixed
                        ? "border-accent bg-accent text-accent-foreground"
                        : readOnly
                            ? "border-border-strong bg-surface"
                            : "border-border-strong bg-surface hover:border-foreground"),
                OnClick = checkDisabled
                    ? null
                    : e =>
                    {
                        e.StopPropagation();
                        onToggleSelection(rowId);
                    },
                Children = isSelected
                    ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")]
                    : isMixed
                        ? [ArcParts.Glyph(ArcIcons.Minus, "size-3 pointer-events-none")]
                        : new NodeList(),
            };
            cb.Attributes["type"] = "button";
            cb.Attributes["tabindex"] = "-1";
            cb.Attributes["role"] = "checkbox";
            cb.Attributes["aria-checked"] = isSelected ? "true" : isMixed ? "mixed" : "false";
            cb.Attributes["aria-label"] = "Select " + row.Id;
            cb.Attributes["data-slot"] = "arc-tree-table-checkbox";
            if (readOnly)
            {
                cb.Attributes["aria-disabled"] = "true";
                cb.Attributes["data-readonly"] = "true";
            }
            if (isMixed)
            {
                cb.Attributes["data-indeterminate"] = "true";
            }

            rowCells.Add(new Div
            {
                Class = "flex shrink-0 items-center justify-center",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px;", palette.CheckColumnWidth),
                Children = [cb],
            });
        }

        for (int c = 0; c < columns.Count; c++)
        {
            var col = columns[c];
            string? aggregated = aggregateLookup?.Invoke(row.Id, col.Key);
            bool isAggregated = aggregated is not null;
            string cellText;
            if (isAggregated)
            {
                cellText = aggregated!;
            }
            else if (resolveCellValue is not null)
            {
                cellText = resolveCellValue(row, col.Key);
            }
            else
            {
                row.Cells.TryGetValue(col.Key, out string? rawText);
                cellText = rawText ?? "";
            }

            bool isCellEditable = !isExiting && !readOnly && !row.Disabled && !isAggregated && (tableEditable || col.Editable);
            bool isEditingThisCell = !isExiting && editingCell is { } ec
                && string.Equals(ec.RowId, row.Id, StringComparison.Ordinal)
                && string.Equals(ec.ColumnKey, col.Key, StringComparison.Ordinal);

            string capturedRowId = row.Id;
            string capturedColKey = col.Key;

            Node BuildCellBody(bool isTreeCol)
            {
                if (isEditingThisCell && onSetDraft is not null && onCommitEdit is not null && onCancelEdit is not null)
                {
                    var editCtx = new TreeTableCellEditContext(
                        row,
                        col,
                        cellText,
                        editDraft ?? cellText,
                        editError,
                        onSetDraft,
                        onCommitEdit,
                        onCancelEdit);

                    Node editorNode = col.CellEditorTemplate is not null
                        ? col.CellEditorTemplate(editCtx)
                        : BuildDefaultEditor(editCtx);

                    var editWrapChildren = new NodeList(2) { editorNode };
                    if (!string.IsNullOrEmpty(editError))
                    {
                        var errBadge = new Span(editError)
                        {
                            Class = "shrink-0 rounded bg-danger-subtle px-1.5 py-0.5 text-[11px] font-medium text-danger whitespace-nowrap",
                        };
                        errBadge.Attributes["data-slot"] = "arc-tree-table-cell-error";
                        errBadge.Attributes["role"] = "alert";
                        editWrapChildren.Add(errBadge);
                    }

                    var editWrap = new Div
                    {
                        Class = "flex min-w-0 flex-1 items-center gap-1.5",
                        OnClick = e => e.StopPropagation(),
                        OnDoubleClick = e => e.StopPropagation(),
                        OnKeyDown = e => e.StopPropagation(),
                        Children = editWrapChildren,
                    };
                    editWrap.Attributes["data-slot"] = "arc-tree-table-cell-editor-host";
                    return editWrap;
                }

                if (col.CellTemplate is not null)
                {
                    var cellCtx = new TreeTableCellContext(
                        row,
                        col,
                        cellText,
                        depth,
                        hasChildren,
                        isExpanded,
                        isSelected,
                        isAggregated,
                        isCellEditable,
                        () =>
                        {
                            if (isCellEditable) onBeginEdit?.Invoke(capturedRowId, capturedColKey);
                        });
                    return col.CellTemplate(cellCtx);
                }

                return new UIText(cellText)
                {
                    Class = isTreeCol
                        ? ArcParts.Cn("min-w-0 truncate text-sm", hasChildren ? "font-medium text-foreground" : "text-foreground")
                        : "truncate",
                };
            }

            string alignClass = col.AlignRight ? "justify-end text-right tabular-nums" : "justify-start text-left";
            string flexClass = string.IsNullOrWhiteSpace(col.Width)
                ? (c == 0 ? "flex-[1.6] min-w-[160px]" : "flex-1 min-w-[96px]")
                : "shrink-0";
            string? widthStyle = string.IsNullOrWhiteSpace(col.Width) ? null : "width: " + col.Width + ";";

            if (c == 0)
            {
                // Tree column: vertical indent guides + indented chevron + icon + label/template/editor + badge
                int guideCount = showGuides ? Math.Min(depth, line.AncestorIds.Length) : 0;
                var treeCellChildren = new NodeList(guideCount + 4);

                for (int level = 0; level < guideCount; level++)
                {
                    bool isActiveGuide = activeBranchId is not null
                        && string.Equals(line.AncestorIds[level], activeBranchId, StringComparison.Ordinal);
                    double guideX = Math.Round(palette.TreeCellMargin + level * palette.IndentWidth + palette.ChevronExtent * 0.5);
                    Ref<Element>? guideRef = null;
                    if (!isExiting && onRegisterGuideRef is not null)
                    {
                        guideRef = new Ref<Element>();
                        onRegisterGuideRef(line.AncestorIds[level], guideRef);
                    }
                    var guide = new Div
                    {
                        Ref = guideRef,
                        Class = "pointer-events-none absolute top-0 bottom-0",
                        Style = string.Format(
                            CultureInfo.InvariantCulture,
                            "left: {0:0}px; width: 1px; background-color: {1};",
                            guideX,
                            isActiveGuide ? palette.GuideActiveColorCss : palette.GuideColorCss),
                    };
                    guide.Attributes["data-slot"] = "arc-tree-table-guide";
                    guide.Attributes["data-level"] = level.ToString(CultureInfo.InvariantCulture);
                    if (isActiveGuide)
                    {
                        guide.Attributes["data-active"] = "true";
                    }
                    treeCellChildren.Add(guide);
                }

                if (hasChildren)
                {
                    if (loadState == TreeNodeLoadState.Loading)
                    {
                        var spinner = new Div
                        {
                            Class = "inline-flex items-center justify-center shrink-0 text-muted",
                            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; height: {0:0}px;", palette.ChevronExtent),
                            Children = [new ArcSpinner { Class = "size-3.5 pointer-events-none" }],
                        };
                        spinner.Attributes["data-slot"] = "arc-tree-table-spinner";
                        spinner.Attributes["aria-hidden"] = "true";
                        treeCellChildren.Add(spinner);
                    }
                    else
                    {
                        string rowId = row.Id;
                        bool nextExpanded = !isExpanded;
                        treeCellChildren.Add(TreeTableGlyphButton.BuildChevron(
                            isExpanded,
                            palette,
                            motionLevel,
                            e =>
                            {
                                e.StopPropagation();
                                onSetExpanded(rowId, nextExpanded);
                            }));
                    }
                }
                else
                {
                    treeCellChildren.Add(new Div
                    {
                        Class = "shrink-0",
                        Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; height: {0:0}px;", palette.ChevronExtent),
                    });
                }

                if (row.Icon is not null)
                {
                    treeCellChildren.Add(ArcParts.Glyph(row.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
                }

                treeCellChildren.Add(BuildCellBody(isTreeCol: true));

                if (!isEditingThisCell && !string.IsNullOrEmpty(row.Badge))
                {
                    treeCellChildren.Add(new Span(row.Badge)
                    {
                        Class = "ml-1.5 inline-flex items-center rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary shrink-0",
                    });
                }

                double padLeft = palette.TreeCellMargin + depth * palette.IndentWidth;
                string treeCellStyle = string.Format(
                    CultureInfo.InvariantCulture,
                    "height: {0:0}px; padding-left: {1:0}px; padding-right: {2:0}px;{3}",
                    palette.RowHeight,
                    padLeft,
                    palette.CellInlinePadding,
                    widthStyle is null ? "" : " " + widthStyle);

                var treeCell = new Div
                {
                    Class = ArcParts.Cn("relative flex items-center gap-1.5 min-w-0", flexClass),
                    Style = treeCellStyle,
                    OnDoubleClick = isCellEditable && !isEditingThisCell && onBeginEdit is not null
                        ? e =>
                        {
                            e.StopPropagation();
                            onBeginEdit(capturedRowId, capturedColKey);
                        }
                        : null,
                    Children = treeCellChildren,
                };
                treeCell.Attributes["role"] = "gridcell";
                treeCell.Attributes["data-col-key"] = col.Key;
                if (isCellEditable) treeCell.Attributes["data-editable"] = "true";
                if (isEditingThisCell) treeCell.Attributes["data-editing"] = "true";
                if (isAggregated)
                {
                    treeCell.Attributes["data-aggregated"] = "true";
                }
                rowCells.Add(treeCell);
            }
            else
            {
                var valueCell = new Div
                {
                    Class = ArcParts.Cn(
                        "flex items-center text-sm min-w-0",
                        isAggregated ? "font-medium text-foreground" : "text-secondary",
                        alignClass,
                        flexClass),
                    Style = string.Format(
                        CultureInfo.InvariantCulture,
                        "padding-left: {0:0}px; padding-right: {0:0}px;{1}",
                        palette.CellInlinePadding,
                        widthStyle is null ? "" : " " + widthStyle),
                    OnDoubleClick = isCellEditable && !isEditingThisCell && onBeginEdit is not null
                        ? e =>
                        {
                            e.StopPropagation();
                            onBeginEdit(capturedRowId, capturedColKey);
                        }
                        : null,
                    Children = [BuildCellBody(isTreeCol: false)],
                };
                valueCell.Attributes["role"] = "gridcell";
                valueCell.Attributes["data-col-key"] = col.Key;
                if (isCellEditable) valueCell.Attributes["data-editable"] = "true";
                if (isEditingThisCell) valueCell.Attributes["data-editing"] = "true";
                if (isAggregated)
                {
                    valueCell.Attributes["data-aggregated"] = "true";
                    valueCell.Attributes["title"] = col.Aggregate == TreeTableAggregateKind.Custom
                        ? "Roll-up (Custom)"
                        : "Roll-up (" + col.Aggregate + ")";
                }
                rowCells.Add(valueCell);
            }
        }

        // Compute OKLCH row background (Selected > Hover > Stripe > Transparent)
        string? rowBgCss = null;
        if (isSelected)
        {
            rowBgCss = palette.SelectedBgCss;
        }
        else if (isHovered)
        {
            rowBgCss = isOddStripe ? palette.StripeHoverBgCss : palette.RowHoverBgCss;
        }
        else if (isOddStripe)
        {
            rowBgCss = palette.StripeBgCss;
        }

        string rowStyle = rowBgCss is not null
            ? string.Format(CultureInfo.InvariantCulture, "height: {0:0}px; background-color: {1};", palette.RowHeight, rowBgCss)
            : string.Format(CultureInfo.InvariantCulture, "height: {0:0}px;", palette.RowHeight);

        var currentRow = row;
        string currentRowId = row.Id;
        var rowNode = new Div
        {
            Key = currentRowId,
            Ref = rowRef,
            Role = isExiting ? Role.Presentation : Role.Row,
            TabIndex = isExiting ? -1 : 0,
            Class = ArcParts.Cn(
                "flex w-full items-center border-b border-border-subtle last:border-b-0 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                isExiting || row.Disabled ? "opacity-50 pointer-events-none" : "cursor-pointer",
                !isExiting && isFocused ? "ring-1 ring-inset ring-accent/45" : null),
            Style = rowStyle,
            OnClick = isExiting ? null : _ => onRowClick(currentRow),
            OnKeyDown = isExiting ? null : e => onRowKeyDown(e, rowIndex),
            Children = rowCells,
        };

        if (isExiting)
        {
            rowNode.Attributes["aria-hidden"] = "true";
            rowNode.Attributes["data-slot"] = "arc-tree-table-row-exiting";
            return rowNode;
        }
        rowNode.Attributes["data-slot"] = "arc-tree-table-row";
        rowNode.Attributes["data-row-id"] = currentRowId;
        rowNode.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
        rowNode.Attributes["aria-level"] = (depth + 1).ToString(CultureInfo.InvariantCulture);
        rowNode.Attributes["aria-posinset"] = line.PositionInSet.ToString(CultureInfo.InvariantCulture);
        rowNode.Attributes["aria-setsize"] = line.SizeOfSet.ToString(CultureInfo.InvariantCulture);
        if (hasChildren)
        {
            rowNode.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
        }
        if (loadState != TreeNodeLoadState.Idle)
        {
            rowNode.Attributes["data-load-state"] = loadState.ToString().ToLowerInvariant();
            if (loadState == TreeNodeLoadState.Loading)
            {
                rowNode.Attributes["aria-busy"] = "true";
            }
        }
        if (isSelected)
        {
            rowNode.Attributes["data-selected"] = "true";
            rowNode.Attributes["aria-selected"] = "true";
        }
        if (isOddStripe)
        {
            rowNode.Attributes["data-striped"] = "true";
        }

        return rowNode;
    }

    public static Div BuildStatusChildRow(
        TreeTableLine parentLine,
        TreeNodeLoadState loadState,
        string? errorMessage,
        int columnCount,
        bool selectable,
        TreeTablePalette palette,
        ArcMotionLevel motionLevel,
        Action<string> onRetry)
    {
        int childDepth = parentLine.Depth + 1;
        double padLeft = palette.TreeCellMargin + childDepth * palette.IndentWidth + palette.ChevronExtent + 6;
        bool isError = loadState == TreeNodeLoadState.Error;
        string parentId = parentLine.Row.Id;

        var content = new NodeList(3);
        if (isError)
        {
            content.Add(ArcParts.Glyph(ArcIcons.TriangleAlert, "size-3.5 shrink-0 text-danger pointer-events-none"));
            content.Add(new UIText(string.IsNullOrWhiteSpace(errorMessage) ? "Failed to load items." : errorMessage!)
            {
                Class = "min-w-0 truncate text-xs text-danger",
            });
            var retryBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "ml-2 inline-flex shrink-0 items-center gap-1 rounded-control border border-border bg-surface px-2 py-0.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    onRetry(parentId);
                },
                Children =
                [
                    ArcParts.Glyph(ArcIcons.RefreshCw, "size-3 pointer-events-none"),
                    new UIText("Retry"),
                ],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-tree-table-retry";
            retryBtn.Attributes["aria-label"] = "Retry loading " + parentId;
            content.Add(retryBtn);
        }
        else
        {
            content.Add(new ArcSpinner { Class = "size-3.5 shrink-0 text-muted pointer-events-none" });
            content.Add(new UIText("Loading…")
            {
                Class = "text-xs text-muted",
            });
        }

        double checkOffset = selectable ? palette.CheckColumnWidth : 0;
        var statusCell = new Div
        {
            Class = "flex min-w-0 flex-1 items-center gap-2",
            Children = content,
        };
        statusCell.Attributes["role"] = "gridcell";
        var rowNode = new Div
        {
            Key = (isError ? "__tt-err-" : "__tt-load-") + parentId,
            Role = Role.Row,
            Class = "flex w-full items-center border-b border-border-subtle last:border-b-0 text-xs",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "height: {0:0}px; padding-left: {1:0}px; padding-right: {2:0}px;",
                palette.RowHeight,
                checkOffset + padLeft,
                palette.CellInlinePadding),
            Children = [statusCell],
        };
        rowNode.Attributes["aria-level"] = (childDepth + 1).ToString(CultureInfo.InvariantCulture);
        rowNode.Attributes["data-slot"] = isError ? "arc-tree-table-error-row" : "arc-tree-table-loading-row";
        rowNode.Attributes["data-parent-id"] = parentId;
        rowNode.Attributes["aria-colspan"] = (columnCount + (selectable ? 1 : 0)).ToString(CultureInfo.InvariantCulture);
        if (isError)
        {
            rowNode.Attributes["role"] = "row";
        }
        else
        {
            rowNode.Attributes["aria-busy"] = "true";
        }
        return rowNode;
    }

    private static UIInput BuildDefaultEditor(TreeTableCellEditContext ctx)
    {
        var input = new UIInput
        {
            Value = ctx.DraftValue,
            Class = ArcParts.Cn(
                "h-7 min-w-0 flex-1 rounded-control border bg-surface px-2 text-xs text-foreground outline-none focus:ring-2",
                string.IsNullOrEmpty(ctx.Error)
                    ? "border-accent focus:ring-focus-ring"
                    : "border-danger focus:ring-danger/40"),
            OnInput = e => ctx.SetDraft(e.Value),
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    ctx.Commit();
                }
                else if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    ctx.Cancel();
                }
            },
        };
        input.Attributes["data-slot"] = "arc-tree-table-cell-editor";
        input.Attributes["aria-label"] = "Edit " + ctx.Column.Header;
        if (!string.IsNullOrEmpty(ctx.Error))
        {
            input.Attributes["aria-invalid"] = "true";
        }
        return input;
    }
}
