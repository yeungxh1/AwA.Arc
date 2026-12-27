using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests;

/// <summary>
/// Regression tests for upstream AwA.Arc Special AI issues #67, #69, and #70.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class UpstreamSpecialIssueRegressionTests
{
    // ---- Issue #67: StarterPrompts app badge preserves AccentSubtle.A ----

    [Fact]
    public void Issue67_StarterPrompts_AppBadge_PreservesAccentSubtleAlpha_SoIconStandsOut()
    {
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Off });
        var tokens = ArcThemeManager.Tokens;
        var scaled = ArcSpecialAiParts.ScaleAlpha(tokens.AccentSubtle, 1.0f);
        Assert.Equal(tokens.AccentSubtle.A, scaled.A, 4);
        Assert.True(scaled.A < 0.5f, $"Expected translucent AccentSubtle alpha, got {scaled.A}");

        using var host = new SpecialTestHost(width: 520f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Off });
        host.Mount(new Div
        {
            Class = "p-4 bg-background",
            Children =
            [
                new StarterPrompts
                {
                    Greeting = "Ask AI Studio",
                    Categories = [new StarterPromptCategory("build", "Build", ArcIcons.Sparkles)],
                    Prompts =
                    [
                        new StarterPrompt(
                            "guided",
                            "build",
                            "Guided build",
                            "Build a workflow step by step.",
                            "Interactive step-by-step workflow authoring",
                            App: new StarterPromptApp("Builder", ArcIcons.Sparkles)),
                    ],
                    VisibleCount = 1,
                    ShowsComposer = false,
                },
            ],
        });

        var cardBtn = host.FindBySlot("arc-starter-prompts-card")!;
        using var bmp = host.RenderBitmap(tokens.Background);

        // Badge is 26x26 at inner top-left (CardPadding = 16px inside card)
        var cardRect = cardBtn.BoundingRect;
        int bx = Math.Clamp((int)(cardRect.X + 16 + 2), 0, bmp.Width - 1);
        int by = Math.Clamp((int)(cardRect.Y + 16 + 2), 0, bmp.Height - 1);
        var badgeCorner = bmp.GetPixel(bx, by);

        // Badge corner must be subtle tinted (light, close to surface), NOT solid saturated Accent!
        float distToAccent = MathF.Abs(badgeCorner.R - tokens.Accent.R)
            + MathF.Abs(badgeCorner.G - tokens.Accent.G)
            + MathF.Abs(badgeCorner.B - tokens.Accent.B);
        Assert.True(distToAccent > 0.25f, $"Badge background collapsed to solid Accent color ({badgeCorner} vs {tokens.Accent})");

        // Inside the 26x26 badge, glyph pixels must contrast sharply with the subtle badge fill
        int contrastingGlyphPixels = 0;
        for (int y = by; y < Math.Min(bmp.Height, by + 22); y++)
        {
            for (int x = bx; x < Math.Min(bmp.Width, bx + 22); x++)
            {
                var px = bmp.GetPixel(x, y);
                float d = MathF.Abs(px.R - badgeCorner.R) + MathF.Abs(px.G - badgeCorner.G) + MathF.Abs(px.B - badgeCorner.B);
                if (d > 0.20f) contrastingGlyphPixels++;
            }
        }
        Assert.True(contrastingGlyphPixels >= 10, $"Expected visible Accent glyph pixels inside app badge, got {contrastingGlyphPixels}");
    }

    // ---- Issue #69: CSS-adjustable typography/icons + ToolCallGroup HeaderMarkMode, ToolMark dedup, and Retry visibility ----

    [Fact]
    public void Issue69_ToolCall_ToolCallGroup_And_ReasoningBlock_RespectExternalCssTypographyAndIcons()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Off });
        host.Pipeline.AddStyleSheet("""
            [data-slot="arc-tool-call"] {
                font-size: 12px;
                --arc-tool-call-title-size: 12px;
                --arc-tool-call-title-line-height: 16px;
                --arc-tool-call-icon-size: 12px;
                --arc-tool-call-chevron-size: 12px;
            }
            [data-slot="arc-tool-call-group"] {
                --arc-tool-call-title-size: 12px;
                --arc-tool-call-title-line-height: 16px;
                --arc-tool-call-head-height: 32px;
                --arc-tool-call-icon-size: 12px;
            }
            [data-slot="arc-reasoning-block"] {
                --arc-reasoning-label-size: 12px;
                --arc-reasoning-label-line-height: 16px;
                --arc-reasoning-mark-size: 14px;
                --arc-reasoning-chevron-size: 12px;
                --arc-reasoning-head-height: 34px;
            }
            """);

        var item = new ToolCallItem("1", "Search", "Read README.md", ToolCallStatus.Success, [], DurationMs: 420);
        host.Mount(new Div
        {
            Class = "flex flex-col gap-3 p-4",
            Children =
            [
                new ToolCall { Item = item },
                new ToolCallGroup { Items = [item], IsExpanded = false },
                new ReasoningBlock
                {
                    Status = ReasoningStatus.Done,
                    Reasoning = "**Plan**\n\nCheck CSS metrics.",
                    IsExpanded = false,
                },
            ],
        });

        // ToolCall icon & title sizes shrink according to external CSS
        var tcStatus = host.FindBySlot("arc-tool-call-status")!;
        var tcChevron = host.FindBySlot("arc-tool-call-chevron")!;
        var tcTitle = host.FindBySlot("arc-tool-call-title")!;
        Assert.Equal(12f, tcStatus.BoundingRect.Width, 0.5f);
        Assert.Equal(12f, tcChevron.BoundingRect.Width, 0.5f);
        Assert.True(tcTitle.BoundingRect.Height < 18.5f, $"Expected compact ToolCall title height < 18.5px, got {tcTitle.BoundingRect.Height:F2}px");

        // ToolCallGroup header height, label line-height, and chevron shrink according to external CSS
        var grpHeader = host.FindBySlot("arc-tool-call-group-header")!;
        var grpLabel = host.FindBySlot("arc-tool-call-group-label")!;
        var grpChevron = host.FindBySlot("arc-tool-call-group-chevron")!;
        Assert.Equal(32f, grpHeader.BoundingRect.Height, 0.5f);
        Assert.Equal(16f, grpLabel.BoundingRect.Height, 0.5f);
        Assert.Equal(12f, grpChevron.BoundingRect.Width, 0.5f);

        // ReasoningBlock head height, label, mark, and chevron shrink according to external CSS
        var rbHead = host.FindBySlot("arc-reasoning-block-head")!;
        var rbLabel = host.FindBySlot("arc-reasoning-block-label")!;
        var rbMark = host.FindBySlot("arc-reasoning-block-mark")!;
        var rbChevron = host.FindBySlot("arc-reasoning-block-chevron")!;
        Assert.Equal(34f, rbHead.BoundingRect.Height, 0.5f);
        Assert.Equal(16f, rbLabel.BoundingRect.Height, 0.5f);
        Assert.Equal(14f, rbMark.BoundingRect.Width, 0.5f);
        Assert.Equal(12f, rbChevron.BoundingRect.Width, 0.5f);
    }

    [Fact]
    public void Issue69_ToolCallGroup_DedupesIdenticalToolMarks_SupportsHeaderMarkModes_AndHidesDeadRetry()
    {
        // 1. Default Stack mode deduplicates distinct ToolNames that share the same ToolMark icon
        var sharedSearchItems = new[]
        {
            new ToolCallItem("1", "studio_search_catalog", "Search catalog", ToolCallStatus.Success, []) { ToolMark = ArcIcons.Search },
            new ToolCallItem("2", "studio_search_components", "Search components", ToolCallStatus.Success, []) { ToolMark = ArcIcons.Search },
            new ToolCallItem("3", "studio_search_samples", "Search samples", ToolCallStatus.Success, []) { ToolMark = ArcIcons.Search },
            new ToolCallItem("4", "studio_read_file", "Read file", ToolCallStatus.Error, [], Message: "Not found") { ToolMark = ArcIcons.FileText },
        };

        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ToolCallGroup? stackGroup = null;
        ToolCallGroup? singleGroup = null;
        ToolCallGroup? noneGroup = null;
        ToolCallGroup? retryableGroup = null;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-3 p-4",
            Children =
            [
                new ToolCallGroup { Items = sharedSearchItems, IsExpanded = true, OnReady = g => stackGroup = g },
                new ToolCallGroup { Items = sharedSearchItems, HeaderMarkMode = ToolCallGroupHeaderMarkMode.Single, HeaderMark = ArcIcons.Wrench, IsExpanded = false, OnReady = g => singleGroup = g },
                new ToolCallGroup { Items = sharedSearchItems, HeaderMarkMode = ToolCallGroupHeaderMarkMode.None, IsExpanded = false, OnReady = g => noneGroup = g },
                new ToolCallGroup { Items = sharedSearchItems, IsExpanded = true, OnRetry = _ => { }, OnReady = g => retryableGroup = g },
            ],
        });

        // 3 search tools sharing ArcIcons.Search + 1 FileText tool -> only 2 discs (not 4!)
        Assert.Equal(2, stackGroup!.MarkStackEngine.Keys.Count);

        // Single mode renders single 16x16 mark; None mode keeps the stack surface mounted but hidden
        var stacks = host.FindAllBySlot("arc-tool-call-group-stack");
        Assert.Equal(4, stacks.Count); // stackGroup, singleGroup, noneGroup (hidden), retryableGroup
        Assert.Equal("single", stacks[1].GetAttribute("data-mark-mode"));
        Assert.Equal(16f, stacks[1].BoundingRect.Width, 0.5f);
        Assert.Equal("none", stacks[2].GetAttribute("data-mark-mode"));
        Assert.Contains("hidden", stacks[2].GetAttribute("class") ?? "", StringComparison.Ordinal);
        Assert.NotNull(singleGroup);
        Assert.NotNull(noneGroup);
        Assert.NotNull(retryableGroup);

        // Non-simulation ToolCallGroup with OnRetry == null hides dead Retry button; with OnRetry != null shows it
        var retryButtons = host.FindAllBySlot("arc-tool-call-retry");
        Assert.Single(retryButtons);
    }

    // ---- Issue #70: SourceCards preview glide produces zero PartialRaster shadow smear ----

    [Fact]
    public void Issue70_SourceCards_PreviewGlide_HasZeroPartialRasterShadowSmear()
    {
        ArcControls.Register();
        ArcTheme.Register();
        AwA.Arc.Special.ArcSpecialControls.Register();
        AwA.Arc.Special.Ai.ArcSpecialAiControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Full });

        static (UIHost Host, HeadlessWindow Window, HeadlessPlatform Platform, ManualUIClock Clock, SourceCards Cards) CreateScene(bool partialRaster)
        {
            var platform = new HeadlessPlatform { DefaultScale = 1 };
            var window = (HeadlessWindow)platform.CreateWindow(new WindowOptions { Size = new Size(640, 320) });
            var clock = new ManualUIClock();
            var host = new UIHost(window, new SoftwareRenderBackend(), new TestTextEngine(), platform.Dispatcher);
            host.Root.Clock = clock;
            host.Pipeline.IncludeAppStyleSheets = true;
            host.Pipeline.IncrementalPaint = partialRaster;
            host.PartialRaster = partialRaster;
            ArcTheme.Attach(host.Root);

            SourceCards? mounted = null;
            var sources = new[]
            {
                new SourceCardsSource("First documentation source", "https://docs.example.com/one", "Docs One", "Summary for source one with shadow."),
                new SourceCardsSource("Second documentation source", "https://docs.example.com/two", "Docs Two", "Summary for source two with shadow."),
                new SourceCardsSource("Third documentation source", "https://docs.example.com/three", "Docs Three", "Summary for source three with shadow."),
            };

            host.Mount(new Div
            {
                Class = "p-6 bg-background flex flex-col justify-end",
                Style = "width: 640px; height: 320px;",
                Children =
                [
                    new SourceCards
                    {
                        Sources = sources,
                        Max = 3,
                        MotionLevelOverride = ArcMotionLevel.Full,
                        OnReady = c => mounted = c,
                    },
                ],
            });
            platform.RunFrame();
            Assert.NotNull(mounted);
            return (host, window, platform, clock, mounted!);
        }

        var (incHost, incWin, incPlat, incClock, incCards) = CreateScene(partialRaster: true);
        var (refHost, refWin, refPlat, refClock, refCards) = CreateScene(partialRaster: false);

        // Open preview on card 1
        incCards.ShowPreviewForSource(1);
        refCards.ShowPreviewForSource(1);
        for (int i = 0; i < 10; i++)
        {
            incClock.Advance(TimeSpan.FromMilliseconds(16));
            refClock.Advance(TimeSpan.FromMilliseconds(16));
            incPlat.RunFrame();
            refPlat.RunFrame();
        }

        // Switch to card 2 and glide across frames under PartialRaster = true -> must match full raster byte-for-byte!
        incCards.ShowPreviewForSource(2);
        refCards.ShowPreviewForSource(2);
        for (int i = 0; i < 25; i++)
        {
            incClock.Advance(TimeSpan.FromMilliseconds(16));
            refClock.Advance(TimeSpan.FromMilliseconds(16));
            incPlat.RunFrame();
            refPlat.RunFrame();
            Assert.True(
                incWin.Framebuffer!.ToRgbaUnpremultiplied().AsSpan()
                    .SequenceEqual(refWin.Framebuffer!.ToRgbaUnpremultiplied()),
                $"Shadow smear detected on preview glide frame {i}");
        }

        // Hide preview and verify zero residual shadow
        incCards.HidePreview(immediately: true);
        refCards.HidePreview(immediately: true);
        incClock.Advance(TimeSpan.FromMilliseconds(16));
        refClock.Advance(TimeSpan.FromMilliseconds(16));
        incPlat.RunFrame();
        refPlat.RunFrame();
        Assert.True(
            incWin.Framebuffer!.ToRgbaUnpremultiplied().AsSpan()
                .SequenceEqual(refWin.Framebuffer!.ToRgbaUnpremultiplied()),
            "Shadow residue remained after hiding preview");

        incHost.Dispose();
        refHost.Dispose();
    }
}
