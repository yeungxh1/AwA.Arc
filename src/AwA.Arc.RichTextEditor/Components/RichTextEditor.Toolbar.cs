using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.RichTextEditor;

public sealed partial class RichTextEditor
{
    private readonly record struct SlashCommandItem(string Id, string Label, string Hint, SvgDocument Icon);

    private static readonly SlashCommandItem[] s_slashCommands =
    [
        new("p", "Paragraph", "Text", ArcIcons.Pilcrow),
        new("h1", "Heading 1", "#", ArcIcons.Heading1),
        new("h2", "Heading 2", "##", ArcIcons.Heading2),
        new("h3", "Heading 3", "###", ArcIcons.Heading3),
        new("bullet", "Bullet list", "-", ArcIcons.List),
        new("ordered", "Numbered list", "1.", ArcIcons.ListOrdered),
        new("task", "Task list", "[]", ArcIcons.ListTodo),
        new("quote", "Blockquote", ">", ArcIcons.Quote),
        new("code", "Code block", "```", ArcIcons.SquareCode),
        new("table", "Table", "3×3", ArcIcons.Table),
        new("hr", "Divider", "---", ArcIcons.Minus),
    ];

    private static readonly SvgDocument s_alignLeftIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M15 12H3 M17 18H3 M21 6H3\"/></svg>");
    private static readonly SvgDocument s_alignCenterIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M17 12H7 M19 18H5 M21 6H3\"/></svg>");
    private static readonly SvgDocument s_alignRightIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M21 12H9 M21 18H7 M21 6H3\"/></svg>");

    private static readonly string[] s_codeLanguages =
    [
        "csharp", "typescript", "javascript", "python", "rust", "json", "html", "css", "sql", "bash", "yaml", "markdown", "plaintext",
    ];

    private List<SlashCommandItem> GetFilteredSlashCommands()
    {
        string filter = _slashFilter.Peek().Trim();
        var list = new List<SlashCommandItem>(s_slashCommands.Length);
        for (int i = 0; i < s_slashCommands.Length; i++)
        {
            var cmd = s_slashCommands[i];
            if (filter.Length == 0 ||
                cmd.Label.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                cmd.Id.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                list.Add(cmd);
            }
        }
        return list;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Top Formatting Toolbar
     * -------------------------------------------------------------------------------------------------------- */

    private Node BuildToolbar()
    {
        var activeKind = _engine.GetActiveBlockKind();
        var activeMarks = _engine.GetActiveMarks();
        var activeAlign = _engine.GetActiveAlignment();
        bool hasLink = !string.IsNullOrEmpty(_engine.GetActiveLinkUrl());
        bool hasColor = !string.IsNullOrEmpty(_engine.GetActiveTextColor()) || !string.IsNullOrEmpty(_engine.GetActiveBackgroundColor());

        var row = new NodeList();

        // Block type dropdown trigger
        var styleTrigger = new UIButton
        {
            Class = "arc-rte-toolbar-btn inline-flex h-7 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = e => e.PreventDefault(),
            OnClick = _ =>
            {
                _showColorMenu.Value = false;
                _showBlockMenu.Value = !_showBlockMenu.Peek();
                BumpChrome();
            },
            Children =
            [
                new UIText(BlockKindLabel(activeKind)) { Class = "min-w-[72px] text-left" },
                ArcRichTextParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted pointer-events-none"),
            ],
        };
        styleTrigger.Attributes["type"] = "button";
        styleTrigger.Attributes["aria-label"] = "Block style";
        row.Add(styleTrigger);

        row.Add(BuildToolbarDivider());

        // Inline marks
        row.Add(ToolbarIconButton(ArcIcons.Bold, "Bold (" + ArcPlatformShortcuts.FormatPrimaryShortcut("B") + ")", (activeMarks & RichTextMarks.Bold) != 0, false, () => ApplyMarkCommand(RichTextMarks.Bold)));
        row.Add(ToolbarIconButton(ArcIcons.Italic, "Italic (" + ArcPlatformShortcuts.FormatPrimaryShortcut("I") + ")", (activeMarks & RichTextMarks.Italic) != 0, false, () => ApplyMarkCommand(RichTextMarks.Italic)));
        row.Add(ToolbarIconButton(ArcIcons.Underline, "Underline (" + ArcPlatformShortcuts.FormatPrimaryShortcut("U") + ")", (activeMarks & RichTextMarks.Underline) != 0, false, () => ApplyMarkCommand(RichTextMarks.Underline)));
        row.Add(ToolbarIconButton(ArcIcons.Strikethrough, "Strikethrough (" + ArcPlatformShortcuts.FormatPrimaryShortcut("X", shift: true) + ")", (activeMarks & RichTextMarks.Strikethrough) != 0, false, () => ApplyMarkCommand(RichTextMarks.Strikethrough)));
        row.Add(ToolbarIconButton(ArcIcons.Code, "Inline Code (" + ArcPlatformShortcuts.FormatPrimaryShortcut("E") + ")", (activeMarks & RichTextMarks.InlineCode) != 0, false, () => ApplyMarkCommand(RichTextMarks.InlineCode)));
        row.Add(ToolbarIconButton(ArcIcons.Highlighter, "Highlight (" + ArcPlatformShortcuts.FormatPrimaryShortcut("H", shift: true) + ")", (activeMarks & RichTextMarks.Highlight) != 0, false, () => ApplyMarkCommand(RichTextMarks.Highlight)));
        row.Add(ToolbarIconButton(ArcIcons.Palette, "Text & Highlight Color", _showColorMenu.Value || hasColor, false, () =>
        {
            _showBlockMenu.Value = false;
            _showColorMenu.Value = !_showColorMenu.Peek();
            BumpChrome();
        }));
        row.Add(ToolbarIconButton(ArcIcons.Link, "Link (" + ArcPlatformShortcuts.FormatPrimaryShortcut("K") + ")", hasLink || _showLinkBar.Value, false, ToggleLinkBar));
        row.Add(ToolbarIconButton(ArcIcons.Eraser, "Clear Formatting", false, false, () =>
        {
            _engine.ClearFormatting();
            FocusSurfaceNoScroll();
            BumpChrome();
        }));

        row.Add(BuildToolbarDivider());

        // Alignment
        row.Add(ToolbarIconButton(s_alignLeftIcon, "Align Left", activeAlign == RichTextAlignment.Start, false, () => _engine.SetAlignment(RichTextAlignment.Start)));
        row.Add(ToolbarIconButton(s_alignCenterIcon, "Align Center", activeAlign == RichTextAlignment.Center, false, () => _engine.SetAlignment(RichTextAlignment.Center)));
        row.Add(ToolbarIconButton(s_alignRightIcon, "Align Right", activeAlign == RichTextAlignment.End, false, () => _engine.SetAlignment(RichTextAlignment.End)));

        row.Add(BuildToolbarDivider());

        // Lists & structural blocks
        row.Add(ToolbarIconButton(ArcIcons.List, "Bullet List", activeKind == RichTextBlockKind.BulletListItem, false, () => _engine.ToggleBlockKind(RichTextBlockKind.BulletListItem)));
        row.Add(ToolbarIconButton(ArcIcons.ListOrdered, "Numbered List", activeKind == RichTextBlockKind.OrderedListItem, false, () => _engine.ToggleBlockKind(RichTextBlockKind.OrderedListItem)));
        row.Add(ToolbarIconButton(ArcIcons.ListTodo, "Task List", activeKind == RichTextBlockKind.TaskListItem, false, () => _engine.ToggleBlockKind(RichTextBlockKind.TaskListItem)));
        row.Add(ToolbarIconButton(ArcIcons.Quote, "Blockquote", activeKind == RichTextBlockKind.BlockQuote, false, () => _engine.ToggleBlockKind(RichTextBlockKind.BlockQuote)));
        row.Add(ToolbarIconButton(ArcIcons.SquareCode, "Insert Code Block", activeKind == RichTextBlockKind.CodeBlock, false, () =>
        {
            _surface.ClearTableCellFocus();
            _engine.InsertCodeBlock("csharp", "// Write code here");
            FocusSurfaceNoScroll();
        }));
        row.Add(ToolbarIconButton(ArcIcons.Table, "Insert Table", activeKind == RichTextBlockKind.Table, false, () =>
        {
            _surface.ClearTableCellFocus();
            _engine.InsertTable(3, 3);
            FocusSurfaceNoScroll();
        }));
        row.Add(ToolbarIconButton(ArcIcons.Minus, "Insert Divider", false, false, () =>
        {
            _surface.ClearTableCellFocus();
            _engine.InsertHorizontalRule();
            FocusSurfaceNoScroll();
        }));

        row.Add(BuildToolbarDivider());

        // History & Find
        row.Add(ToolbarIconButton(ArcIcons.Undo2, "Undo (" + ArcPlatformShortcuts.FormatPrimaryShortcut("Z") + ")", false, !_engine.CanUndo, () => _engine.Undo()));
        row.Add(ToolbarIconButton(ArcIcons.Redo2, "Redo (" + ArcPlatformShortcuts.FormatPrimaryShortcut("Y") + ")", false, !_engine.CanRedo, () => _engine.Redo()));
        row.Add(ToolbarIconButton(ArcIcons.Search, "Find & Replace (" + ArcPlatformShortcuts.FormatPrimaryShortcut("F") + ")", _showFindBar.Value, false, ToggleFindBar));

        var toolbarChildren = new NodeList(3)
        {
            new Div
            {
                Class = "flex flex-wrap items-center gap-0.5 px-2.5 py-2",
                Children = row,
            },
        };

        if (_showBlockMenu.Value)
        {
            toolbarChildren.Add(BuildBlockStyleDrawer(activeKind));
        }
        if (_showColorMenu.Value)
        {
            toolbarChildren.Add(BuildColorSwatchDrawer());
        }

        var container = new Div
        {
            Class = "relative z-20 flex shrink-0 flex-col border-b border-border bg-surface-muted/40",
            Children = toolbarChildren,
        };
        container.Attributes["data-slot"] = "arc-rte-toolbar";
        container.Attributes["role"] = "toolbar";
        container.Attributes["aria-label"] = "Formatting options";
        return container;
    }

    private Node BuildBlockStyleDrawer(RichTextBlockKind activeKind)
    {
        var options = new (RichTextBlockKind Kind, string Label, SvgDocument Icon)[]
        {
            (RichTextBlockKind.Paragraph, "Paragraph", ArcIcons.Pilcrow),
            (RichTextBlockKind.Heading1, "Heading 1", ArcIcons.Heading1),
            (RichTextBlockKind.Heading2, "Heading 2", ArcIcons.Heading2),
            (RichTextBlockKind.Heading3, "Heading 3", ArcIcons.Heading3),
            (RichTextBlockKind.BlockQuote, "Blockquote", ArcIcons.Quote),
            (RichTextBlockKind.BulletListItem, "Bullet List", ArcIcons.List),
            (RichTextBlockKind.OrderedListItem, "Numbered List", ArcIcons.ListOrdered),
            (RichTextBlockKind.TaskListItem, "Task List", ArcIcons.ListTodo),
            (RichTextBlockKind.CodeBlock, "Code Block", ArcIcons.SquareCode),
        };

        var chips = new NodeList(options.Length);
        for (int i = 0; i < options.Length; i++)
        {
            var opt = options[i];
            bool selected = opt.Kind == activeKind;
            var btn = new UIButton
            {
                Class = ArcRichTextParts.Cn(
                    "inline-flex items-center gap-1.5 rounded-control px-2.5 py-1 text-xs font-medium cursor-pointer transition-colors",
                    selected
                        ? "bg-accent-subtle text-accent"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnPointerDown = e => e.PreventDefault(),
                OnClick = _ =>
                {
                    _showBlockMenu.Value = false;
                    _engine.SetBlockKind(opt.Kind);
                    FocusSurfaceNoScroll();
                    BumpChrome();
                },
                Children =
                [
                    ArcRichTextParts.Glyph(opt.Icon, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(opt.Label),
                ],
            };
            btn.Attributes["type"] = "button";
            chips.Add(btn);
        }

        var drawer = new Div
        {
            Class = "flex flex-wrap items-center gap-1 border-t border-border-subtle bg-surface px-3 py-1.5",
            Children = chips,
        };
        drawer.Attributes["data-slot"] = "arc-rte-block-style-menu";
        return drawer;
    }

    private Node BuildColorSwatchDrawer()
    {
        string? curText = _engine.GetActiveTextColor();
        string? curBg = _engine.GetActiveBackgroundColor();
        var textSwatches = new NodeList(RichTextEditorSurface.ColorPalette.Length);
        var bgSwatches = new NodeList(RichTextEditorSurface.ColorPalette.Length);

        for (int i = 0; i < RichTextEditorSurface.ColorPalette.Length; i++)
        {
            var entry = RichTextEditorSurface.ColorPalette[i];
            bool textSelected = string.Equals(curText ?? "", entry.Name == "Default" ? "" : entry.Name, StringComparison.OrdinalIgnoreCase);
            bool bgSelected = string.Equals(curBg ?? "", entry.Name == "Default" ? "" : entry.Name, StringComparison.OrdinalIgnoreCase);

            string? colorArg = entry.Name == "Default" ? null : entry.Name;
            string dotStyle = entry.Name == "Default"
                ? "background: transparent;"
                : $"background-color: {entry.Hex};";

            var tBtn = new UIButton
            {
                Class = ArcRichTextParts.Cn(
                    "inline-flex size-6 items-center justify-center rounded-full border text-[11px] font-semibold cursor-pointer transition-colors",
                    textSelected ? "border-accent ring-2 ring-focus-ring" : "border-border hover:border-border-strong"),
                Style = entry.Name == "Default" ? null : $"color: {entry.Hex};",
                OnPointerDown = e => e.PreventDefault(),
                OnClick = _ =>
                {
                    _engine.SetTextColor(colorArg);
                    FocusSurfaceNoScroll();
                    BumpChrome();
                },
                Children = [new UIText("A")],
            };
            tBtn.Attributes["type"] = "button";
            tBtn.Attributes["title"] = $"Text: {entry.Name}";
            textSwatches.Add(tBtn);

            var bBtn = new UIButton
            {
                Class = ArcRichTextParts.Cn(
                    "inline-flex size-6 items-center justify-center rounded-full border cursor-pointer transition-colors",
                    bgSelected ? "border-accent ring-2 ring-focus-ring" : "border-border hover:border-border-strong"),
                OnPointerDown = e => e.PreventDefault(),
                OnClick = _ =>
                {
                    _engine.SetBackgroundColor(colorArg);
                    FocusSurfaceNoScroll();
                    BumpChrome();
                },
                Children =
                [
                    entry.Name == "Default"
                        ? ArcRichTextParts.Glyph(ArcIcons.X, "size-3 text-muted pointer-events-none")
                        : new Span { Class = "size-3.5 rounded-full pointer-events-none", Style = dotStyle },
                ],
            };
            bBtn.Attributes["type"] = "button";
            bBtn.Attributes["title"] = $"Highlight: {entry.Name}";
            bgSwatches.Add(bBtn);
        }

        var drawer = new Div
        {
            Class = "flex flex-wrap items-center gap-4 border-t border-border-subtle bg-surface px-3 py-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children = [new UIText("Text") { Class = "text-[11px] font-medium text-muted mr-1" }, new Div { Class = "flex items-center gap-1", Children = textSwatches }],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children = [new UIText("Highlight") { Class = "text-[11px] font-medium text-muted mr-1" }, new Div { Class = "flex items-center gap-1", Children = bgSwatches }],
                },
            ],
        };
        drawer.Attributes["data-slot"] = "arc-rte-color-menu";
        return drawer;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Floating Canvas Overlays (Selection Bubble, Slash Menu, Gutter Block Handle, Code Lang Picker, Table Pill)
     * -------------------------------------------------------------------------------------------------------- */

    private Node BuildFloatingSelectionToolbar(Rect selAnchor)
    {
        var activeMarks = _engine.GetActiveMarks();
        float x = MathF.Max(16f, MathF.Min(selAnchor.X, 420f));
        float y = selAnchor.Y >= 46f ? selAnchor.Y - 42f : selAnchor.Bottom + 8f;

        var bar = new Div
        {
            Key = "rte-floating-bar",
            Class = "absolute z-30 inline-flex items-center gap-0.5 rounded-[12px] border border-border bg-surface-raised px-1.5 py-1 shadow-floating",
            Style = string.Create(CultureInfo.InvariantCulture, $"left:{x:0.#}px; top:{y:0.#}px;"),
            Children =
            [
                ToolbarIconButton(ArcIcons.Bold, "Bold", (activeMarks & RichTextMarks.Bold) != 0, false, () => ApplyMarkCommand(RichTextMarks.Bold)),
                ToolbarIconButton(ArcIcons.Italic, "Italic", (activeMarks & RichTextMarks.Italic) != 0, false, () => ApplyMarkCommand(RichTextMarks.Italic)),
                ToolbarIconButton(ArcIcons.Underline, "Underline", (activeMarks & RichTextMarks.Underline) != 0, false, () => ApplyMarkCommand(RichTextMarks.Underline)),
                ToolbarIconButton(ArcIcons.Strikethrough, "Strike", (activeMarks & RichTextMarks.Strikethrough) != 0, false, () => ApplyMarkCommand(RichTextMarks.Strikethrough)),
                ToolbarIconButton(ArcIcons.Code, "Inline code", (activeMarks & RichTextMarks.InlineCode) != 0, false, () => ApplyMarkCommand(RichTextMarks.InlineCode)),
                ToolbarIconButton(ArcIcons.Highlighter, "Highlight", (activeMarks & RichTextMarks.Highlight) != 0, false, () => ApplyMarkCommand(RichTextMarks.Highlight)),
                BuildToolbarDivider(),
                ToolbarIconButton(ArcIcons.Link, "Link", !string.IsNullOrEmpty(_engine.GetActiveLinkUrl()), false, ToggleLinkBar),
                ToolbarIconButton(ArcIcons.Eraser, "Clear formatting", false, false, () => _engine.ClearFormatting()),
            ],
        };
        bar.Attributes["data-slot"] = "arc-rte-floating-bar";
        return bar;
    }

    private Node BuildSlashCommandPopover(Rect caretRect)
    {
        var matches = GetFilteredSlashCommands();
        int activeRow = Math.Clamp(_slashSelectedIndex.Value, 0, Math.Max(0, matches.Count - 1));
        var items = new NodeList(Math.Max(1, matches.Count));

        for (int i = 0; i < matches.Count; i++)
        {
            var cmd = matches[i];
            bool selected = i == activeRow;
            string capturedId = cmd.Id;

            var btn = new UIButton
            {
                Class = ArcRichTextParts.Cn(
                    "flex h-8 w-full items-center gap-2.5 rounded-[10px] px-2.5 text-left transition-colors cursor-pointer outline-none",
                    selected
                        ? "bg-surface-muted text-foreground"
                        : "text-secondary hover:bg-surface-muted/70 hover:text-foreground"),
                OnPointerDown = e => e.PreventDefault(),
                OnClick = _ => ExecuteSlashCommand(capturedId),
                Children =
                [
                    ArcRichTextParts.Glyph(cmd.Icon, "size-4 shrink-0 pointer-events-none"),
                    new UIText(cmd.Label) { Class = "flex-1 truncate text-xs font-medium" },
                    new UIText(cmd.Hint) { Class = "font-mono text-[11px] text-muted" },
                ],
            };
            btn.Attributes["type"] = "button";
            items.Add(btn);
        }

        if (items.Count == 0)
        {
            items.Add(new UIText("No matching commands") { Class = "px-2.5 py-2 text-xs text-muted" });
        }

        float x = MathF.Max(20f, MathF.Min(caretRect.X, 420f));
        float y = caretRect.Bottom + 6f;

        var menu = new Div
        {
            Key = "rte-slash-menu",
            Class = "absolute z-30 flex w-[240px] flex-col gap-0.5 rounded-[16px] border border-border bg-surface-raised p-1.5 shadow-floating",
            Style = string.Create(CultureInfo.InvariantCulture, $"left:{x:0.#}px; top:{y:0.#}px;"),
            Children = items,
        };
        menu.Attributes["data-slot"] = "arc-rte-slash-menu";
        return menu;
    }

    private Node BuildBlockGutterHandle(bool menuOpen)
    {
        var handleBtn = new UIButton
        {
            Key = "rte-block-handle",
            Ref = _handleRef,
            Class = ArcRichTextParts.Cn(
                "absolute z-20 inline-flex size-6 items-center justify-center rounded-[7px] border text-muted transition-colors duration-150 cursor-pointer outline-none",
                menuOpen
                    ? "border-border-strong bg-surface-muted text-foreground shadow-resting"
                    : "border-border-subtle bg-surface-raised hover:border-border-strong hover:bg-surface-muted hover:text-foreground shadow-resting"),
            Style = "left: 8px; top: 0px; pointer-events: none;",
            OnPointerEnter = _ => _surface.HandleGutterPointerEnter(),
            OnPointerLeave = _ => _surface.HandleGutterPointerLeave(),
            OnPointerDown = e => e.PreventDefault(),
            OnClick = _ =>
            {
                int target = _surface.ActiveHandleBlockIndex;
                if (target < 0 || target >= _engine.Blocks.Length) return;
                _codeLangMenuBlock.Value = -1;
                bool closing = _blockHandleMenuBlock.Peek() == target;
                _blockHandleMenuBlock.Value = closing ? -1 : target;
                if (closing)
                {
                    _surface.ReleaseHandlePin();
                }
                else
                {
                    _surface.PinHandleToBlock(target);
                    _engine.SetCaret(target, 0);
                }
                BumpChrome();
            },
            Children = [ArcRichTextParts.Glyph(ArcIcons.GripVertical, "size-3.5 pointer-events-none")],
        };
        handleBtn.Attributes["type"] = "button";
        handleBtn.Attributes["aria-label"] = "Block actions";
        handleBtn.Attributes["data-slot"] = "arc-rte-block-handle";
        return handleBtn;
    }

    private Node BuildBlockHandlePopover(int blockIndex, Rect blockRect)
    {
        var actions = new NodeList
        {
            BlockMenuItem(ArcIcons.Pilcrow, "Turn into Paragraph", () => { _engine.SetBlockKindAt(blockIndex, RichTextBlockKind.Paragraph); CloseHandleMenu(); }),
            BlockMenuItem(ArcIcons.Heading1, "Turn into Heading 1", () => { _engine.SetBlockKindAt(blockIndex, RichTextBlockKind.Heading1); CloseHandleMenu(); }),
            BlockMenuItem(ArcIcons.Heading2, "Turn into Heading 2", () => { _engine.SetBlockKindAt(blockIndex, RichTextBlockKind.Heading2); CloseHandleMenu(); }),
            BlockMenuItem(ArcIcons.List, "Turn into Bullet List", () => { _engine.SetBlockKindAt(blockIndex, RichTextBlockKind.BulletListItem); CloseHandleMenu(); }),
            BlockMenuItem(ArcIcons.ListTodo, "Turn into Task List", () => { _engine.SetBlockKindAt(blockIndex, RichTextBlockKind.TaskListItem); CloseHandleMenu(); }),
            BlockMenuItem(ArcIcons.Quote, "Turn into Quote", () => { _engine.SetBlockKindAt(blockIndex, RichTextBlockKind.BlockQuote); CloseHandleMenu(); }),
            new Div { Class = "my-1 h-px w-full bg-border-subtle" },
            BlockMenuItem(ArcIcons.ArrowUp, "Move up", () => { _engine.MoveBlockUp(blockIndex); CloseHandleMenu(); }, blockIndex <= 0),
            BlockMenuItem(ArcIcons.ArrowDown, "Move down", () => { _engine.MoveBlockDown(blockIndex); CloseHandleMenu(); }, blockIndex + 1 >= _engine.Blocks.Length),
            BlockMenuItem(ArcIcons.Copy, "Duplicate", () => { _engine.DuplicateBlock(blockIndex); CloseHandleMenu(); }),
            BlockMenuItem(ArcIcons.Trash2, "Delete block", () => { _engine.DeleteBlock(blockIndex); CloseHandleMenu(); }, danger: true),
        };

        var popover = new Div
        {
            Key = "rte-block-handle-menu",
            Class = "absolute z-30 flex w-[200px] flex-col gap-0.5 rounded-[14px] border border-border bg-surface-raised p-1.5 shadow-floating",
            Style = string.Create(CultureInfo.InvariantCulture, $"left:36px; top:{_surface.GetHandleAnchorY(blockIndex):0.#}px;"),
            Children = actions,
        };
        popover.Attributes["data-slot"] = "arc-rte-block-handle-menu";
        return popover;
    }

    private void CloseHandleMenu()
    {
        _blockHandleMenuBlock.Value = -1;
        _surface.ReleaseHandlePin();
        FocusSurfaceNoScroll();
        BumpChrome();
    }

    private static UIButton BlockMenuItem(SvgDocument icon, string label, Action onClick, bool disabled = false, bool danger = false)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = ArcRichTextParts.Cn(
                "flex h-7 w-full items-center gap-2 rounded-[8px] px-2 text-left text-xs font-medium transition-colors cursor-pointer disabled:opacity-35 outline-none",
                danger
                    ? "text-danger hover:bg-danger-subtle"
                    : "text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnPointerDown = e => e.PreventDefault(),
            OnClick = _ => onClick(),
            Children =
            [
                ArcRichTextParts.Glyph(icon, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(label) { Class = "truncate" },
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildCodeLanguagePopover(int blockIndex, Rect langRect)
    {
        string current = _engine.Blocks[blockIndex].Language ?? "plaintext";
        var items = new NodeList(s_codeLanguages.Length);
        for (int i = 0; i < s_codeLanguages.Length; i++)
        {
            string lang = s_codeLanguages[i];
            bool selected = string.Equals(current, lang, StringComparison.OrdinalIgnoreCase);
            var btn = new UIButton
            {
                Class = ArcRichTextParts.Cn(
                    "flex h-7 w-full items-center justify-between rounded-[8px] px-2.5 text-left font-mono text-xs cursor-pointer transition-colors outline-none",
                    selected ? "bg-accent-subtle text-accent font-medium" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnPointerDown = e => e.PreventDefault(),
                OnClick = _ =>
                {
                    _engine.SetCodeBlockLanguage(blockIndex, lang);
                    _codeLangMenuBlock.Value = -1;
                    FocusSurfaceNoScroll();
                    BumpChrome();
                },
                Children = [new UIText(lang)],
            };
            btn.Attributes["type"] = "button";
            items.Add(btn);
        }

        var popover = new Div
        {
            Key = "rte-code-lang-menu",
            Class = "absolute z-30 flex max-h-[240px] w-[156px] flex-col gap-0.5 overflow-y-auto rounded-[12px] border border-border bg-surface-raised p-1.5 shadow-floating",
            Style = string.Create(CultureInfo.InvariantCulture, $"left:{langRect.X:0.#}px; top:{langRect.Bottom + 4f:0.#}px;"),
            Children = items,
        };
        popover.Attributes["data-slot"] = "arc-rte-code-lang-menu";
        return popover;
    }

    private Node BuildFloatingTableControls(int tableBlockIndex, Rect tableRect)
    {
        var block = _engine.Blocks[tableBlockIndex];
        int rowCount = block.TableRows.Length;
        int colCount = rowCount > 0 ? block.TableRows[0].Cells.Length : 1;

        var bar = new Div
        {
            Key = "rte-table-controls",
            Class = "absolute z-20 inline-flex items-center gap-1 rounded-[10px] border border-border bg-surface-raised px-1.5 py-1 shadow-raised",
            Style = string.Create(CultureInfo.InvariantCulture, $"left:{tableRect.X:0.#}px; top:{tableRect.Bottom + 4f:0.#}px;"),
            Children =
            [
                TableActionButton("+ Row", () => _engine.InsertTableRow(tableBlockIndex)),
                TableActionButton("− Row", () => _engine.DeleteTableRow(tableBlockIndex, rowCount - 1), rowCount <= 1),
                TableActionButton("+ Col", () => _engine.InsertTableColumn(tableBlockIndex)),
                TableActionButton("− Col", () => _engine.DeleteTableColumn(tableBlockIndex, colCount - 1), colCount <= 1),
                TableActionButton("Delete table", () => { _surface.ClearTableCellFocus(); _engine.DeleteBlock(tableBlockIndex); }),
            ],
        };
        bar.Attributes["data-slot"] = "arc-rte-table-controls";
        return bar;
    }

    private static UIButton TableActionButton(string label, Action onClick, bool disabled = false)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = "inline-flex h-6 items-center rounded-[7px] border border-border-subtle bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-40 cursor-pointer outline-none",
            OnPointerDown = e => e.PreventDefault(),
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Link Bar, Find & Replace Bar, Status Bar
     * -------------------------------------------------------------------------------------------------------- */

    private Node BuildLinkBar()
    {
        var input = new UIInput
        {
            Ref = _linkInputRef,
            Value = _linkInput.Value,
            Placeholder = "https://example.com",
            Class = "h-7 min-w-0 flex-1 rounded-control border border-border bg-surface px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e => _linkInput.Value = e.Value ?? string.Empty,
            OnSubmit = _ => CommitLink(),
        };

        var applyBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-control bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ => CommitLink(),
            Children = [new UIText("Apply")],
        };
        applyBtn.Attributes["type"] = "button";

        var removeBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-control border border-border px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                _linkInput.Value = string.Empty;
                CommitLink();
            },
            Children = [new UIText("Unlink")],
        };
        removeBtn.Attributes["type"] = "button";

        var closeBtn = ToolbarIconButton(ArcIcons.X, "Close link bar", false, false, ToggleLinkBar);

        var bar = new Div
        {
            Class = "flex shrink-0 items-center gap-2 border-b border-border bg-surface-muted/30 px-3 py-2",
            Children =
            [
                ArcRichTextParts.Glyph(ArcIcons.Link, "size-3.5 text-muted shrink-0 pointer-events-none"),
                input,
                applyBtn,
                removeBtn,
                closeBtn,
            ],
        };
        bar.Attributes["data-slot"] = "arc-rte-link-bar";
        return bar;
    }

    private Node BuildFindBar(bool readOnly)
    {
        int matchCount = _engine.FindMatches.Count;
        int activeMatch = _engine.ActiveMatchIndex;
        string counterLabel = string.IsNullOrEmpty(_findQuery.Value)
            ? string.Empty
            : matchCount == 0
                ? "0 matches"
                : string.Create(CultureInfo.InvariantCulture, $"{activeMatch + 1} / {matchCount}");

        var findInput = new UIInput
        {
            Ref = _findInputRef,
            Value = _findQuery.Value,
            Placeholder = "Find in document...",
            Class = "h-7 min-w-[140px] flex-1 rounded-control border border-border bg-surface px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e =>
            {
                string q = e.Value ?? string.Empty;
                _findQuery.Value = q;
                _engine.Find(q, _findMatchCase.Peek());
                _surfacePaintVersion++;
                _surface.InvalidatePaint();
                BumpChrome();
            },
            OnSubmit = _ =>
            {
                _engine.NextMatch();
                _surfacePaintVersion++;
                _surface.InvalidatePaint();
                BumpChrome();
            },
        };

        var caseBtn = new UIButton
        {
            Class = ArcRichTextParts.Cn(
                "inline-flex h-7 items-center justify-center rounded-control border px-2 text-xs font-mono font-medium cursor-pointer",
                _findMatchCase.Value
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted"),
            OnClick = _ =>
            {
                bool next = !_findMatchCase.Peek();
                _findMatchCase.Value = next;
                _engine.Find(_findQuery.Peek(), next);
                _surfacePaintVersion++;
                _surface.InvalidatePaint();
                BumpChrome();
            },
            Children = [new UIText("Aa")],
        };
        caseBtn.Attributes["type"] = "button";
        caseBtn.Attributes["aria-label"] = "Match case";

        var rowChildren = new NodeList(8)
        {
            ArcRichTextParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0 pointer-events-none"),
            findInput,
            caseBtn,
            new UIText(counterLabel) { Class = "min-w-[54px] text-center text-[11px] tabular-nums text-muted" },
            ToolbarIconButton(ArcIcons.ChevronUp, "Previous match", false, matchCount == 0, () => { _engine.PreviousMatch(); _surfacePaintVersion++; _surface.InvalidatePaint(); BumpChrome(); }),
            ToolbarIconButton(ArcIcons.ChevronDown, "Next match", false, matchCount == 0, () => { _engine.NextMatch(); _surfacePaintVersion++; _surface.InvalidatePaint(); BumpChrome(); }),
            ToolbarIconButton(ArcIcons.X, "Close find bar", false, false, ToggleFindBar),
        };

        var rows = new NodeList(2)
        {
            new Div { Class = "flex items-center gap-1.5", Children = rowChildren },
        };

        if (!readOnly)
        {
            var replaceInput = new UIInput
            {
                Value = _replaceText.Value,
                Placeholder = "Replace with...",
                Class = "h-7 min-w-[140px] flex-1 rounded-control border border-border bg-surface px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
                OnInput = e => _replaceText.Value = e.Value ?? string.Empty,
                OnSubmit = _ =>
                {
                    _engine.ReplaceCurrent(_replaceText.Peek());
                    BumpChrome();
                },
            };

            var replaceBtn = new UIButton
            {
                Disabled = matchCount == 0,
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
                OnClick = _ => { _engine.ReplaceCurrent(_replaceText.Peek()); BumpChrome(); },
                Children = [new UIText("Replace")],
            };
            replaceBtn.Attributes["type"] = "button";

            var replaceAllBtn = new UIButton
            {
                Disabled = matchCount == 0,
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
                OnClick = _ => { _engine.ReplaceAll(_replaceText.Peek()); BumpChrome(); },
                Children = [new UIText("Replace All")],
            };
            replaceAllBtn.Attributes["type"] = "button";

            rows.Add(new Div
            {
                Class = "flex items-center gap-1.5",
                Children =
                [
                    ArcRichTextParts.Glyph(ArcIcons.Replace, "size-3.5 text-muted shrink-0 pointer-events-none"),
                    replaceInput,
                    replaceBtn,
                    replaceAllBtn,
                ],
            });
        }

        var bar = new Div
        {
            Class = "flex shrink-0 flex-col gap-1.5 border-b border-border bg-surface-muted/35 px-3 py-2",
            Children = rows,
        };
        bar.Attributes["data-slot"] = "arc-rte-find-bar";
        return bar;
    }

    private Node BuildStatusBar(RichTextDocument doc, int activeIdx, bool readOnly)
    {
        int words = doc.WordCount;
        int chars = doc.CharacterCount;
        int blockCount = doc.BlockCount;
        var activeKind = doc.Blocks[Math.Clamp(activeIdx, 0, doc.Blocks.Length - 1)].Kind;

        string stats = string.Create(
            CultureInfo.InvariantCulture,
            $"{words} {(words == 1 ? "word" : "words")} · {chars} {(chars == 1 ? "char" : "chars")} · {blockCount} {(blockCount == 1 ? "block" : "blocks")}");

        var left = new Div
        {
            Class = "flex items-center gap-2 text-[11px] text-muted",
            Children =
            [
                new UIText(BlockKindLabel(activeKind)) { Class = "rounded-pill border border-border-subtle bg-surface px-2 py-0.5 font-medium text-secondary" },
                new UIText(readOnly ? "Read-only" : "WYSIWYG Canvas") { Class = "text-[11px] text-muted" },
            ],
        };

        var right = new UIText(stats) { Class = "text-[11px] tabular-nums text-muted" };

        var footer = new Div
        {
            Class = "flex shrink-0 items-center justify-between gap-3 border-t border-border bg-surface-muted/30 px-3 py-1.5",
            Children = [left, right],
        };
        footer.Attributes["data-slot"] = "arc-rte-status-bar";
        return footer;
    }

    private static UIButton ToolbarIconButton(SvgDocument icon, string label, bool active, bool disabled, Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = ArcRichTextParts.Cn(
                "arc-rte-toolbar-btn inline-flex size-7 items-center justify-center rounded-control outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-35 cursor-pointer",
                active
                    ? "bg-accent-subtle text-accent"
                    : "text-secondary hover:bg-surface hover:text-foreground"),
            OnPointerDown = e => e.PreventDefault(),
            OnClick = _ => onClick(),
            Children = [ArcRichTextParts.Glyph(icon, "size-3.5 shrink-0 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["title"] = label;
        return btn;
    }

    private static Div BuildToolbarDivider() => new()
    {
        Class = "mx-1 h-4 w-px bg-border shrink-0",
    };
}
