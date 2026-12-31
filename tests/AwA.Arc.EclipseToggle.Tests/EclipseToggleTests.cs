using System;
using System.IO;
using AwA.Arc.EclipseToggle;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using EclipseToggleControl = AwA.Arc.EclipseToggle.EclipseToggle;

namespace AwA.Arc.EclipseToggle.Tests;

public sealed class EclipseToggleTests
{
    static EclipseToggleTests()
    {
        ArcEclipseToggleControls.Register();
    }

    [Fact]
    public void ToggleAndSimulation_TransitionThroughEclipseAndSunriseWithZeroDomRebuilds()
    {
        var toggle = new EclipseToggleControl
        {
            Mode = EclipseToggleMode.Stage,
            Width = 640f,
            Height = 480f,
            IsDark = false,
        };

        bool? notified = null;
        toggle.IsDarkChanged = next => notified = next;

        using var harness = CreateHarness(640f, 480f, toggle);
        int initialBuilds = toggle.BuildCount;

        Assert.False(toggle.CurrentIsDark);
        Assert.InRange(toggle.CurrentProgress, 0.0, 0.001);
        Assert.InRange(toggle.CurrentSkyDarkness, 0.0, 0.001);

        // Trigger Light -> Dark toggle
        toggle.Toggle();
        Assert.True(toggle.CurrentIsDark);
        Assert.Equal(true, notified);

        // Advance ~0.48s into totality and burst
        int maxParticlesSeen = 0;
        for (int i = 0; i < 60; i++)
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
            if (toggle.ActiveParticleCount > maxParticlesSeen)
            {
                maxParticlesSeen = toggle.ActiveParticleCount;
            }
        }

        Assert.True(maxParticlesSeen >= 400, $"Expected swirling vortex burst >= 400 particles, got {maxParticlesSeen}.");
        Assert.InRange(toggle.CurrentProgress, 0.98, 1.001);
        Assert.InRange(toggle.CurrentSkyDarkness, 0.95, 1.001);
        Assert.True(toggle.CurrentCoronaIntensity > 0.5);
        // Zero per-frame DOM rebuilds during 60fps animation!
        Assert.Equal(initialBuilds, toggle.BuildCount);

