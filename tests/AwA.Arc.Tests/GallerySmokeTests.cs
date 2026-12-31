using AwA.Arc.AdvancedCharts;
using AwA.Arc.Blocks;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Shell;
using AwAUI;

namespace AwA.Arc.Tests;

/// <summary>
/// Headless end-to-end smoke tests verifying the ArcGallery-replicated layout:
/// Home view, /components Atlas, 280px Sidebar + Component Page + Right TOC, orthodox category hygiene,
/// full ecosystem coverage across all 40 packages, and mounting every single registered page without errors.
/// </summary>
[Collection("ArcTheme")]
public sealed class GallerySmokeTests
{
    static GallerySmokeTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Theory]
    [InlineData("Allow")]
    [InlineData("Deny")]
    public void ToolCallPlaybackSurvivesStatusUpdatesAndCanReplay(string decision)
    {
        using var host = new ArcTestHost(width: 1024f, height: 1600f);
        var section = Gallery.Demos.Components.ToolCallDemo.BuildSpec().Examples
            .Single(example => example.Title.Contains("ToolCallSimulation", StringComparison.Ordinal));
        host.Mount(section.CreatePreview(new ToastStore()));

        void Click(string label) =>
            host.Click(Assert.Single(host.FindAll(e => e.Tag == "button" && e.TextContent.Trim() == label)));

        void Advance(int milliseconds)
        {
            for (int ms = 0; ms < milliseconds; ms += 50) host.AdvanceClock(50);
        }

        Advance(3800);
        Assert.Contains("Export failed", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Click("Retry");
        Advance(1800);
        Assert.Contains("Slack needs approval", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Click(decision);
        Advance(1500);
        Assert.Contains("Turn settled", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Click("Replay simulation");
        Advance(500);
        Assert.Contains("Running Search", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Advance(3500);
        Assert.Contains("Export failed", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain(host.Diagnostics, diagnostic => diagnostic.Severity == AwAUI.UI.DiagnosticSeverity.Error);
    }

    [Fact]
    public void ExpandingSearch_ExampleStartsCollapsedAndFocusesOnlyWhenOpened()
    {
        using var host = new ArcTestHost();
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "expanding-search");
        var section = ComponentDemoRegistry.Get(entry).Examples.Single(e => e.Title == "Anchored at start");
        host.Mount(section.CreatePreview(new ToastStore()));

        Assert.Null(host.Focused);
        var trigger = Assert.Single(host.FindAllBySlot("arc-expanding-search-trigger"));
        host.Click(trigger);
        Assert.Equal("arc-expanding-search-input", host.Focused?.GetAttribute("data-slot"));
        Assert.Equal("Find a dashboard", host.Focused?.GetAttribute("aria-label"));
    }

    [Fact]
    public void GalleryControls_NonDefaultInitialValuesDoNotWriteStateDuringBuild()
    {
        using var host = new ArcTestHost();
        var chord = new ChordDiagram { DefaultActiveGroupId = "design" };
        var sankey = new SankeyFlow { IsParticlesEnabled = false };
        var mesh = new AwA.Arc.GradientMesh.GradientMesh { SelectedPointIndex = 1 };

        host.Mount(chord);
        Assert.Equal("design", chord.CurrentActiveGroupId);
        host.Mount(sankey);
        Assert.False(sankey.CurrentParticlesEnabled);
        host.Mount(mesh);
        Assert.Equal(1, mesh.CurrentSelectedIndex);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Theory]
    [InlineData("ghost-mascot")]
    [InlineData("workflow-canvas")]
    [InlineData("a2ui-surface")]
    [InlineData("video-player")]
    public void GalleryPage_InitialPropsDoNotWriteStateDuringBuild(string slug)
    {
        using var host = new ArcTestHost(width: 1380f, height: 880f);
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == slug);
        host.Mount(new GalleryPageView { Entry = entry, Toasts = new ToastStore() });
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void GalleryShell_RendersHome_ComponentsAtlas_And_ExplorerWithSidebarAndToc()
    {
        using var host = new ArcTestHost(width: 1380f, height: 880f);
        host.Mount(new GalleryShell());

        // 1. Starts on Home view (full-width aurora hero, no sidebar)
        Assert.Contains("Browse components", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Every example is live", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        using var homeBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(homeBmp, Color.White) > 5000);

        // 2. Navigate to /components Atlas via TopBar
        var componentsNav = host.FindAll(e => e.Tag == "button" && e.TextContent == "Components").First();
        host.Click(componentsNav);
        Assert.Contains("Filter components", host.Root.RootElement.TextContent + host.FindAll(e => e.Tag == "input").FirstOrDefault()?.GetAttribute("placeholder"), StringComparison.Ordinal);
        var atlas = host.FindBySlot("gallery-components-atlas");
        Assert.NotNull(atlas);
        var atlasRect = atlas!.GetBoundingClientRect();
        Assert.True(atlasRect.Width > 600f && atlasRect.Height > 300f, $"Expected Components Atlas DrawingSurface to lay out full masonry grid, got {atlasRect}.");
        using var atlasBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(atlasBmp, Color.White) > 5000);

        // 3. Click the first top-row component pill ("Button") on the Atlas DrawingSurface -> opens 280px Sidebar + PageView + Right TOC
        host.ClickAt(new Point(atlasRect.X + 36f, atlasRect.Y + 65f));
        Assert.Contains("On this page", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Implemented", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("dotnet add package AwAUI.Arc", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("API reference", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        using var pageBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(pageBmp, Color.White) > 5000);
    }

    [Fact]
    public void GalleryCatalog_HasCleanOrthodoxCategories_AndFullEcosystemCoverage()
    {
        var codes = GalleryCatalog.Categories.Select(c => c.Code).ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("Track1Inputs", codes);
        Assert.DoesNotContain("ParityTrack2", codes);

        Assert.Contains("Applications", codes);
        Assert.Contains("MediaAnd3D", codes);
        Assert.Contains("Special.Ai", codes);
        Assert.Contains("Special.Glass", codes);
        Assert.Contains("Mobile", codes);

        // uiarc.dev-style top-level sections
        var sectionCodes = GalleryCatalog.Sections.Select(s => s.Code).ToArray();
        Assert.Equal(["Components", "Blocks", "Screens", "Special"], sectionCodes);

        // Verify unique slugs across Docs and Components
        var allEntries = GalleryCatalog.Docs.Concat(GalleryCatalog.AllComponents).ToList();
        var slugs = allEntries.Select(e => e.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.Equal(allEntries.Count, slugs.Count);

        // Verify 100% coverage of Special (71 group demos + 3 standalone pages), Special.Ai (51), Blocks & Screens (154), Apps/Media (11), Mobile (6 groups / 36 controls)
        Assert.Equal(71, ComponentDemoRegistry.SpecialGroups.Values.Sum(items => items.Length));
        Assert.Equal(51, ComponentDemoRegistry.SpecialAiGroups.Values.Sum(items => items.Length));
        Assert.Equal(159, BlockCatalog.AllBlocks.Count);
        int SectionEntryCount(string code) => GalleryCatalog.Sections.Single(s => s.Code == code).Categories.Sum(c => c.Entries.Count);
        Assert.Equal(BlockCatalog.AllBlocks.Count, SectionEntryCount("Blocks") + SectionEntryCount("Screens"));
        Assert.Equal(125, SectionEntryCount("Special"));
        Assert.Equal(51, GalleryCatalog.Categories.Single(c => c.Code == "Special.Ai").Entries.Count);
        Assert.Equal(6, GalleryCatalog.Categories.Single(c => c.Code == "Applications").Entries.Count);
        Assert.Equal(5, GalleryCatalog.Categories.Single(c => c.Code == "MediaAnd3D").Entries.Count);
        Assert.Equal(6, GalleryCatalog.Categories.Single(c => c.Code == "Mobile").Entries.Count);
    }

    [Fact]
    public void GalleryCatalog_AllRegisteredPages_HaveSpecsAndMountCleanly()
    {
        var allEntries = GalleryCatalog.Docs.Concat(GalleryCatalog.AllComponents).ToList();
        Assert.True(allEntries.Count >= 200, $"Expected >= 200 gallery pages, got {allEntries.Count}");

        using var host = new ArcTestHost(width: 1280f, height: 840f);
        var toasts = new ToastStore();

        foreach (var entry in allEntries)
        {
            var spec = ComponentDemoRegistry.Get(entry);
            Assert.True(spec.Examples.Count > 0, $"Missing preview examples for {entry.Slug}");
            Assert.False(
                spec.Examples.Count == 1 && spec.ApiProps.Count == 0 && spec.Examples[0].Code.StartsWith($"// {entry.ClassName} example", StringComparison.Ordinal),
                $"Entry '{entry.Slug}' hit the generic fallback instead of a real demo spec.");

            host.Diagnostics.Clear();
            host.Mount(new GalleryPageView { Key = entry.Slug, Entry = entry, Toasts = toasts });
            Assert.Contains(entry.Title, host.Root.RootElement.TextContent, StringComparison.Ordinal);
            var errors = host.Diagnostics.Where(d => d.Severity == AwAUI.UI.DiagnosticSeverity.Error).ToList();
            Assert.True(
                errors.Count == 0,
                $"Page '{entry.Slug}' emitted diagnostic errors: {string.Join("; ", errors.Select(d => d.Message))}");
        }
    }

    [Fact]
    public void GalleryToc_ExternalUiArcLink_IsClickableAndInvokesCallbackWithUrl()
    {
        using var host = new ArcTestHost(width: 1380f, height: 880f);
        string? openedUrl = null;

        host.Mount(new GalleryToc
        {
            Sections = ["Default", "Vertical", "API reference"],
            ActiveIndex = 0,
            UiArcSlug = "resizable-panels",
            OnOpenExternal = url => openedUrl = url,
        });

        var externalLink = host.FindBySlot("toc-external-link");
        Assert.NotNull(externalLink);
        Assert.Equal("button", externalLink.Tag);
        Assert.Contains("uiarc.dev/components/resizable-panels", externalLink.TextContent, StringComparison.Ordinal);

        host.Click(externalLink);
        Assert.Equal("https://uiarc.dev/components/resizable-panels", openedUrl);
    }

    [Fact]
    public void GalleryPage_GenerationStats_RunsThroughAllSimulatedRunsWithoutHanging()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "generation-stats");
        using var host = new ArcTestHost(width: 1440f, height: 900f);
        var toasts = new ToastStore();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        host.Mount(new GalleryPageView { Key = entry.Slug, Entry = entry, Toasts = toasts });

        for (int i = 0; i < 1800; i++) // ~28.8 seconds of simulation across all 4 runs (including error + retry)
        {
            host.AdvanceClock(16);
            if (sw.ElapsedMilliseconds > 5_000)
            {
                Assert.Fail($"GenerationStats page exceeded 5s budget at tick {i} ({sw.ElapsedMilliseconds}ms).");
            }
        }

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        var errors = host.Diagnostics.Where(d => d.Severity == AwAUI.UI.DiagnosticSeverity.Error).ToList();
        Assert.Empty(errors);
    }
}
