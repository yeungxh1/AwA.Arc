using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance tests for <see cref="ImageGeneration"/>, <see cref="ImageGenerationMosaic"/>,
/// <see cref="ImageGenerationSimulation"/>, <see cref="ImageGenerationArtwork"/>, <see cref="ImageGenerationLabels"/>,
/// and <see cref="ImageGenerationGridEngine"/> against official <c>TKCode.Arc.Special.Ai</c>:
/// 5-level true-average pixel mosaic math, center-first coarse fade-in, grid capping, download filename slugging,
/// collapsing model chips, aspect-ratio shape chips, suggestions overlay, stop/retry/vary/upscale-sweep/close/download
/// workflows, Light &amp; Dark OKLCH rendering, Full/Reduced/Off motion compliance, 0 per-frame DOM rebuilds across
/// 120+ generation frames and 90+ upscale sweep frames, and zero idle timers when settled, paused, or unmounted.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ImageGenerationFidelityTests
{
    private static (SpecialTestHost Host, ImageGeneration Card) MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 820f,
        Action<ImageGeneration>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ImageGeneration? mounted = null;
        var card = new ImageGeneration
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-6 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    [Fact]
    public void Filmstrip_ProgressiveSelection_FailedTileRetry_UpscaleAndSave()
    {
        using var source = new Bitmap(new PixelSize(96, 96));
        source.Clear(Color.White);
        var (host, card) = MountCard(width: 647, setup: c =>
        {
            c.Layout = ImageGenerationLayout.Filmstrip;
            c.AutoGenerate = true;
            c.Simulation = new ImageGenerationSimulation
            {
                Prompt = "Mediterranean summer on 35mm film",
                Pictures = [new() { Image = source, AltText = "Open water" }],
                FailIndex = 2,
            };
            c.AspectRatios = [ImageGenerationAspect.FromSize("4:5", "4:5", 96, 120)];
        });
        using (host)
        {
            Assert.NotNull(host.FindBySlot("arc-image-generation-frame"));
            int builds = card.BuildCount;
            host.AdvanceClock(3000);
            Assert.True(card.IsGenerating);
            Assert.Equal(builds, card.BuildCount);
            using var progress = host.RenderBitmap(Color.White);
            host.AdvanceClock(1900);
            Assert.True(card.IsGenerating);
            Assert.Equal(0, card.SelectedIndex);
            Assert.Equal(426122, card.SelectedImage?.Seed);
            Assert.Equal(TimeSpan.FromSeconds(4.7), card.SelectedImage?.Duration);
            host.AdvanceClock(1300);
            Assert.False(card.IsGenerating);
            Assert.Equal(ImageGenerationTileState.Failed, card.GridEngine.Tiles[2].State);
            card.SelectTile(1);
            var second = card.SelectedImage;
            Assert.Equal(434041, second?.Seed);
            Assert.Equal("Open water", second?.Description);
            card.RetryTile(2);
            host.AdvanceClock(6000);
            Assert.Same(second, card.SelectedImage);
            Assert.Equal(ImageGenerationTileState.Done, card.GridEngine.Tiles[2].State);
            card.Upscale();
            Assert.True(card.IsUpscaling);
            Assert.False(card.IsExpanded);
            host.AdvanceClock(2400);
            Assert.True(card.SelectedImage?.IsUpscaled);
            using var output = card.SelectedImage?.RenderOutput();
            Assert.Equal(192, output?.Width);
            Assert.Equal(240, output?.Height);
            card.SaveAsync = _ => Task.FromResult(false);
            card.Download();
            Assert.False(card.IsSaved);
            card.SaveAsync = _ => Task.FromResult(true);
            card.Download();
            Assert.True(card.IsSaved);
            host.AdvanceClock(1800);
            Assert.False(card.IsSaved);
            Assert.False(card.IsLoopActive);
            card.Vary();
            host.AdvanceClock(6200);
            Assert.Equal(457798, card.SelectedImage?.Seed);
            Assert.Same(second?.Source, card.GridEngine.Tiles[0].Request?.VariationOf?.Source);
        }
    }

    // ---- 1. Pure algorithm 1:1 parity tests (matching TKCode.Arc.Special.Tests/ImageGenerationTests.cs) ----

    [Fact]
    public void Mosaic_Phases_Step_Through_Five_Levels_Then_The_Image()
    {
        Assert.Equal((0, 0.0), ImageGenerationMosaic.Phase(0.0));
        Assert.Equal(0, ImageGenerationMosaic.Phase(0.09).Stage);
        Assert.Equal(1, ImageGenerationMosaic.Phase(0.18).Stage);
        Assert.Equal(3, ImageGenerationMosaic.Phase(0.50).Stage);
        Assert.Equal(5, ImageGenerationMosaic.Phase(0.83).Stage);
        Assert.Equal((5, 1.0), ImageGenerationMosaic.Phase(1.0));
        Assert.Equal((0, 0.0), ImageGenerationMosaic.Phase(double.NaN));
        Assert.Equal((5, 1.0), ImageGenerationMosaic.Phase(2.0));
    }

    [Fact]
    public void Mosaic_Levels_Are_True_Averages_That_Halve()
    {
        // 64 x 64 BGRA: left half red (R=255, B=0), right half blue (B=255, R=0)
        const int size = 64;
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int i = (y * size + x) * 4;
                pixels[i] = (byte)(x < size / 2 ? 0 : 255);     // B
                pixels[i + 2] = (byte)(x < size / 2 ? 255 : 0); // R
                pixels[i + 3] = 255;                             // A
            }
        }

        var mosaic = ImageGenerationMosaic.Build(pixels, size, size, aspect: 1.0, seed: 7);
        Assert.Equal(
            [(4, 4), (8, 8), (16, 16), (32, 32), (64, 64)],
            mosaic.Levels.Select(l => (l.Columns, l.Rows)).ToArray());

        var coarse = mosaic.Levels[0];
        Assert.Equal(255, (coarse.Colors[0] >> 16) & 0xFF); // left col is red
        Assert.Equal(0, coarse.Colors[0] & 0xFF);
        Assert.Equal(255, coarse.Colors[3] & 0xFF);         // right col is blue
        Assert.Equal(0, (coarse.Colors[3] >> 16) & 0xFF);

        // 16:9 shape keeps block rows aligned: 4x2 doubling to 64x32, cropped to center
        var wide = ImageGenerationMosaic.Build(pixels, size, size, aspect: 9.0 / 16.0, seed: 7);
        Assert.Equal(
            [(4, 2), (8, 4), (16, 8), (32, 16), (64, 32)],
            wide.Levels.Select(l => (l.Columns, l.Rows)).ToArray());
        Assert.Equal(36, wide.Crop.Height);
        Assert.Equal(14, wide.Crop.Y);
    }

    [Fact]
    public void Coarse_Blocks_Fade_In_From_The_Centre()
    {
        int[] rank = ImageGenerationMosaic.Rank(4, 4, 3);
        Assert.Equal(Enumerable.Range(0, 16).ToArray(), rank.OrderBy(r => r).ToArray());

        int centreMax = new[] { 5, 6, 9, 10 }.Max(i => rank[i]);
        int cornersMin = new[] { 0, 3, 12, 15 }.Min(i => rank[i]);
        Assert.True(centreMax < cornersMin, $"Expected center blocks (max {centreMax}) before corners (min {cornersMin}).");
        Assert.Equal(rank, ImageGenerationMosaic.Rank(4, 4, 3));
    }

    [Fact]
    public void Grid_Keeps_Its_Shape_And_Caps_Its_Height()
    {
        Assert.Equal(new Size(420f, 420f), ImageGenerationGridEngine.GridSize(608, 1.0, 8, 420));
        Assert.Equal(new Size(300f, 300f), ImageGenerationGridEngine.GridSize(300, 1.0, 8, 420));

        Size wide = ImageGenerationGridEngine.GridSize(608, 9.0 / 16.0, 8, 420);
        Assert.Equal(608f, wide.Width, precision: 2);
        Assert.Equal((float)(300.0 * 9.0 / 16.0 * 2.0 + 8.0), wide.Height, precision: 2);
    }

    [Fact]
    public void FileName_Comes_From_Prompt_Number_And_Size()
    {
        Assert.Equal(
            "a-quiet-mountain-lake-at-golden-2-1024x1024.png",
            ImageGeneration.FileName("A quiet mountain lake at golden hour, mist", 2, 1024, 1024));
        Assert.Equal(
            "neon-city-1-1344x756.png",
            ImageGeneration.FileName("  Neon!! city  ", 1, 1344, 756));
        Assert.Equal(
            "image-4-10x20.png",
            ImageGeneration.FileName("", 4, 10, 20));
    }

    [Fact]
    public void Simulation_PaintSize_Curve_Seed_And_ArtworkPainter_AreDeterministic()
    {
        Assert.Equal((320, 180), ImageGenerationSimulation.PaintSize(1344, 756, 320));
        Assert.Equal((256, 320), ImageGenerationSimulation.PaintSize(896, 1120, 320));

        double last = 0.0;
        for (double t = 0.0; t <= 1.0; t += 0.01)
        {
            double p = ImageGenerationSimulation.Curve(t, 1234);
            Assert.InRange(p, 0.0, 0.99);
            last = p;
        }
        Assert.True(last > 0.9);

        var model = ImageGenerationSimulation.DefaultModels[0];
        var aspect = ImageGenerationAspect.FromSize("1:1", "1:1", 1024, 1024);
        uint seed0 = ImageGenerationSimulation.Seed(new ImageGenerationRequest { Prompt = "x", Model = model, Aspect = aspect, Index = 0 });
        uint seed1 = ImageGenerationSimulation.Seed(new ImageGenerationRequest { Prompt = "x", Model = model, Aspect = aspect, Index = 1 });
        Assert.NotEqual(seed0, seed1);

        byte[] p1 = ImageGenerationArtwork.Paint("A quiet mountain lake", seed0, 64, 48);
        byte[] p2 = ImageGenerationArtwork.Paint("A quiet mountain lake", seed0, 64, 48);
        byte[] p3 = ImageGenerationArtwork.Paint("A neon city street after rain", seed1, 64, 48);
        Assert.Equal(64 * 48 * 4, p1.Length);
        Assert.Equal(p1, p2);
        Assert.NotEqual(p1, p3);
    }

    // ---- 2. Backward compatibility & interactive studio workflow ----

    [Fact]
    public void BackwardCompatible_PublicApi_Records_And_Slots_WorkCleanly()
    {
        var customModels = new ImageGenerationModel[]
        {
            new("m1", "Alpha", "Fast"),
            new("m2", "Beta", "Crisp"),
        };
        var customAspects = new ImageGenerationAspect[]
        {
            new("16:9", "16:9", 16f / 9f),
            new("1:1", "1:1", 1f),
        };
        var customSuggestions = new[] { "Minimalist vase", "Neon city" };

        ImageGenerationImage? generated = null;
        ImageGenerationImage? selected = null;
        ImageGenerationImage? downloaded = null;
        ImageGenerationDownloadEventArgs? downloadArgs = null;

        var (host, card) = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Prompt = "Minimalist ceramic vase";
            c.Placeholder = "Enter prompt...";
            c.Models = customModels;
            c.AspectRatios = customAspects;
            c.Suggestions = customSuggestions;
            c.AutoGenerate = true;
            c.OnGenerated = img => generated = img;
            c.OnSelectionChanged = img => selected = img;
            c.OnDownloadRequested = img => downloaded = img;
            c.OnDownload = args => downloadArgs = args;
        });

        using (host)
        {
            Assert.NotNull(host.FindBySlot("arc-image-generation"));
            Assert.NotNull(host.FindBySlot("arc-image-generation-prompt"));
            Assert.NotNull(host.FindBySlot("arc-image-generation-generate"));
            Assert.NotNull(host.FindBySlot("arc-image-generation-canvas"));
            Assert.NotNull(host.FindBySlot("arc-image-generation-upscale"));
            Assert.NotNull(host.FindBySlot("arc-image-generation-vary"));
            Assert.NotNull(host.FindBySlot("arc-image-generation-download"));

            Assert.True(card.IsGenerating);
            Assert.Equal("m1", card.EffectiveModel.Id);
            Assert.Equal("16:9", card.EffectiveAspect.Id);
            Assert.Equal("Enter prompt...", card.Placeholder);

            // Advance through full simulated generation (~3.2s)
            host.AdvanceClock(3500);

            Assert.False(card.IsGenerating);
            Assert.NotNull(generated);
            Assert.Equal(0, card.SelectedIndex); // Auto-batch selects Image 1 when untouched
            Assert.NotNull(selected);
            Assert.Equal(generated!.Id, selected!.Id);
            Assert.Equal("Alpha", generated.ModelName);
            Assert.Equal("16:9", generated.AspectLabel);

            // Click Download -> fires both legacy OnDownloadRequested and rich OnDownload + flashes "Saved"
            host.Click(host.FindBySlot("arc-image-generation-download")!);
            Assert.NotNull(downloaded);
            Assert.NotNull(downloadArgs);
            Assert.Equal("minimalist-ceramic-vase-1-1344x756.png", downloadArgs!.FileName);
            Assert.True(card.IsSaved);

            // After SavedDuration (1.6s), reverts back to Download and stops loop
            host.AdvanceClock(1800);
            Assert.False(card.IsSaved);
            Assert.False(card.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void CollapsingModelChips_AspectChips_And_SuggestionsOverlay_MatchOfficialBehavior()
    {
        string? pickedModel = null;
        string? pickedAspect = null;
        var (host, card) = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.AutoGenerate = false;
            c.OnModelChanged = id => pickedModel = id;
            c.OnAspectChanged = id => pickedAspect = id;
        });

        using (host)
        {
            // Empty state: suggestions visible, status reads Empty, zero active timers
            Assert.False(card.IsGenerating);
            Assert.False(card.IsLoopActive);
            Assert.NotNull(host.FindBySlot("arc-image-generation-suggestions"));
            Assert.Equal(ImageGenerationLabels.Default.Empty, card.StatusText);

            // Model chips: 3 chips, only the selected one shows its name text
            var modelChips = host.FindAllBySlot("arc-image-generation-model");
            Assert.Equal(3, modelChips.Count);
            Assert.Contains("Flux 1.1 Pro", modelChips[0].TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("GPT Image 1", modelChips[1].TextContent, StringComparison.Ordinal);

            // Click second model chip -> expands GPT Image 1 and collapses Flux 1.1 Pro
            host.Click(modelChips[1]);
            Assert.Equal("gpt-image", pickedModel);
            modelChips = host.FindAllBySlot("arc-image-generation-model");
            Assert.DoesNotContain("Flux 1.1 Pro", modelChips[0].TextContent, StringComparison.Ordinal);
            Assert.Contains("GPT Image 1", modelChips[1].TextContent, StringComparison.Ordinal);

            // Keyboard arrow right moves selection to 3rd chip (Imagen 4)
            host.KeyDown(modelChips[1], PhysicalKey.ArrowRight);
            Assert.Equal("imagen-4", card.EffectiveModel.Id);

            // Click aspect chip 16:9 before first batch -> empty grid ratio animates toward 9/16
            var aspectChips = host.FindAllBySlot("arc-image-generation-aspect");
            Assert.Equal(3, aspectChips.Count);
            host.Click(aspectChips[2]);
            Assert.Equal("16:9", pickedAspect);
            host.AdvanceClock(500);
            Assert.Equal(756.0 / 1344.0, card.GridEngine.Ratio, precision: 2);

            // Click a starter suggestion -> populates prompt, hides suggestions overlay, starts 4-tile batch
            var suggestions = host.FindAllBySlot("arc-image-generation-suggestion");
            Assert.Equal(3, suggestions.Count);
            host.Click(suggestions[1]);
            Assert.True(card.IsGenerating);
            Assert.Null(host.FindBySlot("arc-image-generation-suggestions"));
            Assert.Contains("neon city", card.CurrentPrompt, StringComparison.OrdinalIgnoreCase);

            // Changing aspect during batch keeps the batch's aspect until next Generate()
            host.Click(host.FindAllBySlot("arc-image-generation-aspect")[0]); // 1:1
            Assert.Equal("1:1", card.EffectiveAspect.Id);
            Assert.Equal(756.0 / 1344.0, card.GridEngine.Ratio, precision: 2);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Stop_Retry_Select_UpscaleExpandSweep_Close_And_Vary_WorkEndToEnd()
    {
        var (host, card) = MountCard(ArcMotionLevel.Full, setup: c => c.AutoGenerate = true);

        using (host)
        {
            Assert.True(card.IsGenerating);
            host.AdvanceClock(400);

            // Press Stop -> halts all running tiles
            host.Click(host.FindBySlot("arc-image-generation-generate")!);
            Assert.False(card.IsGenerating);
            Assert.All(card.GridEngine.Tiles, t => Assert.Equal(ImageGenerationTileState.Stopped, t.State));
            Assert.Contains("Stopped", card.StatusText, StringComparison.Ordinal);

            // Retry tile 0 -> only tile 0 runs and completes
            card.RetryTile(0);
            Assert.True(card.IsGenerating);
            Assert.Equal(ImageGenerationTileState.Running, card.GridEngine.Tiles[0].State);
            Assert.Equal(ImageGenerationTileState.Stopped, card.GridEngine.Tiles[1].State);
            host.AdvanceClock(3400);
            Assert.False(card.IsGenerating);
            Assert.Equal(ImageGenerationTileState.Done, card.GridEngine.Tiles[0].State);

            // Generate a full batch and settle
            card.Generate();
            host.AdvanceClock(3500);
            Assert.All(card.GridEngine.Tiles, t => Assert.Equal(ImageGenerationTileState.Done, t.State));

            // Select tile 2 -> footer shows Image 3 · 1024 × 1024
            card.SelectTile(2);
            host.Frame();
            Assert.Equal(2, card.SelectedIndex);
            Assert.Equal("Image 3 · 1024 × 1024", card.StatusText);

            // Click Upscale -> expands tile 2, runs 1.9s sweep, upgrades to 2048 × 2048
            host.Click(host.FindBySlot("arc-image-generation-upscale")!);
            Assert.True(card.IsExpanded);
            Assert.True(card.IsUpscaling);
            Assert.NotNull(host.FindBySlot("arc-image-generation-close"));
            Assert.Equal("Upscaling image 3", card.StatusText);

            host.AdvanceClock(700);
            Assert.True(card.GridEngine.ExpandProgress > 0.8);
            Assert.True(card.GridEngine.Tiles[2].SweepShown > 0.1);

            host.AdvanceClock(1800);
            Assert.False(card.IsUpscaling);
            Assert.True(card.SelectedImage!.IsUpscaled);
            Assert.Equal(2048, card.SelectedImage.Width);
            Assert.Equal(2048, card.SelectedImage.Height);
            Assert.Equal("Image 3 upscaled to 2048 × 2048", card.StatusText);

            // Press Close button -> collapses back to 2x2 grid
            host.Click(host.FindBySlot("arc-image-generation-close")!);
            Assert.False(card.IsExpanded);
            host.AdvanceClock(500);
            Assert.Equal(-1, card.GridEngine.ExpandedIndex);

            // Click Vary -> launches new 4-tile batch with VariationOf set
            host.Click(host.FindBySlot("arc-image-generation-vary")!);
            Assert.True(card.IsGenerating);
            Assert.NotNull(card.GridEngine.Tiles[0].Request?.VariationOf);
            host.AdvanceClock(3500);
            Assert.False(card.IsGenerating);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 3. EXTREME PERFORMANCE: 0 per-frame DOM rebuilds & 0 idle timers ----

    [Fact]
    public void ExtremePerf_ZeroPerFrameDomRebuilds_Across120GenerationFrames_And90UpscaleFrames()
    {
        var (host, card) = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Prompt = "Architectural concrete courtyard with geometric sunlight";
            c.AutoGenerate = true;
        });

        using (host)
        {
            Assert.True(card.IsGenerating);
            Assert.True(card.IsLoopActive);

            // Record BuildCount right after batch starts
            int buildsDuringGen = card.BuildCount;
            double prevShown = card.GridEngine.Tiles[0].Shown;

            // Advance 120 frames (120 * 16 ms = 1920 ms, spanning stages 0 -> 1 -> 2 -> 3 -> 4 -> 5!)
            for (int frame = 0; frame < 120; frame++)
            {
                host.AdvanceClock(16);
            }

            // Strictly ZERO DOM rebuilds across all 120 generation frames!
            Assert.Equal(buildsDuringGen, card.BuildCount);
            Assert.True(card.GridEngine.Tiles[0].Shown > prevShown + 0.5, "Expected mosaic progress to advance smoothly.");

            // Render mid-generation frame (mosaic + diagonal shimmer + progress pill) to verify clean rasterization
            using (var midBmp = host.RenderBitmap(Color.White))
            {
                Assert.True(SpecialTestHost.CountNonColorPixels(midBmp, Color.White) > 10_000);
            }

            // Finish batch & settle completely -> zero active timers!
            host.AdvanceClock(1600);
            Assert.False(card.IsGenerating);
            Assert.False(card.IsLoopActive);

            // Start 2x upscale sweep on tile 0 and flush the single discrete DOM update (button state + close button)
            card.SelectTile(0);
            card.Upscale();
            host.Frame();
            Assert.True(card.IsUpscaling);
            Assert.True(card.IsExpanded);

            int buildsDuringUpscale = card.BuildCount;

            // Advance 90 frames (90 * 16 ms = 1440 ms, spanning expand spring + left-to-right crispness sweep!)
            for (int frame = 0; frame < 90; frame++)
            {
                host.AdvanceClock(16);
            }

            // Strictly ZERO DOM rebuilds across all 90 upscale sweep frames!
            Assert.Equal(buildsDuringUpscale, card.BuildCount);
            Assert.True(card.GridEngine.Tiles[0].SweepShown > 0.5);

            // Finish upscale + sweep + pill fade & settle -> zero active timers!
            host.AdvanceClock(1500);
            Assert.False(card.IsUpscaling);
            Assert.False(card.IsLoopActive);

            // Collapse and verify 0 DOM rebuilds across pointer hover across all 4 tiles!
            card.Close();
            host.AdvanceClock(500);
            int buildsBeforeHover = card.BuildCount;
            var canvasEl = host.FindBySlot("arc-image-generation-canvas")!;
            var canvasRect = canvasEl.GetBoundingClientRect();
            for (int tile = 0; tile < 4; tile++)
            {
                var tileRect = card.GridEngine.GetTileRect(tile);
                var pt = new Point(canvasRect.X + tileRect.Center.X, canvasRect.Y + tileRect.Center.Y);
                host.MoveTo(pt);
                host.AdvanceClock(160);
            }
            Assert.Equal(buildsBeforeHover, card.BuildCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void MotionCompliance_Full_Reduced_Off_And_PauseUnmountTimerTeardown()
    {
        // Reduced: mosaic resolves cleanly, shimmer suppressed, expand jumps instantaneously
        {
            var (host, card) = MountCard(ArcMotionLevel.Reduced, setup: c => c.AutoGenerate = true);
            using (host)
            {
                host.AdvanceClock(600);
                Assert.Equal(0.0, card.GridEngine.Tiles[0].ShimmerPhase); // never advances in Reduced
                host.AdvanceClock(3000);
                Assert.False(card.IsGenerating);
                card.SelectTile(0);
                card.Upscale();
                Assert.Equal(1.0, card.GridEngine.ExpandProgress); // instant expand in Reduced
                host.AdvanceClock(2400);
                Assert.False(card.IsLoopActive);
            }
        }

        // Off: instant transitions, zero idle timers once settled
        {
            var (host, card) = MountCard(ArcMotionLevel.Off, setup: c => c.AutoGenerate = true);
            using (host)
            {
                host.AdvanceClock(3500);
                Assert.False(card.IsGenerating);
                Assert.False(card.IsLoopActive);
                card.SelectTile(1);
                card.Upscale();
                Assert.Equal(1.0, card.GridEngine.ExpandProgress);
                host.AdvanceClock(2200);
                Assert.False(card.IsUpscaling);
                Assert.False(card.IsLoopActive);
            }
        }

        // Pause & Unmount tear down UIClock timer immediately
        {
            var (host, card) = MountCard(ArcMotionLevel.Full, setup: c =>
            {
                c.AutoGenerate = true;
                c.IsPaused = true;
            });
            using (host)
            {
                Assert.False(card.IsLoopActive);
            }

            var (host2, card2) = MountCard(ArcMotionLevel.Full, setup: c => c.AutoGenerate = true);
            using (host2)
            {
                Assert.True(card2.IsLoopActive);
                host2.Mount(new Div()); // unmount ImageGeneration
                Assert.False(card2.IsLoopActive);
            }
        }
    }

    [Fact]
    public void LightAndDark_OKLCH_Themes_RenderDistinctHighContrastPixels()
    {
        int lightPainted;
        int darkPainted;
        Color lightSample;
        Color darkSample;

        using (var lightHost = new SpecialTestHost(width: 720f, height: 760f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Full });
            lightHost.Mount(new Div
            {
                Class = "p-6 flex items-start justify-center bg-background",
                Children = [new ImageGeneration { AutoGenerate = true }],
            });
            lightHost.AdvanceClock(3500);
            using var bmp = lightHost.RenderBitmap(Color.White);
            lightPainted = SpecialTestHost.CountNonColorPixels(bmp, Color.White);
            lightSample = bmp.GetPixel(2, 2);
            Assert.Empty(lightHost.Diagnostics);
        }

        using (var darkHost = new SpecialTestHost(width: 720f, height: 760f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Full });
            darkHost.Mount(new Div
            {
                Class = "p-6 flex items-start justify-center bg-background",
                Children = [new ImageGeneration { AutoGenerate = true }],
            });
            darkHost.AdvanceClock(3500);
            using var bmp = darkHost.RenderBitmap(Color.Black);
            darkPainted = SpecialTestHost.CountNonColorPixels(bmp, Color.Black);
            darkSample = bmp.GetPixel(2, 2);
            Assert.Empty(darkHost.Diagnostics);
        }

        Assert.True(lightPainted > 20_000, $"Expected rich light-theme rendering, got {lightPainted} pixels.");
        Assert.True(darkPainted > 20_000, $"Expected rich dark-theme rendering, got {darkPainted} pixels.");
        Assert.True(lightSample.R > darkSample.R + 0.5f, "Expected Light and Dark backgrounds to differ sharply.");
    }

    [Fact]
    public void CustomGenerator_FailureAndRetry_And_LocalizationLabels_WorkCleanly()
    {
        var customLabels = new ImageGenerationLabels
        {
            Generate = "Create",
            Stop = "Abort",
            Empty = "Type an idea",
            Failed = "Error",
            Retry = "Try again",
        };

        int calls = 0;
        var (host, card) = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Labels = customLabels;
            c.Prompt = "Custom prompt";
            c.Generator = (req, _) =>
            {
                calls++;
                if (req.Index == 1 && calls <= 4)
                {
                    return Task.FromException<ImageGenerationImage>(new InvalidOperationException("boom"));
                }
                return Task.FromResult(new ImageGenerationImage(
                    "ext-" + req.Index,
                    req.Prompt,
                    req.Model.Name,
                    req.Aspect.Label,
                    req.Index)
                {
                    Width = req.Aspect.EffectiveWidth,
                    Height = req.Aspect.EffectiveHeight,
                });
            };
        });

        using (host)
        {
            Assert.Equal("Type an idea", card.StatusText);
            card.Generate();
            host.Frame();

            Assert.Equal(ImageGenerationTileState.Done, card.GridEngine.Tiles[0].State);
            Assert.Equal(ImageGenerationTileState.Failed, card.GridEngine.Tiles[1].State);
            Assert.Equal(ImageGenerationTileState.Done, card.GridEngine.Tiles[2].State);
            Assert.Equal(ImageGenerationTileState.Done, card.GridEngine.Tiles[3].State);
            Assert.Equal("3 of 4 images ready", card.StatusText);

            // Retry failed tile 1 -> succeeds now
            card.RetryTile(1);
            host.Frame();
            Assert.Equal(ImageGenerationTileState.Done, card.GridEngine.Tiles[1].State);
            Assert.Equal("4 images ready, pick one", card.StatusText);
            Assert.Empty(host.Diagnostics);
        }
    }
}