        // Let outward burst settle into calm Dark mode (~2.5s)
        for (int i = 0; i < 160; i++)
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
        }
        Assert.Equal(0, toggle.ActiveParticleCount);

        // Trigger Dark -> Light toggle (sunrise crescent + reverse CW inward vortex!)
        toggle.Toggle();
        Assert.False(toggle.CurrentIsDark);
        Assert.Equal(false, notified);

        double maxSunrise = 0.0;
        int maxInwardParticles = 0;
        for (int i = 0; i < 180; i++)
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
            if (toggle.CurrentSunriseWarmth > maxSunrise) maxSunrise = toggle.CurrentSunriseWarmth;
            if (toggle.ActiveParticleCount > maxInwardParticles) maxInwardParticles = toggle.ActiveParticleCount;
        }

        Assert.True(maxSunrise > 0.35, $"Expected burnt-orange sunrise warmth peak > 0.35, got {maxSunrise:F3}.");
        Assert.True(maxInwardParticles >= 400, $"Expected inward CW vortex >= 400 particles, got {maxInwardParticles}.");
        Assert.InRange(toggle.CurrentProgress, 0.0, 0.01);
        Assert.InRange(toggle.CurrentSkyDarkness, 0.0, 0.02);
        Assert.Equal(initialBuilds, toggle.BuildCount);
    }

    [Fact]
    public void PointerDrag_PartialScrubSnapsBack_FullScrubCommits()
    {
        var toggle = new EclipseToggleControl
        {
            Mode = EclipseToggleMode.Stage,
            Width = 640f,
            Height = 480f,
            IsDark = false,
        };

        int changeCount = 0;
        toggle.IsDarkChanged = _ => changeCount++;

        using var harness = CreateHarness(640f, 480f, toggle);
        // Track centered at (320, 240), trackH = 192, trackW = 395.5 -> leftCx ~ 218, rightCx ~ 422, travel ~ 204
        var moonCenter = new Point(218f, 240f);
        var partialPos = new Point(280f, 240f); // ~30% drag -> below 50% threshold

        harness.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, moonCenter,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        harness.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, partialPos,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(180)));
        harness.RunFrames();

        Assert.InRange(toggle.CurrentProgress, 0.20, 0.45);
        Assert.False(toggle.CurrentIsDark);

        // Release slowly below threshold -> snaps back to Light without firing change!
        harness.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, partialPos,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(400)));
        for (int i = 0; i < 60; i++)
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
        }
        Assert.False(toggle.CurrentIsDark);
        Assert.Equal(0, changeCount);
        Assert.InRange(toggle.CurrentProgress, 0.0, 0.02);

        // Now drag past 50% threshold -> commits Dark!
        var pastHalf = new Point(360f, 240f);
        harness.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 2, moonCenter,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(1200)));
        harness.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 2, pastHalf,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(1400)));
        harness.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 2, pastHalf,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(1600)));
        for (int i = 0; i < 60; i++)
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
        }
        Assert.True(toggle.CurrentIsDark);
        Assert.Equal(1, changeCount);
        Assert.InRange(toggle.CurrentProgress, 0.98, 1.001);
    }

    [Fact]
    public void Moon3DRenderer_ShadesSunlitRightHemisphereAndDarkEarthshine()
    {
        using var moon = new EclipseMoonRenderer();

        // Light mode: right hemisphere brightly sunlit, left hemisphere sculptural matte grey
        var lightBmp = moon.Render(new EclipseMoonLightState(0f, 0f, 0f, 0f, 0f, 0f), displayDiameterPx: 180f);
        int mid = lightBmp.Height / 2;
        int leftX = lightBmp.Width / 4;
        int rightX = (int)(lightBmp.Width * 0.88f);
        var midRow = lightBmp.GetRow(mid);
        int leftLum = midRow[leftX * 4] + midRow[leftX * 4 + 1] + midRow[leftX * 4 + 2];
        int rightLum = midRow[rightX * 4] + midRow[rightX * 4 + 1] + midRow[rightX * 4 + 2];
        Assert.True(rightLum > leftLum + 80, $"Expected sunlit right hemisphere ({rightLum}) much brighter than left ({leftLum}).");

        // Dark mode: deep charcoal earthshine inside, bright razor-thin corona wrap at outer limb
        var darkBmp = moon.Render(new EclipseMoonLightState(1f, 1f, 0f, 0f, 0.85f, 0f), displayDiameterPx: 180f);
        var darkRow = darkBmp.GetRow(mid);
        int rimX = darkBmp.Width - 2;
        int centerLum = darkRow[mid * 4] + darkRow[mid * 4 + 1] + darkRow[mid * 4 + 2];
        int rimLum = darkRow[rimX * 4] + darkRow[rimX * 4 + 1] + darkRow[rimX * 4 + 2];
        Assert.InRange(centerLum, 25, 160);
        Assert.True(rimLum > centerLum, $"Expected corona rim ({rimLum}) brighter than dark moon center ({centerLum}).");

        // Adaptive compact sizing renders 128px disc for compact toggles
        var compactBmp = moon.Render(new EclipseMoonLightState(0f, 0f, 0f, 0f, 0f, 0f), displayDiameterPx: 64f);
        Assert.Equal(128, compactBmp.Width);

        // Verify true physical 139° sphere rolling: surface craters & maria shift visibly as Progress changes
        var bmpStart = moon.Render(new EclipseMoonLightState(0.00f, 0f, 0f, 0f, 0f, 0f), 180f);
        byte[] centerStart = bmpStart.GetRow(mid).ToArray();
        var bmpRolled = moon.Render(new EclipseMoonLightState(0.32f, 0f, 0f, 0f, 0f, 0f), 180f);
        byte[] centerRolled = bmpRolled.GetRow(mid).ToArray();
        long diffSum = 0;
        for (int x = lightBmp.Width / 4; x < (lightBmp.Width * 3) / 4; x++)
        {
            diffSum += Math.Abs(centerStart[x * 4] - centerRolled[x * 4]);
        }
        Assert.True(diffSum > 350, $"Expected visible lunar surface rolling shift across center row, diffSum={diffSum}.");
    }

    [Fact]
    public void UnifiedStarChoreography_LandsInnerToOuterOnEclipseAndPeelsInWaveOnSunrise()
    {
        var engine = new EclipseVortexEngine();
        engine.Initialize(false);
        Assert.True(engine.Stars.Length >= 250, "Expected a dense starfield of faint dust plus medium and hero stars.");
        engine.SetDark(true, fullMotion: true);

        // Reach totality (outward vortex fires and schedules the landing wave).
        for (int i = 0; i < 45; i++) engine.Step(1.0 / 60.0, fullMotion: true);

        // ~1.35 s after totality: inner stars are mid-glide or resting while the far hero corner star is still waiting.
        for (int i = 0; i < 81; i++) engine.Step(1.0 / 60.0, fullMotion: true);
        int gliding = 0;
        float minWaitingR = float.MaxValue, maxGlidingR = 0f;
        foreach (ref readonly var st in engine.Stars)
        {
            if (st.State == EclipseStarPhase.Landing && st.Delay <= 0f) { gliding++; maxGlidingR = MathF.Max(maxGlidingR, st.RefR); }
            if (st.State == EclipseStarPhase.Landing && st.Delay > 0f) minWaitingR = MathF.Min(minWaitingR, st.RefR);
        }
        Assert.True(gliding > 20, $"Expected many stars gliding in as decelerating needles, got {gliding}.");
        Assert.Equal(EclipseStarPhase.Landing, engine.Stars[0].State);

        // Landing ends with zero tail: the glide's final step has no remaining offset.
        EclipseStarfield.EvaluateLanding(1f, 0.6f, out float rEnd, out float aEnd, out _);
        Assert.Equal(1f, rEnd, 4);
        Assert.Equal(0f, aEnd, 4);

        for (int i = 0; i < 120; i++) engine.Step(1.0 / 60.0, fullMotion: true);
        foreach (ref readonly var st in engine.Stars) Assert.Equal(EclipseStarPhase.Resting, st.State);

        // Dark -> Light: inner stars peel off first; the far bottom-left hero keeps shining through the orange crescent.
        engine.SetDark(false, fullMotion: true);
        for (int i = 0; i < 20; i++) engine.Step(1.0 / 60.0, fullMotion: true);
        Assert.True(engine.Stars[0].Delay > 0f, "Far bottom-left hero star should still be resting during the initial crescent.");
        bool innerMoving = false;
        foreach (ref readonly var st in engine.Stars)
        {
            if (st.RefR < 2.4f && st.State == EclipseStarPhase.Departing && st.Delay <= 0f) { innerMoving = true; break; }
        }
        Assert.True(innerMoving, "Inner stars should already be stretching into CW needles.");

        for (int i = 0; i < 160; i++) engine.Step(1.0 / 60.0, fullMotion: true);
        foreach (ref readonly var st in engine.Stars) Assert.Equal(EclipseStarPhase.Hidden, st.State);
    }

    [Fact]
    public void HotLoopPerformance_ZeroAllocSimulationAndSubMillisecondMoonShading()
    {
        using var moon = new EclipseMoonRenderer();
        var engine = new EclipseVortexEngine();
        engine.Initialize(false);
        engine.SetDark(true, fullMotion: true);

        // Warm up static atlas, LUTs, and JIT
        _ = moon.Render(new EclipseMoonLightState(0.4f, 0.3f, 0f, 0f, 0f, 0f), 180f);
        engine.SpawnOutwardVortex();
        for (int i = 0; i < 10; i++) engine.Step(1.0 / 60.0, fullMotion: true);

        long allocBeforeSim = GC.GetAllocatedBytesForCurrentThread();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < 120; i++)
        {
            engine.Step(1.0 / 60.0, fullMotion: true);
        }
        double simMsPerFrame = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds / 120.0;
        long allocSim = GC.GetAllocatedBytesForCurrentThread() - allocBeforeSim;

        long allocBeforeMoon = GC.GetAllocatedBytesForCurrentThread();
        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < 60; i++)
        {
            float p = i / 60f;
            _ = moon.Render(new EclipseMoonLightState(p, p, 0f, 0f, p > 0.9f ? 0.8f : 0f, 0f), 180f);
        }
        double moonMsPerFrame = System.Diagnostics.Stopwatch.GetElapsedTime(t1).TotalMilliseconds / 60.0;
        long allocMoon = GC.GetAllocatedBytesForCurrentThread() - allocBeforeMoon;

        Assert.Equal(0, allocSim);
        Assert.Equal(0, allocMoon);
        Assert.True(simMsPerFrame < 1.0, $"Vortex step too slow: {simMsPerFrame:F3} ms/frame");
        Assert.True(moonMsPerFrame < 2.5, $"Moon shading too slow: {moonMsPerFrame:F3} ms/frame");
    }

    [Fact]
    public void SeparatedTrailsGetSmallMasksAndTransitiveOverlapsStayTogether()
    {
        using var dc = new DrawingContext();
        var particles = new EclipseParticlePaths();
        particles.BeginFrame();
        var trails = new PathBuilder();
        trails.AddRect(new Rect(10, 10, 20, 10));
        trails.AddRect(new Rect(50, 10, 20, 10));
        trails.AddRect(new Rect(27, 11, 26, 8));
        trails.AddRect(new Rect(600, 400, 10, 10));
        particles.Fill(dc, trails.ToPathShared(), Color.White);
        var list = dc.Finish();
        Assert.Equal(2, list.CommandCount);
        Assert.Collection(list.Resources,
            group => Assert.Equal(new Rect(10, 10, 60, 10), Assert.IsType<VectorPath>(group).Bounds),
            group => Assert.Equal(new Rect(600, 400, 10, 10), Assert.IsType<VectorPath>(group).Bounds));
    }

    [Fact]
    public void MovingDustCannotOverwriteTheRecordedRestingStars()
    {
        using var dc = new DrawingContext();
        var particles = new EclipseParticlePaths();
        var dots = new PathBuilder();
        particles.BeginFrame();
        dots.AddCircle(new Point(35, 40), 1f);
        particles.Fill(dc, dots.ToPathShared(), Color.White, circles: 1);
        dots.Clear().AddCircle(new Point(88, 103), 2f).AddCircle(new Point(557, 380), 1f);
        particles.Fill(dc, dots.ToPathShared(), Color.White, circles: 2);
        dots.Clear().AddCircle(new Point(260, 207), 3f);
        var list = dc.Finish();
        Assert.Equal(3, list.CommandCount);
        Assert.Collection(list.Resources,
            item => Assert.Equal(new Point(36, 40), Assert.IsType<VectorPath>(item).Points[0]),
            item => Assert.Equal(new Point(90, 103), Assert.IsType<VectorPath>(item).Points[0]),
            item => Assert.Equal(new Point(558, 380), Assert.IsType<VectorPath>(item).Points[0]));
    }

    [Fact]
    public void TinyScaleUsesOneMaskToPreservePixelCoverage()
    {
        using var dc = new DrawingContext();
        dc.Transform(System.Numerics.Matrix3x2.CreateScale(0.125f));
        var trails = new PathBuilder().AddRect(new Rect(4, 6, 2, 3)).AddRect(new Rect(432, 161, 1, 1));
        var particles = new EclipseParticlePaths();
        particles.BeginFrame();
        var path = trails.ToPathShared();
        particles.Fill(dc, path, Color.White);
        Assert.Same(path, Assert.Single(dc.Finish().Resources));
    }

    [Fact]
    public void HiddenShowcaseStopsTwinklingAndWakesWithoutCatchingUp()
    {
        const string key = "AwA.Arc.PauseOffscreenDemos";
        bool previous = AppContext.TryGetSwitch(key, out bool value) && value;
        AppContext.SetSwitch(key, true);
        try
        {
            var toggle = new EclipseToggleControl { Mode = EclipseToggleMode.Stage, Width = 480f, Height = 320f, IsDark = true };
            using var host = CreateHarness(640f, 320f, new Div
            {
                Style = "position: absolute; top: 500px; left: 20px; width: 500px;",
                Children = [toggle],
            });

            double start = toggle.Engine.AmbientTime;
            AdvanceMs(host, 1000);
            Assert.Equal(start, toggle.Engine.AmbientTime);
            host.Pipeline.SetViewport(new Size(640f, 700f), 2f);
            host.RunFrames();
            AdvanceMs(host, 64);
            Assert.InRange(toggle.Engine.AmbientTime - start, 0.01, 0.10);
            host.Pipeline.SetViewport(new Size(640f, 320f), 2f);
            host.RunFrames();
            double paused = toggle.Engine.AmbientTime;
            AdvanceMs(host, 500);
            Assert.Equal(paused, toggle.Engine.AmbientTime);
            host.Root.Mount(new Div());
            host.Pipeline.SetViewport(new Size(640f, 900f), 2f);
            host.RunFrames();
            AdvanceMs(host, 96);
            Assert.Equal(paused, toggle.Engine.AmbientTime);
        }
        finally
        {
            AppContext.SetSwitch(key, previous);
        }
    }

    [Fact]
    public void IdleDarkAndWideAspect_ZeroBrushRebuildsAndCleanStarBounds()
    {
        // 1. Steady-state 30fps Dark mode (twinkling stars + breathing corona) must rebuild 0 gradient brushes!
        var darkToggle = new EclipseToggleControl { Mode = EclipseToggleMode.Stage, Width = 640f, Height = 480f, IsDark = true };
        using (var harness = CreateHarness(640f, 480f, darkToggle))
        {
            // Warm up initial frame
            harness.Clock.Advance(TimeSpan.FromMilliseconds(34));
            harness.RunFrames();
            int brushesAfterWarmup = darkToggle.Renderer.BrushBuildCount;
            Assert.True(brushesAfterWarmup > 0);

            // Advance 3 seconds of idle Dark mode breathing & star scintillation
            for (int f = 0; f < 90; f++)
            {
                harness.Clock.Advance(TimeSpan.FromMilliseconds(34));
                harness.RunFrames();
            }
            Assert.Equal(brushesAfterWarmup, darkToggle.Renderer.BrushBuildCount);
        }

        // 2. Non-4:3 widescreen viewport (16:9) renders cleanly with cached brushes and zero exceptions
        var wideToggle = new EclipseToggleControl { Mode = EclipseToggleMode.Stage, Width = 800f, Height = 450f, IsDark = true };
        using (var harness = CreateHarness(800f, 450f, wideToggle))
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(34));
            harness.RunFrames();
            int afterFirst = wideToggle.Renderer.BrushBuildCount;
            harness.Clock.Advance(TimeSpan.FromMilliseconds(34));
            harness.RunFrames();
            Assert.Equal(afterFirst, wideToggle.Renderer.BrushBuildCount);
        }

        // 3. Rapid reverse toggle mid-swirl must cleanly clear opposing particle streams (no CW/CCW collision!)
        var rapid = new EclipseVortexEngine();
        rapid.Initialize(false);
        rapid.SetDark(true, fullMotion: true);
        for (int i = 0; i < 40; i++) rapid.Step(1.0 / 60.0, fullMotion: true);
        Assert.True(rapid.OutwardCount > 0);

        rapid.SetDark(false, fullMotion: true);
        Assert.Equal(0, rapid.OutwardCount);
        Assert.Equal(0, rapid.PreSparkCount);
        Assert.True(rapid.InwardCount > 0);
    }

    [Fact]
    public void OutwardAndInwardVortexColors_MatchReferenceChromaticProgression()
    {
        // Swirl colour over time since totality: warm gold -> rose magenta -> violet
        var cGold = EclipseVortexEngine.EvaluateSwirlColor(0.08f);
        var cPink = EclipseVortexEngine.EvaluateSwirlColor(0.62f);
        var cViolet = EclipseVortexEngine.EvaluateSwirlColor(0.92f);

        Assert.True(cGold.R > 0.9f && cGold.G > 0.65f && cGold.B < 0.45f);
        Assert.True(cPink.R > 0.8f && cPink.B > 0.4f && cPink.G < 0.45f);
        Assert.True(cViolet.B > 0.8f && cViolet.R > 0.45f);

        // Inward over bright white sky: vivid saturated coral-orange/vermilion ink
        var cCoral = EclipseVortexEngine.EvaluateInwardColor(0.40f, skyLightness: 0.95f);
        Assert.True(cCoral.R > 0.85f && cCoral.G < 0.45f && cCoral.B < 0.40f);
    }

    [Fact]
    public void RenderVisualKeyframeSnapshots_ForSideBySideInspection()
    {
        string? outDir = Environment.GetEnvironmentVariable("ECLIPSE_SNAPSHOT_DIR");
        if (string.IsNullOrWhiteSpace(outDir))
        {
            outDir = Path.Combine(Path.GetTempPath(), "awa-eclipse-toggle-shots");
        }
        Directory.CreateDirectory(outDir);

        var toggle = new EclipseToggleControl
        {
            Mode = EclipseToggleMode.Stage,
            Width = 640f,
            Height = 480f,
            IsDark = false,
        };

        using var harness = CreateHarness(640f, 480f, toggle);

        // 1. Light resting (matches t=0.00)
        harness.SavePng(Path.Combine(outDir, "01_light_rest.png"));

        // 2. Partial Light -> Dark eclipse (matches t=1.67)
        toggle.Toggle();
        AdvanceMs(harness, 195);
        harness.SavePng(Path.Combine(outDir, "02_eclipse_partial.png"));

        // 3. Solar mane build-up sequence right before totality (matches t=1.77 .. 1.93)
        for (int k = 0; k < 4; k++)
        {
            AdvanceMs(harness, 32);
            harness.SavePng(Path.Combine(outDir, $"03_mane_{k}.png"));
        }
        harness.SavePng(Path.Combine(outDir, "03_diamond_ring.png"));

        // 4. Totality golden spiral burst (matches t=2.00)
        AdvanceMs(harness, 320);
        harness.SavePng(Path.Combine(outDir, "04_totality_gold_vortex.png"));

        // 5. Mid outward vortex magenta/rose/violet wave (matches t=2.67)
        AdvanceMs(harness, 720);
        harness.SavePng(Path.Combine(outDir, "05_vortex_magenta_violet.png"));

        // 6. Late outward vortex indigo/blue + inner stars gliding in to land (matches t=3.60..3.90)
        AdvanceMs(harness, 520);
        harness.SavePng(Path.Combine(outDir, "06_vortex_blue_stars.png"));

        // 6b. Outer stars finishing landing & blooming cross flares (matches t=4.20)
        AdvanceMs(harness, 580);
        harness.SavePng(Path.Combine(outDir, "06b_stars_landing.png"));

        // 7. Dark resting with serene corona & living twinkling stars (matches t=5.00)
        AdvanceMs(harness, 1400);
        harness.SavePng(Path.Combine(outDir, "07_dark_rest.png"));

        // 8. Dark -> Light burnt-orange crescent & dark moon silhouette (matches t=6.20)
        toggle.Toggle();
        AdvanceMs(harness, 105);
        harness.SavePng(Path.Combine(outDir, "08_sunrise_orange_crescent.png"));

        // 8b. Inner stars peeling off into CW streaks while outer cross star still gleams (matches t=6.35)
        AdvanceMs(harness, 160);
        harness.SavePng(Path.Combine(outDir, "08b_stars_peel_wave.png"));

        // 9. Dark -> Light mid reverse spiral (matches t=7.17)
        AdvanceMs(harness, 180);
        harness.SavePng(Path.Combine(outDir, "09_sunrise_mid_spiral.png"));

        // 10. Dark -> Light bright white sky with coral-vermilion streaks collapsing into sun (matches t=7.83)
        AdvanceMs(harness, 760);
        harness.SavePng(Path.Combine(outDir, "10_sunrise_coral_on_white.png"));

        Assert.True(File.Exists(Path.Combine(outDir, "01_light_rest.png")));
        Assert.True(File.Exists(Path.Combine(outDir, "10_sunrise_coral_on_white.png")));
    }

    [Fact]
    public void RenderSwirlSequence_KeyedToTimeSinceTotality()
    {
        string outDir = Environment.GetEnvironmentVariable("ECLIPSE_SNAPSHOT_DIR") ?? Path.Combine(Path.GetTempPath(), "awa-eclipse-toggle-shots");
        Directory.CreateDirectory(outDir);
        var toggle = new EclipseToggleControl { Mode = EclipseToggleMode.Stage, Width = 640f, Height = 480f, IsDark = false };
        using var harness = CreateHarness(640f, 480f, toggle);
        toggle.Toggle();

        float[] targets = [0.10f, 0.30f, 0.50f, 0.80f, 1.10f, 1.40f];
        int next = 0;
        for (int frame = 0; frame < 400 && next < targets.Length; frame++)
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
            var e = toggle.Engine;
            if (e.SwirlTime < 5f && e.SwirlTime >= targets[next])
            {
                harness.SavePng(Path.Combine(outDir, $"swirl_{next}.png"));
                next++;
            }
        }
        Assert.Equal(targets.Length, next);
    }

    [Fact]
    public void RenderSlowDragManeSequence()
    {
        string outDir = Environment.GetEnvironmentVariable("ECLIPSE_SNAPSHOT_DIR") ?? Path.Combine(Path.GetTempPath(), "awa-eclipse-toggle-shots");
        Directory.CreateDirectory(outDir);
        var toggle = new EclipseToggleControl { Mode = EclipseToggleMode.Stage, Width = 640f, Height = 480f, IsDark = false };
        using var harness = CreateHarness(640f, 480f, toggle);
        var e = toggle.Engine;
        e.BeginDrag();
        int shot = 0;
        // Slow drag from p=0.45 to p=0.93 over ~1.3 s (like a user scrubbing), capturing the mane as it builds up.
        for (int f = 0; f <= 80; f++)
        {
            e.UpdateDrag(0.45 + 0.48 * f / 80.0);
            toggle.StepSimulation(1.0 / 60.0);
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
            if (f is 40 or 60 or 80) harness.SavePng(Path.Combine(outDir, $"drag_mane_{shot++}.png"));
        }
        Assert.Equal(3, shot);
    }

    [Fact]
    public void RenderHalfwayAndCloseSequences()
    {
        string outDir = Environment.GetEnvironmentVariable("ECLIPSE_SNAPSHOT_DIR") ?? Path.Combine(Path.GetTempPath(), "awa-eclipse-toggle-shots");
        Directory.CreateDirectory(outDir);

        // A) Click Light -> Dark, capture every 2 frames during the first half of the glide.
        var a = new EclipseToggleControl { Mode = EclipseToggleMode.Stage, Width = 640f, Height = 480f, IsDark = false };
        using (var h = CreateHarness(640f, 480f, a))
        {
            a.Toggle();
            for (int f = 1; f <= 24; f++)
            {
                h.Clock.Advance(TimeSpan.FromMilliseconds(16));
                h.RunFrames();
                if (f % 3 == 0) h.SavePng(Path.Combine(outDir, $"half_{f / 3 - 1}_p{a.CurrentProgress:F2}.png"));
            }
        }

        // B) Dark -> Light close: capture at fixed times after the click.
        var b = new EclipseToggleControl { Mode = EclipseToggleMode.Stage, Width = 640f, Height = 480f, IsDark = true };
        using (var h = CreateHarness(640f, 480f, b))
        {
            for (int f = 0; f < 30; f++) { h.Clock.Advance(TimeSpan.FromMilliseconds(16)); h.RunFrames(); }
            b.Toggle();
            int[] ms = [100, 200, 300, 450, 600, 800, 1000, 1300, 1700, 2200];
            int elapsed = 0, k = 0;
            while (k < ms.Length)
            {
                h.Clock.Advance(TimeSpan.FromMilliseconds(16));
                h.RunFrames();
                elapsed += 16;
                if (elapsed >= ms[k]) { h.SavePng(Path.Combine(outDir, $"close_{k}.png")); k++; }
            }
        }
    }

    private static void AdvanceMs(TestHarness harness, int totalMs)
    {
        int steps = Math.Max(1, totalMs / 16);
        for (int i = 0; i < steps; i++)
        {
            harness.Clock.Advance(TimeSpan.FromMilliseconds(16));
            harness.RunFrames();
        }
    }

    private static TestHarness CreateHarness(float width, float height, Node node)
    {
        var fonts = new FontCollection();
        var textEngine = new DefaultTextEngine(fonts);
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), 2f);
        var clock = new ManualUIClock();
        var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);
        root.Mount(node);
        var harness = new TestHarness(pipeline, clock, backend, root);
        harness.RunFrames();
        return harness;
    }

    private sealed class TestHarness : IDisposable
    {
        public RenderPipeline Pipeline { get; }
        public ManualUIClock Clock { get; }
        public SoftwareRenderBackend Backend { get; }
        public UIRoot Root { get; }

        public TestHarness(RenderPipeline pipeline, ManualUIClock clock, SoftwareRenderBackend backend, UIRoot root)
        {
            Pipeline = pipeline;
            Clock = clock;
            Backend = backend;
            Root = root;
        }

        public void RunFrames()
        {
            for (int i = 0; i < 12; i++)
            {
                Root.RunFrame();
                if (!Root.NeedsFrame) return;
            }
        }

        public void SavePng(string path)
        {
            RunFrames();
            var px = PixelSize.FromSize(Pipeline.Viewport, Pipeline.Scale);
            using var target = (BitmapRenderTarget)Backend.CreateOffscreenTarget(px, Pipeline.Scale);
            target.Render(Pipeline.Frame, new RenderOptions(Color.Black));
            File.WriteAllBytes(path, PngCodec.Encode(target.Bitmap));
        }

        public void Dispose()
        {
            Root.Unmount();
            Backend.Dispose();
        }
    }
}
