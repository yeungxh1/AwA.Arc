using System.Reflection;
using AwA.Arc.RichTextEditor;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using RichEditor = AwA.Arc.RichTextEditor.RichTextEditor;

namespace AwA.Arc.Productivity.Tests.Issue24Workbench;

[Collection("ProductivityTheme")]
public sealed class Issue24RichTextTests
{
    private sealed class AsyncTestClipboard(bool supported = true, ClipboardFormats formats = ClipboardFormats.Text | ClipboardFormats.Html) : Clipboard
    {
        public string? Text;
        public string? Html;
        public bool DelayReads;
        public TaskCompletionSource<string?>? PendingTextRead;
        public TaskCompletionSource<string?>? PendingHtmlRead;
        public int TextWrites;
        public int HtmlWrites;

        public override bool IsSupported => supported;
        public override ClipboardFormats SupportedFormats => formats;

        public override Task<string?> GetTextAsync()
        {
            if (DelayReads)
            {
                PendingTextRead = new TaskCompletionSource<string?>();
                return PendingTextRead.Task;
            }
            return Task.FromResult(Text);
        }

        public override Task<bool> SetTextAsync(string text)
        {
            TextWrites++;
            Text = text;
            return Task.FromResult(true);
        }

        public override Task<string?> GetHtmlAsync()
        {
            if (DelayReads)
            {
                PendingHtmlRead = new TaskCompletionSource<string?>();
                return PendingHtmlRead.Task;
            }
            return Task.FromResult(Html);
        }

        public override Task<bool> SetHtmlAsync(string html)
        {
            HtmlWrites++;
            Html = html;
            return Task.FromResult(true);
        }
    }

    private static RichEditor MountTableCell(ProductivityHost host, AsyncTestClipboard clipboard, bool readOnly = false)
    {
        host.Root.Input.Clipboard = clipboard;
        var table = new RichTextBlock(RichTextBlockKind.Table, tableRows:
        [
            RichTextTableRow.Create(true, "Name", "Score"),
            new RichTextTableRow([
                RichTextTableCell.FromText("Alpha"),
                new RichTextTableCell([new RichTextRun("9", RichTextMarks.Bold), new RichTextRun("8", RichTextMarks.Italic)],
                    alignment: RichTextAlignment.End),
            ]),
        ]);
        var editor = new RichEditor { Document = new RichTextDocument([table]), ReadOnly = readOnly };
        host.Mount(new Div { Class = "w-[960px] p-4", Children = [editor] });
        var bounds = host.FindBySlot("arc-rte-surface")!.GetBoundingClientRect();
        Assert.True(editor.SurfaceForTesting.TryGetTableCellLocalRect(0, 1, 1, out var cell));
        host.ClickPoint(new Point(bounds.X + cell.X + cell.Width / 2, bounds.Y + cell.Y + cell.Height / 2));
        Assert.Equal(1, editor.SurfaceForTesting.ActiveTableCell?.Col);
        return editor;
    }

