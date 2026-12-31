using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Terminal;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class TerminalTests
{
    [Fact]
    public void ManagedVtBackend_ParsesSgrTrueColorCursorOscAndWideGlyphs()
    {
        using var vt = new ManagedVtBackend(columns: 60, rows: 10);
        string? lastTitle = null;
        int bells = 0;
        vt.TitleChanged += (_, t) => lastTitle = t;
        vt.Bell += (_, _) => bells++;

        vt.Feed("\x1b]2;AwA Terminal\x07");
        vt.Feed("\x1b]133;A\x07$ \x1b]133;B\x07");
        vt.Feed("\x1b[1;38;2;255;120;40;4:3mHello\x1b[0m \x1b]8;;https://awaui.com\x1b\\Link\x1b]8;;\x1b\\\r\n");
        vt.Feed("中文宽字符\x07");

        Assert.Equal("AwA Terminal", lastTitle);
        Assert.Equal(1, bells);

        var frame = vt.CaptureFrame();
        Assert.Equal(10, frame.Rows.Length);
        Assert.Equal(60, frame.Columns);
        Assert.Contains("$ Hello Link", frame.Rows[0].GetPlainText());
        Assert.True((frame.Rows[0].Flags & RowFlags.PromptLine) != 0);
        Assert.True((frame.Rows[0].Flags & RowFlags.HasHyperlink) != 0);
        Assert.Single(frame.Links);
        Assert.Equal("https://awaui.com", frame.Links[0]);

        // Verify TrueColor + Bold + Curly underline on 'H' (column 2)
        ulong cellH = frame.Rows[0].Cells[2];
        Assert.Equal((uint)'H', TCell.Codepoint(cellH));
        var styleH = frame.Rows[0].Styles[TCell.StyleIndex(cellH)];
        Assert.True((styleH.Flags & StyleFlags.Bold) != 0);
        Assert.Equal(UnderlineStyle.Curly, styleH.Underline);
        Assert.Equal(new TerminalRgb(255, 120, 40), styleH.Foreground.ToRgb());

        // Verify CJK wide cell + spacer tail on row 1
        ulong cellCjk = frame.Rows[1].Cells[0];
        Assert.Equal(CellWidth.Wide, TCell.Width(cellCjk));
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(frame.Rows[1].Cells[1]));
        Assert.Equal("中文宽字符", frame.Rows[1].GetPlainText());
    }

    [Fact]
    public void ManagedVtBackend_SupportsAltScreenScrollbackSelectionAndSearch()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 4, maxScrollback: 100);
        for (int i = 1; i <= 8; i++)
        {
            vt.Feed($"line-{i} needle\r\n");
        }

        var bottom = vt.CaptureFrame();
        Assert.True(bottom.Scrollbar.TotalRows > 4);
        Assert.True(bottom.Scrollbar.IsAtBottom);

        // Search across scrollback + active screen
        vt.Search("needle");
        var searchFrame = vt.CaptureFrame();
        Assert.NotNull(searchFrame.Search);
        Assert.Equal(8, searchFrame.Search!.TotalMatches);
        vt.NextMatch();

        // Scroll to top and select word/range
        vt.Scroll(ViewportScroll.Top);
        var topFrame = vt.CaptureFrame();
        Assert.Equal(0, topFrame.Scrollbar.Offset);
        Assert.Contains("line-1", topFrame.Rows[0].GetPlainText());

        vt.Select(SelectionRequest.Range(new ViewportPoint(0, 0), new ViewportPoint(5, 0)));
        Assert.Equal("line-1", vt.GetSelectedText(TextFormat.Plain));
        Assert.Contains("<span>line-1</span>", vt.GetSelectedText(TextFormat.Html));

        // Alternate screen switch preserves primary buffer
        vt.Feed("\x1b[?1049hALT SCREEN");
        Assert.True(vt.IsAlternateScreen);
        Assert.Contains("ALT SCREEN", vt.CaptureFrame().Rows[0].GetPlainText());
        vt.Feed("\x1b[?1049l");
        Assert.False(vt.IsAlternateScreen);
    }

    [Fact]
    public void ColorMathAndInputEncoder_ComputeContrastAndVtSequences()
    {
        var darkBg = new TerminalRgb(20, 22, 27);
        var dimFg = new TerminalRgb(40, 42, 48);
        var adjusted = TerminalColorMath.EnsureContrast(dimFg, darkBg, 4.5);
        Assert.True(TerminalColorMath.ContrastRatio(adjusted, darkBg) >= 4.5);

        Assert.Equal("\x1b[A", Encoding.ASCII.GetString(TerminalInputEncoder.EncodeKey(new TerminalKeyEvent("ArrowUp"), applicationCursorKeys: false)));
        Assert.Equal("\x1bOA", Encoding.ASCII.GetString(TerminalInputEncoder.EncodeKey(new TerminalKeyEvent("ArrowUp"), applicationCursorKeys: true)));
        Assert.Equal([0x03], TerminalInputEncoder.EncodeKey(new TerminalKeyEvent("c", TerminalKeyModifiers.Control)));
        Assert.Equal("\x1b[200~hello\x1b[201~", Encoding.UTF8.GetString(TerminalInputEncoder.EncodePaste("hello", bracketedPasteMode: true)));
    }

    [Fact]
    public void TerminalView_HeadlessSoftwareRenderAndRowCacheReuse()
    {
        using var vt = new ManagedVtBackend(columns: 50, rows: 12);
        vt.Feed("\x1b]2;CI Terminal\x07");
        vt.Feed("┌──────────┐\r\n│ \x1b[32mPASS 100\x1b[0m │\r\n└──────────┘\r\n");
        vt.Feed("\x1b[48;5;24mStatus Bar\x1b[0m");
        vt.Select(SelectionRequest.Line(new ViewportPoint(0, 1)));

        byte[]? capturedInput = null;
        var view = new TerminalView
        {
            Backend = vt,
            ShowHeader = true,
            Width = 520f,
            Height = 280f,
            ImeCompositionText = "你好",
            OnData = bytes => capturedInput = bytes,
        };

        using var host = new MediaProtocolHost(640f, 400f);
        host.Mount(view);

        using var bmp1 = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp1, Color.White) > 50000);
        Assert.True(view.RowCache.Misses > 0);

        // Update a single row so the view repaints: unchanged rows hit the row cache
        long hitsBefore = view.RowCache.Hits;
        vt.Feed("\x1b[5;1HRow 5 updated");
        host.Frame();
        using var bmp2 = host.RenderBitmap(Color.White);
        Assert.True(view.RowCache.Hits > hitsBefore);

        // Verify key & IME input dispatch
        view.HandleKeyInput(new TerminalKeyEvent("Enter"));
        Assert.Equal("\r"u8.ToArray(), capturedInput);
        view.CommitImeText("测试");
        Assert.Equal("测试", Encoding.UTF8.GetString(capturedInput!));
    }

    [Fact]
    public void TerminalView_StreamingOutputAndSelectionDrag_ZeroRebuilds()
    {
        using var vt = new ManagedVtBackend(columns: 50, rows: 12);
        vt.Feed("Ready $ \r\n");

        var view = new TerminalView
        {
            Backend = vt,
            ShowHeader = true,
            Width = 520f,
            Height = 280f,
        };

        using var host = new MediaProtocolHost(640f, 400f);
        host.Mount(view);

        int buildsInitial = view.BuildCount;

        // Streaming 20 terminal output chunks must repaint the DrawingSurface with ZERO VDOM rebuilds
        for (int i = 0; i < 20; i++)
        {
            vt.Feed($"log line {i:D2}: streaming zero-rebuild frame\r\n");
            host.Frame();
        }
        Assert.Equal(buildsInitial, view.BuildCount);

        // Dragging text selection across the terminal surface must also cause ZERO VDOM rebuilds
        var surface = host.FindBySlot("arc-terminal-surface");
        Assert.NotNull(surface);
        var rect = surface!.GetBoundingClientRect();
        var startPt = new Point(rect.Left + 20f, rect.Top + 20f);
        host.PointerDown(startPt);
        for (int i = 1; i <= 15; i++)
        {
            host.PointerMove(new Point(startPt.X + i * 10f, startPt.Y + i * 4f));
        }
        host.PointerUp(new Point(startPt.X + 150f, startPt.Y + 60f));
        Assert.Equal(buildsInitial, view.BuildCount);
    }

    [Fact]
    public void TerminalTextMetrics_ParsesCssFontFamilies_WithPlatformFallbacksAndWeakCache()
    {
        var parsedQuoted = TerminalTextMetrics.ParseFontFamilies(
            " 'SF Mono', \"Menlo\", Monaco, 'Cascadia Code', Consolas, JetBrains Mono, monospace ",
            isMacOs: true,
            isWindows: false);
        Assert.Equal("SF Mono", parsedQuoted[0]);
        Assert.Equal("Menlo", parsedQuoted[1]);
        Assert.Equal("Monaco", parsedQuoted[2]);
        Assert.Equal("Cascadia Code", parsedQuoted[3]);
        Assert.Equal("Consolas", parsedQuoted[4]);
        Assert.Equal("JetBrains Mono", parsedQuoted[5]);
        Assert.Equal("monospace", parsedQuoted[^1]);
        Assert.Equal(parsedQuoted.Length, parsedQuoted.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var macExpanded = TerminalTextMetrics.ParseFontFamilies("ui-monospace, SFMono-Regular, monospace", isMacOs: true, isWindows: false);
        Assert.Equal(["SF Mono", "Menlo", "Monaco", "JetBrains Mono", "monospace"], macExpanded);

        var winExpanded = TerminalTextMetrics.ParseFontFamilies("ui-monospace, monospace", isMacOs: false, isWindows: true);
        Assert.Equal(["Cascadia Code", "Consolas", "Courier New", "monospace"], winExpanded);

        var linuxExpanded = TerminalTextMetrics.ParseFontFamilies("ui-monospace, monospace", isMacOs: false, isWindows: false);
        Assert.Equal(["JetBrains Mono", "DejaVu Sans Mono", "Liberation Mono", "Ubuntu Mono", "monospace"], linuxExpanded);

        var emptyFallback = TerminalTextMetrics.ParseFontFamilies("   ", isMacOs: true, isWindows: false);
        Assert.Equal(["SF Mono", "Menlo", "Monaco", "JetBrains Mono", "monospace"], emptyFallback);

        // Verify per-engine cache is strictly bounded at 64 entries
        var engine = new TestTextEngine();
        for (int i = 0; i < 90; i++)
        {
            _ = TerminalTextMetrics.GetOrCreate(engine, "SF Mono, Menlo, monospace", 10f + i * 0.25f, 1.25);
        }
        Assert.InRange(TerminalTextMetrics.GetCachedCountForEngine(engine), 1, TerminalTextMetrics.MaxEntriesPerEngine);

        // Verify weak engine cache does not pin temporary TextEngine instances
        var weakEngine = CreateTerminalMetricsOnTempEngine();
        for (int attempt = 0; attempt < 6 && IsAlive(weakEngine); attempt++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        }
        Assert.False(IsAlive(weakEngine), "TerminalTextMetrics static cache pinned a temporary TextEngine.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<TextEngine> CreateTerminalMetricsOnTempEngine()
    {
        var temp = new TestTextEngine();
        var metrics = TerminalTextMetrics.GetOrCreate(temp, "SF Mono, Menlo, monospace", 13f, 1.25);
        Assert.Same(temp, metrics.Engine);
        return new WeakReference<TextEngine>(temp);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive<T>(WeakReference<T> wr) where T : class => wr.TryGetTarget(out _);

    [Fact]
    public void TerminalView_RealTextRenderer_HandlesPromptCjkStylesCursor_AndNullEngineFallback()
    {
        using var vt = new ManagedVtBackend(columns: 72, rows: 10);
        vt.Feed("token@tokendeMacBook-Air AwA.Code % \r\n");
        vt.Feed("\x1b[1mBoldText\x1b[0m \x1b[3mItalicText\x1b[0m \x1b[7mInverseVideo\x1b[0m \x1b[2mDimText\x1b[0m\r\n");
        vt.Feed("中文宽字符测试 Hello@100% 🚀\r\n");
        vt.Feed("┌────┐\r\n│ ok │\r\n└────┘");
        // Place focused block cursor directly over lowercase 't' on row 0 col 0
        vt.Feed("\x1b[1;1H");

        var view = new TerminalView
        {
            Backend = vt,
            FontFamily = "SF Mono, Menlo, Monaco, Cascadia Code, Consolas, JetBrains Mono, monospace",
            FontSize = 13f,
            LineHeight = 1.25,
            Width = 640f,
            Height = 260f,
            IsFocused = true,
        };

        using var host = new MediaProtocolHost(720f, 340f);
        host.Mount(view);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 50000);
        Assert.True(view.UsedRealTextMetrics);
        Assert.True(view.LastGlyphRunBatchCount > 0, "Expected ASCII GlyphRun fast-path draws when TextEngine is active.");
        Assert.True(view.LastShapedLayoutDrawCount > 0, "Expected shaped TextLayout draws for CJK/emoji cells.");
        Assert.True(view.LastFallbackGlyphDrawCount == 0);
        Assert.True(view.CachedGlyphLayoutCount > 0);

        // Also verify real system font engine resolution & rendering (SF Mono / Menlo on macOS, etc.)
        var systemEngine = new DefaultTextEngine(SystemFonts.CreateCollection());
        var sysMetrics = TerminalTextMetrics.GetOrCreate(
            systemEngine,
            "SF Mono, Menlo, Monaco, Cascadia Code, Consolas, JetBrains Mono, monospace",
            13f,
            1.25);
        if (sysMetrics.RegularFace is not null)
        {
            Assert.True(sysMetrics.SupportsAsciiFastPath);
            Assert.InRange(sysMetrics.CellMetrics.CellWidth, 5f, 16f);
            Assert.InRange(sysMetrics.CellMetrics.CellHeight, 12f, 28f);
            using var sysDc = new DrawingContext();
            var sysStats = default(TerminalView.TerminalRenderStats);
            TerminalView.DrawTerminal(
                sysDc,
                new Rect(0, 0, 640, 260),
                vt.CaptureFrame(),
                sysMetrics.CellMetrics,
                8f,
                new TerminalRowCache(),
                boldIsBright: false,
                minContrast: 1.0,
                customGlyphs: true,
                isFocused: true,
                unfocusedStyle: TerminalUnfocusedCursorStyle.Hollow,
                cursorBarWidth: 2f,
                cursorTextColor: null,
                hoveredLink: null,
                linkForeground: null,
                imeCompositionText: "你好",
                textMetrics: sysMetrics,
                layoutCache: new TerminalGlyphLayoutCache(),
                ref sysStats);
            Assert.True(sysStats.GlyphRunBatches > 0);
            Assert.True(sysStats.ShapedLayoutDraws > 0);
            Assert.Equal(0, sysStats.FallbackGlyphDraws);
        }

        // Verify headless null-TextEngine fallback path safely draws fallback glyphs without throwing
        var frame = vt.CaptureFrame();
        var fallbackMetrics = CellMetrics.FromFont(13f, 1.25);
        using var dc = new DrawingContext();
        var stats = default(TerminalView.TerminalRenderStats);
        TerminalView.DrawTerminal(
            dc,
            new Rect(0, 0, 640, 260),
            frame,
            fallbackMetrics,
            8f,
            new TerminalRowCache(),
            boldIsBright: false,
            minContrast: 1.0,
            customGlyphs: true,
            isFocused: true,
            unfocusedStyle: TerminalUnfocusedCursorStyle.Hollow,
            cursorBarWidth: 2f,
            cursorTextColor: null,
            hoveredLink: null,
            linkForeground: null,
            imeCompositionText: "测试",
            textMetrics: null,
            layoutCache: null,
            ref stats);
        Assert.Equal(0, stats.GlyphRunBatches);
        Assert.Equal(0, stats.ShapedLayoutDraws);
        Assert.True(stats.FallbackGlyphDraws > 0);
    }

    [Fact]
    public void TerminalView_ShowBorderFalse_FillContainer_ViewportSizeCallback_AndFocusRouting()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 10);
        vt.Feed("token@mac AwA.Code % ");

        var reportedSizes = new List<(int Cols, int Rows)>();
        byte[]? lastKeyBytes = null;

        var view = new TerminalView
        {
            Backend = vt,
            ShowBorder = false,
            FillContainer = true,
            Padding = 8f,
            FontSize = 13f,
            LineHeight = 1.25,
            OnViewportSizeChanged = (cols, rows) => reportedSizes.Add((cols, rows)),
            OnData = bytes => lastKeyBytes = bytes,
        };

        using var host = new MediaProtocolHost(640f, 320f);
        host.Mount(new Div
        {
            Style = "width: 640px; height: 320px; display: flex; flex-direction: column;",
            Children = [view],
        });

        var rootEl = host.FindBySlot("arc-terminal");
        var surfaceEl = host.FindBySlot("arc-terminal-surface");
        Assert.NotNull(rootEl);
        Assert.NotNull(surfaceEl);

        // ShowBorder = false omits rounded-panel and border-border card chrome
        var rootClass = rootEl!.GetAttribute("class") ?? string.Empty;
        Assert.DoesNotContain("rounded-panel", rootClass, StringComparison.Ordinal);
        Assert.DoesNotContain("border-border", rootClass, StringComparison.Ordinal);

        // OnViewportSizeChanged reports accurate (cols, rows) derived from real CellMetrics & measured ContentBox
        Assert.NotEmpty(reportedSizes);
        var (cols, rows) = reportedSizes[^1];
        var surfRect = surfaceEl!.GetBoundingClientRect();
        var expectedCols = Math.Max(1, (int)MathF.Floor(MathF.Max(0f, surfRect.Width - 16f) / view.Metrics.CellWidth));
        var expectedRows = Math.Max(1, (int)MathF.Floor(MathF.Max(0f, surfRect.Height - 16f) / view.Metrics.CellHeight));
        Assert.Equal(expectedCols, cols);
        Assert.Equal(expectedRows, rows);
        Assert.True(cols >= 20 && rows >= 8);

        // Clicking the terminal surface focuses it and routes keystrokes to OnData
        host.Click(surfaceEl);
        Assert.Same(surfaceEl, host.Root.FocusManager.FocusedElement);

        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.KeyL, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(100), "l"));
        host.Frame();
        Assert.Equal("l"u8.ToArray(), lastKeyBytes);

        // Default ShowBorder = true keeps card border chrome
        var borderedView = new TerminalView { Backend = vt };
        using var borderedHost = new MediaProtocolHost(800f, 500f);
        borderedHost.Mount(borderedView);
        var borderedClass = borderedHost.FindBySlot("arc-terminal")!.GetAttribute("class") ?? string.Empty;
        Assert.Contains("rounded-panel", borderedClass, StringComparison.Ordinal);
        Assert.Contains("border-border", borderedClass, StringComparison.Ordinal);
    }

    [Fact]
    public void TerminalRowRenderer_CachesCompiledGlyphRuns_AndSupportsExternalCustomGlyphs()
    {
        using var vt = new ManagedVtBackend(columns: 64, rows: 6);
        vt.Feed("\x1b[38;2;130;170;255mpublic sealed class\x1b[0m Demo \u23FA\r\n");
        vt.Feed("第二行 中文测试 Hello 123\r\n");
        vt.Feed("third line plain ascii");

        var systemEngine = new DefaultTextEngine(SystemFonts.CreateCollection());
        var textMetrics = TerminalTextMetrics.GetOrCreate(
            systemEngine,
            "SF Mono, Menlo, Monaco, Cascadia Code, Consolas, JetBrains Mono, monospace",
            13f,
            1.25);

        var rowCache = new TerminalRowCache();
        var renderCache = new TerminalRowRenderCache();
        var layoutCache = new TerminalGlyphLayoutCache();
        var frame = vt.CaptureFrame();
        var customDrawn = new List<uint>();

        using (var dc1 = new DrawingContext())
        {
            TerminalRowRenderer.DrawRows(
                dc1,
                new Rect(0, 0, 640, 200),
                frame,
                textMetrics.CellMetrics,
                8f,
                rowCache,
                renderCache,
                textMetrics,
                layoutCache,
                isExternalCustomGlyph: static cp => cp == 0x23FA,
                drawExternalCustomGlyph: (dc, cp, rect, fg) =>
                {
                    customDrawn.Add(cp);
                    dc.FillRect(rect, fg);
                });
        }

        Assert.Single(customDrawn, 0x23FAu);
        long firstMisses = renderCache.Misses;
        Assert.True(firstMisses >= 6);
        Assert.Equal(0, renderCache.Hits);

        // Second paint of identical frame must hit 100% in TerminalRowRenderCache with zero new misses
        using (var dc2 = new DrawingContext())
        {
            TerminalRowRenderer.DrawRows(
                dc2,
                new Rect(0, 0, 640, 200),
                frame,
                textMetrics.CellMetrics,
                8f,
                rowCache,
                renderCache,
                textMetrics,
                layoutCache,
                isExternalCustomGlyph: static cp => cp == 0x23FA,
                drawExternalCustomGlyph: (dc, cp, rect, fg) =>
                {
                    customDrawn.Add(cp);
                    dc.FillRect(rect, fg);
                });
        }

        Assert.Equal(firstMisses, renderCache.Misses);
        Assert.True(renderCache.Hits >= firstMisses);
        Assert.Equal(2, customDrawn.Count);
    }

    [Fact]
    public void TerminalView_WiresNativeImeClient_CommitsCjk_AndAvoidsDoubleTypingWithPlatformTextInput()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 10);
        vt.Feed("prompt> ");
        var received = new List<byte[]>();

        var view = new TerminalView
        {
            Backend = vt,
            FillContainer = true,
            ShowBorder = false,
            OnData = bytes => received.Add(bytes),
        };

        using var host = new MediaProtocolHost(640f, 320f);
        var ime = new RecordingTextInputMethod();
        host.Root.Input.TextInputMethod = ime;
        host.Mount(new Div
        {
            Style = "width: 640px; height: 320px; display: flex; flex-direction: column;",
            Children = [view],
        });

        var surfaceEl = host.FindBySlot("arc-terminal-surface");
        Assert.NotNull(surfaceEl);
        Assert.NotNull(surfaceEl!.CustomTextInputClient);

        // Focus activates the platform TextInputMethod client so OS IME can switch 中/英.
        host.Click(surfaceEl);
        host.Frame();
        Assert.Same(surfaceEl.CustomTextInputClient, ime.Client);
        Assert.Same(surfaceEl, host.Root.Input.ActiveTextInputElement);
        Assert.True(ime.ShowCount >= 1);

        var client = ime.Client!;
        var caretBefore = client.GetCaretRect();
        Assert.True(caretBefore.Width > 0f && caretBefore.Height > 0f);

        // IME preedit updates composition state, advances caret rect, and suppresses raw KeyDown.
        client.SetComposition("nihao", new TextInputRange(5, 5));
        host.Frame();
        Assert.True(view.IsImeComposing);
        Assert.Equal(new TextInputRange(0, 5), client.Composition);
        Assert.Equal("nihao", client.GetText(new TextInputRange(0, 5)));
        Assert.True(client.GetCaretRect().Left > caretBefore.Left);

        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(10), "Enter"));
        Assert.Empty(received);

        // Committing CJK text writes UTF-8 once and exits composition.
        client.Commit("你好");
        host.Frame();
        Assert.False(view.IsImeComposing);
        Assert.Null(client.Composition);
        Assert.Single(received);
        Assert.Equal("你好", Encoding.UTF8.GetString(received[0]));
        received.Clear();

        // Real platform English key: KeyDown (Text=null) followed by Commit("a") must emit "a" only ONCE.
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.KeyA, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(20), "a"));
        client.Commit("a");
        host.Frame();
        Assert.Single(received);
        Assert.Equal("a"u8.ToArray(), received[0]);
        received.Clear();

        // Special & control keys still emit via KeyDown.
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(30), "Enter"));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.KeyC, KeyModifiers.Control, false, 0, TimeSpan.FromMilliseconds(40), "c"));
        Assert.Equal(2, received.Count);
        Assert.Equal("\r"u8.ToArray(), received[0]);
        Assert.Equal([0x03], received[1]);

        // Blur clears active preedit and detaches the platform IME client.
        client.SetComposition("zhong", new TextInputRange(5, 5));
        Assert.True(view.IsImeComposing);
        host.Root.FocusManager.ClearFocus();
        host.Frame();
        Assert.False(view.IsImeComposing);
        Assert.Null(ime.Client);
    }

    [Fact]
    public void ManagedVtBackend_WideCharacterIntegrity_OverwriteEraseAndRightEdgeWrap()
    {
        using var vt = new ManagedVtBackend(columns: 6, rows: 4);

        // Overwriting SpacerTail clears its Wide head
        vt.Feed("中文");
        vt.Feed("\x1b[1;2HX");
        var row0 = vt.CaptureFrame().Rows[0];
        Assert.Equal(0u, TCell.Codepoint(row0.Cells[0]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(row0.Cells[0]));
        Assert.Equal((uint)'X', TCell.Codepoint(row0.Cells[1]));
        Assert.Equal(CellWidth.Wide, TCell.Width(row0.Cells[2]));
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(row0.Cells[3]));

        // Overwriting Wide head clears its SpacerTail
        vt.Feed("\x1b[1;3HY");
        row0 = vt.CaptureFrame().Rows[0];
        Assert.Equal((uint)'Y', TCell.Codepoint(row0.Cells[2]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(row0.Cells[2]));
        Assert.Equal(0u, TCell.Codepoint(row0.Cells[3]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(row0.Cells[3]));

        // Overwriting across two wide chars cleans both split ends
        vt.Feed("\x1b[2;1H中文");
        vt.Feed("\x1b[2;2H汉");
        var row1 = vt.CaptureFrame().Rows[1];
        Assert.Equal(0u, TCell.Codepoint(row1.Cells[0]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(row1.Cells[0]));
        Assert.Equal((uint)'汉', TCell.Codepoint(row1.Cells[1]));
        Assert.Equal(CellWidth.Wide, TCell.Width(row1.Cells[1]));
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(row1.Cells[2]));
        Assert.Equal(0u, TCell.Codepoint(row1.Cells[3]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(row1.Cells[3]));

        // CSI 0K starting at SpacerTail cleans its Wide head; CSI 1K ending at Wide head cleans its SpacerTail
        vt.Feed("\x1b[3;1H中文\x1b[3;2H\x1b[0K");
        var row2 = vt.CaptureFrame().Rows[2];
        Assert.Equal(0u, TCell.Codepoint(row2.Cells[0]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(row2.Cells[0]));

        vt.Feed("\x1b[3;1H中文\x1b[3;3H\x1b[1K");
        row2 = vt.CaptureFrame().Rows[2];
        Assert.Equal(0u, TCell.Codepoint(row2.Cells[3]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(row2.Cells[3]));

        // Right-edge wide wrap clears stale last column before wrapping when WrapPending is false
        using var vtWrap = new ManagedVtBackend(columns: 5, rows: 4);
        vtWrap.Feed("ABCDE");
        vtWrap.Feed("\x1b[1;5H中");
        var wrapFrame = vtWrap.CaptureFrame();
        Assert.Equal("ABCD", wrapFrame.Rows[0].GetPlainText());
        Assert.Equal(0u, TCell.Codepoint(wrapFrame.Rows[0].Cells[4]));
        Assert.True((wrapFrame.Rows[0].Flags & RowFlags.SoftWrapped) != 0);
        Assert.Equal("中", wrapFrame.Rows[1].GetPlainText());
        Assert.True((wrapFrame.Rows[1].Flags & RowFlags.WrapContinuation) != 0);

        // When WrapPending is true, last column 'E' is preserved and '中' wraps to next row
        using var vtPending = new ManagedVtBackend(columns: 5, rows: 4);
        vtPending.Feed("ABCDE中");
        var pendingFrame = vtPending.CaptureFrame();
        Assert.Equal("ABCDE", pendingFrame.Rows[0].GetPlainText());
        Assert.Equal("中", pendingFrame.Rows[1].GetPlainText());
    }

    [Fact]
    public void ManagedVtBackend_ClearRange_IsolatesHyperlinkStyle_ClearsWrapFlags_AndCompactsStyles()
    {
        using var vt = new ManagedVtBackend(columns: 8, rows: 4);
        // Wrap row 0 onto row 1 while an active hyperlink and full SGR style are set
        vt.Feed("\x1b]8;;https://example.com\x1b\\\x1b[1;4;31;44m12345678AB");
        var before = vt.CaptureFrame();
        Assert.True((before.Rows[0].Flags & RowFlags.SoftWrapped) != 0);
        Assert.True((before.Rows[0].Flags & RowFlags.HasHyperlink) != 0);
        Assert.True((before.Rows[1].Flags & RowFlags.WrapContinuation) != 0);

        // Clear to EOL on row 0 from col 4 while hyperlink + bold + underline + fg + bg are active
        vt.Feed("\x1b[1;5H\x1b[0K");
        var afterEol = vt.CaptureFrame();
        Assert.Equal(RowFlags.None, afterEol.Rows[0].Flags & RowFlags.SoftWrapped);
        ulong clearedCell = afterEol.Rows[0].Cells[4];
        Assert.False(TCell.Hyperlink(clearedCell));
        var clearedStyle = afterEol.Rows[0].Styles[TCell.StyleIndex(clearedCell)];
        Assert.Equal(0, clearedStyle.HyperlinkId);
        Assert.Equal(UnderlineStyle.None, clearedStyle.Underline);
        Assert.Equal(StyleFlags.None, clearedStyle.Flags);
        Assert.Equal(TerminalColor.Default, clearedStyle.Foreground);
        Assert.Equal(TerminalColor.Palette(4), clearedStyle.Background); // BCE preserves background only

        // Add many unique styles to row 0, then full-row clear (CSI 2K) compacts Styles and clears HasHyperlink
        for (int i = 0; i < 20; i++)
        {
            vt.Feed($"\x1b[1;1H\x1b[38;2;{i * 10};10;20mX");
        }
        vt.Feed("\x1b[1;1H\x1b[2K");
        var afterFull = vt.CaptureFrame();
        Assert.Equal(RowFlags.None, afterFull.Rows[0].Flags & (RowFlags.HasHyperlink | RowFlags.SoftWrapped | RowFlags.WrapContinuation));
        Assert.True(afterFull.Rows[0].Styles.Length <= 2);

        // Full-screen clear (CSI 2J) clears WrapContinuation on row 1
        vt.Feed("\x1b[2J");
        var afterClearAll = vt.CaptureFrame();
        Assert.Equal(RowFlags.None, afterClearAll.Rows[1].Flags & RowFlags.WrapContinuation);
    }

    [Fact]
    public void ManagedVtBackend_SupportsIchDchRepHpaHprVprChtAndCbt()
    {
        using var vt = new ManagedVtBackend(columns: 20, rows: 6);

        // ICH (CSI @): insert blanks shifting right and cleaning split wide pairs
        vt.Feed("A中B汉");
        vt.Feed("\x1b[1;3H\x1b[1@"); // cursor on SpacerTail of '中'
        var ichRow = vt.CaptureFrame().Rows[0];
        Assert.Equal((uint)'A', TCell.Codepoint(ichRow.Cells[0]));
        Assert.Equal(0u, TCell.Codepoint(ichRow.Cells[1])); // '中' head cleared
        Assert.Equal(0u, TCell.Codepoint(ichRow.Cells[2])); // inserted blank
        Assert.Equal(0u, TCell.Codepoint(ichRow.Cells[3])); // cleared tail shifted right
        Assert.Equal((uint)'B', TCell.Codepoint(ichRow.Cells[4]));
        Assert.Equal((uint)'汉', TCell.Codepoint(ichRow.Cells[5]));
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(ichRow.Cells[6]));

        // ICH pushing wide head onto right edge clears orphaned wide head
        using var vtIchEdge = new ManagedVtBackend(columns: 4, rows: 2);
        vtIchEdge.Feed("A中B");
        vtIchEdge.Feed("\x1b[1;1H\x1b[2@");
        var edgeRow = vtIchEdge.CaptureFrame().Rows[0];
        Assert.Equal((uint)'A', TCell.Codepoint(edgeRow.Cells[2]));
        Assert.Equal(0u, TCell.Codepoint(edgeRow.Cells[3]));
        Assert.Equal(CellWidth.Narrow, TCell.Width(edgeRow.Cells[3]));

        // DCH (CSI P): delete chars shifting left and cleaning split wide pairs
        vt.Feed("\x1b[2;1HA中文B\x1b[2;2H\x1b[1P"); // delete 1 at '中' head -> clears its tail at col 2
        var dchRow = vt.CaptureFrame().Rows[1];
        Assert.Equal((uint)'A', TCell.Codepoint(dchRow.Cells[0]));
        Assert.Equal(0u, TCell.Codepoint(dchRow.Cells[1]));
        Assert.Equal((uint)'文', TCell.Codepoint(dchRow.Cells[2]));
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(dchRow.Cells[3]));
        Assert.Equal((uint)'B', TCell.Codepoint(dchRow.Cells[4]));

        // REP (CSI b): repeats preceding graphic char and resets on non-graphic
        vt.Feed("\x1b[3;1H*\x1b[4b");
        Assert.Equal("*****", vt.CaptureFrame().Rows[2].GetPlainText());
        vt.Feed("\r\n\x1b[3b"); // LF reset _lastPrintedCodepoint -> no-op
        Assert.Equal(string.Empty, vt.CaptureFrame().Rows[3].GetPlainText());

        // HPA (`), HPR (a), VPR (e), CHT (I), CBT (Z)
        vt.Feed("\x1b[1;1H");
        vt.Feed("\x1b[5`"); // HPA -> col 4
        Assert.Equal(4, vt.CaptureFrame().Cursor.Column);
        vt.Feed("\x1b[3a"); // HPR -> col 7
        Assert.Equal(7, vt.CaptureFrame().Cursor.Column);
        vt.Feed("\x1b[2e"); // VPR -> row 2
        Assert.Equal(2, vt.CaptureFrame().Cursor.Row);
        vt.Feed("\x1b[1;1H\x1b[2I"); // CHT 2 from col 0 -> col 16
        Assert.Equal(16, vt.CaptureFrame().Cursor.Column);
        vt.Feed("\x1b[1Z"); // CBT 1 from col 16 -> col 8
        Assert.Equal(8, vt.CaptureFrame().Cursor.Column);
    }

    [Fact]
    public void ManagedVtBackend_ScrollRegionBoundsSafety_ForInsertDeleteAndCursorVerticalMove()
    {
        using var vt = new ManagedVtBackend(columns: 20, rows: 10);
        for (int r = 0; r < 10; r++)
        {
            vt.Feed($"\x1b[{r + 1};1Hrow-{r}");
        }

        // Scroll region rows 3..6 (0-based 2..5)
        vt.Feed("\x1b[3;6r");

        // CSI L and CSI M outside scroll region (above and below) must be no-ops and never throw
        vt.Feed("\x1b[1;1H\x1b[2L\x1b[2M");
        vt.Feed("\x1b[9;1H\x1b[2L\x1b[2M");
        var frame = vt.CaptureFrame();
        for (int r = 0; r < 10; r++)
        {
            Assert.Equal($"row-{r}", frame.Rows[r].GetPlainText());
        }

        // CSI A / B outside scroll region clamp to [0, rows - 1], not [ScrollTop, ScrollBottom]
        vt.Feed("\x1b[9;1H\x1b[2A"); // row 8 -> row 6
        Assert.Equal(6, vt.CaptureFrame().Cursor.Row);
        vt.Feed("\x1b[10B"); // row 6 -> row 9 (not clamped back to ScrollBottom=5)
        Assert.Equal(9, vt.CaptureFrame().Cursor.Row);
        vt.Feed("\x1b[1;1H\x1b[1B"); // row 0 -> row 1
        Assert.Equal(1, vt.CaptureFrame().Cursor.Row);

        // CSI A / B inside scroll region clamp to [ScrollTop, ScrollBottom]
        vt.Feed("\x1b[4;1H\x1b[10A"); // inside [2,5] -> clamps to 2
        Assert.Equal(2, vt.CaptureFrame().Cursor.Row);
        vt.Feed("\x1b[10B"); // inside [2,5] -> clamps to 5
        Assert.Equal(5, vt.CaptureFrame().Cursor.Row);
    }

    [Fact]
    public void ManagedVtBackend_BmpEmojis_ZeroWidthFormatChars_CombiningMarksAndHashInvalidation()
    {
        using var vt = new ManagedVtBackend(columns: 20, rows: 4);

        // Common BMP Emoji_Presentation=Yes glyphs occupy 2 cells
        vt.Feed("✅⚡✨❌⭐");
        var row0 = vt.CaptureFrame().Rows[0];
        Assert.Equal(10, vt.CaptureFrame().Cursor.Column);
        for (int i = 0; i < 5; i++)
        {
            Assert.Equal(CellWidth.Wide, TCell.Width(row0.Cells[i * 2]));
            Assert.Equal(CellWidth.SpacerTail, TCell.Width(row0.Cells[i * 2 + 1]));
        }

        // Zero-width format characters (ZWSP, ZWNJ, ZWJ, WJ, BOM) never advance cursor column
        vt.Feed("\x1b[2;1H\u200BA\u200BB\u200DC\u2060D\uFEFFE");
        var frame1 = vt.CaptureFrame();
        Assert.Equal(5, frame1.Cursor.Column);
        Assert.Equal((uint)'A', TCell.Codepoint(frame1.Rows[1].Cells[0]));
        Assert.Equal((uint)'B', TCell.Codepoint(frame1.Rows[1].Cells[1]));
        Assert.Equal((uint)'C', TCell.Codepoint(frame1.Rows[1].Cells[2]));
        Assert.Equal((uint)'D', TCell.Codepoint(frame1.Rows[1].Cells[3]));
        Assert.Equal((uint)'E', TCell.Codepoint(frame1.Rows[1].Cells[4]));

        // Combining mark after wide char attaches to Wide head (not SpacerTail) and invalidates ContentHash
        vt.Feed("\x1b[3;1H中");
        ulong hashBeforeCombining = vt.CaptureFrame().Rows[2].ContentHash;
        vt.Feed("\u0301");
        var row2 = vt.CaptureFrame().Rows[2];
        Assert.NotEqual(hashBeforeCombining, row2.ContentHash);
        Assert.True(TCell.HasGrapheme(row2.Cells[0]));
        Assert.False(TCell.HasGrapheme(row2.Cells[1]));
        Assert.Equal("中\u0301", row2.TextAt(0));

        // Additional combining mark on an already-grapheme cell still changes ContentHash
        ulong hashOneMark = row2.ContentHash;
        vt.Feed("\u0308");
        var row2TwoMarks = vt.CaptureFrame().Rows[2];
        Assert.NotEqual(hashOneMark, row2TwoMarks.ContentHash);
        Assert.Equal("中\u0301\u0308", row2TwoMarks.TextAt(0));

        // VS16 (U+FE0F) promotes narrow BMP emoji base (>= U+2300) to Wide + SpacerTail
        vt.Feed("\x1b[4;1H\u2699\uFE0F!");
        var frameVs = vt.CaptureFrame();
        var row3 = frameVs.Rows[3];
        Assert.Equal(CellWidth.Wide, TCell.Width(row3.Cells[0]));
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(row3.Cells[1]));
        Assert.Equal((uint)'!', TCell.Codepoint(row3.Cells[2]));
        Assert.Equal(3, frameVs.Cursor.Column);

        // Combining mark at right edge with WrapPending attaches to the last column
        using var vtEdge = new ManagedVtBackend(columns: 4, rows: 2);
        vtEdge.Feed("ABCD\u0301");
        var edgeRow = vtEdge.CaptureFrame().Rows[0];
        Assert.False(TCell.HasGrapheme(edgeRow.Cells[2]));
        Assert.True(TCell.HasGrapheme(edgeRow.Cells[3]));
        Assert.Equal("D\u0301", edgeRow.TextAt(3));
    }

    [Fact]
    public void TerminalRowCache_InvalidatesEntriesWhenPaletteChanges()
    {
        using var vt = new ManagedVtBackend(columns: 20, rows: 2);
        vt.Feed("Hello");
        var row = vt.CaptureFrame().Rows[0];

        var cache = new TerminalRowCache();
        var dark1 = cache.GetOrBuild(row, TerminalPalette.DefaultDark, boldIsBright: false, minimumContrastRatio: 1.0);
        Assert.Equal(1, cache.Misses);
        Assert.Equal(0, cache.Hits);
        Assert.Equal(TerminalPalette.DefaultDark.Foreground, dark1.Runs[0].Foreground);

        var dark2 = cache.GetOrBuild(row, TerminalPalette.DefaultDark, boldIsBright: false, minimumContrastRatio: 1.0);
        Assert.Same(dark1, dark2);
        Assert.Equal(1, cache.Hits);

        // Switching palette invalidates cache and rebuilds runs with new palette colors
        var light = cache.GetOrBuild(row, TerminalPalette.DefaultLight, boldIsBright: false, minimumContrastRatio: 1.0);
        Assert.Equal(2, cache.Misses);
        Assert.Equal(TerminalPalette.DefaultLight.Foreground, light.Runs[0].Foreground);
        Assert.Equal(TerminalPalette.DefaultLight.Background, light.Runs[0].Background);
    }

    private sealed class RecordingTextInputMethod : TextInputMethod
    {
        public int ShowCount { get; private set; }
        public int NotifyCount { get; private set; }
        public int ResetCount { get; private set; }

        protected override void OnClientChanged(ITextInputClient? oldClient, ITextInputClient? newClient) { }
        public override void Show() => ShowCount++;
        public override void NotifyStateChanged() => NotifyCount++;
        public override void ResetComposition() => ResetCount++;
    }

    [Fact]
    public void Search_TraversesScreenOrderAndWrapsBothWays()
    {
        using var vt = new ManagedVtBackend(40, 10);
        vt.Feed("needle\r\nneedle\r\nneedle");
        vt.Search("needle");
        Assert.Equal(2, vt.CaptureFrame().Search!.SelectedIndex);
        vt.NextMatch();
        Assert.Equal(0, vt.CaptureFrame().Search!.SelectedIndex);
        vt.NextMatch();
        Assert.Equal(1, vt.CaptureFrame().Search!.SelectedIndex);
        vt.PreviousMatch();
        Assert.Equal(0, vt.CaptureFrame().Search!.SelectedIndex);
        vt.PreviousMatch();
        Assert.Equal(2, vt.CaptureFrame().Search!.SelectedIndex);
    }
}
