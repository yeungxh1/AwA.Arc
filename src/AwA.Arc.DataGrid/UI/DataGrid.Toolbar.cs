using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private Node BuildToolbar(
        DataGridStore store,
        DataGridView view,
        string searchQuery,
        Dictionary<string, DataGridFilter> filters,
        DataGridFilterGroup filterGroup,
        List<string> groupBy,
        HashSet<string> hiddenCols,
        Dictionary<string, DataGridPinSide> pinOverrides,
        DataGridDensity density,
        DataGridViewMode viewMode,
        bool filterRowOpen,
        bool colsMenuOpen,
        bool groupMenuOpen,
        bool exportMenuOpen,
        bool historyMenuOpen,
        bool findOpen,
        bool showGroupFooters)
    {
        var searchInput = new UIInput
        {
            Value = searchQuery,
            Placeholder = SearchPlaceholder,
            Class = "h-7 flex-1 min-w-0 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                _searchQuery.Value = e.Value;
                _scrollTop.Value = 0f;
                _cachedViewKey = int.MinValue;
                OnQueryStateChanged();
            },
        };
        searchInput.Attributes["aria-label"] = "Search " + (Title ?? "data grid");

        var searchBox = new Div
        {
            Class = "flex h-8 w-[190px] items-center gap-2 overflow-hidden rounded-control border border-border-subtle bg-surface-muted/45 px-2.5 focus-within:border-border-strong focus-within:bg-surface transition-colors",
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0 pointer-events-none"),
                searchInput,
            ],
        };

        var leftGroup = new NodeList();
        if (!string.IsNullOrEmpty(Title))
        {
            leftGroup.Add(new UIText(Title) { Class = "text-xs font-semibold text-foreground pr-1" });
        }
        leftGroup.Add(searchBox);
        leftGroup.Add(new Div
        {
            Class = "inline-flex items-center gap-1 text-xs text-muted tabular-nums pl-1",
            Children =
            [
                new ArcRollingDigits { Text = view.FilteredRows.Count.ToString("N0", CultureInfo.InvariantCulture) },
                new UIText("rows"),
            ],
        });

        // View mode switcher (Table / Card / Tile / Layout)
        if (ShowViewSwitcher)
        {
            var vmBtnKids = new NodeList(4);
            (DataGridViewMode Mode, string Label, AwAUI.Svg.SvgDocument Icon)[] modes =
            [
                (DataGridViewMode.Table, "Table", ArcIcons.Table),
                (DataGridViewMode.Card, "Card", ArcIcons.LayoutGrid),
                (DataGridViewMode.Tile, "Tile", ArcIcons.Columns2),
                (DataGridViewMode.Layout, "Layout", ArcIcons.LayoutTemplate),
            ];
            for (int i = 0; i < modes.Length; i++)
            {
                var m = modes[i];
                bool active = viewMode == m.Mode;
                var b = new UIButton
                {
                    Key = "vmode-" + m.Label,
                    Class = ArcDataGridParts.Cn(
                        "inline-flex h-7 items-center gap-1 rounded-[5px] border-0 px-2 text-[11px] font-medium cursor-pointer",
                        active ? "bg-surface text-foreground shadow-sm" : "bg-transparent text-muted hover:text-foreground"),
                    OnClick = _ => SetViewMode(m.Mode),
                    Children = [ArcDataGridParts.Glyph(m.Icon, "size-3 pointer-events-none")],
                };
                b.Attributes["type"] = "button";
                b.Attributes["aria-label"] = m.Label + " view";
                b.Attributes["aria-pressed"] = active ? "true" : "false";
                vmBtnKids.Add(b);
            }
            var switcher = new Div
            {
                Class = "inline-flex items-center gap-0.5 rounded-control border border-border-subtle bg-surface-muted/60 p-0.5",
                Children = vmBtnKids,
            };
            switcher.Attributes["data-slot"] = "arc-datagrid-view-switcher";
            leftGroup.Add(switcher);
        }

        // Right toolbar controls
        var rightItems = new NodeList();

        if (AllowAddRow)
        {
            var addBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => BeginAddRow(),
                Children = [ArcDataGridParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Add row")],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["data-slot"] = "arc-datagrid-add-row";
            rightItems.Add(addBtn);
        }

        var undoBtn = new UIButton
        {
            Disabled = !store.CanUndo,
            Class = "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground disabled:opacity-30 transition-colors cursor-pointer outline-none",
            OnClick = _ => Undo(),
            Children = [ArcDataGridParts.Glyph(ArcIcons.RotateCcw)],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["aria-label"] = "Undo";
        undoBtn.Attributes["data-slot"] = "arc-datagrid-undo";
        rightItems.Add(undoBtn);

        var redoBtn = new UIButton
        {
            Disabled = !store.CanRedo,
            Class = "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground disabled:opacity-30 transition-colors cursor-pointer outline-none",
            OnClick = _ => Redo(),
            Children = [ArcDataGridParts.Glyph(ArcIcons.RotateCw)],
        };
        redoBtn.Attributes["type"] = "button";
        redoBtn.Attributes["aria-label"] = "Redo";
        redoBtn.Attributes["data-slot"] = "arc-datagrid-redo";
        rightItems.Add(redoBtn);

        var findBtn = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex size-8 items-center justify-center rounded-control border-0 transition-colors cursor-pointer outline-none",
                findOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ =>
            {
                if (findOpen) CloseFind();
                else OpenFind();
            },
            Children = [ArcDataGridParts.Glyph(ArcIcons.ScanText)],
        };
        findBtn.Attributes["type"] = "button";
        findBtn.Attributes["aria-label"] = "Find and replace";
        rightItems.Add(findBtn);

        int activeFilters = filters.Count + filterGroup.ActiveRuleCount;
        var filterBtn = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                filterRowOpen || activeFilters > 0 ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => _filterRowOpen.Value = !_filterRowOpen.Peek(),
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.ListFilter),
                new UIText(activeFilters > 0 ? $"Filter ({activeFilters})" : "Filter"),
            ],
        };
        filterBtn.Attributes["type"] = "button";
        filterBtn.Attributes["data-slot"] = "arc-datagrid-filter-toggle";
        rightItems.Add(filterBtn);

        // Filter history & saved presets button
        var historyTrigger = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex size-8 items-center justify-center rounded-control border-0 transition-colors cursor-pointer outline-none",
                historyMenuOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            Children = [ArcDataGridParts.Glyph(ArcIcons.Clock3)],
        };
        historyTrigger.Attributes["type"] = "button";
        historyTrigger.Attributes["aria-label"] = "Filter history";
        rightItems.Add(BuildAnchoredPopover(
            key: "dg-history-popover",
            open: historyMenuOpen,
            onOpenChange: open =>
            {
                _historyMenuOpen.Value = open;
                if (open)
                {
                    _columnsMenuOpen.Value = false;
                    _groupMenuOpen.Value = false;
                    _exportMenuOpen.Value = false;
                    _openFilterColKey.Value = null;
                    _aggMenuTarget.Value = null;
                }
            },
            trigger: historyTrigger,
            contentItemsFactory: BuildFilterHistoryMenuItems,
            contentClass: "z-50 flex w-[280px] max-w-[calc(100vw-16px)] flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-2 shadow-floating outline-none",
            side: Side.Bottom,
            align: PopperAlign.End,
            contentSlot: "arc-datagrid-filter-history"));

        // Validate button when rules/validators exist
        bool hasValidators = store.RowValidator is not null;
        if (!hasValidators)
        {
            for (int i = 0; i < store.ColumnCount; i++)
            {
                if (store.Columns[i].Validator is not null || store.Columns[i].ValidationRules is { Count: > 0 })
                {
                    hasValidators = true;
                    break;
                }
            }
        }
        if (hasValidators)
        {
            var validateBtn = new UIButton
            {
                Class = ArcDataGridParts.Cn(
                    "inline-flex size-8 items-center justify-center rounded-control border-0 transition-colors cursor-pointer",
                    _validationErrors.Value.Count > 0 ? "bg-danger-subtle text-danger" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    var errs = ValidateAll();
                    _statusMessage.Value = errs.Count == 0 ? "All cells valid" : $"{errs.Count} validation error(s)";
                },
                Children = [ArcDataGridParts.Glyph(ArcIcons.ShieldCheck)],
            };
            validateBtn.Attributes["type"] = "button";
            validateBtn.Attributes["aria-label"] = "Validate all cells";
            validateBtn.Attributes["data-slot"] = "arc-datagrid-validate";
            rightItems.Add(validateBtn);
        }

        // Group By dropdown trigger + menu
        var groupTrigger = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                groupMenuOpen || groupBy.Count > 0 ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            Children = [ArcDataGridParts.Glyph(ArcIcons.Layers), new UIText("Group")],
        };
        groupTrigger.Attributes["type"] = "button";

        rightItems.Add(BuildAnchoredPopover(
            key: "dg-group-popover",
            open: groupMenuOpen,
            onOpenChange: open =>
            {
                _groupMenuOpen.Value = open;
                if (open)
                {
                    _columnsMenuOpen.Value = false;
                    _exportMenuOpen.Value = false;
                    _historyMenuOpen.Value = false;
                    _openFilterColKey.Value = null;
                    _aggMenuTarget.Value = null;
                }
            },
            trigger: groupTrigger,
            contentItemsFactory: () =>
            {
                var gItems = new NodeList
                {
                    MakeMenuAction(_groupPanelOpen.Peek() ? "Hide group panel" : "Show group panel", () =>
                    {
                        _groupPanelOpen.Value = !_groupPanelOpen.Peek();
                        _groupMenuOpen.Value = false;
                    }),
                    MakeMenuAction(showGroupFooters ? "Hide group footers" : "Show group footers", () =>
                    {
                        _showGroupFooters.Value = !showGroupFooters;
                        _cachedViewKey = int.MinValue;
                        NotifyLayoutChanged();
                    }),
                };
                for (int i = 0; i < store.ColumnCount; i++)
                {
                    DataGridColumn col = store.Columns[i];
                    bool isGrouped = groupBy.Contains(col.Key);
                    var item = new UIButton
                    {
                        Key = "gopt-" + col.Key,
                        Class = ArcDataGridParts.Cn(
                            "flex w-full items-center justify-between gap-2 rounded-[5px] border-0 px-2 py-1.5 text-left text-xs cursor-pointer",
                            isGrouped ? "bg-accent-subtle text-accent font-medium" : "bg-transparent text-foreground hover:bg-surface-muted"),
                        OnClick = _ => ToggleGroupBy(col.Key),
                        Children =
                        [
                            new UIText(col.Header),
                            isGrouped ? ArcDataGridParts.Glyph(ArcIcons.Check, "size-3 text-accent") : new Span(string.Empty),
                        ],
                    };
                    item.Attributes["type"] = "button";
                    gItems.Add(item);
                }
                if (groupBy.Count > 0)
                {
                    gItems.Add(MakeMenuAction("Expand all", ExpandAllGroups));
                    gItems.Add(MakeMenuAction("Collapse all", CollapseAllGroups));
                    gItems.Add(MakeMenuAction("Clear grouping", () =>
                    {
                        _groupBy.Value = new List<string>();
                        _groupMenuOpen.Value = false;
                        _cachedViewKey = int.MinValue;
                        NotifyLayoutChanged();
                        OnQueryStateChanged();
                    }));
                }
                return gItems;
            },
            contentClass: "z-50 flex min-w-[190px] max-w-[calc(100vw-16px)] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating outline-none",
            side: Side.Bottom,
            align: PopperAlign.End,
            contentSlot: "arc-datagrid-group-menu"));

        // Density switcher
        string densityLbl = density switch
        {
            DataGridDensity.Compact => "Compact",
            DataGridDensity.Comfortable => "Comfortable",
            _ => "Standard",
        };
        var densityBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1 rounded-control border-0 bg-transparent px-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => CycleDensity(),
            Children = [ArcDataGridParts.Glyph(ArcIcons.Rows2), new UIText(densityLbl)],
        };
        densityBtn.Attributes["type"] = "button";
        densityBtn.Attributes["aria-label"] = "Row density: " + densityLbl;
        densityBtn.Attributes["data-slot"] = "arc-datagrid-density";
        rightItems.Add(densityBtn);

        // Columns chooser menu with search + reorder + L/R pin
        var colsTrigger = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                colsMenuOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            Children = [ArcDataGridParts.Glyph(ArcIcons.Columns2), new UIText("Columns")],
        };
        colsTrigger.Attributes["type"] = "button";
        colsTrigger.Attributes["data-slot"] = "arc-datagrid-columns-trigger";

        rightItems.Add(BuildAnchoredPopover(
            key: "dg-columns-popover",
            open: colsMenuOpen,
            onOpenChange: open =>
            {
                _columnsMenuOpen.Value = open;
                if (open)
                {
                    _groupMenuOpen.Value = false;
                    _exportMenuOpen.Value = false;
                    _historyMenuOpen.Value = false;
                    _openFilterColKey.Value = null;
                    _aggMenuTarget.Value = null;
                }
            },
            trigger: colsTrigger,
            contentItemsFactory: () => BuildColumnsChooserMenuItems(store, hiddenCols, pinOverrides),
            contentClass: "z-50 flex w-[268px] max-w-[calc(100vw-16px)] flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-2 shadow-floating outline-none",
            side: Side.Bottom,
            align: PopperAlign.End,
            contentSlot: "arc-datagrid-column-chooser"));

        // Export dropdown with scope selector (All / Filtered / Selected) + CSV/TSV/JSON/XLSX/HTML/PDF/Print preview
        var exportTrigger = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                exportMenuOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            Children = [ArcDataGridParts.Glyph(ArcIcons.Download), new UIText("Export")],
        };
        exportTrigger.Attributes["type"] = "button";

        rightItems.Add(BuildAnchoredPopover(
            key: "dg-export-popover",
            open: exportMenuOpen,
            onOpenChange: open =>
            {
                _exportMenuOpen.Value = open;
                if (open)
                {
                    _columnsMenuOpen.Value = false;
                    _groupMenuOpen.Value = false;
                    _historyMenuOpen.Value = false;
                    _openFilterColKey.Value = null;
                    _aggMenuTarget.Value = null;
                }
            },
            trigger: exportTrigger,
            contentItemsFactory: () =>
            {
                DataGridExportScope curScope = _exportScope.Value;
                Node MakeScopeBtn(DataGridExportScope s, string lbl)
                {
                    var b = new UIButton(lbl)
                    {
                        Class = ArcDataGridParts.Cn(
                            "flex-1 rounded-[4px] border-0 px-1.5 py-1 text-[10px] font-medium cursor-pointer",
                            curScope == s ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted hover:text-foreground"),
                        OnClick = _ => _exportScope.Value = s,
                    };
                    b.Attributes["type"] = "button";
                    return b;
                }

                return new NodeList
                {
                    new UIText("Scope") { Class = "px-1 text-[10px] font-semibold uppercase tracking-wide text-muted" },
                    new Div
                    {
                        Class = "mb-1 flex gap-1",
                        Children =
                        [
                            MakeScopeBtn(DataGridExportScope.All, "All"),
                            MakeScopeBtn(DataGridExportScope.Filtered, "Filtered"),
                            MakeScopeBtn(DataGridExportScope.Selected, "Selected"),
                        ],
                    },
                    MakeMenuAction("Export CSV", () => TriggerExport(DataGridExportFormat.Csv)),
                    MakeMenuAction("Export TSV", () => TriggerExport(DataGridExportFormat.Tsv)),
                    MakeMenuAction("Export JSON", () => TriggerExport(DataGridExportFormat.Json)),
                    MakeMenuAction("Export XLSX", () => TriggerExport(DataGridExportFormat.Xlsx)),
                    MakeMenuAction("Export HTML", () => TriggerExport(DataGridExportFormat.Html)),
                    MakeMenuAction("Export PDF", () => TriggerExport(DataGridExportFormat.Pdf)),
                    new Div { Class = "my-0.5 border-t border-border-subtle" },
                    MakeMenuAction("Print preview...", () => OpenPrintPreview(_exportScope.Peek())),
                };
            },
            contentClass: "z-50 flex min-w-[190px] max-w-[calc(100vw-16px)] flex-col gap-0.5 rounded-panel border border-border bg-surface-raised p-1.5 shadow-floating outline-none",
            side: Side.Bottom,
            align: PopperAlign.End,
            contentSlot: "arc-datagrid-export-menu"));

        var toolbar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-3 py-2",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-2", Children = leftGroup },
                new Div { Class = "flex flex-wrap items-center gap-1", Children = rightItems },
            ],
        };
        toolbar.Attributes["data-slot"] = "arc-datagrid-toolbar";
        return toolbar;
    }

    private static Node BuildAnchoredPopover(
        string key,
        bool open,
        Action<bool> onOpenChange,
        Node trigger,
        Func<NodeList> contentItemsFactory,
        string contentClass,
        Side side = Side.Bottom,
        PopperAlign align = PopperAlign.End,
        float sideOffset = 4f,
        float collisionPadding = 8f,
        string? contentSlot = null,
        string? contentRole = null,
        string? contentAriaLabel = null)
    {
        var contentAttrs = new AttributeDictionary();
        if (!string.IsNullOrEmpty(contentSlot)) contentAttrs["data-slot"] = contentSlot;
        if (!string.IsNullOrEmpty(contentRole)) contentAttrs["role"] = contentRole;
        if (!string.IsNullOrEmpty(contentAriaLabel)) contentAttrs["aria-label"] = contentAriaLabel;

        return new PopoverPrimitive.Root
        {
            Key = key,
            Open = open,
            OnOpenChange = onOpenChange,
            Children =
            [
                new PopoverPrimitive.Trigger
                {
                    AsChild = true,
                    Children = [trigger],
                },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = side,
                            Align = align,
                            SideOffset = sideOffset,
                            AvoidCollisions = true,
                            CollisionPadding = collisionPadding,
                            Sticky = PopperSticky.Partial,
                            Class = contentClass,
                            Attributes = contentAttrs.Count > 0 ? contentAttrs : null,
                            Children = open ? contentItemsFactory() : new NodeList(),
                        },
                    ],
                },
            ],
        };
    }

    private NodeList BuildColumnsChooserMenuItems(
        DataGridStore store,
        HashSet<string> hiddenCols,
        Dictionary<string, DataGridPinSide> pinOverrides)
    {
        string search = _columnChooserSearch.Value;
        List<string> orderedKeys = GetEffectiveColumnOrder(store);

        var searchInput = new UIInput
        {
            Value = search,
            Placeholder = "Search columns...",
            Class = "h-7 w-full rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => _columnChooserSearch.Value = e.Value,
        };
        searchInput.Attributes["aria-label"] = "Search columns";

        var colItems = new NodeList();
        for (int idx = 0; idx < orderedKeys.Count; idx++)
        {
            string key = orderedKeys[idx];
            DataGridColumn? col = store.GetColumn(key);
            if (col is null) continue;
            if (!string.IsNullOrEmpty(search) &&
                !col.Header.Contains(search, StringComparison.OrdinalIgnoreCase) &&
                !col.Key.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int pos = idx;
            bool isHidden = hiddenCols.Contains(col.Key);
            DataGridPinSide pinSide = pinOverrides.TryGetValue(col.Key, out DataGridPinSide ov) ? ov : col.PinSide;

            var visBtn = new UIButton
            {
                Class = "flex flex-1 min-w-0 items-center gap-1.5 border-0 bg-transparent text-left text-xs text-foreground cursor-pointer",
                OnClick = _ => ToggleColumnVisibility(col.Key, store.ColumnCount),
                Children =
                [
                    ArcDataGridParts.Glyph(isHidden ? ArcIcons.EyeOff : ArcIcons.Eye, isHidden ? "size-3 text-muted shrink-0" : "size-3 text-accent shrink-0"),
                    new UIText(col.Header) { Class = isHidden ? "truncate text-muted line-through" : "truncate text-foreground" },
                ],
            };
            visBtn.Attributes["type"] = "button";

            var upBtn = MakeSmallIconBtn(ArcIcons.ChevronUp, "Move column up", () => MoveColumnOrder(pos, pos - 1, store));
            upBtn.Disabled = pos <= 0;
            upBtn.Class = "inline-flex size-5 items-center justify-center rounded border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground disabled:opacity-30 cursor-pointer";

            var downBtn = MakeSmallIconBtn(ArcIcons.ChevronDown, "Move column down", () => MoveColumnOrder(pos, pos + 1, store));
            downBtn.Disabled = pos >= orderedKeys.Count - 1;
            downBtn.Class = "inline-flex size-5 items-center justify-center rounded border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground disabled:opacity-30 cursor-pointer";

            var pinLeftBtn = new UIButton("L")
            {
                Class = ArcDataGridParts.Cn(
                    "size-5 rounded text-[10px] font-semibold border-0 cursor-pointer",
                    pinSide == DataGridPinSide.Left ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted hover:text-foreground"),
                OnClick = _ => SetColumnPin(col.Key, pinSide == DataGridPinSide.Left ? DataGridPinSide.None : DataGridPinSide.Left),
            };
            pinLeftBtn.Attributes["type"] = "button";
            pinLeftBtn.Attributes["aria-label"] = "Pin left";

            var pinRightBtn = new UIButton("R")
            {
                Class = ArcDataGridParts.Cn(
                    "size-5 rounded text-[10px] font-semibold border-0 cursor-pointer",
                    pinSide == DataGridPinSide.Right ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted hover:text-foreground"),
                OnClick = _ => SetColumnPin(col.Key, pinSide == DataGridPinSide.Right ? DataGridPinSide.None : DataGridPinSide.Right),
            };
            pinRightBtn.Attributes["type"] = "button";
            pinRightBtn.Attributes["aria-label"] = "Pin right";

            colItems.Add(new Div
            {
                Key = "cmenu-" + col.Key,
                Class = "flex items-center justify-between gap-1 rounded-[5px] px-1.5 py-1 hover:bg-surface-muted/60",
                Children =
                [
                    visBtn,
                    new Div { Class = "flex items-center gap-0.5 shrink-0", Children = [upBtn, downBtn, pinLeftBtn, pinRightBtn] },
                ],
            });
        }

        var autoHeightToggle = new Checkbox
        {
            Checked = EffectiveAutoRowHeight,
            Label = "Auto row height",
            CheckedChanged = v =>
            {
                _autoRowHeightOverride.Value = v;
                NotifyLayoutChanged();
            },
        };

        return new NodeList
        {
            searchInput,
            new Div { Class = "flex max-h-[240px] flex-col overflow-y-auto", Children = colItems },
            new Div { Class = "border-t border-border-subtle pt-1.5 px-1", Children = [autoHeightToggle] },
        };
    }

    private Node BuildGroupPanel(DataGridStore store, List<string> groupBy, bool isGrouped, bool showGroupFooters)
    {
        bool dropActive = _draggingOverGroupPanel.Value;
        var chips = new NodeList();
        if (groupBy.Count == 0)
        {
            chips.Add(new UIText("Drag a column header here to group rows")
            {
                Class = "text-[11px] text-muted italic",
            });
        }
        else
        {
            for (int i = 0; i < groupBy.Count; i++)
            {
                int idx = i;
                string gk = groupBy[i];
                string label = store.GetColumn(gk)?.Header ?? gk;
                var chipKids = new NodeList();
                if (i > 0)
                {
                    var leftBtn = new UIButton("‹")
                    {
                        Class = "border-0 bg-transparent px-0.5 text-[11px] text-accent/80 hover:text-accent cursor-pointer",
                        OnClick = _ => ReorderGroupBy(idx, idx - 1),
                    };
                    leftBtn.Attributes["type"] = "button";
                    leftBtn.Attributes["aria-label"] = $"Move group {label} left";
                    chipKids.Add(leftBtn);
                }
                chipKids.Add(ArcDataGridParts.Glyph(ArcIcons.GripVertical, "size-3 text-accent/70"));
                chipKids.Add(new Span(label) { Class = "text-[11px] font-medium text-accent" });
                if (i < groupBy.Count - 1)
                {
                    var rightBtn = new UIButton("›")
                    {
                        Class = "border-0 bg-transparent px-0.5 text-[11px] text-accent/80 hover:text-accent cursor-pointer",
                        OnClick = _ => ReorderGroupBy(idx, idx + 1),
                    };
                    rightBtn.Attributes["type"] = "button";
                    rightBtn.Attributes["aria-label"] = $"Move group {label} right";
                    chipKids.Add(rightBtn);
                }
                var removeBtn = new UIButton("×")
                {
                    Class = "border-0 bg-transparent pl-0.5 text-xs text-accent hover:text-foreground cursor-pointer",
                    OnClick = _ => RemoveGroupBy(gk),
                };
                removeBtn.Attributes["type"] = "button";
                removeBtn.Attributes["aria-label"] = $"Remove group {label}";
                chipKids.Add(removeBtn);

                var chipEl = new Div
                {
                    Key = "gchip-" + gk,
                    Class = "inline-flex items-center gap-1 rounded-pill border border-accent/35 bg-accent-subtle px-2 py-0.5 cursor-grab select-none",
                    OnPointerDown = e => _draggingGroupChipKey.Value = gk,
                    OnPointerEnter = _ =>
                    {
                        string? dragged = _draggingGroupChipKey.Peek();
                        if (dragged is not null && !string.Equals(dragged, gk, StringComparison.Ordinal))
                        {
                            int from = _groupBy.Peek().IndexOf(dragged);
                            if (from >= 0 && from != idx) ReorderGroupBy(from, idx);
                        }
                    },
                    OnPointerUp = _ => _draggingGroupChipKey.Value = null,
                    Children = chipKids,
                };
                chipEl.Attributes["data-slot"] = "arc-datagrid-group-chip";
                chips.Add(chipEl);
            }
        }

        var actions = new NodeList();
        if (isGrouped)
        {
            var expandAll = new UIButton("Expand all")
            {
                Class = "h-6 rounded-control border border-border-subtle bg-surface px-2 text-[11px] text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => ExpandAllGroups(),
            };
            expandAll.Attributes["type"] = "button";
            actions.Add(expandAll);

            var collapseAll = new UIButton("Collapse all")
            {
                Class = "h-6 rounded-control border border-border-subtle bg-surface px-2 text-[11px] text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => CollapseAllGroups(),
            };
            collapseAll.Attributes["type"] = "button";
            actions.Add(collapseAll);

            var footerToggle = new UIButton(showGroupFooters ? "Footers: On" : "Footers: Off")
            {
                Class = ArcDataGridParts.Cn(
                    "h-6 rounded-control border px-2 text-[11px] cursor-pointer",
                    showGroupFooters ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-secondary"),
                OnClick = _ =>
                {
                    _showGroupFooters.Value = !showGroupFooters;
                    _cachedViewKey = int.MinValue;
                    NotifyLayoutChanged();
                },
            };
            footerToggle.Attributes["type"] = "button";
            actions.Add(footerToggle);
        }

        var panel = new Div
        {
            Class = ArcDataGridParts.Cn(
                "flex min-h-9 flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-3 py-1.5 transition-colors",
                dropActive ? "bg-accent-subtle/60 border-accent" : "bg-surface-muted/30"),
            OnPointerEnter = _ =>
            {
                if (_draggingHeaderColKey.Peek() is not null) _draggingOverGroupPanel.Value = true;
            },
            OnPointerLeave = _ => _draggingOverGroupPanel.Value = false,
            OnPointerUp = _ =>
            {
                string? colKey = _draggingHeaderColKey.Peek();
                if (colKey is not null)
                {
                    AddGroupBy(colKey);
                    EndHeaderDrag();
                }
                _draggingGroupChipKey.Value = null;
            },
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = [ArcDataGridParts.Glyph(ArcIcons.Layers, "size-3.5 text-muted shrink-0"), .. chips] },
                new Div { Class = "flex items-center gap-1 shrink-0", Children = actions },
            ],
        };
        panel.Attributes["data-slot"] = "arc-datagrid-group-panel";
        return panel;
    }

    private Node BuildFindBar(
        DataGridStore store,
        DataGridView view,
        string findQuery,
        string replaceDraft,
        bool matchCase,
        bool matchWhole,
        bool useRegex)
    {
        string? regexError = useRegex ? _findController.RegexError : null;
        var findInput = new UIInput
        {
            Value = findQuery,
            Placeholder = useRegex ? "Regex pattern..." : "Find in grid...",
            Class = ArcDataGridParts.Cn(
                "h-7 w-[180px] rounded-control border bg-surface px-2 text-xs text-foreground outline-none",
                regexError is not null ? "border-danger text-danger" : "border-border-subtle focus:border-accent"),
            OnInput = e => _findQuery.Value = e.Value,
            OnSubmit = _ => NavigateFind(next: true),
        };

        var replaceInput = new UIInput
        {
            Value = replaceDraft,
            Placeholder = "Replace with...",
            Class = "h-7 w-[160px] rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => _replaceDraft.Value = e.Value,
        };

        int count = _findController.MatchCount;
        string matchLabel = regexError is not null
            ? "Invalid regex"
            : count == 0
                ? (findQuery.Length > 0 ? "0 matches" : string.Empty)
                : FormattableString.Invariant($"{_findController.CurrentIndex + 1} of {count}");

        var prevBtn = MakeSmallIconBtn(ArcIcons.ChevronUp, "Previous match", () => NavigateFind(next: false));
        var nextBtn = MakeSmallIconBtn(ArcIcons.ChevronDown, "Next match", () => NavigateFind(next: true));

        var caseBtn = new UIButton("Aa")
        {
            Class = ArcDataGridParts.Cn(
                "h-7 rounded-control border px-2 text-xs font-medium cursor-pointer",
                matchCase ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _findMatchCase.Value = !_findMatchCase.Peek(),
        };
        caseBtn.Attributes["type"] = "button";
        caseBtn.Attributes["aria-label"] = "Match case";

        var wholeBtn = new UIButton("Exact")
        {
            Class = ArcDataGridParts.Cn(
                "h-7 rounded-control border px-2 text-xs font-medium cursor-pointer",
                matchWhole ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _findMatchWholeCell.Value = !_findMatchWholeCell.Peek(),
        };
        wholeBtn.Attributes["type"] = "button";
        wholeBtn.Attributes["aria-label"] = "Match whole cell";

        var regexBtn = new UIButton(".*")
        {
            Class = ArcDataGridParts.Cn(
                "h-7 rounded-control border px-2 font-mono text-xs font-semibold cursor-pointer",
                useRegex ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _findRegex.Value = !_findRegex.Peek(),
        };
        regexBtn.Attributes["type"] = "button";
        regexBtn.Attributes["aria-label"] = "Use regular expression";
        regexBtn.Attributes["aria-pressed"] = useRegex ? "true" : "false";
        regexBtn.Attributes["data-slot"] = "arc-datagrid-find-regex";

        var replaceBtn = new UIButton("Replace")
        {
            Disabled = count == 0,
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                if (_findController.ReplaceCurrent(store, view, _replaceDraft.Peek(), EffectiveCulture))
                {
                    _statusMessage.Value = "Replaced match";
                    BumpRevision();
                }
            },
        };
        replaceBtn.Attributes["type"] = "button";

        var replaceAllBtn = new UIButton("Replace all")
        {
            Disabled = count == 0,
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                int replaced = _findController.ReplaceAll(store, view, _replaceDraft.Peek(), EffectiveCulture);
                _statusMessage.Value = $"Replaced {replaced} cells";
                BumpRevision();
            },
        };
        replaceAllBtn.Attributes["type"] = "button";

        var closeBtn = MakeSmallIconBtn(ArcIcons.X, "Close find bar", CloseFind);

        var bar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle bg-surface-muted/40 px-3 py-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children =
                    [
                        findInput, prevBtn, nextBtn, caseBtn, wholeBtn, regexBtn,
                        new UIText(matchLabel) { Class = ArcDataGridParts.Cn("text-xs tabular-nums px-1", regexError is not null ? "text-danger" : "text-muted") },
                    ],
                },
                new Div { Class = "flex items-center gap-1.5", Children = [replaceInput, replaceBtn, replaceAllBtn, closeBtn] },
            ],
        };
        bar.Attributes["data-slot"] = "arc-datagrid-findbar";
        return bar;
    }

    private Node BuildSelectionActionBar(DataGridStore store, DataGridView view)
    {
        int count = _selection.SelectedRowIds.Count;
        var batchEditBtn = new UIButton("Batch edit")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => OpenBatchEdit(),
        };
        batchEditBtn.Attributes["type"] = "button";

        var printSelBtn = new UIButton("Print selected")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => OpenPrintPreview(DataGridExportScope.Selected),
        };
        printSelBtn.Attributes["type"] = "button";

        var copyBtn = new UIButton("Copy rows")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                string tsv = DataGridExporter.ExportToTsv(store, view, DataGridExportScope.Selected, _selection, includeHeaders: true, EffectiveCulture);
                CopyToClipboard(tsv, $"Copied {count} selected row(s)");
            },
        };
        copyBtn.Attributes["type"] = "button";

        var exportSelBtn = new UIButton("Export selected")
        {
            Class = "h-7 rounded-pill bg-foreground px-3 text-xs font-medium text-background hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                string csv = DataGridExporter.ExportToCsv(store, view, DataGridExportScope.Selected, _selection, includeHeaders: true, neutralizeFormulas: true, EffectiveCulture);
                OnExportText?.Invoke(DataGridExportFormat.Csv, csv);
                CopyToClipboard(csv, $"Exported {count} selected row(s)");
            },
        };
        exportSelBtn.Attributes["type"] = "button";

        var deleteBtn = new UIButton("Delete")
        {
            Class = "h-7 rounded-pill border border-danger/35 bg-danger-subtle px-2.5 text-xs font-medium text-danger hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                int deleted = store.RemoveRows(_selection.SelectedRowIds);
                _selection.ClearCheckedRows();
                _statusMessage.Value = $"Deleted {deleted} row(s)";
                RefreshValidationStateIfNeeded(store);
                BumpRevision();
            },
        };
        deleteBtn.Attributes["type"] = "button";

        var clearBtn = new UIButton("Clear")
        {
            Class = "h-7 rounded-pill border-0 bg-transparent px-2 text-xs text-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                _selection.ClearCheckedRows();
                BumpRevision();
            },
        };
        clearBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle bg-accent-subtle/35 px-3 py-1.5",
            Children =
            [
                new UIText($"{count} row(s) selected") { Class = "text-xs font-medium text-foreground tabular-nums" },
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = [batchEditBtn, printSelBtn, copyBtn, exportSelBtn, deleteBtn, clearBtn] },
            ],
        };
    }

    private static UIButton MakeMenuAction(string label, Action onClick)
    {
        var btn = new UIButton(label)
        {
            Class = "flex w-full items-center justify-start rounded-[5px] border-0 bg-transparent px-2.5 py-1.5 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private static UIButton MakeSmallIconBtn(AwAUI.Svg.SvgDocument icon, string ariaLabel, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcDataGridParts.Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        return btn;
    }

    private void TriggerExport(DataGridExportFormat format)
    {
        _exportMenuOpen.Value = false;
        DataGridExportScope scope = _exportScope.Peek();
        (_, IReadOnlyList<DataGridRow> scopedRows) = DataGridExporter.ResolveScope(ActiveStore, _currentView, scope, _selection);
        switch (format)
        {
            case DataGridExportFormat.Csv:
                string csv = ExportCsv(scope);
                OnExportText?.Invoke(format, csv);
                CopyToClipboard(csv, $"Exported {scopedRows.Count:N0} rows (CSV)");
                break;
            case DataGridExportFormat.Tsv:
                string tsv = ExportTsv(scope);
                OnExportText?.Invoke(format, tsv);
                CopyToClipboard(tsv, $"Exported {scopedRows.Count:N0} rows (TSV)");
                break;
            case DataGridExportFormat.Json:
                string json = ExportJson(scope);
                OnExportText?.Invoke(format, json);
                CopyToClipboard(json, $"Exported {scopedRows.Count:N0} rows (JSON)");
                break;
            case DataGridExportFormat.Xlsx:
                byte[] xlsx = ExportXlsx(scope);
                OnExportXlsx?.Invoke(xlsx);
                _statusMessage.Value = $"Generated XLSX ({xlsx.Length:N0} bytes)";
                break;
            case DataGridExportFormat.Html:
                string html = ExportHtml(scope);
                OnExportText?.Invoke(format, html);
                CopyToClipboard(html, $"Exported {scopedRows.Count:N0} rows (HTML)");
                break;
            case DataGridExportFormat.Pdf:
                byte[] pdf = ExportPdf(scope);
                OnExportPdf?.Invoke(pdf);
                _statusMessage.Value = $"Generated PDF ({pdf.Length:N0} bytes)";
                break;
        }
    }

    private void CycleDensity()
    {
        _density.Value = _density.Peek() switch
        {
            DataGridDensity.Compact => DataGridDensity.Standard,
            DataGridDensity.Standard => DataGridDensity.Comfortable,
            _ => DataGridDensity.Compact,
        };
        NotifyLayoutChanged();
    }

    private List<string> GetEffectiveColumnOrder(DataGridStore store)
    {
        var list = new List<string>(store.ColumnCount);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        List<string> saved = _columnOrder.Peek();
        for (int i = 0; i < saved.Count; i++)
        {
            if (store.IndexOfColumn(saved[i]) >= 0 && seen.Add(saved[i]))
            {
                list.Add(saved[i]);
            }
        }
        for (int i = 0; i < store.ColumnCount; i++)
        {
            string key = store.Columns[i].Key;
            if (seen.Add(key)) list.Add(key);
        }
        return list;
    }

    private void MoveColumnOrder(int fromIndex, int toIndex, DataGridStore store)
    {
        List<string> order = GetEffectiveColumnOrder(store);
        if (fromIndex < 0 || fromIndex >= order.Count || toIndex < 0 || toIndex >= order.Count || fromIndex == toIndex)
        {
            return;
        }
        string item = order[fromIndex];
        order.RemoveAt(fromIndex);
        order.Insert(toIndex, item);
        _columnOrder.Value = order;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void MoveColumnBefore(string sourceKey, string targetKey, DataGridStore store)
    {
        if (string.Equals(sourceKey, targetKey, StringComparison.Ordinal)) return;
        List<string> order = GetEffectiveColumnOrder(store);
        int from = order.IndexOf(sourceKey);
        int to = order.IndexOf(targetKey);
        if (from < 0 || to < 0) return;
        order.RemoveAt(from);
        order.Insert(from < to ? to - 1 : to, sourceKey);
        _columnOrder.Value = order;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void ToggleColumnVisibility(string key, int totalColumns)
    {
        var next = new HashSet<string>(_hiddenCols.Peek(), StringComparer.Ordinal);
        if (!next.Remove(key) && totalColumns - next.Count > 1)
        {
            next.Add(key);
        }
        _hiddenCols.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void SetColumnPin(string key, DataGridPinSide side)
    {
        var next = new Dictionary<string, DataGridPinSide>(_pinOverrides.Peek(), StringComparer.Ordinal)
        {
            [key] = side,
        };
        _pinOverrides.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void AddGroupBy(string key)
    {
        var next = new List<string>(_groupBy.Peek());
        if (!next.Contains(key))
        {
            next.Add(key);
            _groupBy.Value = next;
            _cachedViewKey = int.MinValue;
            NotifyLayoutChanged();
            OnQueryStateChanged();
        }
    }

    private void ToggleGroupBy(string key)
    {
        var next = new List<string>(_groupBy.Peek());
        if (!next.Remove(key)) next.Add(key);
        _groupBy.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
        OnQueryStateChanged();
    }

    private void RemoveGroupBy(string key)
    {
        var next = new List<string>(_groupBy.Peek());
        if (next.Remove(key))
        {
            _groupBy.Value = next;
            _cachedViewKey = int.MinValue;
            NotifyLayoutChanged();
            OnQueryStateChanged();
        }
    }

    private void ReorderGroupBy(int fromIdx, int toIdx)
    {
        var next = new List<string>(_groupBy.Peek());
        if (fromIdx < 0 || fromIdx >= next.Count || toIdx < 0 || toIdx >= next.Count || fromIdx == toIdx)
        {
            return;
        }
        string item = next[fromIdx];
        next.RemoveAt(fromIdx);
        next.Insert(toIdx, item);
        _groupBy.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
        OnQueryStateChanged();
    }

    private void NavigateFind(bool next)
    {
        DataGridCellAddress? addr = next ? _findController.Next() : _findController.Previous();
        if (addr.HasValue)
        {
            _selection.SelectCell(addr.Value.Row, addr.Value.Column);
            double rowH = DataGridViewportLayout.RowHeightFor(_density.Peek());
            _scrollTop.Value = (float)Math.Max(0.0, (addr.Value.Row - 2) * rowH);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }
}
