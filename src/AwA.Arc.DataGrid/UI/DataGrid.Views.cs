using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIImage = AwAUI.UI.Image;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private Node BuildAlternateViewViewport(
        DataGridStore store,
        DataGridView view,
        DataGridViewMode mode,
        DataGridConditionalFormatEngine condEngine,
        string? searchQuery,
        string? findQuery,
        double viewHeight)
    {
        if (view.FilteredRows.Count == 0)
        {
            return BuildEmptyStateOverlay(HasAnyActiveFilter);
        }

        var cards = new NodeList(view.FilteredRows.Count);
        IReadOnlyList<DataGridColumn> cols = view.VisibleColumns;

        for (int r = 0; r < view.FilteredRows.Count; r++)
        {
            DataGridRow row = view.FilteredRows[r];
            bool isChecked = _selection.SelectedRowIds.Contains(row.Id);
            string? rowCondStyle = condEngine.EvaluateRowStyle(store, row);

            Node customNode;
            if (mode == DataGridViewMode.Card && CardTemplate is { } cardTpl)
            {
                customNode = cardTpl(row, view);
            }
            else if (mode == DataGridViewMode.Tile && TileTemplate is { } tileTpl)
            {
                customNode = tileTpl(row, view);
            }
            else if (mode == DataGridViewMode.Layout && LayoutTemplate is { } layoutTpl)
            {
                customNode = layoutTpl(row, view);
            }
            else
            {
                customNode = BuildDefaultCardItem(store, view, row, cols, mode, condEngine, isChecked, searchQuery, findQuery);
            }

            var wrapper = new Div
            {
                Key = $"vm-{mode}-{row.Id}",
                Class = ArcDataGridParts.Cn(
                    mode switch
                    {
                        DataGridViewMode.Tile => "flex flex-col rounded-control border p-2.5 transition-colors cursor-pointer",
                        DataGridViewMode.Layout => "flex w-full flex-col rounded-panel border p-3.5 transition-colors cursor-pointer",
                        _ => "flex flex-col rounded-panel border p-3 transition-colors cursor-pointer",
                    },
                    isChecked ? "border-accent bg-accent-subtle/25" : "border-border-subtle bg-surface hover:bg-surface-muted/40"),
                Style = rowCondStyle ?? string.Empty,
                OnClick = _ => OnRowClick?.Invoke(row),
                Children = [customNode],
            };
            wrapper.Attributes["data-slot"] = $"arc-datagrid-{mode.ToString().ToLowerInvariant()}-item";
            wrapper.Attributes["data-row-id"] = row.Id;
            cards.Add(wrapper);
        }

        string containerClass = mode switch
        {
            DataGridViewMode.Tile => "grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-2.5 p-3 overflow-auto",
            DataGridViewMode.Layout => "flex flex-col gap-2.5 p-3 overflow-auto",
            _ => "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3 p-3 overflow-auto",
        };

        var scroller = new Div
        {
            Class = containerClass,
            Style = FormattableString.Invariant($"max-height: {viewHeight:0}px;"),
            Children = cards,
        };
        scroller.Attributes["data-slot"] = $"arc-datagrid-view-{mode.ToString().ToLowerInvariant()}";
        return scroller;
    }

    private Node BuildDefaultCardItem(
        DataGridStore store,
        DataGridView view,
        DataGridRow row,
        IReadOnlyList<DataGridColumn> cols,
        DataGridViewMode mode,
        DataGridConditionalFormatEngine condEngine,
        bool isChecked,
        string? searchQuery,
        string? findQuery)
    {
        string? titleText = cols.Count > 0 ? store.GetFormattedValue(row.Id, cols[0].Key, EffectiveCulture) : row.Id;
        var headerKids = new NodeList();
        if (ShowCheckboxes)
        {
            headerKids.Add(new Checkbox
            {
                Checked = isChecked,
                CheckedChanged = chk =>
                {
                    _selection.SetRowChecked(row.Id, chk);
                    OnSelectionChanged?.Invoke(_selection);
                    BumpRevision();
                },
            });
        }
        headerKids.Add(BuildHighlightedTextNode(
            titleText,
            "truncate text-xs font-semibold text-foreground",
            findQuery,
            _findMatchCase.Value,
            _findRegex.Value,
            searchQuery));

        if (HasMasterDetail)
        {
            bool expanded = _expandedDetailIds.Value.Contains(row.Id);
            headerKids.Add(MakeSmallIconBtn(
                expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight,
                expanded ? "Collapse details" : "Expand details",
                () => ToggleDetail(row.Id)));
        }

        var fields = new NodeList();
        int startCol = 1;
        int maxFields = mode == DataGridViewMode.Tile ? Math.Min(cols.Count, 4) : cols.Count;
        for (int c = startCol; c < maxFields; c++)
        {
            DataGridColumn col = cols[c];
            object? val = store.GetValue(row.Id, col.Key);
            string formatted = DataGridValueFormat.Format(val, col, row, EffectiveCulture);
            DataGridConditionalCellResult cond = condEngine.EvaluateCell(col, row, val);

            Node valNode = col.ColumnType switch
            {
                DataGridColumnType.Badge => BuildStatusBadge(formatted),
                DataGridColumnType.Image when val is string imgSrc && imgSrc.Length > 0 =>
                    new UIImage { Source = imgSrc, Alt = col.Header, Class = "size-7 rounded object-cover border border-border-subtle" },
                DataGridColumnType.Sparkline => BuildSparklineNode(col, val),
                _ => BuildHighlightedTextNode(
                    formatted,
                    ArcDataGridParts.Cn("truncate text-xs", col.IsNumeric ? "font-medium tabular-nums text-foreground" : "text-secondary"),
                    findQuery,
                    _findMatchCase.Value,
                    _findRegex.Value,
                    searchQuery),
            };

            fields.Add(new Div
            {
                Key = "cf-" + col.Key,
                Class = mode == DataGridViewMode.Layout
                    ? "flex items-center gap-2 min-w-[140px]"
                    : "flex items-center justify-between gap-2",
                Style = cond.InlineStyle ?? string.Empty,
                Children =
                [
                    new UIText(col.Header) { Class = "text-[11px] text-muted shrink-0" },
                    valNode,
                ],
            });
        }

        var bodyKids = new NodeList
        {
            new Div { Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-1.5 mb-1.5", Children = headerKids },
            new Div
            {
                Class = mode == DataGridViewMode.Layout ? "flex flex-wrap gap-x-5 gap-y-1.5" : "flex flex-col gap-1",
                Children = fields,
            },
        };

        if (HasMasterDetail && _expandedDetailIds.Value.Contains(row.Id))
        {
            bodyKids.Add(new Div
            {
                Class = "mt-2 border-t border-border-subtle pt-2",
                Children = [BuildDetailInlineSnippet(row)],
            });
        }

        return new Div { Class = "flex flex-col", Children = bodyKids };
    }

    private Node BuildDetailInlineSnippet(DataGridRow row)
    {
        if (DetailRowBuilder is not null) return DetailRowBuilder(row);
        if (DetailTabs is { Count: > 0 } tabs)
        {
            return BuildDetailTabBody(row, FindActiveDetailTab(row.Id, tabs)!);
        }
        if (DetailAsyncLoader is not null)
        {
            return BuildAsyncDetailBody(row.Id, row, DetailAsyncLoader);
        }
        return new UIText("No details") { Class = "text-xs text-muted" };
    }

    private Node BuildLoadingOverlay()
    {
        var overlay = new Div
        {
            Class = "flex h-48 w-full flex-col items-center justify-center gap-2 text-xs text-muted",
            Children =
            [
                new ArcSpinner { Class = "size-5 text-accent" },
                new UIText("Loading data...") { Class = "text-xs font-medium text-secondary" },
            ],
        };
        overlay.Attributes["role"] = "status";
        overlay.Attributes["aria-live"] = "polite";
        overlay.Attributes["data-slot"] = "arc-datagrid-loading";
        return overlay;
    }

    private Node BuildErrorStateOverlay(string errorMessage, Action retryAction)
    {
        var retryBtn = new UIButton("Retry")
        {
            Class = "h-7 rounded-control border border-danger/40 bg-surface px-3 text-xs font-medium text-danger hover:bg-danger-subtle cursor-pointer",
            OnClick = _ => retryAction(),
        };
        retryBtn.Attributes["type"] = "button";

        var overlay = new Div
        {
            Class = "flex h-48 w-full flex-col items-center justify-center gap-2.5 px-4 text-center",
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.TriangleAlert, "size-6 text-danger"),
                new UIText("Failed to load data") { Class = "text-xs font-semibold text-foreground" },
                new UIText(errorMessage) { Class = "max-w-[380px] text-xs text-muted" },
                retryBtn,
            ],
        };
        overlay.Attributes["role"] = "alert";
        overlay.Attributes["data-slot"] = "arc-datagrid-error";
        return overlay;
    }

    private Node BuildEmptyStateOverlay(bool filtered)
    {
        var kids = new NodeList
        {
            ArcDataGridParts.Glyph(ArcIcons.Table, "size-5 text-muted/70"),
            new UIText(filtered ? "No matching rows" : "No rows to display") { Class = "text-xs font-medium text-muted" },
        };
        if (filtered)
        {
            var clearBtn = new UIButton("Clear filters")
            {
                Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ClearAllFilters(),
            };
            clearBtn.Attributes["type"] = "button";
            kids.Add(clearBtn);
        }

        var empty = new Div
        {
            Class = "flex h-40 w-full flex-col items-center justify-center gap-2 text-xs text-muted",
            Children = kids,
        };
        empty.Attributes["data-slot"] = "arc-datagrid-empty";
        return empty;
    }

    private Node BuildRemotePaginationControls()
    {
        int total = _remoteTotalCount.Value;
        int pageSize = Math.Max(1, PageSize);
        int pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        int pageIdx = Math.Clamp(_remotePageIndex.Value, 0, pageCount - 1);

        var firstBtn = MakeSmallIconBtn(ArcIcons.ChevronsLeft, "First page", () => _ = GoToRemotePageAsync(0));
        firstBtn.Disabled = pageIdx <= 0;
        var prevBtn = MakeSmallIconBtn(ArcIcons.ChevronLeft, "Previous page", () => _ = GoToRemotePageAsync(pageIdx - 1));
        prevBtn.Disabled = pageIdx <= 0;
        var nextBtn = MakeSmallIconBtn(ArcIcons.ChevronRight, "Next page", () => _ = GoToRemotePageAsync(pageIdx + 1));
        nextBtn.Disabled = pageIdx >= pageCount - 1;
        var lastBtn = MakeSmallIconBtn(ArcIcons.ChevronsRight, "Last page", () => _ = GoToRemotePageAsync(pageCount - 1));
        lastBtn.Disabled = pageIdx >= pageCount - 1;

        var pager = new Div
        {
            Class = "flex items-center gap-1 border-l border-border-subtle pl-2",
            Children =
            [
                firstBtn,
                prevBtn,
                new UIText(FormattableString.Invariant($"Page {pageIdx + 1} / {pageCount} ({total:N0})"))
                {
                    Class = "text-[11px] text-muted tabular-nums px-1",
                },
                nextBtn,
                lastBtn,
            ],
        };
        pager.Attributes["data-slot"] = "arc-datagrid-pagination";
        return pager;
    }
}