    private static void Key(ProductivityHost host, PhysicalKey key, string text, KeyModifiers mods = KeyModifiers.Control)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, mods, false, 0, TimeSpan.FromMilliseconds(64), text));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, mods, false, 0, TimeSpan.FromMilliseconds(80), text));
        host.Frame();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TableCellClipboard_SelectAllCutAndPaste_KeepTableAndSeparateUndoSteps(bool systemClipboard)
    {
        using var host = new ProductivityHost(960, 600);
        var clipboard = new AsyncTestClipboard(supported: systemClipboard);
        var editor = MountTableCell(host, clipboard);
        var original = editor.Engine.Document;
        Key(host, PhysicalKey.KeyA, "a");
        Key(host, PhysicalKey.KeyX, "x");

        var table = Assert.Single(editor.Engine.Blocks);
        Assert.Equal(RichTextBlockKind.Table, table.Kind);
        Assert.Equal("Alpha", table.TableRows[1].Cells[0].PlainText);
        Assert.Empty(table.TableRows[1].Cells[1].Runs);
        if (systemClipboard)
        {
            Assert.Equal("98", clipboard.Text);
            Assert.DoesNotContain("<table", clipboard.Html!, StringComparison.Ordinal);
        }
        else
        {
            Assert.Equal(0, clipboard.TextWrites);
        }
        Assert.Equal(0, editor.SurfaceForTesting.ActiveTableCell?.FocusOffset);

        Key(host, PhysicalKey.KeyV, "v");
        Assert.True(original.ContentEquals(editor.Engine.Document));
        Assert.Equal(2, editor.SurfaceForTesting.ActiveTableCell?.FocusOffset);
        Assert.True(editor.Engine.Undo());
        Assert.Empty(editor.Engine.Blocks[0].TableRows[1].Cells[1].Runs);
        Assert.True(editor.Engine.Undo());
        Assert.True(original.ContentEquals(editor.Engine.Document));
        Assert.True(editor.Engine.Redo());
        Assert.True(editor.Engine.Redo());
        Assert.True(original.ContentEquals(editor.Engine.Document));
    }

    [Fact]
    public void TableCellClipboard_PartialSelectionAndExternalPaste_PreserveOtherRuns()
    {
        using var host = new ProductivityHost(960, 600);
        var clipboard = new AsyncTestClipboard { Text = "untouched" };
        var editor = MountTableCell(host, clipboard);
        Key(host, PhysicalKey.End, "End", KeyModifiers.None);
        Key(host, PhysicalKey.KeyC, "c");
        Key(host, PhysicalKey.KeyX, "x");
        Assert.Equal(0, clipboard.TextWrites);
        Assert.False(editor.Engine.CanUndo);

        Key(host, PhysicalKey.ArrowLeft, "ArrowLeft", KeyModifiers.Shift);
        Key(host, PhysicalKey.KeyC, "c", KeyModifiers.Meta);
        Assert.Equal("8", clipboard.Text);
        Assert.Contains("<em>8</em>", clipboard.Html!, StringComparison.Ordinal);
        clipboard.Text = "A\r\nB";
        clipboard.Html = null;
        Key(host, PhysicalKey.KeyV, "v", KeyModifiers.Meta);
        var cell = Assert.Single(editor.Engine.Blocks).TableRows[1].Cells[1];
        Assert.Equal("9A B", cell.PlainText);
        Assert.Equal(RichTextMarks.Bold, cell.Runs[0].Marks);
        Assert.Equal(RichTextAlignment.End, cell.Alignment);
        Assert.Equal(4, editor.SurfaceForTesting.ActiveTableCell?.FocusOffset);

        clipboard.Text = null;
        clipboard.Html = "<p><strong>HTML</strong></p>";
        Key(host, PhysicalKey.KeyA, "a");
        Key(host, PhysicalKey.KeyV, "v");
        var pasted = Assert.Single(Assert.Single(editor.Engine.Blocks).TableRows[1].Cells[1].Runs);
        Assert.Equal("HTML", pasted.Text);
        Assert.Equal(RichTextMarks.Bold, pasted.Marks);
    }

    [Fact]
    public void TableCellClipboard_ReadOnly_CopiesOnlySelectionAndIgnoresCutAndPaste()
    {
        using var host = new ProductivityHost(960, 600);
        var clipboard = new AsyncTestClipboard();
        var editor = MountTableCell(host, clipboard, readOnly: true);
        Key(host, PhysicalKey.KeyA, "a");
        Key(host, PhysicalKey.KeyC, "c");
        Assert.Equal("98", clipboard.Text);
        clipboard.Text = "other";
        Key(host, PhysicalKey.KeyX, "x");
        Key(host, PhysicalKey.KeyV, "v");
        Assert.Equal("other", clipboard.Text);
        Assert.Equal("98", editor.Engine.Blocks[0].TableRows[1].Cells[1].PlainText);
        Assert.False(editor.Engine.CanUndo);
    }

    [Fact]
    public async Task TableCellClipboard_DelayedPaste_DoesNotWriteToNewSelection()
    {
        using var host = new ProductivityHost(960, 600);
        var clipboard = new AsyncTestClipboard(formats: ClipboardFormats.Text) { DelayReads = true };
        var editor = MountTableCell(host, clipboard);
        var original = editor.Engine.Document;
        Key(host, PhysicalKey.KeyA, "a");
        var pending = editor.PasteFromClipboardAsync();
        Assert.False(pending.IsCompleted);
        Key(host, PhysicalKey.Tab, "Tab", KeyModifiers.Shift);
        Assert.Equal(0, editor.SurfaceForTesting.ActiveTableCell?.Col);
        clipboard.PendingTextRead!.SetResult("late");
        await pending.WaitAsync(TimeSpan.FromSeconds(5));
        host.Frame();
        Assert.Same(original, editor.Engine.Document);
    }

    private static RichTextDocument BuildFullFidelityDocument() => new([
        RichTextBlock.CreateHeading(1, "Quarterly Architecture Review"),
        new RichTextBlock(
            RichTextBlockKind.Paragraph,
            [
                new RichTextRun("Plain "),
                new RichTextRun("bold", RichTextMarks.Bold),
                new RichTextRun(" "),
                new RichTextRun("italic", RichTextMarks.Italic),
                new RichTextRun(" "),
                new RichTextRun("mark", RichTextMarks.Highlight, BackgroundColor: "Yellow"),
                new RichTextRun(" "),
                new RichTextRun("code", RichTextMarks.InlineCode),
                new RichTextRun(" "),
                new RichTextRun("AwAUI", RichTextMarks.Underline, LinkUrl: "https://awaui.com", TextColor: "Blue"),
                new RichTextRun(" "),
                new RichTextRun("2", RichTextMarks.Superscript),
            ],
            alignment: RichTextAlignment.Center),
        RichTextBlock.CreateBlockQuote("Keep rendering pure and NativeAOT safe.", indentLevel: 1),
        RichTextBlock.CreateListItem(RichTextBlockKind.BulletListItem, "Bullet A", indentLevel: 0),
        RichTextBlock.CreateListItem(RichTextBlockKind.OrderedListItem, "First", indentLevel: 0),
        RichTextBlock.CreateListItem(RichTextBlockKind.OrderedListItem, "Second", indentLevel: 0),
        RichTextBlock.CreateListItem(RichTextBlockKind.TaskListItem, "Done task", indentLevel: 0, isChecked: true),
        RichTextBlock.CreateListItem(RichTextBlockKind.TaskListItem, "Open task", indentLevel: 0, isChecked: false),
        RichTextBlock.CreateCodeBlock("csharp", "var total = 1 + 2;"),
        RichTextBlock.CreateHorizontalRule(),
        new RichTextBlock(
            RichTextBlockKind.Table,
            tableRows:
            [
                new RichTextTableRow(
                [
                    new RichTextTableCell([new RichTextRun("Name", RichTextMarks.Bold)], isHeader: true, RichTextAlignment.Start),
                    new RichTextTableCell([new RichTextRun("Score", RichTextMarks.Bold)], isHeader: true, RichTextAlignment.End),
                ], isHeader: true),
                new RichTextTableRow(
                [
                    new RichTextTableCell([new RichTextRun("Alpha")], isHeader: false, RichTextAlignment.Start),
                    new RichTextTableCell([new RichTextRun("99", RichTextMarks.Italic)], isHeader: false, RichTextAlignment.End),
                ], isHeader: false),
            ]),
        RichTextBlock.CreateImage("https://example.com/diagram.png", "System diagram"),
    ]);

    [Fact]
    public void RichTextViewer_HasNoEditorEngineOrSurfaceOrTextInputClient_AndRendersAllBlocks()
    {
        // Structural guarantee: RichTextViewer never allocates editor engine/surface/TextInputClient
        var fields = typeof(RichTextViewer).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(fields, f => f.FieldType == typeof(RichTextEditorEngine));
        Assert.DoesNotContain(fields, f => f.FieldType == typeof(RichTextEditorSurface));
        Assert.DoesNotContain(fields, f => f.FieldType.Name.Contains("TextInputClient", StringComparison.Ordinal));

        using var host = new ProductivityHost(960, 900);
        string? clickedUrl = null;
        string? copiedCode = null;
        var doc = BuildFullFidelityDocument();

        var viewer = new RichTextViewer
        {
            Document = doc,
            OnLinkClick = url => clickedUrl = url,
            OnCodeCopy = code => copiedCode = code,
        };
        host.Mount(new Div { Class = "w-[960px] p-4", Children = [viewer] });

        Assert.NotNull(host.FindBySlot("arc-rich-text-viewer"));
        Assert.Null(host.FindBySlot("arc-rte-surface"));
        Assert.NotNull(host.FindBySlot("arc-rtv-heading"));
        Assert.NotNull(host.FindBySlot("arc-rtv-blockquote"));
        Assert.NotNull(host.FindBySlot("arc-rtv-bullet-item"));
        Assert.Equal(2, host.FindAllBySlot("arc-rtv-ordered-item").Count);
        Assert.Equal(2, host.FindAllBySlot("arc-rtv-task-item").Count);
        Assert.NotNull(host.FindBySlot("arc-rtv-highlight"));
        Assert.NotNull(host.FindBySlot("arc-rtv-inline-code"));
        Assert.NotNull(host.FindBySlot("arc-rtv-table"));
        Assert.NotNull(host.FindBySlot("arc-rtv-hr"));
        Assert.NotNull(host.FindBySlot("arc-rtv-image"));

        var link = host.FindBySlot("arc-rtv-link")!;
        host.Click(link);
        Assert.Equal("https://awaui.com", clickedUrl);

        var copyBtn = host.FindBySlot("arc-rtv-code-copy")!;
        host.Click(copyBtn);
        Assert.Equal("var total = 1 + 2;", copiedCode);

        // Verify paragraph alignment attribute
        var p = host.FindBySlot("arc-rtv-paragraph")!;
        Assert.Equal("center", p.GetAttribute("data-align"));
    }

    [Fact]
    public void RichTextJsonConverter_RoundTripsFullDocumentAotSafely()
    {
        var original = BuildFullFidelityDocument();
        string json = RichTextJsonConverter.ToJson(original, indented: true);
        Assert.Contains("\"awa-arc-richtext\"", json, StringComparison.Ordinal);

        Assert.True(RichTextJsonConverter.TryFromJson(json, out var roundTripped, out var error));
        Assert.Null(error);
        Assert.NotNull(roundTripped);
        Assert.True(original.ContentEquals(roundTripped));

        // Document convenience API matches
        var viaDoc = RichTextDocument.FromJson(original.ToJson());
        Assert.True(original.ContentEquals(viaDoc));

        // Rejects invalid format/version cleanly
        Assert.False(RichTextJsonConverter.TryFromJson("{\"format\":\"other\",\"version\":1}", out _, out var fmtErr));
        Assert.NotNull(fmtErr);
        Assert.False(RichTextJsonConverter.TryFromJson("{not json", out _, out var parseErr));
        Assert.NotNull(parseErr);
    }

    [Fact]
    public async Task RichTextEditor_ClipboardPaste_PrefersNewerExternalTextAndHtml_AndHandlesAsyncReads()
    {
        using var host = new ProductivityHost(960, 600);
        var clipboard = new AsyncTestClipboard();
        host.Root.Input.Clipboard = clipboard;

        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown = "Initial **bold** text",
            ShowToolbar = false,
        };
        host.Mount(new Div { Class = "w-[960px] p-4", Children = [editor] });

        // 1. Copy internal selection -> writes both plain text & HTML to system clipboard
        editor.Engine.SelectAll();
        var frag = editor.Engine.Copy();
        await editor.WriteClipboardFragmentAsync(frag);
        editor.StoreClipboardFragment(frag);
        await Task.Delay(20);
        Assert.True(clipboard.TextWrites >= 1);
        Assert.True(clipboard.HtmlWrites >= 1);
        Assert.Contains("<strong>bold</strong>", clipboard.Html!, StringComparison.Ordinal);

        // 2. When system clipboard still matches internal copy -> lossless internal fragment paste succeeds
        editor.Engine.SetCaret(0, editor.Engine.Blocks[0].Length);
        await editor.PasteFromClipboardAsync();
        host.Frame();
        Assert.Equal(RichTextMarks.Bold, editor.Engine.Blocks[0].Runs.First(r => r.Text == "bold").Marks);

        // 3. External plain text overwrites system clipboard -> MUST NOT be shadowed by stale _internalClipboard!
        clipboard.Text = "Fresh external plain text";
        clipboard.Html = null;
        editor.Engine.LoadDocument(RichTextDocument.FromPlainText("Start: "));
        editor.Engine.SetCaret(0, editor.Engine.Blocks[0].Length);
        await editor.PasteFromClipboardAsync();
        host.Frame();
        Assert.Contains("Fresh external plain text", editor.Engine.Document.PlainText, StringComparison.Ordinal);

        // 4. External HTML overwrites system clipboard -> routes through PasteHtml
        clipboard.Text = "External heading";
        clipboard.Html = "<h2>External heading</h2>";
        editor.Engine.LoadDocument(RichTextDocument.FromPlainText(""));
        editor.Engine.SetCaret(0, 0);
        await editor.PasteFromClipboardAsync();
        host.Frame();
        Assert.Contains(editor.Engine.Blocks, b => b.Kind == RichTextBlockKind.Heading2 && b.PlainText.Contains("External heading", StringComparison.Ordinal));

        // 5. Delayed async clipboard read (not synchronously completed)
        clipboard.DelayReads = true;
        editor.Engine.LoadDocument(RichTextDocument.FromPlainText("Async: "));
        editor.Engine.SetCaret(0, editor.Engine.Blocks[0].Length);
        var pendingPaste = editor.PasteFromClipboardAsync();
        Assert.False(pendingPaste.IsCompleted);
        clipboard.PendingTextRead!.SetResult("Delayed text");
        // Wait briefly for GetHtmlAsync TCS to be created
        for (int i = 0; i < 20 && clipboard.PendingHtmlRead is null; i++)
        {
            await Task.Delay(5);
        }
        clipboard.PendingHtmlRead?.SetResult(null);
        await pendingPaste;
        host.Frame();
        Assert.Contains("Delayed text", editor.Engine.Document.PlainText, StringComparison.Ordinal);
    }
}
