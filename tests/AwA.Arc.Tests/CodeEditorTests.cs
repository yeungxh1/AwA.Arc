using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Platform;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform.Markers;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class CodeEditorTests
{
    private const string SampleCSharp = """
        namespace Demo;

        public sealed class Calculator
        {
            public int Add(int a, int b)
            {
                var sum = a + b;
                return sum;
            }
        }
        """;

    [Fact]
    public void CodeEditor_HeadlessRender_DrawsVisibleGutterTokensMinimapWithZeroDiagnostics()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 480f);
        host.Mount(new CodeEditor
        {
            Text = SampleCSharp,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            ShowIndentGuides = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Equal("csharp", editor!.Model.GetLanguageId());
        Assert.Equal(SampleCSharp, editor.GetText());

        using var bmp = host.RenderBitmap(Color.Black);
        var nonBlack = ArcTestHost.CountNonColorPixels(bmp, Color.Black);
        Assert.True(nonBlack > 2000, $"Expected rich CodeEditor rendering (>2000 px), got {nonBlack}");
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(KeyModifiers.None)]
    [InlineData(KeyModifiers.Shift)]
    public void CodeEditor_SpacePreventsPageScrollAndCommitsTextOnce(KeyModifiers modifiers)
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new CodeEditor { Text = "ab", OnReady = e => editor = e });
        Assert.NotNull(editor);
        var surface = host.FindBySlot("arc-code-editor");
        Assert.NotNull(surface);
        editor.SetPosition(new EditorPosition(1, 2));
        AwAUI.UI.KeyEvent? key = null;
        editor.EditorKeyDown += e => key = e;

        host.KeyDown(surface, PhysicalKey.Space, " ", modifiers);

        Assert.NotNull(key);
        Assert.True(key.DefaultPrevented);
        Assert.Equal("ab", editor.GetText());
        host.TypeText(" ");
        Assert.Equal("a b", editor.GetText());
    }

    [Fact]
    public void CodeEditor_EditingUndoRedoAutoClosingAndImePreeditCommit()
    {
        CodeEditor? editor = null;
        string? lastChanged = null;
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new CodeEditor
        {
            Text = "var x = 1;",
            LanguageId = "csharp",
            OnReady = e => editor = e,
            OnTextChanged = t => lastChanged = t,
        });

        Assert.NotNull(editor);
        editor!.SetPosition(new EditorPosition(1, 11));
        editor.PushUndoStop();
        editor.ExecuteEdits("test", [new SingleEditOperation(new EditorRange(1, 11, 1, 11), "\nvar y = 2;")]);
        editor.PushUndoStop();
        Assert.Equal("var x = 1;\nvar y = 2;", editor.GetText());
        Assert.Equal("var x = 1;\nvar y = 2;", lastChanged);
        Assert.True(editor.CanUndo);

        Assert.True(editor.Undo());
        Assert.Equal("var x = 1;", editor.GetText());
        Assert.True(editor.CanRedo);

        Assert.True(editor.Redo());
        Assert.Equal("var x = 1;\nvar y = 2;", editor.GetText());

        // Exercise Wave 0 custom ITextInputClient IME preedit + commit pipeline
        var ime = editor.Surface.TextInputClient;
        Assert.NotNull(ime);
        ime.SetComposition("zhongwen", new TextInputRange(0, 4));
        Assert.True(ime.IsComposing);
        Assert.Equal("zhongwen", ime.PreeditText);
        var caretRect = ime.GetCaretRect();
        Assert.True(caretRect.Height > 8);

        ime.Commit("中文");
        Assert.False(ime.IsComposing);
        Assert.Contains("中文", editor.GetText(), StringComparison.Ordinal);

        // Render with CJK fallback path (non-ASCII line) without errors
        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task CodeEditor_FindReplace_Snippets_Folding_MultiCursor_And_Markers()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 500f);
        host.Mount(new CodeEditor
        {
            Text = SampleCSharp,
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        // 1. Find & Replace
        var find = editor!.GetContribution<FindController>(FindController.Id);
        Assert.NotNull(find);
        find!.Open(replace: true);
        find.SetQuery("sum");
        Assert.Equal(2, find.MatchCount);
        find.MoveNext();
        var matchSel = editor.GetSelection();
        Assert.NotNull(matchSel);
        Assert.Equal("sum", editor.Model.GetValueInRange(matchSel!.Value.Range));

        // Open find overlay renders cleanly
        host.AdvanceClock(20);
        using (var bmpFind = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmpFind, Color.Black) > 2000);
        }

        // Replace All
        editor.SetPosition(new EditorPosition(1, 1));
        await editor.ExecuteCommand("editor.action.selectAll");
        var allSel = editor.GetSelection();
        Assert.NotNull(allSel);
        Assert.Equal(editor.Model.GetLineCount(), allSel!.Value.EndLineNumber);

        find.Close();
        Assert.False(find.IsOpen);

        // 2. Multi-cursor add next match
        var sumLine = 7;
        editor.SetSelection(new EditorSelection(sumLine, 13, sumLine, 16));
        await editor.ExecuteCommand("editor.action.addSelectionToNextFindMatch");
        Assert.Equal(2, editor.GetSelections().Count);

        // 3. Folding controller
        var fold = editor.GetContribution<FoldingController>(FoldingController.Id);
        Assert.NotNull(fold);
        editor.SetPosition(new EditorPosition(5, 5)); // inside class Calculator { ... }
        fold!.FoldAtCursor();
        Assert.True(fold.CollapsedCount > 0);
        fold.SetAllCollapsed(false);
        Assert.Equal(0, fold.CollapsedCount);

        // 4. Snippets (tabstops & choices)
        editor.SetText("");
        editor.SetPosition(new EditorPosition(1, 1));
        var snippet = editor.GetContribution<CodeEditorSnippetController>(CodeEditorSnippetController.Id);
        Assert.NotNull(snippet);
        snippet!.Insert("for (int ${1:i} = 0; ${1:i} < ${2|10,20,30|}; ${1:i}++)\n{\n    $0\n}");
        Assert.True(snippet.IsInSnippetMode);
        Assert.Contains("for (int i = 0; i < 10; i++)", editor.GetText(), StringComparison.Ordinal);
        snippet.Next();
        snippet.Cancel();
        Assert.False(snippet.IsInSnippetMode);

        // 5. Markers & F8 navigation
        editor.SetText("int a = 1;\nint b = 2;\nint c = 3;");
        editor.MarkerService.ChangeOne("test-owner", editor.Model.Uri,
        [
            new MarkerData
            {
                Severity = MarkerSeverity.Error,
                Message = "Unused variable 'b'",
                StartLineNumber = 2,
                StartColumn = 5,
                EndLineNumber = 2,
                EndColumn = 6,
            },
        ]);
        editor.SetPosition(new EditorPosition(1, 1));
        await editor.ExecuteCommand("editor.action.marker.next");
        Assert.Equal(2, editor.GetPosition()?.LineNumber);

        host.AdvanceClock(20);
        using var bmpFinal = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmpFinal, Color.Black) > 1000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task CodeEditor_ToggleLineComment_And_DeleteMoveLines()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 360f);
        host.Mount(new CodeEditor
        {
            Text = "line1\nline2\nline3",
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        editor!.SetSelection(new EditorSelection(2, 1, 2, 1));
        await editor.ExecuteCommand("editor.action.commentLine");
        Assert.Equal("line1\n// line2\nline3", editor.GetText());

        await editor.ExecuteCommand("editor.action.commentLine");
        Assert.Equal("line1\nline2\nline3", editor.GetText());

        await editor.ExecuteCommand("editor.action.moveLinesUpAction");
        Assert.Equal("line2\nline1\nline3", editor.GetText());

        editor.SetSelection(new EditorSelection(1, 1, 1, 1));
        await editor.ExecuteCommand("editor.action.deleteLines");
        Assert.Equal("line1\nline3", editor.GetText());
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_PointerHoverClickDrag_KeyboardNavDelete_And_OverlayIsolation()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 420f);
        host.Mount(new CodeEditor
        {
            Text = SampleCSharp,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor");
        Assert.NotNull(editorEl);
        var rect = editorEl!.GetBoundingClientRect();

        // 1. Hover then click at exact same point (regression: previously swallowed by <1.5px hover filter)
        var line3Y = (float)(rect.Y + editor!.Surface.GetY(3) + editor.Surface.LineHeight * 0.5);
        var colX = (float)(rect.X + editor.Surface.GetX(3, 8));
        host.ClickAt(new Point(colX, line3Y));
        Assert.True(editor.IsTextFocused);
        var clickedPos = editor.GetPosition();
        Assert.NotNull(clickedPos);
        Assert.Equal(3, clickedPos!.Value.LineNumber);
        Assert.True(clickedPos.Value.Column > 1, $"Expected cursor column > 1 after clicking line 3, got {clickedPos.Value}");

        // 2. Drag selection across line 3
        var dragStartX = (float)(rect.X + editor.Surface.GetX(3, 1));
        var dragEndX = (float)(rect.X + editor.Surface.GetX(3, 7));
        host.PointerDown(new Point(dragStartX, line3Y));
        host.PointerMove(new Point(dragEndX, line3Y));
        host.PointerUp(new Point(dragEndX, line3Y));
        var dragSel = editor.GetSelection();
        Assert.NotNull(dragSel);
        Assert.False(dragSel!.Value.IsEmpty, "Expected non-empty drag selection");
        Assert.Equal("public", editor.Model.GetValueInRange(dragSel.Value.Range));

        // 3. Escape cancels selection (requires textInputFocus context key)
        host.KeyDown(editorEl, PhysicalKey.Escape);
        Assert.True(editor.GetSelection()!.Value.IsEmpty, "Escape should clear selection");

        // 4. Arrow keys, Home/End, Backspace, Delete, Enter, Tab, and TypeText via InputManager
        editor.SetPosition(new EditorPosition(1, 1));
        host.KeyDown(editorEl, PhysicalKey.ArrowRight);
        Assert.Equal(new EditorPosition(1, 2), editor.GetPosition());
        host.KeyDown(editorEl, PhysicalKey.ArrowDown);
        Assert.Equal(2, editor.GetPosition()!.Value.LineNumber);
        host.KeyDown(editorEl, PhysicalKey.ArrowUp);
        Assert.Equal(1, editor.GetPosition()!.Value.LineNumber);
        host.KeyDown(editorEl, PhysicalKey.End);
        var line1MaxCol = editor.Model.GetLineMaxColumn(1);
        Assert.Equal(new EditorPosition(1, line1MaxCol), editor.GetPosition());

        // Type text + Backspace + Delete
        host.TypeText(" // hi");
        Assert.StartsWith("namespace Demo; // hi", editor.Model.GetLineContent(1), StringComparison.Ordinal);
        host.KeyDown(editorEl, PhysicalKey.Backspace);
        host.KeyDown(editorEl, PhysicalKey.Backspace);
        Assert.StartsWith("namespace Demo; // ", editor.Model.GetLineContent(1), StringComparison.Ordinal);

        host.KeyDown(editorEl, PhysicalKey.ArrowLeft);
        host.KeyDown(editorEl, PhysicalKey.Delete);
        Assert.StartsWith("namespace Demo; //", editor.Model.GetLineContent(1), StringComparison.Ordinal);

        // Word navigation (Alt+Left on macOS, Ctrl+Left on Win/Linux)
        var wordMod = OperatingSystem.IsMacOS() ? KeyModifiers.Alt : KeyModifiers.Control;
        var beforeWordLeft = editor.GetPosition()!.Value.Column;
        host.KeyDown(editorEl, PhysicalKey.ArrowLeft, "ArrowLeft", wordMod);
        Assert.True(editor.GetPosition()!.Value.Column < beforeWordLeft, "Word-left should move cursor left by a word");

        // 5. Overlay isolation: opening Find and pressing Cmd/Ctrl+A in Find input must NOT select editor text
        var find = editor.GetContribution<FindController>(FindController.Id)!;
        find.Open(replace: false);
        host.Frame();
        var findInput = host.FindAll(static e => e.Tag == "input").FirstOrDefault();
        Assert.NotNull(findInput);
        findInput!.Focus();
        host.Frame();
        editor.SetPosition(new EditorPosition(1, 1));
        var primaryMod = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        host.KeyDown(findInput, PhysicalKey.KeyA, "a", primaryMod);
        Assert.True(editor.GetSelection()!.Value.IsEmpty, "Cmd/Ctrl+A inside Find overlay must not select CodeEditor text");

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_SyntaxHighlighting_NoBogusHorizontalScrollbar_And_SharedTextEngine()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 420f);
        host.Mount(new CodeEditor
        {
            Text = SampleCSharp,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);

        // 1. Shared TextEngine from UIRoot (no duplicate SystemFonts collection)
        Assert.False(editor!.Surface.Metrics.IsPlaceholder);
        Assert.Same(host.Root.TextEngine, editor.Surface.Metrics.Engine);

        // 2. Monarch syntax highlighting actually produces multiple distinct token foreground colors
        var line1Tokens = editor.Model.Tokenization.GetLineTokens(1); // "namespace Demo;"
        var line3Tokens = editor.Model.Tokenization.GetLineTokens(3); // "public sealed class Calculator"
        var fgColors = new HashSet<int>();
        for (var i = 0; i < line1Tokens.GetCount(); i++) fgColors.Add((int)line1Tokens.GetForeground(i));
        for (var i = 0; i < line3Tokens.GetCount(); i++) fgColors.Add((int)line3Tokens.GetForeground(i));
        Assert.True(fgColors.Count >= 2,
            $"Expected >=2 distinct foreground colors, got {fgColors.Count}: hasTokens={editor.Model.Tokenization.HasTokens}, " +
            $"support={editor.TokenizationRegistry.Get("csharp")?.GetType().Name ?? "null"}, " +
            $"l1Count={line1Tokens.GetCount()}, l3Count={line3Tokens.GetCount()}, " +
            $"fgs=[{string.Join(',', fgColors)}], lang={editor.Model.GetLanguageId()}");

        // 3. No bogus horizontal scrollbar on short lines
        Assert.True(
            editor.ViewModel!.ViewLayout.GetScrollWidth() <= editor.Surface.ContentWidth + 1,
            $"Short lines should not trigger horizontal scrollbar: scrollWidth={editor.ViewModel.ViewLayout.GetScrollWidth():F1}, contentWidth={editor.Surface.ContentWidth:F1}");

        // 4. Long line DOES trigger horizontal scrollbar
        editor.SetText(new string('x', 220));
        host.Frame();
        Assert.True(
            editor.ViewModel.ViewLayout.GetScrollWidth() > editor.Surface.ContentWidth + 1,
            "Long line should enable horizontal scrollbar");

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_GutterWidth_ResizesDynamicallyWithLineCount()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 420f);
        host.Mount(new CodeEditor
        {
            Text = SampleCSharp,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var initialGutter = editor!.Surface.GutterWidth;
        var initialContent = editor.Surface.ContentWidth;
        var charW = editor.Surface.CharWidth;

        // Grow document past 15,000 lines via edit (5 digits vs initial 2 digits)
        var extraLines = string.Concat(Enumerable.Repeat("\nvar x = 1;", 15_100));
        var lastLine = editor.Model.GetLineCount();
        var lastCol = editor.Model.GetLineMaxColumn(lastLine);
        editor.PushUndoStop();
        editor.ExecuteEdits("paste", [new SingleEditOperation(new EditorRange(lastLine, lastCol, lastLine, lastCol), extraLines)]);
        editor.PushUndoStop();

        Assert.True(editor.Model.GetLineCount() > 15_000);
        var expandedGutter = editor.Surface.GutterWidth;
        var expectedDelta = Math.Floor(3 * charW);
        Assert.True(
            expandedGutter >= initialGutter + expectedDelta,
            $"Expected gutter width to grow by at least ~3 char widths ({expectedDelta:F1}px) for 5-digit lines, was {initialGutter:F1} -> {expandedGutter:F1}");
        Assert.True(
            editor.Surface.ContentWidth < initialContent,
            $"Expected content width to shrink when gutter expands: {initialContent:F1} -> {editor.Surface.ContentWidth:F1}");

        // Scroll to 5-digit lines and render without diagnostics
        editor.RevealLine(15_097);
        host.Frame();
        using (var bmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        }

        // Undo back to 2-digit line count: gutter should shrink back to original width
        Assert.True(editor.Undo());
        Assert.Equal(initialGutter, editor.Surface.GutterWidth);
        Assert.Equal(initialContent, editor.Surface.ContentWidth);

        // Flush / SetValue with 4-digit line count also updates gutter width
        editor.Model.SetValue(string.Join('\n', Enumerable.Range(1, 1_500).Select(static i => $"line {i}")));
        Assert.True(
            editor.Surface.GutterWidth >= initialGutter + Math.Floor(2 * charW),
            $"Expected gutter width to grow for 4-digit SetValue: {initialGutter:F1} -> {editor.Surface.GutterWidth:F1}");

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_ImePreedit_OffsetsRenderedCaretAndCandidateRect()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 640f, height: 240f);
        host.Mount(new CodeEditor
        {
            Text = "",
            LanguageId = "plaintext",
            ShowLineNumbers = true,
            ShowMinimap = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        host.Frame();

        var surface = editor!.Surface;
        var baseX = surface.GetPrimaryCaretViewportX();
        var baseImeRect = surface.TextInputClient.GetCaretRect();

        // Start Chinese pinyin composition "di" with caret at end (offset 2)
        surface.TextInputClient.SetComposition("di", AwAUI.Platform.TextInputRange.Caret(2));
        host.Frame();

        var expectedDiAdvance = surface.MeasurePreeditAdvance("di", 2);
        Assert.True(expectedDiAdvance > 0, $"Expected positive preedit advance, got {expectedDiAdvance}");
        Assert.Equal(baseX + expectedDiAdvance, surface.GetPrimaryCaretViewportX(), precision: 2);

        var diImeRect = surface.TextInputClient.GetCaretRect();
        Assert.Equal(baseImeRect.X + (float)expectedDiAdvance, diImeRect.X, precision: 2);

        // Moving caret inside preedit ("d|i") places caret strictly between base and end
        surface.TextInputClient.SetComposition("di", AwAUI.Platform.TextInputRange.Caret(1));
        host.Frame();
        var midX = surface.GetPrimaryCaretViewportX();
        Assert.True(midX > baseX && midX < baseX + expectedDiAdvance,
            $"Expected mid-preedit caret between {baseX:F1} and {baseX + expectedDiAdvance:F1}, got {midX:F1}");

        // CJK preedit text also advances caret by measured width and paints cleanly
        surface.TextInputClient.SetComposition("你好", AwAUI.Platform.TextInputRange.Caret(2));
        host.Frame();
        var cjkAdvance = surface.MeasurePreeditAdvance("你好", 2);
        Assert.True(cjkAdvance > 0);
        Assert.Equal(baseX + cjkAdvance, surface.GetPrimaryCaretViewportX(), precision: 2);
        using (var bmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 0);
        }

        // Committing clears preedit and advances document caret past committed text
        surface.TextInputClient.Commit("地");
        host.Frame();
        Assert.False(surface.TextInputClient.IsComposing);
        Assert.Equal("地", editor.Model.GetValue());
        Assert.True(surface.GetPrimaryCaretViewportX() > baseX);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_FindAndReplaceInputs_RenderAtFullWidthWithEmbeddedTailwind()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 420f);
        host.Mount(new CodeEditor
        {
            Text = "alpha beta\nalpha gamma\nalpha delta\n",
            LanguageId = "plaintext",
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        Assert.True(editor!.ShowFindReplace());
        var find = editor.GetContribution<FindController>(FindController.Id);
        Assert.NotNull(find);
        find!.SetQuery("alpha");
        host.Frame();

        var editorRoot = host.FindBySlot("arc-code-editor");
        Assert.NotNull(editorRoot);

        var inputs = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-input", StringComparison.Ordinal)
            && editorRoot!.IsInclusiveAncestorOf(e));
        Assert.Equal(2, inputs.Count);

        foreach (var inputWrapper in inputs)
        {
            var rect = inputWrapper.GetBoundingClientRect();
            Assert.True(rect.Width >= 180f, $"Expected Find/Replace input width >= 180px (w-48 = 192px), got {rect.Width:F1}px");
            Assert.True(rect.Height >= 22f, $"Expected Find/Replace input height >= 22px, got {rect.Height:F1}px");
        }
    }
}
