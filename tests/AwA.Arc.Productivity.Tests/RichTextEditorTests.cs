using AwA.Arc.RichTextEditor;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class RichTextEditorTests
{
    [Fact]
    public void Engine_EditingFormattingUndoRedoAndRunCoalescing()
    {
        long now = 0;
        var engine = new RichTextEditorEngine { Clock = () => now };

        engine.InsertText("Hello world");
        now += 2000; // separate undo transaction
        engine.SetSelection(RichTextSelection.Range(new RichTextPosition(0, 6), new RichTextPosition(0, 11)));
        engine.ToggleMark(RichTextMarks.Bold);
        engine.ToggleMark(RichTextMarks.Italic);

        var firstBlock = engine.Blocks[0];
        Assert.Equal("Hello world", firstBlock.PlainText);
        Assert.Equal(2, firstBlock.Runs.Length);
        Assert.Equal(RichTextMarks.None, firstBlock.Runs[0].Marks);
        Assert.Equal(RichTextMarks.Bold | RichTextMarks.Italic, firstBlock.Runs[1].Marks);

        // Undo italic, then undo bold
        Assert.True(engine.CanUndo);
        Assert.True(engine.Undo());
        Assert.Equal(RichTextMarks.Bold, engine.Blocks[0].Runs[1].Marks);
        Assert.True(engine.Redo());
        Assert.Equal(RichTextMarks.Bold | RichTextMarks.Italic, engine.Blocks[0].Runs[1].Marks);

        // Split block & convert to heading
        engine.SetCaret(0, 5);
        engine.SplitBlock();
        Assert.Equal(2, engine.Blocks.Length);
        engine.SetBlockKindAt(0, RichTextBlockKind.Heading1);
        Assert.Equal(RichTextBlockKind.Heading1, engine.Blocks[0].Kind);
    }

    [Fact]
    public void Engine_TablesCodeBlocksFindReplaceAndClipboard()
    {
        var engine = new RichTextEditorEngine();
        engine.InsertText("Alpha beta alpha");
        int codeIdx = engine.InsertCodeBlock("csharp", "public sealed class Demo { }");
        Assert.Equal(RichTextBlockKind.CodeBlock, engine.Blocks[codeIdx].Kind);
        Assert.Equal("csharp", engine.Blocks[codeIdx].Language);

        int tableIdx = engine.InsertTable(2, 2);
        Assert.Equal(RichTextBlockKind.Table, engine.Blocks[tableIdx].Kind);
        Assert.True(engine.SetTableCellText(tableIdx, 0, 0, "Name"));
        Assert.True(engine.SetTableCellText(tableIdx, 1, 0, "Alpha"));
        Assert.True(engine.InsertTableRow(tableIdx));
        Assert.Equal(3, engine.Blocks[tableIdx].TableRows.Length);

        // Find & Replace
        var found = engine.Find("alpha", matchCase: false);
        Assert.True(found.Count >= 2);
        int replaced = engine.ReplaceAll("gamma");
        Assert.True(replaced >= 2);
        Assert.Contains("gamma", engine.Blocks[0].PlainText, StringComparison.Ordinal);

        // Clipboard Copy & Paste
        engine.SetSelection(RichTextSelection.Range(new RichTextPosition(0, 0), new RichTextPosition(0, 5)));
        var frag = engine.Copy();
        Assert.False(frag.IsEmpty);
        Assert.Equal("gamma", frag.PlainText);

        engine.SetCaret(0, engine.Blocks[0].Length);
        engine.Paste(frag);
        Assert.EndsWith("gamma", engine.Blocks[0].PlainText, StringComparison.Ordinal);
    }

    [Fact]
    public void Engine_MarkdownInputShortcutsAndNavigation()
    {
        var engine = new RichTextEditorEngine();
        engine.InsertText("##");
        Assert.True(engine.TryApplyMarkdownShortcut(" "));
        Assert.Equal(RichTextBlockKind.Heading2, engine.Blocks[0].Kind);
        Assert.Equal(string.Empty, engine.Blocks[0].PlainText);

        engine.InsertText("Hello brave world");
        engine.MoveHorizontal(-1, extendSelection: false, byWord: true);
        Assert.Equal(12, engine.Selection.Focus.Offset);

        engine.SelectWordAt(0, 7);
        Assert.Equal(6, engine.Selection.Start.Offset);
        Assert.Equal(11, engine.Selection.End.Offset);

        engine.DeleteWordBackward();
        Assert.Equal("Hello  world", engine.Blocks[0].PlainText);
    }

    [Fact]
    public void MarkdownAndHtml_Converters_RoundTripRichContent()
    {
        string md =
            "# Release Notes\n\n" +
            "This build adds **bold**, *italic*, `inline code`, and [docs](https://awaui.com).\n\n" +
            "- [x] Ship Dock\n" +
            "- [ ] Ship Ribbon\n\n" +
            "```csharp\nvar x = 42;\n```\n\n" +
            "| Package | Status |\n" +
            "| --- | --- |\n" +
            "| Dock | Ready |\n";

        var doc = RichTextMarkdownConverter.FromMarkdown(md);
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.Heading1);
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.TaskListItem && b.IsChecked);
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.CodeBlock && b.Language == "csharp");
        Assert.Contains(doc.Blocks, b => b.Kind == RichTextBlockKind.Table);

        string exportedMd = RichTextMarkdownConverter.ToMarkdown(doc);
        Assert.Contains("# Release Notes", exportedMd, StringComparison.Ordinal);
        Assert.Contains("```csharp", exportedMd, StringComparison.Ordinal);

        string html = RichTextHtmlConverter.ToHtml(doc);
        Assert.Contains("<h1>", html, StringComparison.Ordinal);
        Assert.Contains("<strong>bold</strong>", html, StringComparison.Ordinal);
        Assert.Contains("<table", html, StringComparison.Ordinal);

        var fromHtml = RichTextHtmlConverter.FromHtml(html);
        Assert.True(fromHtml.Blocks.Length >= 4);
    }

    [Fact]
    public void RichTextEditor_HeadlessSoftwareRender_WithHighlightingCodeBlock()
    {
        using var host = new ProductivityHost(1000, 720);
        Assert.True(ArcHighlighting.IsEnabled);

        string sampleMd =
            "# Architecture Overview\n\n" +
            "Built with **AwAUI** and *Arc* tokens.\n\n" +
            "```csharp\npublic static int Add(int a, int b) => a + b;\n```\n\n" +
            "- [x] Highlighting enabled\n" +
            "- [ ] Export HTML\n";

        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown = sampleMd,
            ShowToolbar = true,
            ShowStatusBar = true,
        };
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;
        host.Mount(new Div { Class = "w-[1000px] p-4", Children = [editor] });
        Assert.Empty(diagnostics);

        var surface = host.FindAll(e => e.GetAttribute("data-slot") == "arc-rte-surface").FirstOrDefault();
        Assert.NotNull(surface);
        Assert.True(surface!.BoundingRect.Height >= 260f, $"Expected WYSIWYG DrawingSurface height >= 260px, got {surface.BoundingRect.Height:0.0}px.");

        Assert.True(editor.Engine.Blocks.Length >= 4);
        using var bmp = host.RenderBitmap(Color.White);
        int painted = ProductivityHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 5000, $"Expected RichTextEditor to render toolbar + WYSIWYG canvas + highlighted CodeBlock, got {painted} pixels.");
    }

    [Theory]
    [InlineData(KeyModifiers.None)]
    [InlineData(KeyModifiers.Shift)]
    public void SpaceInEditableSurfaceCommitsOnceWithoutReachingThePage(KeyModifiers modifiers)
    {
        using var host = new ProductivityHost(960, 680);
        var editor = new AwA.Arc.RichTextEditor.RichTextEditor { Markdown = string.Empty };
        bool reachedPage = false;
        host.Mount(new Div
        {
            Class = "w-[960px] p-4",
            OnKeyDown = _ => reachedPage = true,
            Children = [editor],
        });
        host.FindAll(e => e.GetAttribute("data-slot") == "arc-rte-surface").Single().Focus();
        host.Frame();

        host.Root.Input.DispatchTextInput("a");
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Space, modifiers, false, 0, TimeSpan.FromMilliseconds(16), " "));
        host.Root.Input.DispatchTextInput(" ");
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Space, modifiers, false, 0, TimeSpan.FromMilliseconds(32), " "));
        host.Root.Input.DispatchTextInput("b");
        host.Frame();

        Assert.False(reachedPage);
        Assert.Equal("a b", editor.Engine.Blocks[0].PlainText);
    }

    [Fact]
    public void RichTextEditor_DirectCanvasTypingSelectionAndSlashCommand()
    {
        using var host = new ProductivityHost(960, 680);
        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown = string.Empty,
            ShowToolbar = true,
            ShowFloatingToolbar = true,
            ShowStatusBar = true,
        };
        host.Mount(new Div { Class = "w-[960px] p-4", Children = [editor] });

        var surface = host.FindAll(e => e.GetAttribute("data-slot") == "arc-rte-surface").Single();
        surface.Focus();
        host.Frame();

        // Type "# " Markdown shortcut directly into the canvas -> converts to Heading 1
        host.Root.Input.DispatchTextInput("#");
        host.Root.Input.DispatchTextInput(" ");
        host.Frame();
        Assert.Equal(RichTextBlockKind.Heading1, editor.Engine.Blocks[0].Kind);

        host.Root.Input.DispatchTextInput("Direct Canvas");
        host.Frame();
        Assert.Equal("Direct Canvas", editor.Engine.Blocks[0].PlainText);

        // Select "Canvas" -> floating selection toolbar appears without inserting into block flow
        editor.Engine.SetSelection(RichTextSelection.Range(0, 7, 13));
        host.Frame();
        var floatingBar = host.FindAll(e => e.GetAttribute("data-slot") == "arc-rte-floating-bar").FirstOrDefault();
        Assert.NotNull(floatingBar);

        // Press Ctrl+B -> bolds selected word in place while keeping selection
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.KeyB, KeyModifiers.Control, false, 0, TimeSpan.FromMilliseconds(32), "b"));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.KeyB, KeyModifiers.Control, false, 0, TimeSpan.FromMilliseconds(48), "b"));
        host.Frame();
        Assert.Equal(RichTextMarks.Bold, editor.Engine.Blocks[0].MarksAt(10));

        // Press Enter at end -> creates empty paragraph, type "/quote" -> slash menu opens, Enter commits BlockQuote
        editor.Engine.SetCaret(0, editor.Engine.Blocks[0].Length);
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(64), "Enter"));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(80), "Enter"));
        host.Frame();
        Assert.Equal(2, editor.Engine.Blocks.Length);

        host.Root.Input.DispatchTextInput("/quote");
        host.Frame();
        Assert.NotNull(host.FindAll(e => e.GetAttribute("data-slot") == "arc-rte-slash-menu").FirstOrDefault());

        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(96), "Enter"));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(112), "Enter"));
        host.Frame();
        Assert.Equal(RichTextBlockKind.BlockQuote, editor.Engine.Blocks[1].Kind);
        Assert.Null(host.FindAll(e => e.GetAttribute("data-slot") == "arc-rte-slash-menu").FirstOrDefault());
    }

    [Fact]
    public void RichTextEditor_TableCellClick_DoesNotScrollAndMovesCaretBetweenRows()
    {
        using var host = new ProductivityHost(1000, 820);
        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown =
                "# AwA.Arc v1.0 Release Notes\n\n" +
                "Build native cross-platform rich documents with **bold**, *italic*, ~~strikethrough~~, `inline code`, and [AwAUI docs](https://awaui.com). Select any text to reveal the floating toolbar, or type `/` on an empty line.\n\n" +
                "> All editing mutations are immutable, undoable, and serialize cleanly to Markdown or sanitized HTML.\n\n" +
                "## Release Checklist\n\n" +
                "- [x] Direct-drawing WYSIWYG canvas with multi-block selection & caret\n" +
                "- [x] Interactive tables with direct cell editing & column resize\n" +
                "- [x] Live Monarch syntax highlighting inside editable code blocks\n" +
                "- [ ] Publish desktop & web live playground\n\n" +
                "```csharp\npublic static decimal ComputeArr(int seats, decimal unitPrice)\n{\n    return seats * unitPrice * 12m;\n}\n```\n\n" +
                "| Package | Capability | Runtime |\n" +
                "| --- | --- | --- |\n" +
                "| AwA.Arc.RichTextEditor | WYSIWYG Canvas & Converters | NativeAOT |\n" +
                "| AwA.Arc.DataGrid | Virtualized Spreadsheet | NativeAOT |\n" +
                "| AwA.Arc.Workflow | DAG Node Graph Canvas | NativeAOT |\n",
            ShowToolbar = true,
            ShowStatusBar = true,
        };
        host.Mount(new Div { Class = "w-[960px] p-4", Children = [editor] });

        int tableIndex = Enumerable.Range(0, editor.Engine.Blocks.Length)
            .First(i => editor.Engine.Blocks[i].Kind == RichTextBlockKind.Table);
        var surfaceElement = host.FindBySlot("arc-rte-surface")!;
        var surfaceBounds = surfaceElement.GetBoundingClientRect();
        int inputMs = 0;
        void SendPointer(RawPointerEventType type, Point point, PointerButtons changed, PointerButtons buttons)
        {
            inputMs += 16;
            host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, point, changed, buttons, KeyModifiers.None, TimeSpan.FromMilliseconds(inputMs)));
        }
        void ClickPointWithInterleavedFrame(Point point)
        {
            SendPointer(RawPointerEventType.Move, point, PointerButtons.None, PointerButtons.None);
            SendPointer(RawPointerEventType.Down, point, PointerButtons.Left, PointerButtons.Left);
            host.Frame();
            SendPointer(RawPointerEventType.Up, point, PointerButtons.Left, PointerButtons.None);
            host.Frame();
        }

        Assert.True(editor.SurfaceForTesting.TryGetTableCellLocalRect(tableIndex, 1, 1, out var upperCell));
        ClickPointWithInterleavedFrame(new Point(
            surfaceBounds.X + upperCell.X + upperCell.Width * 0.5f,
            surfaceBounds.Y + upperCell.Y + upperCell.Height * 0.5f));
        Assert.Equal(1, editor.SurfaceForTesting.ActiveTableCell?.Row);
        Assert.Equal(1, editor.SurfaceForTesting.ActiveTableCell?.Col);
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.KeyA, KeyModifiers.Control, false, 0, TimeSpan.FromMilliseconds(32), "a"));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.KeyA, KeyModifiers.Control, false, 0, TimeSpan.FromMilliseconds(48), "a"));
        host.Frame();

        var boundsAfterFirst = surfaceElement.GetBoundingClientRect();
        Assert.True(MathF.Abs(boundsAfterFirst.Y - surfaceBounds.Y) < 0.01f, $"surface scrolled from Y={surfaceBounds.Y} to Y={boundsAfterFirst.Y}");
        Assert.True(editor.SurfaceForTesting.TryGetTableCellLocalRect(tableIndex, 2, 2, out var lowerCell));
        ClickPointWithInterleavedFrame(new Point(
            boundsAfterFirst.X + lowerCell.X + lowerCell.Width * 0.5f,
            boundsAfterFirst.Y + lowerCell.Y + lowerCell.Height * 0.5f));
        Assert.Equal(2, editor.SurfaceForTesting.ActiveTableCell?.Row);
        Assert.Equal(2, editor.SurfaceForTesting.ActiveTableCell?.Col);

        host.Root.Input.DispatchTextInput("!");
        host.Frame();
        Assert.Equal("NativeAOT!", editor.Engine.Blocks[tableIndex].TableRows[2].Cells[2].PlainText);
    }

    [Fact]
    public void RichTextEditor_BlockGutterHandle_GlidesSmoothlyWithSpringAndZeroRebuilds()
    {
        using var host = new ProductivityHost(960, 720);
        string md =
            "# Release Notes\n\n" +
            "First paragraph introducing the editor.\n\n" +
            "- [x] First checklist item\n" +
            "- [x] Second checklist item\n" +
            "- [ ] Third checklist item\n\n" +
            "Closing paragraph at the bottom of the canvas.";

        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown = md,
            ShowToolbar = true,
            ShowBlockHandles = true,
            ShowStatusBar = true,
        };
        host.Mount(new Div { Class = "w-[960px] p-4", Children = [editor] });

        var surface = host.FindBySlot("arc-rte-surface");
        var handle = host.FindBySlot("arc-rte-block-handle");
        Assert.NotNull(surface);
        Assert.NotNull(handle);

        // Initially hidden in place
        Assert.True(handle!.VisualOverride.Opacity <= 0.01f);

        var surfRect = surface!.BoundingRect;
        // Hover over paragraph #1 (~95px inside surface)
        host.MovePointer(new Point(surfRect.Left + 240f, surfRect.Top + 95f));
        double firstY = handle.VisualOverride.TranslateY;
        Assert.True(firstY > 40.0, $"First appearance should snap directly to the hovered block (not fly from y=0), got y={firstY:0.##}.");

        // Advance 260ms so fade-in settles to opacity 1.0
        host.Clock.Advance(TimeSpan.FromMilliseconds(260));
        host.Frame();
        Assert.True(handle.VisualOverride.Opacity >= 0.98f);
        Assert.Same(handle, host.FindBySlot("arc-rte-block-handle"));

        // Move pointer straight down to the closing paragraph near bottom (~245px inside surface)
        host.MovePointer(new Point(surfRect.Left + 240f, surfRect.Top + 245f));

        // Mid-flight at 36ms: spring must be smoothly in between firstY and final target
        host.Clock.Advance(TimeSpan.FromMilliseconds(36));
        host.Frame();
        double midY = handle.VisualOverride.TranslateY;

        // Let spring fully settle (500ms)
        host.Clock.Advance(TimeSpan.FromMilliseconds(500));
        host.Frame();
        double endY = handle.VisualOverride.TranslateY;

        Assert.True(endY > firstY + 60.0, $"Expected handle to move to lower block: firstY={firstY:0.##}, endY={endY:0.##}.");
        Assert.True(midY > firstY + 4.0 && midY < endY - 4.0,
            $"Expected smooth spring intermediate position at 36ms: firstY={firstY:0.##}, midY={midY:0.##}, endY={endY:0.##}.");
        Assert.Same(handle, host.FindBySlot("arc-rte-block-handle"));

        // Leave canvas -> stays visible during 300ms grace period, then fades out cleanly
        host.MovePointer(new Point(surfRect.Left + 240f, MathF.Max(2f, surfRect.Top - 20f)));
        host.Clock.Advance(TimeSpan.FromMilliseconds(140));
        host.Frame();
        Assert.True(handle.VisualOverride.Opacity >= 0.95f, "Handle should stay visible during the hide grace period.");

        host.Clock.Advance(TimeSpan.FromMilliseconds(700));
        host.Frame();
        Assert.True(handle.VisualOverride.Opacity <= 0.02f, "Handle should fade out cleanly after leaving editor.");
    }

    [Theory]
    [InlineData("**not bold** and `literal` *x* ~~x~~ _word_ [x](a)")]
    [InlineData("# not a heading")]
    [InlineData("1. not a list")]
    [InlineData(@"- not a list \* <u>literal</u>")]
    [InlineData("> not a quote")]
    public void Markdown_PreservesLiteralMarkup(string text)
    {
        var doc = RichTextDocument.FromPlainText(text);
        var restored = RichTextDocument.FromMarkdown(doc.ToMarkdown());
        Assert.True(doc.ContentEquals(restored), restored.PlainText);
    }

    [Theory]
    [InlineData("a`b")]
    [InlineData("`**code**`")]
    [InlineData("a``b")]
    [InlineData(" padded ")]
    public void Markdown_PreservesInlineCode(string text)
    {
        var run = new RichTextRun(text, RichTextMarks.InlineCode);
        var doc = new RichTextDocument([new RichTextBlock(RichTextBlockKind.Paragraph, [run])]);
        Assert.True(doc.ContentEquals(RichTextDocument.FromMarkdown(doc.ToMarkdown())), doc.ToMarkdown());
    }
}
