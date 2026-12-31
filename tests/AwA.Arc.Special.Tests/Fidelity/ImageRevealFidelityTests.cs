using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance tests for <see cref="ImageReveal"/>, <see cref="ImageRevealEngine"/>,
/// <see cref="ImageRevealChain"/>, <see cref="ImageRevealGrain"/>, <see cref="ImageRevealSimulation"/>,
/// <see cref="ImageRevealCanvas"/>, <see cref="ImageRevealPill"/>, and <see cref="ImageRevealLabels"/> against
/// official <c>TKCode.Arc.Special.Ai</c>:
/// pose engine math, 200 ms exponential follow, 0.9 s fastest sweep cap, blur-out reset, completion sheen,
/// pill fade-out, pre-baked 6→48 px blur chain, 256×256 grain tile, all five modes (Empty, Shown, Auto, Job, Controlled),
/// Small/Medium/Large sizing, custom labels, keyboard-accessible Retry, Light &amp; Dark OKLCH themes, Full/Reduced/Off
/// motion compliance, strictly 0 per-frame DOM rebuilds across 180+ frames, and zero idle timers once settled/unmounted.
/// </summary>
[Collection("SpecialTheme")]
public sealed class ImageRevealFidelityTests
{
    private static void Step(ImageRevealEngine engine, double seconds, double frame = 1.0 / 60.0)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += frame)
        {
            engine.Tick(Math.Min(frame, seconds - t));
        }
    }

    private static void Step(ImageReveal reveal, double seconds, double frame = 1.0 / 60.0)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += frame)
        {
            reveal.Advance(Math.Min(frame, seconds - t));
        }
    }

    private static Bitmap CreateTestBitmap(Color topColor, Color bottomColor, int width = 128, int height = 160)
    {
        var bmp = new Bitmap(new PixelSize(width, height), PixelFormat.Rgba8888);
        for (int y = 0; y < height; y++)
        {
            float t = y / (float)Math.Max(1, height - 1);
            byte r = (byte)Math.Clamp((int)((topColor.R + (bottomColor.R - topColor.R) * t) * 255f + 0.5f), 0, 255);
            byte g = (byte)Math.Clamp((int)((topColor.G + (bottomColor.G - topColor.G) * t) * 255f + 0.5f), 0, 255);
            byte b = (byte)Math.Clamp((int)((topColor.B + (bottomColor.B - topColor.B) * t) * 255f + 0.5f), 0, 255);
            Span<byte> row = bmp.GetRow(y);
            for (int x = 0; x < width; x++)
            {
                int o = x * 4;
                row[o] = r;
                row[o + 1] = g;
                row[o + 2] = b;
                row[o + 3] = 255;
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    private static ImageRevealSimulation CreateThreePictureSimulation(out List<Bitmap> owned)
    {
        var b1 = CreateTestBitmap(new Color(0.95f, 0.55f, 0.25f, 1f), new Color(0.15f, 0.20f, 0.45f, 1f));
        var b2 = CreateTestBitmap(new Color(0.12f, 0.16f, 0.38f, 1f), new Color(0.82f, 0.45f, 0.28f, 1f));
        var b3 = CreateTestBitmap(new Color(0.90f, 0.65f, 0.58f, 1f), new Color(0.12f, 0.35f, 0.44f, 1f));
        owned = [b1, b2, b3];
        return new ImageRevealSimulation
        {
            Pictures =
            [
                new ImageRevealSimulationPicture { Image = b1, AltText = "A calm alpine lake at golden hour" },
                new ImageRevealSimulationPicture { Image = b2, AltText = "Desert dunes under a rising moon at dusk" },
                new ImageRevealSimulationPicture { Image = b3, AltText = "A lighthouse on sea cliffs at dawn" },
            ],
        };
    }

    private static (SpecialTestHost Host, ImageReveal Reveal) MountReveal(
        ArcMotionLevel level = ArcMotionLevel.Off,
        Action<ImageReveal>? setup = null,
        float hostWidth = 640f,
        float hostHeight = 800f,
        bool dark = false)
    {
        var host = new SpecialTestHost(width: hostWidth, height: hostHeight);
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            MotionLevel = level,
            Appearance = dark ? ArcAppearance.Dark : ArcAppearance.Light,
        });
        ImageReveal? mounted = null;
        var reveal = new ImageReveal
        {
            OnReady = r => mounted = r,
        };
        setup?.Invoke(reveal);
        host.Mount(new Div
        {
            Class = "w-full flex items-start justify-center bg-background",
            Children = [reveal],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    // ==================================================================
    [Fact]
    public void CompactBatch_ReportsStepsThenDecodingAndAThreeSecondDuration()
    {
        using var photo = CreateTestBitmap(Color.White, Color.Black);
        var (host, reveal) = MountReveal(ArcMotionLevel.Full, c =>
        {
            c.Size = ControlSize.Small;
            c.ShowDuration = true;
            c.IsLooping = false;
            c.Duration = TimeSpan.FromSeconds(3);
            c.QueueDuration = TimeSpan.FromMilliseconds(650);
            c.Simulation = new ImageRevealSimulation
            {
                Pictures = [new() { Image = photo, AltText = "Coastline" }],
                DecodingDuration = TimeSpan.FromMilliseconds(600),
            };
        });
        using (host)
        {
            Assert.Equal("Queued", reveal.PillText);
            host.AdvanceClock(1830);
            Assert.Equal("15 / 30", reveal.CountText);
            var pill = host.FindBySlot("arc-image-reveal-pill")!;
            Assert.Equal("Step 15 of 30", pill.GetAttribute("aria-valuetext"));
            host.AdvanceClock(1450);
            Assert.Equal("Decoding", reveal.PillText);
            Assert.Equal("Decoding", reveal.CanvasName);
            Assert.Null(pill.GetAttribute("aria-valuetext"));
            Assert.Null(reveal.CountText);
            host.AdvanceClock(600);
            Assert.Equal("3.0s", reveal.PillText);
            host.AdvanceClock(2600);
            Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);
            Assert.Equal(1, reveal.BuildCount);
            Assert.False(reveal.IsLoopActive);
        }
    }

    [Theory]
    [InlineData(ArcMotionLevel.Full)]
    [InlineData(ArcMotionLevel.Reduced)]
    public void CompactBatch_DecodesInRasterOrderOrCrossfadesTheWholeImage(ArcMotionLevel motion)
    {
        // Single-pixel stripes vanish in the soft prediction and return in the decoded image.
        using var photo = CreateTestBitmap(Color.White, Color.White, 192, 192);
        for (int y = 0; y < photo.Height; y++)
        {
            var row = photo.GetRow(y);
            for (int x = 0; x < photo.Width; x += 2) row.Slice(x * 4, 3).Clear();
        }
        photo.Invalidate();
        var (host, reveal) = MountReveal(motion, c =>
        {
            c.AspectRatio = 1;
            c.ShowsProgress = false;
            c.IsLooping = false;
            c.Duration = TimeSpan.FromSeconds(3);
            c.QueueDuration = TimeSpan.Zero;
            c.Simulation = new ImageRevealSimulation
            {
                Pictures = [new() { Image = photo, AltText = "Stripes" }],
                DecodingDuration = TimeSpan.FromMilliseconds(600),
            };
        }, hostWidth: 192, hostHeight: 192);
        using (host)
        {
            host.AdvanceClock(2720);
            Assert.True(reveal.Engine.Decoding);
            Assert.InRange(reveal.Engine.DecodeProgress, 0.44, 0.56);
            using var mid = host.RenderBitmap(Color.White);
            static int Contrast(Bitmap image, int y)
            {
                var row = image.GetRow(y);
                return Math.Abs(row[80 * 4] - row[81 * 4]);
            }
            int top = Contrast(mid, 20), bottom = Contrast(mid, 172);
            if (motion == ArcMotionLevel.Full)
                Assert.True(top > bottom + 100, $"Top {top}, bottom {bottom}");
            else
                Assert.InRange(Math.Abs(top - bottom), 0, 1);
            host.AdvanceClock(360);
            Assert.Equal(1, reveal.Engine.Reveal);
            using var done = host.RenderBitmap(Color.White);
            Assert.True(Contrast(done, 172) > 200);
            Assert.Equal(1, reveal.BuildCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ErrorPreviewIsMutedAndCachedWithoutModifyingTheRetryImage()
    {
        var red = Color.FromRgb(255, 0, 0);
        using var photo = CreateTestBitmap(red, red);
        using var chain = ImageRevealChain.Build(photo, 1, 64)!;
        var error = chain.ErrorPreview;
        Assert.Same(error, chain.ErrorPreview);
        Assert.InRange(error.GetRow(0)[0] - error.GetRow(0)[1], 0, 26);
        Assert.Equal(255, chain.Near.GetRow(0)[0]);
        Assert.Equal(0, chain.Near.GetRow(0)[1]);
    }

    // 1. Engine 1:1 Math & Timing Fidelity
    // ==================================================================

    [Fact]
    public void Engine_Simulation_Queues_Generates_Resolves_Holds_And_Loops()
    {
        var engine = new ImageRevealEngine { HasImage = true, Level = ArcMotionLevel.Full };
        var changes = new List<(ImageRevealStatus Old, ImageRevealStatus New)>();
        int completed = 0;
        int runs = 0;
        engine.StatusChanged += (o, n) => changes.Add((o, n));
        engine.Completed += () => completed++;
        engine.RunStarting += () => runs++;

        engine.Restart();
        Assert.Equal(1, runs);
        Assert.Equal(ImageRevealStatus.Queued, engine.Status);

        Step(engine, 0.85);
        Assert.Equal(ImageRevealStatus.Queued, engine.Status);
        Step(engine, 0.1);
        Assert.Equal(ImageRevealStatus.Generating, engine.Status);

        // Ease out: composition resolves early (> 0.6 target at 40% of 5.2s)
        Step(engine, 5.2 * 0.4);
        Assert.True(engine.Target > 0.6);
        Assert.Equal(1.0, engine.Preview, precision: 6);
        Assert.True(engine.Reveal > 0.4);

        Step(engine, 5.2 * 0.6 + 0.05);
        Assert.Equal(ImageRevealStatus.Done, engine.Status);
        Step(engine, 0.6);
        Assert.Equal(1.0, engine.Reveal, precision: 6);
        Assert.Equal(1, completed);
        Assert.True(engine.IsResolved);

        // Sheen plays once (1.1s), then pill fades out (240ms)
        Assert.True(engine.Sheen >= 0.0);
        Step(engine, 1.2);
        Assert.Equal(-1.0, engine.Sheen, precision: 6);
        Step(engine, 0.3);
        Assert.Equal(0.0, engine.PillOpacity, precision: 6);

        // After 2.6s hold, sharp layers blur back out (500ms) before starting next run
        int frames = 0;
        while (engine.Status != ImageRevealStatus.Queued && frames++ < 600)
        {
            engine.Tick(1.0 / 60.0);
        }
        Assert.Equal(ImageRevealStatus.Queued, engine.Status);
        Assert.True(engine.IsResetting);
        Assert.Equal(1, runs);

        Step(engine, 0.55);
        Assert.False(engine.IsResetting);
        Assert.Equal(2, runs);
        Assert.Equal(0.0, engine.Reveal, precision: 6);
        Assert.Equal(1.0, engine.Focus, precision: 6);
        Assert.Equal(1, completed);

        Assert.Equal(
        [
            (ImageRevealStatus.Queued, ImageRevealStatus.Generating),
            (ImageRevealStatus.Generating, ImageRevealStatus.Done),
            (ImageRevealStatus.Done, ImageRevealStatus.Queued),
        ], changes);
    }

    [Fact]
    public void Engine_StartDelay_AddsQueueTime_And_NoLoop_RestsWhenDone()
    {
        var engine = new ImageRevealEngine { HasImage = true, StartDelay = 0.42, Loops = false, Level = ArcMotionLevel.Full };
        engine.Restart();
        Step(engine, 1.2);
        Assert.Equal(ImageRevealStatus.Queued, engine.Status);
        Step(engine, 0.2);
        Assert.Equal(ImageRevealStatus.Generating, engine.Status);
        Step(engine, 12.0);
        Assert.Equal(ImageRevealStatus.Done, engine.Status);
        Assert.True(engine.IsResolved);
        Assert.False(engine.WantsFrames);
    }

    [Fact]
    public void Engine_CoarseProgress_SmoothedWith200msFollow_AndFastestSweepCap()
    {
        var engine = new ImageRevealEngine { IsAuto = false, HasImage = true, Level = ArcMotionLevel.Full };
        engine.Request(ImageRevealStatus.Generating);
        engine.RequestedProgress = 0.3;
        engine.Tick(0.2);

        Assert.Equal(0.3 * (1.0 - Math.Exp(-1.0)), engine.PillValue, precision: 3);
        Assert.True(engine.Reveal <= 0.2 / ImageRevealEngine.FastestSweep + 1e-9);

        Step(engine, 1.5);
        Assert.Equal(0.3, engine.Reveal, precision: 6);
        Assert.Equal(0.3, engine.PillValue, precision: 6);
        Assert.Equal(9, engine.StepOf(30));
    }

    [Fact]
    public void Engine_WithoutProgress_EstimateWaitsAtCap_AndLateImageSweeps()
    {
        var engine = new ImageRevealEngine { IsAuto = false, HasImage = false, Duration = 2.0, Level = ArcMotionLevel.Full };
        engine.Request(ImageRevealStatus.Generating);
        Step(engine, 6.0);

        Assert.Equal(ImageRevealStatus.Generating, engine.Status);
        Assert.InRange(engine.PillValue, ImageRevealEngine.EstimateCap - 0.002, ImageRevealEngine.EstimateCap + 0.002);
        Assert.Equal(0.0, engine.Reveal, precision: 6);
        Assert.Equal(0.0, engine.Preview, precision: 6);

        engine.HasImage = true;
        engine.Request(ImageRevealStatus.Done);
        Step(engine, 0.45);
        Assert.InRange(engine.Reveal, 0.3, 0.55);

        Step(engine, 1.6);
        Assert.Equal(1.0, engine.Reveal, precision: 6);
        Assert.True(engine.IsResolved);
    }

    [Fact]
    public void Engine_Failing_BlursSharpOut_AndRestartResetsUnderneath()
    {
        var engine = new ImageRevealEngine { IsAuto = false, HasImage = true, Level = ArcMotionLevel.Full };
        engine.Request(ImageRevealStatus.Generating);
        engine.RequestedProgress = 0.6;
        Step(engine, 2.0);
        engine.Request(ImageRevealStatus.Error);
        engine.Tick(0.25);
        Assert.InRange(engine.Focus, 0.49, 0.51);

        Step(engine, 0.5);
        Assert.Equal(0.0, engine.Focus, precision: 6);
        Assert.Equal(ImageRevealEngine.ErrorDim, engine.Dim, precision: 6);
        Assert.Equal(0.6, engine.Reveal, precision: 6);

        engine.RequestedProgress = 0.0;
        engine.Request(ImageRevealStatus.Generating);
        Assert.Equal(0.0, engine.Reveal, precision: 6);
        Assert.Equal(1.0, engine.Focus, precision: 6);
        Assert.Equal(ImageRevealStatus.Generating, engine.Status);
    }

    [Fact]
    public void Engine_RestartingFinishedImage_BlursOutBeforeReset()
    {
        var engine = new ImageRevealEngine { IsAuto = false, HasImage = true, Level = ArcMotionLevel.Full };
        engine.Settle(ImageRevealStatus.Done);
        Assert.Equal(1.0, engine.Reveal, precision: 6);
        Assert.True(engine.IsResolved);

        engine.Request(ImageRevealStatus.Generating);
        Assert.True(engine.IsResetting);
        engine.Tick(0.2);
        Assert.Equal(1.0, engine.Reveal, precision: 6);
        Assert.True(engine.Focus < 1.0);

        Step(engine, 0.4);
        Assert.False(engine.IsResetting);
        Assert.True(engine.Reveal < 0.2);
    }

    [Fact]
    public void Engine_ReducedDropsSheen_AndOffJumpsImmediately()
    {
        var reduced = new ImageRevealEngine { IsAuto = false, HasImage = true, Level = ArcMotionLevel.Reduced };
        reduced.Request(ImageRevealStatus.Done);
        Step(reduced, 2.0);
        Assert.True(reduced.IsResolved);
        Assert.Equal(-1.0, reduced.Sheen, precision: 6);

        var off = new ImageRevealEngine { IsAuto = false, HasImage = true, Level = ArcMotionLevel.Off };
        int completed = 0;
        off.Completed += () => completed++;
        off.Request(ImageRevealStatus.Done);
        off.Tick(1.0 / 60.0);
        Assert.Equal(1.0, off.Reveal, precision: 6);
        off.Tick(1.0 / 60.0);
        Assert.Equal(1, completed);
        Assert.Equal(-1.0, off.Sheen, precision: 6);
        off.Tick(1.0 / 60.0);
        Assert.Equal(0.0, off.PillOpacity, precision: 6);
    }

    [Fact]
    public void Engine_ProgressCurve_And_ChainGeometry_And_PrebakedBuffers()
    {
        Assert.Equal(0.0, ImageRevealEngine.Ease(0), precision: 6);
        Assert.Equal(1.0, ImageRevealEngine.Ease(1), precision: 6);
        Assert.Equal(1.0, ImageRevealEngine.Ease(2), precision: 6);
        for (double t = 0.0; t < 1.0 - 1e-6; t += 0.05)
        {
            Assert.True(ImageRevealEngine.Ease(t + 0.05) > ImageRevealEngine.Ease(t));
            Assert.True(ImageRevealEngine.Ease(t) >= t - 1e-9);
        }
        Assert.Equal(0, new ImageRevealEngine().StepOf(0));

        // Exact official CoverCrop and NearWidthFor formulas
        Assert.Equal(new Rect(250f, 0f, 500f, 500f), ImageRevealChain.CoverCrop(new Size(1000f, 500f), 1.0));
        Assert.Equal(new Rect(0f, 250f, 500f, 500f), ImageRevealChain.CoverCrop(new Size(500f, 1000f), 1.0));
        Assert.Equal(new Rect(0f, 0f, 800f, 1000f), ImageRevealChain.CoverCrop(new Size(800f, 1000f), 0.8));
        Assert.Equal(368, ImageRevealChain.NearWidthFor(1120));
        Assert.Equal(64, ImageRevealChain.NearWidthFor(100));

        // Pre-baked 6->48px blur chain + 256x256 deterministic grain tile
        using var src = CreateTestBitmap(new Color(1f, 0.2f, 0.1f, 1f), new Color(0.1f, 0.3f, 0.9f, 1f), 256, 256);
        using var chain = ImageRevealChain.Build(src, aspect: 1.0, nearWidth: 160);
        Assert.NotNull(chain);
        Assert.Equal(4, chain!.Soft.Length);
        Assert.Equal(4, chain.SoftBlurred.Length);
        Assert.Equal(6, chain.Soft[0].Width);
        Assert.Equal(12, chain.Soft[1].Width);
        Assert.Equal(24, chain.Soft[2].Width);
        Assert.Equal(48, chain.Soft[3].Width);
        Assert.Equal(160, chain.Near.Width);
        Assert.Equal(256, ImageRevealGrain.Tile.Width);
        Assert.Equal(256, ImageRevealGrain.Tile.Height);
    }

    // ==================================================================
    // 2. Control Modes, Accessibility & Backward Compatibility
    // ==================================================================

    [Fact]
    public void StatusEnum_CompleteEqualsDone_AndIdleRestsWithZeroTimers()
    {
        Assert.Equal(ImageRevealStatus.Complete, ImageRevealStatus.Done);
        Assert.Equal(0, (int)ImageRevealStatus.Idle);
        Assert.Equal(1, (int)ImageRevealStatus.Queued);
        Assert.Equal(2, (int)ImageRevealStatus.Generating);
        Assert.Equal(3, (int)ImageRevealStatus.Complete);
        Assert.Equal(4, (int)ImageRevealStatus.Error);

        var (host, reveal) = MountReveal(ArcMotionLevel.Full, r => r.Status = ImageRevealStatus.Idle);
        using (host)
        {
            Assert.Equal(ImageRevealStatus.Idle, reveal.ActualStatus);
            Assert.False(reveal.Engine.WantsFrames);
            Assert.False(reveal.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void EmptyCanvas_WithNoInputs_RestsEmpty_WithZeroIdleTimers()
    {
        var (host, reveal) = MountReveal(ArcMotionLevel.Full);
        using (host)
        {
            int changes = 0;
            reveal.OnStatusChanged = _ => changes++;

            Assert.True(reveal.IsEmpty);
            Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);
            Assert.False(reveal.Engine.IsAuto);
            Assert.True(reveal.Engine.IsBlank);
            Assert.Null(reveal.DisplayedImage);
            Assert.Equal("No image", reveal.CanvasName);
            Assert.Equal("No image", host.FindBySlot("arc-image-reveal")!.GetAttribute("aria-label"));
            Assert.Null(reveal.Announcement);
            Assert.False(reveal.Engine.WantsFrames);
            Assert.False(reveal.IsLoopActive);

            Step(reveal, 10.0);
            Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);
            Assert.Equal(0, changes);

            reveal.Restart();
            Step(reveal, 2.0);
            Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void SourceAlone_WinsOverSimulation_AndClearingHandsToSimulation()
    {
        using var pic = CreateTestBitmap(new Color(0.2f, 0.8f, 0.5f, 1f), new Color(0.1f, 0.3f, 0.2f, 1f));
        var sim = CreateThreePictureSimulation(out var owned);
        try
        {
            var (host, reveal) = MountReveal(ArcMotionLevel.Off, r =>
            {
                r.Source = pic;
                r.AltText = "A sunlit greenhouse";
                r.Simulation = sim;
            });
            using (host)
            {
                int completed = 0;
                reveal.OnCompleted = () => completed++;

                Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);
                Assert.False(reveal.Engine.IsAuto);
                Assert.True(reveal.Engine.IsResolved);
                Assert.Same(pic, reveal.DisplayedImage);
                Assert.Equal("A sunlit greenhouse", host.FindBySlot("arc-image-reveal")!.GetAttribute("aria-label"));
                Assert.False(reveal.IsLoopActive);

                Step(reveal, 12.0);
                Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);
                Assert.Equal(0, completed);

                // Clearing Source hands canvas back to Simulation
                reveal.Source = null;
                Assert.True(reveal.Engine.IsAuto);
                Step(reveal, 1.0);
                Assert.Equal(ImageRevealStatus.Generating, reveal.ActualStatus);
                Assert.Same(sim.Pictures[0].Image, reveal.DisplayedImage);
            }
        }
        finally
        {
            foreach (var b in owned) b.Dispose();
        }
    }

    [Fact]
    public void Simulation_PlaysOverPictures_SeedsFirst_AndLoopAdvances()
    {
        var sim = CreateThreePictureSimulation(out var owned);
        try
        {
            var (host, reveal) = MountReveal(ArcMotionLevel.Off, r => r.Simulation = sim);
            using (host)
            {
                var changes = new List<ImageRevealStatusChangedEventArgs>();
                int completed = 0;
                reveal.StatusChanged += (_, e) => changes.Add(e);
                reveal.Completed += (_, _) => completed++;

                Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);
                Assert.True(reveal.Engine.IsAuto);
                Assert.Equal(0, sim.Index);
                Assert.Same(sim.Pictures[0].Image, reveal.DisplayedImage);
                Assert.Equal("Queued", reveal.PillText);
                Assert.Equal("Queued", host.FindBySlot("arc-image-reveal")!.GetAttribute("aria-label"));

                Step(reveal, 1.0);
                Assert.Equal(ImageRevealStatus.Generating, reveal.ActualStatus);
                Assert.Single(changes);
                Assert.Equal(ImageRevealStatus.Queued, changes[0].OldStatus);
                Assert.Equal(ImageRevealStatus.Generating, changes[0].NewStatus);
                Assert.Equal("Generating", reveal.PillText);
                Assert.NotNull(reveal.CountText);
                Assert.EndsWith(" / 30", reveal.CountText, StringComparison.Ordinal);
                Assert.Equal("Generating image (simulated)", reveal.Announcement);

                Step(reveal, 5.4);
                Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);
                Assert.Equal(1, completed);
                Assert.Equal("Done", reveal.PillText);
                Assert.Null(reveal.CountText);
                Assert.Equal("Image ready (simulated)", reveal.Announcement);
                Assert.Equal("A calm alpine lake at golden hour", host.FindBySlot("arc-image-reveal")!.GetAttribute("aria-label"));

                // Clearing Simulation empties canvas
                reveal.Simulation = null;
                Assert.True(reveal.IsEmpty);
                Assert.Equal("No image", host.FindBySlot("arc-image-reveal")!.GetAttribute("aria-label"));
            }

            // Seed 2 picks picture index 1, then loop advances to index 2
            var sim2 = new ImageRevealSimulation { Pictures = sim.Pictures };
            var (host2, reveal2) = MountReveal(ArcMotionLevel.Off, r =>
            {
                r.Seed = 2;
                r.Simulation = sim2;
            });
            using (host2)
            {
                Assert.Equal(1, sim2.Index);
                Step(reveal2, 0.9 + 5.2 + 0.2 + 2.7);
                Assert.Equal(ImageRevealStatus.Queued, reveal2.ActualStatus);
                Assert.Equal(2, sim2.Index);
                Assert.Same(sim2.Pictures[2].Image, reveal2.DisplayedImage);
            }
        }
        finally
        {
            foreach (var b in owned) b.Dispose();
        }
    }

    [Fact]
    public void RunKey_Restart_AndAutoPlayOff_BehaveAsSpecified()
    {
        var sim = CreateThreePictureSimulation(out var owned);
        try
        {
            var (host, reveal) = MountReveal(ArcMotionLevel.Off, r =>
            {
                r.AutoPlay = false;
                r.IsLooping = false;
                r.Simulation = sim;
            });
            using (host)
            {
                Step(reveal, 3.0);
                Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);

                reveal.Restart();
                Step(reveal, 1.0);
                Assert.Equal(ImageRevealStatus.Generating, reveal.ActualStatus);
                Step(reveal, 6.0);
                Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);

                reveal.RunKey = 1;
                Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);
                Step(reveal, 1.0);
                Assert.Equal(ImageRevealStatus.Generating, reveal.ActualStatus);
            }
        }
        finally
        {
            foreach (var b in owned) b.Dispose();
        }
    }

    [Fact]
    public void ControlledStatusProgress_SmallSize_CustomLabels_AndPillProgressBarA11y()
    {
        using var pic = CreateTestBitmap(new Color(0.8f, 0.4f, 0.2f, 1f), new Color(0.2f, 0.2f, 0.5f, 1f));
        var (host, reveal) = MountReveal(ArcMotionLevel.Off, r =>
        {
            r.Source = pic;
            r.Status = ImageRevealStatus.Generating;
            r.Progress = 18f / 30f;
        });
        using (host)
        {
            Step(reveal, 0.1);
            Assert.Equal("18 / 30", reveal.CountText);
            Assert.True(reveal.Pill.IsProgress);
            Assert.Equal(18, reveal.Pill.Value);
            Assert.Equal(30, reveal.Pill.Maximum);

            var pillEl = host.FindBySlot("arc-image-reveal-pill")!;
            Assert.Equal("progressbar", pillEl.GetAttribute("role"));
            Assert.Equal("18", pillEl.GetAttribute("aria-valuenow"));
            Assert.Equal("30", pillEl.GetAttribute("aria-valuemax"));
            Assert.Equal("Step 18 of 30", pillEl.GetAttribute("aria-label"));

            reveal.Steps = 50;
            reveal.Progress = 0.5f;
            Step(reveal, 0.1);
            Assert.Equal("25 / 50", reveal.CountText);

            // Small size omits "Generating" label, keeping only ring + count
            reveal.Size = ControlSize.Small;
            Assert.Null(reveal.PillText);
            Assert.Equal("25 / 50", reveal.CountText);

            // Custom labels localize everything
            reveal.Size = ControlSize.Medium;
            reveal.Labels = new ImageRevealLabels
            {
                Generating = "Génération",
                GeneratingImage = "Image en cours",
                Count = (s, total) => $"{s} sur {total}",
                StepOf = (s, total) => $"Étape {s} sur {total}",
            };
            Step(reveal, 0.05);
            Assert.Equal("Génération", reveal.PillText);
            Assert.Equal("25 sur 50", reveal.CountText);
            Assert.Equal("Image en cours", host.FindBySlot("arc-image-reveal")!.GetAttribute("aria-label"));
            Assert.Equal("Étape 25 sur 50", pillEl.GetAttribute("aria-label"));

            // Transition to Done
            int completed = 0;
            reveal.OnCompleted = () => completed++;
            reveal.AltText = "A calm alpine lake at golden hour";
            reveal.Status = ImageRevealStatus.Done;
            Step(reveal, 0.1);
            Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);
            Assert.Equal(1, completed);
            Assert.False(reveal.Pill.IsProgress);
            Assert.Equal("A calm alpine lake at golden hour", host.FindBySlot("arc-image-reveal")!.GetAttribute("aria-label"));
        }
    }

    [Fact]
    public void ErrorState_ShowsMessage_AndRetry_WorksViaClickAndKeyboard()
    {
        var (host, reveal) = MountReveal(ArcMotionLevel.Off, r =>
        {
            r.Status = ImageRevealStatus.Error;
            r.ErrorMessage = "The image could not be generated.";
        });
        using (host)
        {
            int retries = 0;
            reveal.OnRetry = () => retries++;
            reveal.RetryRequested += (_, _) => retries++;

            var root = host.FindBySlot("arc-image-reveal")!;
            Assert.Equal("error", root.GetAttribute("data-status"));
            Assert.Equal("The image could not be generated.", root.GetAttribute("aria-label"));

            var retryBtn = host.FindBySlot("arc-image-reveal-retry")!;
            host.Click(retryBtn);
            Assert.Equal(2, retries);

            // Keyboard Enter on Retry button
            host.KeyDown(retryBtn, PhysicalKey.Enter);
            Assert.Equal(4, retries);

            // AllowsRetry = false hides retry button
            reveal.AllowsRetry = false;
            Assert.Equal("none", retryBtn.GetStyleOverride("display"));

            // Transition back to Generating hides error overlay
            reveal.Status = ImageRevealStatus.Generating;
            Assert.Equal("none", host.FindBySlot("arc-image-reveal-error")!.GetStyleOverride("display"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Generator_ReportsProgress_CancelsOldRuns_AndRetriesAfterFailure()
    {
        using var pic = CreateTestBitmap(new Color(0.3f, 0.7f, 0.9f, 1f), new Color(0.1f, 0.2f, 0.4f, 1f));
        int calls = 0;
        IProgress<ImageRevealProgress>? report = null;
        var tokens = new List<CancellationToken>();
        TaskCompletionSource<Bitmap?>? finish = null;

        var (host, reveal) = MountReveal(ArcMotionLevel.Off, r => r.Generator = (progress, token) =>
        {
            calls++;
            report = progress;
            tokens.Add(token);
            finish = new TaskCompletionSource<Bitmap?>(TaskCreationOptions.RunContinuationsAsynchronously);
            return finish.Task;
        });
        using (host)
        {
            Assert.Equal(1, calls);
            Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);

            report!.Report(new ImageRevealProgress(0.5, pic));
            Assert.Equal(ImageRevealStatus.Generating, reveal.ActualStatus);
            Assert.Same(pic, reveal.DisplayedImage);
            Step(reveal, 0.1);
            Assert.Equal("15 / 30", reveal.CountText);

            // Restart cancels run 1
            var prevFinish = finish!;
            reveal.Restart();
            Assert.Equal(2, calls);
            Assert.True(tokens[0].IsCancellationRequested);
            prevFinish.SetException(new OperationCanceledException(tokens[0]));
            Step(reveal, 0.05);
            Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);

            // Fail run 2 -> Error state -> Retry starts run 3
            finish!.SetException(new InvalidOperationException("boom"));
            for (int i = 0; i < 20 && reveal.ActualStatus != ImageRevealStatus.Error; i++)
            {
                Thread.Sleep(5);
            }
            host.Frame();
            Assert.Equal(ImageRevealStatus.Error, reveal.ActualStatus);

            host.Click(host.FindBySlot("arc-image-reveal-retry")!);
            Assert.Equal(3, calls);
            Assert.Equal(ImageRevealStatus.Queued, reveal.ActualStatus);

            // Complete run 3 -> Done
            finish!.SetResult(pic);
            for (int i = 0; i < 20 && reveal.ActualStatus != ImageRevealStatus.Done; i++)
            {
                Thread.Sleep(5);
            }
            host.Frame();
            Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);
            Assert.Same(pic, reveal.DisplayedImage);
        }
    }

    [Fact]
    public void Sizing_FillsContainerUpTo560_KeepsAspectRatio_AndNeverShiftsWhileGenerating()
    {
        var (host, reveal) = MountReveal(ArcMotionLevel.Off, r => r.AspectRatio = 1.5f, hostWidth: 700f, hostHeight: 600f);
        using (host)
        {
            var surface = (DrawingSurfaceElement)host.FindBySlot("arc-image-reveal-canvas")!;
            Assert.Equal(560f, surface.LastMeasuredSize.Width, precision: 1);
            Assert.Equal(560f / 1.5f, surface.LastMeasuredSize.Height, precision: 1);

            reveal.Status = ImageRevealStatus.Generating;
            reveal.Progress = 0.5f;
            Step(reveal, 0.5);
            Assert.Equal(560f, surface.LastMeasuredSize.Width, precision: 1);
            Assert.Equal(560f / 1.5f, surface.LastMeasuredSize.Height, precision: 1);
        }

        // Narrow 300px container shrinks proportionally
        var (narrowHost, _) = MountReveal(ArcMotionLevel.Off, r => r.AspectRatio = 1.5f, hostWidth: 300f, hostHeight: 600f);
        using (narrowHost)
        {
            var surface = (DrawingSurfaceElement)narrowHost.FindBySlot("arc-image-reveal-canvas")!;
            Assert.Equal(300f, surface.LastMeasuredSize.Width, precision: 1);
            Assert.Equal(200f, surface.LastMeasuredSize.Height, precision: 1);
        }
    }

    // ==================================================================
    // 3. Software Rasterization, Light & Dark OKLCH Fidelity
    // ==================================================================

    [Fact]
    public void LightAndDarkOklchThemes_RenderDistinctRevealStagesCleanly()
    {
        foreach (bool dark in new[] { false, true })
        {
            var bg = dark ? Color.Black : Color.White;
            var (host, reveal) = MountReveal(
                ArcMotionLevel.Full,
                r =>
                {
                    r.AspectRatio = 1.25f;
                    r.MaxWidth = 360f;
                    r.Source = ImageRevealArtwork.AlpineLake;
                    r.Status = ImageRevealStatus.Generating;
                    r.Progress = 0.25f;
                },
                hostWidth: 420f,
                hostHeight: 360f,
                dark: dark);
            using (host)
            {
                Step(reveal, 0.6);
                using var earlyBmp = host.RenderBitmap(bg);
                int earlyPixels = SpecialTestHost.CountNonColorPixels(earlyBmp, bg);
                Assert.True(earlyPixels > 5000, $"Expected rich painted canvas in {(dark ? "Dark" : "Light")} mode, got {earlyPixels}.");

                // Advance progress to 0.75 -> feathered band moves downward and pixels change visibly
                reveal.Progress = 0.78f;
                Step(reveal, 1.0);
                using var lateBmp = host.RenderBitmap(bg);
                int latePixels = SpecialTestHost.CountNonColorPixels(lateBmp, bg);
                Assert.True(latePixels > 5000);

                // Verify visual progression between 25% and 78% reveal
                int diffPixels = CountDifferentPixels(earlyBmp, lateBmp);
                Assert.True(diffPixels > 1000, $"Expected visible pixel progression across reveal band, got {diffPixels} differing pixels.");

                // Resolve to Done + Sheen + Settled
                reveal.Status = ImageRevealStatus.Done;
                Step(reveal, 0.5);
                using var sheenBmp = host.RenderBitmap(bg);
                Assert.True(SpecialTestHost.CountNonColorPixels(sheenBmp, bg) > 5000);

                // Error state renders cleanly
                reveal.Status = ImageRevealStatus.Error;
                Step(reveal, 0.6);
                using var errBmp = host.RenderBitmap(bg);
                Assert.True(SpecialTestHost.CountNonColorPixels(errBmp, bg) > 5000);

                Assert.Empty(host.Diagnostics);
            }
        }
    }

    // ==================================================================
    // 4. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & 0 Idle Timers
    // ==================================================================

    [Fact]
    public void ZeroPerFrameDomRebuilds_Across180Frames_AndZeroIdleTimersOnceSettledOrUnmounted()
    {
        var (host, reveal) = MountReveal(
            ArcMotionLevel.Full,
            r =>
            {
                r.AspectRatio = 1.25f;
                r.MaxWidth = 360f;
                r.IsLooping = false;
                r.QueueDuration = TimeSpan.FromMilliseconds(300);
                r.Duration = TimeSpan.FromMilliseconds(1600);
                r.Simulation = ImageRevealSimulation.CreateDefault();
            },
            hostWidth: 420f,
            hostHeight: 360f);

        int initialBuilds = reveal.BuildCount;
        Assert.True(initialBuilds >= 1);
        Assert.True(reveal.IsLoopActive);

        // Drive 180 frames through UIClock (180 * 16ms = 2880ms: Queued -> Generating -> Done -> Sheen -> PillFade)
        for (int i = 0; i < 180; i++)
        {
            host.AdvanceClock(16);
        }

        // STRICT 0 PER-FRAME DOM REBUILDS!
        Assert.Equal(initialBuilds, reveal.BuildCount);
        Assert.Equal(ImageRevealStatus.Done, reveal.ActualStatus);

        // Render software bitmap to confirm active DrawingSurface painting
        using (var bmp = host.RenderBitmap(Color.White))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }
        Assert.True(reveal.CanvasRenderer.Frames >= 1);

        // Advance past sheen (1.1s) + pill fade (0.24s) with IsLooping = false -> ZERO idle timers!
        for (int i = 0; i < 120; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(initialBuilds, reveal.BuildCount);
        Assert.True(reveal.Engine.IsResolved);
        Assert.False(reveal.Engine.WantsFrames);
        Assert.False(reveal.IsLoopActive);
        Assert.Empty(host.Diagnostics);

        // Verify clean unmount teardown on a still-running looping simulation
        reveal.IsLooping = true;
        reveal.Restart();
        Assert.True(reveal.IsLoopActive);
        host.Dispose();
        Assert.False(reveal.IsLoopActive);
    }

    private static int CountDifferentPixels(Bitmap a, Bitmap b)
    {
        int w = Math.Min(a.Width, b.Width);
        int h = Math.Min(a.Height, b.Height);
        int diff = 0;
        for (int y = 0; y < h; y++)
        {
            ReadOnlySpan<byte> ra = a.GetRow(y);
            ReadOnlySpan<byte> rb = b.GetRow(y);
            for (int x = 0; x < w * 4; x += 4)
            {
                if (Math.Abs(ra[x] - rb[x]) > 4
                    || Math.Abs(ra[x + 1] - rb[x + 1]) > 4
                    || Math.Abs(ra[x + 2] - rb[x + 2]) > 4)
                {
                    diff++;
                }
            }
        }
        return diff;
    }
}
