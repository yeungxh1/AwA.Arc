using System;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Spreadsheet;

public sealed partial class Spreadsheet
{
    private static readonly string[] s_swatchColors =
    [
        "#111827", "#DC2626", "#D97706", "#059669", "#2563EB", "#7C3AED", "#DB2777", "#64748B",
        "#FFFFFF", "#FEE2E2", "#FEF3C7", "#D1FAE5", "#DBEAFE", "#EDE9FE", "#FCE7F3", "#F1F5F9",
    ];

    private readonly record struct ToolbarState(SpreadsheetCellStyle Style, bool Locked,
        bool CanUndo, bool CanRedo, bool Merged, bool SingleCell, bool Frozen,
        bool ForegroundOpen, bool BackgroundOpen, bool ExportOpen);
    private ToolbarState _toolbarState;
    private Node? _toolbar;

    private Node BuildToolbar(SpreadsheetWorkbook wb, SpreadsheetSheet sheet, bool fgOpen, bool bgOpen, bool exportOpen)
    {
        bool locked = ReadOnly || sheet.ReadOnly;
        SpreadsheetCellStyle curStyle = sheet.GetStyle(_selection.ActiveCell.Row, _selection.ActiveCell.Column) ?? SpreadsheetCellStyle.Default;
        bool isMerged = sheet.IntersectsMerge(_selection.Range);
        bool isFrozen = sheet.FrozenRows > 0 || sheet.FrozenColumns > 0;

        // Scrolling or moving within a run of equally formatted cells leaves
        // the entire toolbar unchanged. Commands read the current selection
        // when invoked. Only the menu closures capture state from this build.
        var state = new ToolbarState(curStyle, locked, wb.History.CanUndo, wb.History.CanRedo, isMerged,
            _selection.Range.IsSingleCell, isFrozen, fgOpen, bgOpen, exportOpen);
        if (_toolbar is not null && _toolbarState == state) return _toolbar;

        var items = new NodeList();

        // Undo / Redo
        items.Add(MakeToolBtn(ArcIcons.Undo2, "Undo (" + ArcPlatformShortcuts.FormatPrimaryShortcut("Z") + ")", () => Undo(), disabled: locked || !state.CanUndo));
        items.Add(MakeToolBtn(ArcIcons.Redo2, "Redo (" + ArcPlatformShortcuts.FormatPrimaryShortcut("Y") + ")", () => Redo(), disabled: locked || !state.CanRedo));
        items.Add(ToolbarDivider());

        // Cut / Copy / Paste
        items.Add(MakeToolBtn(ArcSpreadsheetIcons.Scissors, "Cut (" + ArcPlatformShortcuts.FormatPrimaryShortcut("X") + ")", Cut, disabled: locked));
        items.Add(MakeToolBtn(ArcIcons.Copy, "Copy (" + ArcPlatformShortcuts.FormatPrimaryShortcut("C") + ")", Copy));
        items.Add(MakeToolBtn(ArcIcons.ClipboardPaste, "Paste (" + ArcPlatformShortcuts.FormatPrimaryShortcut("V") + ")", () => Paste(), disabled: locked));
        items.Add(ToolbarDivider());

        // Text formatting
        items.Add(MakeToolBtn(ArcIcons.Bold, "Bold (" + ArcPlatformShortcuts.FormatPrimaryShortcut("B") + ")", ToggleBold, active: curStyle.Bold, disabled: locked));
        items.Add(MakeToolBtn(ArcIcons.Italic, "Italic (" + ArcPlatformShortcuts.FormatPrimaryShortcut("I") + ")", ToggleItalic, active: curStyle.Italic, disabled: locked));
        items.Add(MakeToolBtn(ArcIcons.Underline, "Underline (" + ArcPlatformShortcuts.FormatPrimaryShortcut("U") + ")", ToggleUnderline, active: curStyle.Underline, disabled: locked));
        items.Add(ToolbarDivider());

        // Alignment
        items.Add(MakeToolBtn(ArcSpreadsheetIcons.AlignLeft, "Align left", () => SetHorizontalAlign(SpreadsheetHorizontalAlign.Left),
            active: curStyle.HorizontalAlign == SpreadsheetHorizontalAlign.Left, disabled: locked));
        items.Add(MakeToolBtn(ArcSpreadsheetIcons.AlignCenter, "Align center", () => SetHorizontalAlign(SpreadsheetHorizontalAlign.Center),
            active: curStyle.HorizontalAlign == SpreadsheetHorizontalAlign.Center, disabled: locked));
        items.Add(MakeToolBtn(ArcSpreadsheetIcons.AlignRight, "Align right", () => SetHorizontalAlign(SpreadsheetHorizontalAlign.Right),
            active: curStyle.HorizontalAlign == SpreadsheetHorizontalAlign.Right, disabled: locked));
        items.Add(ToolbarDivider());

        // Text & Background color pickers
        items.Add(BuildColorDropdown(
            ArcIcons.Type,
            "Text color",
            curStyle.TextColor,
            fgOpen,
            locked,
            () =>
            {
                _bgPaletteOpen.Value = false;
                _exportMenuOpen.Value = false;
                _fgPaletteOpen.Value = !fgOpen;
            },
            SetTextColor));

        items.Add(BuildColorDropdown(
            ArcIcons.Highlighter,
            "Fill color",
            curStyle.BackgroundColor,
            bgOpen,
            locked,
            () =>
            {
                _fgPaletteOpen.Value = false;
                _exportMenuOpen.Value = false;
                _bgPaletteOpen.Value = !bgOpen;
            },
            SetBackgroundColor));

        items.Add(ToolbarDivider());

        // Merge & Freeze
        items.Add(MakeToolBtn(ArcSpreadsheetIcons.MergeCells, isMerged ? "Unmerge cells" : "Merge cells", () => ToggleMerge(),
            active: isMerged, disabled: locked || (!isMerged && state.SingleCell)));
        items.Add(MakeToolBtn(ArcSpreadsheetIcons.FreezePane, isFrozen ? "Unfreeze panes" : "Freeze panes at active cell", ToggleFreezeAtActive,
            active: isFrozen));

        // Right-aligned Import / Export actions
        var rightItems = new NodeList();
        var importBtn = new UIButton
        {
            Class = "arc-ss-btn inline-flex h-7 items-center gap-1 rounded-control border border-border-subtle bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            OnClick = _ => OnImportRequested?.Invoke(),
            Children =
            [
                ArcSpreadsheetParts.Glyph(ArcIcons.Upload, "size-3 shrink-0"),
                new UIText("Import"),
            ],
        };
        importBtn.Attributes["type"] = "button";
        importBtn.Attributes["aria-label"] = "Import spreadsheet";
        rightItems.Add(importBtn);

        var exportTrigger = new UIButton
        {
            Class = "arc-ss-btn inline-flex h-7 items-center gap-1 rounded-control border border-border-subtle bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            OnClick = _ =>
            {
                _fgPaletteOpen.Value = false;
                _bgPaletteOpen.Value = false;
                _exportMenuOpen.Value = !exportOpen;
            },
            Children =
            [
                ArcSpreadsheetParts.Glyph(ArcIcons.Download, "size-3 shrink-0"),
                new UIText("Export"),
            ],
        };
        exportTrigger.Attributes["type"] = "button";
        exportTrigger.Attributes["aria-label"] = "Export spreadsheet";
        exportTrigger.Attributes["aria-expanded"] = exportOpen ? "true" : "false";

        var exportWrapKids = new NodeList { exportTrigger };
        if (exportOpen)
        {
            exportWrapKids.Add(new Div
            {
                Class = "absolute right-0 top-8 z-50 flex w-36 flex-col gap-0.5 rounded-panel border border-border bg-surface p-1 shadow-floating",
                Children =
                [
                    MakeMenuItem("Excel (.xlsx)", () => _ = ExportXlsxBytes()),
                    MakeMenuItem("CSV (.csv)", () => _ = ExportCsv()),
                    MakeMenuItem("TSV (.tsv)", () => _ = ExportTsv()),
                    MakeMenuItem("JSON snapshot", () => _ = ExportJson()),
                ],
            });
        }
        rightItems.Add(new Div { Class = "relative", Children = exportWrapKids });

        var toolbar = new Div
        {
            Class = "flex min-h-10 flex-wrap items-center justify-between gap-2 border-b border-border-subtle bg-surface-muted/35 px-2.5 py-1",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-0.5 min-w-0", Children = items },
                new Div { Class = "flex items-center gap-1.5 shrink-0", Children = rightItems },
            ],
        };
        toolbar.Attributes["role"] = "toolbar";
        toolbar.Attributes["aria-label"] = "Spreadsheet formatting toolbar";
        toolbar.Attributes["data-slot"] = "arc-spreadsheet-toolbar";
        _toolbarState = state;
        _toolbar = toolbar;
        return toolbar;
    }

    private Node BuildColorDropdown(
        AwAUI.Svg.SvgDocument icon,
        string label,
        string? activeColor,
        bool isOpen,
        bool disabled,
        Action toggle,
        Action<string?> pick)
    {
        var btn = MakeToolBtn(icon, label, toggle, active: isOpen, disabled: disabled);
        var indicator = new Div
        {
            Class = "absolute bottom-0.5 left-1.5 right-1.5 h-0.5 rounded-pill pointer-events-none",
            Style = activeColor is not null ? $"background-color: {activeColor};" : "background-color: transparent;",
        };

        var wrapKids = new NodeList { btn, indicator };
        if (isOpen && !disabled)
        {
            var swatches = new NodeList(s_swatchColors.Length);
            for (int i = 0; i < s_swatchColors.Length; i++)
            {
                string color = s_swatchColors[i];
                var sw = new UIButton
                {
                    Class = "size-5 rounded-control border border-border-strong/50 cursor-pointer hover:scale-110 transition-transform",
                    Style = $"background-color: {color};",
                    OnClick = _ => pick(color),
                };
                sw.Attributes["type"] = "button";
                sw.Attributes["aria-label"] = $"{label} {color}";
                sw.Attributes["title"] = color;
                swatches.Add(sw);
            }

            var clearBtn = new UIButton("Clear")
            {
                Class = "mt-1 w-full rounded-control border border-border-subtle bg-surface-muted/60 py-0.5 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => pick(null),
            };
            clearBtn.Attributes["type"] = "button";

            wrapKids.Add(new Div
            {
                Class = "absolute left-0 top-8 z-50 w-[196px] rounded-panel border border-border bg-surface p-2 shadow-floating",
                Children =
                [
                    new Div { Class = "grid grid-cols-8 gap-1", Children = swatches },
                    clearBtn,
                ],
            });
        }
        return new Div { Class = "relative", Children = wrapKids };
    }

    private static UIButton MakeMenuItem(string label, Action onClick)
    {
        var item = new UIButton(label)
        {
            Class = "flex h-7 w-full items-center rounded-control border-0 bg-transparent px-2 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
        };
        item.Attributes["type"] = "button";
        return item;
    }

    private static Node ToolbarDivider()
    {
        var sep = new Div { Class = "mx-1 h-4 w-px bg-border-subtle shrink-0" };
        sep.Attributes["aria-hidden"] = "true";
        return sep;
    }
}
