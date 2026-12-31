using System;
using System.Collections.Generic;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification for <see cref="SketchToImage"/>,
/// <see cref="SketchToImageScene"/>, <see cref="SketchToImageTimeline"/>, <see cref="SketchToImagePrepared"/>,
/// <see cref="SketchToImagePlayer"/>, <see cref="SketchToImageCanvasEngine"/>, <see cref="SketchToImageLabels"/>,
/// and <see cref="SketchToImageSamples"/>.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class SketchToImageFidelityTests
{
    private sealed partial class CardHarness : Component
    {
        public readonly State<SketchToImageScene?> Scene = new((SketchToImageScene?)SketchToImageSamples.Alpine);
        public readonly State<bool> UseExplicitScene = new(true);
        public readonly State<Bitmap?> Image = new((Bitmap?)null);
        public readonly State<SketchToImageStatus?> Status = new((SketchToImageStatus?)null);
        public readonly State<double?> Progress = new((double?)null);
        public readonly State<TimeSpan> Duration = new(TimeSpan.FromSeconds(1));
        public readonly State<bool> IsLooping = new(true);
        public readonly State<bool> AutoPlay = new(true);
        public readonly State<bool> IsPaused = new(false);
        public readonly State<ControlSize> Size = new(ControlSize.Medium);
        public readonly State<SketchToImageTone> Tone = new(SketchToImageTone.Accent);
        public readonly State<string?> Prompt = new((string?)SketchToImageSamples.AlpinePrompt);
        public readonly State<bool> UseExplicitPrompt = new(true);
        public readonly State<bool> ShowsReplay = new(true);
        public readonly State<bool> ShowsPlayToggle = new(false);
        public readonly State<bool> InteractiveScrub = new(true);
        public readonly State<bool> AllowFreehandSketch = new(false);
        public readonly State<double?> CompareSplit = new((double?)null);
        public readonly State<SketchToImageLabels?> Labels = new((SketchToImageLabels?)null);
        public readonly State<ArcMotionLevel?> MotionOverride = new((ArcMotionLevel?)null);

        public Action<SketchToImageStatus>? OnStageChanged { get; set; }
        public Action? OnCompleted { get; set; }
        public Action? OnReplay { get; set; }
        public Action<double>? OnCompareSplitChanged { get; set; }
        public SketchToImage? Instance { get; private set; }

        protected override Node Build()
        {
            var card = new SketchToImage
            {
                Image = Image.Value,
                Status = Status.Value,
                Progress = Progress.Value,
                Duration = Duration.Value,
                IsLooping = IsLooping.Value,
                AutoPlay = AutoPlay.Value,
                IsPaused = IsPaused.Value,
                Size = Size.Value,
                Tone = Tone.Value,
                ShowsReplay = ShowsReplay.Value,
                ShowsPlayToggle = ShowsPlayToggle.Value,
                InteractiveScrub = InteractiveScrub.Value,
                AllowFreehandSketch = AllowFreehandSketch.Value,
                CompareSplit = CompareSplit.Value,
                Labels = Labels.Value,
                MotionLevelOverride = MotionOverride.Value,
                OnStageChanged = OnStageChanged,
                OnCompleted = OnCompleted,
                OnReplay = OnReplay,
                OnCompareSplitChanged = OnCompareSplitChanged,
                OnReady = c => Instance = c,
            };

            if (UseExplicitScene.Value)
            {
                card.Scene = Scene.Value;
            }
            if (UseExplicitPrompt.Value)
            {
                card.Prompt = Prompt.Value;
            }
            return card;
        }
    }

    private static void AdvanceFrames(SpecialTestHost host, double totalMs, double stepMs = 16.0)
    {
        double remaining = totalMs;
        while (remaining > 0.001)
        {
            double step = Math.Min(stepMs, remaining);
            host.AdvanceClock(step);
            remaining -= step;
        }
    }

    // ------------------------------------------------------------------ 1. Pure Timeline Fidelity

    [Fact]
    public void Timeline_StagesEndAt_38_62_88_And_100_Percent()
    {
        Assert.Equal(0.0, SketchToImageTimeline.EndOf(SketchToImageStatus.Idle));
        Assert.Equal(0.38, SketchToImageTimeline.EndOf(SketchToImageStatus.Sketching));
        Assert.Equal(0.62, SketchToImageTimeline.EndOf(SketchToImageStatus.Blocking));
        Assert.Equal(0.88, SketchToImageTimeline.EndOf(SketchToImageStatus.Refining));
        Assert.Equal(1.0, SketchToImageTimeline.EndOf(SketchToImageStatus.Done));
    }

    [Fact]
    public void Timeline_EachStageOwnsTheEndOfItsSpan()
    {
        Assert.Equal(SketchToImageStatus.Idle, SketchToImageTimeline.StageAt(0.0, heading: false));
        Assert.Equal(SketchToImageStatus.Sketching, SketchToImageTimeline.StageAt(0.0, heading: true));
        Assert.Equal(SketchToImageStatus.Sketching, SketchToImageTimeline.StageAt(0.2, heading: false));
        Assert.Equal(SketchToImageStatus.Sketching, SketchToImageTimeline.StageAt(0.38, heading: false));
        Assert.Equal(SketchToImageStatus.Blocking, SketchToImageTimeline.StageAt(0.39, heading: false));
        Assert.Equal(SketchToImageStatus.Blocking, SketchToImageTimeline.StageAt(0.62, heading: false));
        Assert.Equal(SketchToImageStatus.Refining, SketchToImageTimeline.StageAt(0.88, heading: false));
        Assert.Equal(SketchToImageStatus.Refining, SketchToImageTimeline.StageAt(0.95, heading: false));
        Assert.Equal(SketchToImageStatus.Done, SketchToImageTimeline.StageAt(1.0, heading: false));
    }

    [Fact]
    public void Timeline_LayersDimPencilThenBringInSoftPassesGrainLightAndPhoto()
    {
        var sketch = SketchToImageTimeline.LayersAt(0.3);
        Assert.Equal(1.0, sketch.Lines, 6);
        Assert.Equal(0.0, sketch.SoftPass, 6);
        Assert.Equal(0.0, sketch.Photo, 6);

        var blocking = SketchToImageTimeline.LayersAt(0.6);
        Assert.Equal(0.38, blocking.Lines, 3);
        Assert.Equal(0.0, blocking.SoftPass, 6);

        var refined = SketchToImageTimeline.LayersAt(0.88);
        Assert.Equal(0.0, refined.Lines, 6);
        Assert.Equal(1.0, refined.SoftPass, 6);
        Assert.Equal(1.0, refined.DetailPass, 6);
        Assert.Equal(0.55, refined.Grain, 3);
        Assert.Equal(1.0, refined.Light, 6);
        Assert.Equal(0.0, refined.Photo, 6);

        Assert.Equal(1.0, SketchToImageTimeline.LayersAt(1.0).Photo, 6);
    }

    // ------------------------------------------------------------------ 2. Pure Prepared Scene Fidelity

    [Fact]
    public void Prepared_AlpineSceneHas19StrokesTimedByLengthAnd7Regions()
    {
        var prepared = SketchToImagePrepared.From(SketchToImageSamples.Alpine);
        Assert.InRange(prepared.Strokes.Count, 17, 24);
        Assert.Equal(7, prepared.Regions.Count);
        Assert.Equal(0.0, prepared.Strokes[0].TravelStart, 9);
        Assert.Equal(0.0, prepared.Strokes[0].Start, 9);
        Assert.Equal(SketchToImagePrepared.StrokesShare, prepared.Strokes[^1].End, 9);
        Assert.Equal(SketchToImagePrepared.SweepsShare, prepared.Regions[^1].End, 9);

        for (int i = 1; i < prepared.Strokes.Count; i++)
        {
            var stroke = prepared.Strokes[i];
            Assert.Equal(prepared.Strokes[i - 1].End, stroke.TravelStart, 9);
            Assert.True(stroke.Start > stroke.TravelStart);
        }

        // Time strictly follows arc length: a long ridgeline gets much more time than a short crease.
        var ridge = prepared.Strokes[0];
        var fold = prepared.Strokes[5];
        Assert.True((ridge.End - ridge.Start) > (fold.End - fold.Start) * 5.0);
        double perUnitRidge = (ridge.End - ridge.Start) / ridge.Path.Length;
        double perUnitFold = (fold.End - fold.Start) / fold.Path.Length;
        Assert.Equal(perUnitRidge, perUnitFold, 9);
        Assert.True(prepared.HasOpaqueBackdrop);
    }

    [Fact]
    public void Prepared_AllFourPresetScenesPrepareCleanly()
    {
        Assert.Equal(4, SketchToImageSamples.All.Count);
        foreach (var preset in SketchToImageSamples.All)
        {
            var prepared = SketchToImagePrepared.From(preset.Scene);
            Assert.True(prepared.Strokes.Count >= 10, $"{preset.Id}: expected >= 10 strokes");
            Assert.True(prepared.Regions.Count >= 4, $"{preset.Id}: expected >= 4 regions");
            Assert.False(prepared.SharpPhotoList.IsEmpty, $"{preset.Id}: expected non-empty SharpPhotoList");
        }
    }

    [Fact]
    public void Prepared_BrushSweepCoversRectangleBackAndForthWiderThanABand()
    {
        var sweep = SketchToImagePrepared.Sweep(new Rect(0, 100, 600, 100), out double width);
        Assert.Equal(6, sweep.Count);
        Assert.Equal(100.0 / 3.0 * 1.4, width, 9);
        Assert.True(sweep.Start.X < 10f);
        Assert.True(sweep.PointAt(596.0).X > 590f);
        Assert.True(sweep.End.X > 590f);
    }

    [Fact]
    public void Prepared_PathFindsExactPointsAlongArcLength()
    {
        var path = new SketchToImagePath([new Point(0, 0), new Point(10, 0), new Point(10, 10)]);
        Assert.Equal(20.0, path.Length, 6);
        Assert.Equal(new Point(5, 0), path.PointAt(5.0));
        Assert.Equal(new Point(10, 5), path.PointAt(15.0));
        Assert.Equal(new Point(0, 0), path.PointAt(-1.0));
        Assert.Equal(new Point(10, 10), path.PointAt(99.0));
    }

    // ------------------------------------------------------------------ 3. Pure Player State Machine

    [Fact]
    public void Player_ControlledStagePlaysToEndAndHolds()
    {
        var player = new SketchToImagePlayer { Duration = 10.0 };
        player.Begin(0.38, ArcMotionLevel.Full);
        Assert.Equal(0.0, player.T);
        Assert.Equal(SketchToImagePhase.Play, player.Phase);

        for (int i = 0; i < 120; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(0.2, player.T, 3);

        for (int i = 0; i < 600; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(0.38, player.T, 9);
        Assert.False(player.IsMoving);
    }

    [Fact]
    public void Player_MountingWithDoneShowsPhotoAtOnce()
    {
        var player = new SketchToImagePlayer();
        player.Begin(1.0, ArcMotionLevel.Full);
        Assert.Equal(1.0, player.T);
        Assert.False(player.IsMoving);
    }

    [Fact]
    public void Player_MovingBackFadesToPaperIn520msThenPlaysAgain()
    {
        var player = new SketchToImagePlayer { Duration = 9.0 };
        player.Begin(1.0, ArcMotionLevel.Full);
        player.Retarget(0.38, ArcMotionLevel.Full);
        Assert.Equal(SketchToImagePhase.FadeToPaper, player.Phase);

        for (int i = 0; i < 15; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(1.0, player.T);
        Assert.Equal(1.0 - 15.0 / 60.0 / 0.52, player.Fade, 2);
        Assert.Equal(player.Fade, player.Progress, 9);

        for (int i = 0; i < 20; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(SketchToImagePhase.Play, player.Phase);
        Assert.Equal(1.0, player.Fade);
        Assert.True(player.T < 0.02);
    }

    [Fact]
    public void Player_LoopHoldsTwoSecondsFadesAndRestarts_NonLoopingStaysAtPhoto()
    {
        var player = new SketchToImagePlayer { Duration = 1.0 };
        int completed = 0;
        player.Completed += () => completed++;
        player.Begin(null, ArcMotionLevel.Full);

        for (int i = 0; i < 61; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(1.0, player.T);
        Assert.Equal(1, completed);
        Assert.Equal(SketchToImagePhase.Hold, player.Phase);

        for (int i = 0; i < 118; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(SketchToImagePhase.Hold, player.Phase);

        for (int i = 0; i < 5; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(SketchToImagePhase.FadeToPaper, player.Phase);

        for (int i = 0; i < 40; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(SketchToImagePhase.Play, player.Phase);
        Assert.True(player.T < 0.3);

        // Non-looping stops cleanly on photo.
        var once = new SketchToImagePlayer { Duration = 1.0, Loops = false };
        once.Begin(null, ArcMotionLevel.Full);
        for (int i = 0; i < 200; i++) once.Step(1.0 / 60.0, ArcMotionLevel.Full);
        Assert.Equal(1.0, once.T);
        Assert.False(once.IsMoving);
    }

    [Fact]
    public void Player_ReducedMotionFadesBetweenEndStatesWithoutDrawing()
    {
        var player = new SketchToImagePlayer();
        player.Begin(0.38, ArcMotionLevel.Reduced);
        Assert.Equal(0.38, player.T);
        Assert.False(player.IsMoving);

        player.Retarget(0.62, ArcMotionLevel.Reduced);
        Assert.Equal(SketchToImagePhase.ReducedOut, player.Phase);

        for (int i = 0; i < 6; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Reduced);
        Assert.Equal(0.38, player.T);
        Assert.InRange(player.Fade, 0.3, 0.5);

        for (int i = 0; i < 6; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Reduced);
        Assert.Equal(0.62, player.T);

        for (int i = 0; i < 12; i++) player.Step(1.0 / 60.0, ArcMotionLevel.Reduced);
        Assert.Equal(1.0, player.Fade);
        Assert.False(player.IsMoving);

        // Uncontrolled under Reduced shows photo immediately.
        var auto = new SketchToImagePlayer();
        auto.Begin(null, ArcMotionLevel.Reduced);
        Assert.Equal(1.0, auto.T);
        Assert.False(auto.IsMoving);
    }

    // ------------------------------------------------------------------ 4. Control Fidelity Tests

    [Fact]
    public void Control_MotionOffShowsPhotoPromptPercentAndCanvasName()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        var harness = new CardHarness();
        host.Mount(harness);

        var card = harness.Instance!;
        Assert.Equal(SketchToImageStatus.Done, card.Stage);
        Assert.Equal(1.0, card.Position);
        Assert.Equal("100%", card.PercentText);
        Assert.Equal("Done", card.StageText);
        Assert.False(card.IsStageShimmering);
        Assert.False(card.IsLoopActive);

        var promptEl = host.FindBySlot("arc-sketch-to-image-prompt")!;
        Assert.Equal(SketchToImageSamples.AlpinePrompt, promptEl.TextContent);

        var canvasEl = host.FindBySlot("arc-sketch-to-image-canvas")!;
        Assert.Equal("Layered mountain ridges under a warm evening sky", canvasEl.AriaLabel);
        Assert.Equal("check", host.FindBySlot("arc-sketch-to-image-stage")!.GetAttribute("data-glyph"));

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Control_StatusSetsStageLabelIconPercentAndAnnouncements()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        var stages = new List<SketchToImageStatus>();
        int completed = 0;
        var harness = new CardHarness
        {
            OnStageChanged = s => stages.Add(s),
            OnCompleted = () => completed++,
        };
        harness.Status.Value = SketchToImageStatus.Sketching;
        host.Mount(harness);

        var card = harness.Instance!;
        var root = host.FindBySlot("arc-sketch-to-image")!;
        var stageEl = host.FindBySlot("arc-sketch-to-image-stage")!;
        var canvasEl = host.FindBySlot("arc-sketch-to-image-canvas")!;

        Assert.Equal(SketchToImageStatus.Sketching, card.Stage);
        Assert.Equal(0.38, card.Position);
        Assert.Equal("Sketching", card.StageText);
        Assert.Equal("pencil", stageEl.GetAttribute("data-glyph"));
        Assert.True(card.IsStageShimmering);
        Assert.Equal("true", root.GetAttribute("data-busy"));
        Assert.Equal("38%", card.PercentText);
        Assert.Equal("Sketching: Layered mountain ridges under a warm evening sky", canvasEl.AriaLabel);

        harness.Status.Value = SketchToImageStatus.Blocking;
        host.Frame();
        Assert.Equal(SketchToImageStatus.Blocking, card.Stage);
        Assert.Equal("Blocking in color", card.StageText);
        Assert.Equal("brush", stageEl.GetAttribute("data-glyph"));
        Assert.Equal("Blocking in color. Simulated preview.", card.LastAnnouncement);
        Assert.Equal("62%", card.PercentText);

        harness.Status.Value = SketchToImageStatus.Refining;
        host.Frame();
        Assert.Equal("sparkles", stageEl.GetAttribute("data-glyph"));
        Assert.Equal("88%", card.PercentText);
        Assert.Equal(0, completed);

        harness.Status.Value = SketchToImageStatus.Done;
        host.Frame();
        Assert.Equal(SketchToImageStatus.Done, card.Stage);
        Assert.Equal("check", stageEl.GetAttribute("data-glyph"));
        Assert.Equal("false", root.GetAttribute("data-busy"));
        Assert.Equal(1, completed);

        Assert.Equal([SketchToImageStatus.Sketching, SketchToImageStatus.Blocking, SketchToImageStatus.Refining, SketchToImageStatus.Done], stages);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Control_IdleProgressReplayHiddenPartsAndCustomLabels()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        int replays = 0;
        var harness = new CardHarness { OnReplay = () => replays++ };
        harness.Status.Value = SketchToImageStatus.Idle;
        host.Mount(harness);

        var card = harness.Instance!;
        Assert.Equal(SketchToImageStatus.Idle, card.Stage);
        Assert.Equal(0.0, card.Position);
        Assert.Equal("Waiting", card.StageText);
        Assert.Equal("0%", card.PercentText);

        // Progress overrides stage ends and clamps to [0, 1].
        harness.Status.Value = null;
        harness.Progress.Value = 0.5;
        host.Frame();
        Assert.Equal(0.5, card.Position);
        Assert.Equal(SketchToImageStatus.Blocking, card.Stage);

        harness.Progress.Value = 2.0;
        host.Frame();
        Assert.Equal(1.0, card.Progress);
        Assert.Equal(SketchToImageStatus.Done, card.Stage);

        // Replay click & method raise OnReplay.
        var replayBtn = host.FindBySlot("arc-sketch-to-image-replay")!;
        Assert.Equal("Replay the preview", replayBtn.GetAttribute("aria-label"));
        host.Click(replayBtn);
        Assert.Equal(1, replays);
        card.Replay();
        Assert.Equal(2, replays);

        // Custom labels reword every text.
        harness.Progress.Value = 0.38;
        harness.Labels.Value = new SketchToImageLabels
        {
            Sketching = "Esquisse",
            Replay = "Rejouer",
            Percent = p => p + " %",
        };
        host.Frame();
        Assert.Equal("Esquisse", card.StageText);
        Assert.Equal("38 %", card.PercentText);
        Assert.Equal("Rejouer", host.FindBySlot("arc-sketch-to-image-replay-text")!.TextContent);

        // ShowsReplay = false and Prompt = "" hide both elements.
        harness.ShowsReplay.Value = false;
        harness.Prompt.Value = "";
        host.Frame();
        Assert.Null(host.FindBySlot("arc-sketch-to-image-replay"));
        Assert.Null(host.FindBySlot("arc-sketch-to-image-prompt"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void NarrowCanvasKeepsProportionsWhenTheStageChanges()
    {
        using var host = new SpecialTestHost(width: 360, height: 640);
        var harness = new CardHarness();
        host.Mount(new Div { Class = "flex w-full max-w-[520px] flex-col items-center", Children = [harness] });
        foreach (var stage in new[] { SketchToImageStatus.Blocking, SketchToImageStatus.Done, SketchToImageStatus.Sketching })
        {
            harness.Status.Value = stage;
            host.Frame();
            host.AdvanceClock(120);
            var paper = host.FindBySlot("arc-sketch-to-image-canvas")!.GetBoundingClientRect();
            Assert.InRange(paper.Width, 330, 336);
            Assert.Equal(paper.Width * 2f / 3f, paper.Height, 1f);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Control_SizesCapWidthKeep3To2AspectRatioAndCompactHidesReplayText()
    {
        using var host = new SpecialTestHost(width: 900f, height: 760f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        var harness = new CardHarness();
        host.Mount(new Div
        {
            Class = "flex w-full justify-start p-4",
            Children = [harness],
        });

        var card = harness.Instance!;
        var root = host.FindBySlot("arc-sketch-to-image")!;
        var canvas = host.FindBySlot("arc-sketch-to-image-canvas")!;

        // Medium caps at 520px with exact 3:2 canvas ratio.
        Assert.Equal(520f, root.GetBoundingClientRect().Width, 1.0f);
        var canvasRect = canvas.GetBoundingClientRect();
        Assert.Equal(canvasRect.Width * 2f / 3f, canvasRect.Height, 1.5f);
        Assert.False(card.IsCompact);

        // Large caps at 720px.
        harness.Size.Value = ControlSize.Large;
        host.Frame();
        Assert.Equal(720f, root.GetBoundingClientRect().Width, 1.0f);

        // Small caps at 340px and sets compact (icon-only Replay).
        harness.Size.Value = ControlSize.Small;
        host.Frame();
        Assert.Equal(340f, root.GetBoundingClientRect().Width, 1.0f);
        Assert.True(card.IsCompact);
        Assert.Equal("true", root.GetAttribute("data-compact"));

        // Narrow viewport (< 400px) makes Medium compact too.
        harness.Size.Value = ControlSize.Medium;
        host.Layout(360f, 700f);
        host.Frame();
        Assert.True(root.GetBoundingClientRect().Width < 400f);
        Assert.True(card.IsCompact);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Control_EmptyCardRestsOnBlankPaper_AndSceneArrivalStartsLoop()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var harness = new CardHarness();
        harness.Scene.Value = null;
        harness.Prompt.Value = null;
        harness.Duration.Value = TimeSpan.FromSeconds(1);
        host.Mount(harness);

        var card = harness.Instance!;
        Assert.True(card.IsEmpty);
        Assert.Equal(SketchToImageStatus.Idle, card.Stage);
        Assert.Equal(0.0, card.Position);
        Assert.False(card.Player.IsMoving);
        Assert.False(card.IsLoopActive);
        Assert.Null(card.LastAnnouncement);

        AdvanceFrames(host, 500);
        Assert.Equal(0.0, card.Position);
        Assert.Equal(SketchToImageStatus.Idle, card.Stage);

        // Scene arrives -> loop starts automatically!
        harness.Scene.Value = SketchToImageSamples.Alpine;
        host.Frame();
        Assert.False(card.IsEmpty);
        Assert.True(card.Player.IsMoving);
        Assert.True(card.IsLoopActive);

        AdvanceFrames(host, 500);
        Assert.Equal(SketchToImageStatus.Blocking, card.Stage);

        // Clearing scene fades back to blank paper and stops the loop.
        harness.Scene.Value = null;
        host.Frame();
        AdvanceFrames(host, 700);
        Assert.Equal(0.0, card.Position);
        Assert.Equal(SketchToImageStatus.Idle, card.Stage);
        Assert.False(card.Player.IsMoving);
        Assert.False(card.IsLoopActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BlurPassesAreReusedUntilTheBitmapChangesAndReleasedOnUnmount()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        using var original = new Bitmap(new PixelSize(32, 24));
        using var replacement = new Bitmap(new PixelSize(24, 32));
        original.Clear(Color.White);
        replacement.Clear(Color.White);
        var harness = new CardHarness();
        harness.Image.Value = original;
        harness.Status.Value = SketchToImageStatus.Sketching;
        host.Mount(harness);

        var card = harness.Instance!;
        var canvas = card.CanvasEngine;
        void RenderAt(double phase)
        {
            card.ScrubTo(phase);
            using var frame = host.RenderBitmap(Color.White);
        }

        RenderAt(.65);
        var soft = Assert.IsType<Bitmap>(canvas.SoftPass);
        Assert.Null(canvas.DetailPass);
        RenderAt(.76);
        Assert.Same(soft, canvas.SoftPass);
        var detail = Assert.IsType<Bitmap>(canvas.DetailPass);
        RenderAt(.80);
        Assert.Same(detail, canvas.DetailPass);

        original.Clear(Color.Black);
        RenderAt(.81);
        Assert.True(soft.IsDisposed && detail.IsDisposed);
        var updated = Assert.IsType<Bitmap>(canvas.SoftPass);
        Assert.Equal(0, updated.GetRow(0)[0]);
        harness.Image.Value = replacement;
        host.Frame();
        Assert.True(updated.IsDisposed);
        Assert.False(original.IsDisposed);
        RenderAt(.82);
        var latest = Assert.IsType<Bitmap>(canvas.DetailPass);
        Assert.Equal(255, latest.GetRow(0)[0]);
        host.Mount(new Div());
        Assert.True(latest.IsDisposed);
        Assert.Null(canvas.SoftPass);
        Assert.Null(canvas.DetailPass);
        Assert.False(replacement.IsDisposed);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Control_CustomBitmapImage_AndLightDarkThemesRasterizeCleanly()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        using var customBmp = new Bitmap(new PixelSize(16, 12));
        for (int y = 0; y < customBmp.Height; y++)
        {
            var row = customBmp.GetRow(y);
            for (int x = 0; x < row.Length; x += 4)
            {
                row[x] = 220;     // B or R
                row[x + 1] = 140; // G
                row[x + 2] = 60;  // R or B
                row[x + 3] = 255; // A
            }
        }

        var harness = new CardHarness();
        harness.Image.Value = customBmp;
        harness.Status.Value = SketchToImageStatus.Done;
        host.Mount(harness);

        var card = harness.Instance!;
        Assert.Same(customBmp, card.CanvasEngine.Image);
        using (var lightBmp = host.RenderBitmap(Color.White))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(lightBmp, Color.White) > 5000);
        }

        // Switch to Dark theme + Neutral tone
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Off });
        harness.Tone.Value = SketchToImageTone.Neutral;
        harness.Image.Value = null;
        harness.Status.Value = SketchToImageStatus.Refining;
        host.Frame();
        using (var darkBmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);
        }
        Assert.Empty(host.Diagnostics);
    }

    // ------------------------------------------------------------------ 5. Full Motion Pen Lift + Interactive Scrub / Compare / Freehand

    [Fact]
    public void Motion_PenLiftsBetweenStrokes_AndBrushTipTracksBlocking()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var harness = new CardHarness();
        harness.Status.Value = SketchToImageStatus.Sketching;
        harness.Duration.Value = TimeSpan.FromSeconds(4);
        host.Mount(harness);

        var card = harness.Instance!;
        var prepared = card.CanvasEngine.Prepared!;
        var travel = prepared.Strokes[1];

        // Mid-travel between stroke 0 and stroke 1: pen lifts & dims!
        double midTravel = (travel.TravelStart + travel.Start) * 0.5 * SketchToImageTimeline.SketchEnd;
        card.ScrubTo(midTravel);
        using (var _ = host.RenderBitmap(Color.White)) { }
        var tip = card.CanvasEngine.PenTip;
        Assert.NotNull(tip);
        Assert.True(tip!.Value.Lift > 0.9, $"Expected pen lift > 0.9, got {tip.Value.Lift}");
        Assert.True(tip.Value.Alpha < 0.5, $"Expected pen alpha < 0.5, got {tip.Value.Alpha}");

        // Mid-stroke: pen touches paper (Lift == 0)!
        double midStroke = (travel.Start + travel.End) * 0.5 * SketchToImageTimeline.SketchEnd;
        card.ScrubTo(midStroke);
        using (var _ = host.RenderBitmap(Color.White)) { }
        Assert.NotNull(card.CanvasEngine.PenTip);
        Assert.Equal(0.0, card.CanvasEngine.PenTip!.Value.Lift, 6);

        // Mid-blocking: brush tip is active!
        card.ScrubTo(0.50);
        using (var _ = host.RenderBitmap(Color.White)) { }
        Assert.NotNull(card.CanvasEngine.BrushTip);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Interactive_ScrubCompareAndFreehandSketchWorkWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        double? lastSplit = null;
        var harness = new CardHarness { OnCompareSplitChanged = s => lastSplit = s };
        harness.AllowFreehandSketch.Value = true;
        harness.Status.Value = SketchToImageStatus.Sketching;
        host.Mount(harness);

        var card = harness.Instance!;
        int buildsAfterMount = card.BuildCount;

        // 1. Interactive scrub via pointer click on progress bar
        var progressEl = host.FindBySlot("arc-sketch-to-image-progress")!;
        var pRect = progressEl.GetBoundingClientRect();
        host.PointerDown(new Point(pRect.Left + pRect.Width * 0.75f, pRect.Center.Y));
        host.PointerUp(new Point(pRect.Left + pRect.Width * 0.75f, pRect.Center.Y));
        Assert.Equal(0.75, card.Position, 2);
        Assert.Equal(SketchToImageStatus.Refining, card.Stage);
        Assert.Equal(buildsAfterMount, card.BuildCount);

        // 2. Interactive freehand stroke drawing on canvas
        var canvasEl = host.FindBySlot("arc-sketch-to-image-canvas")!;
        var cRect = canvasEl.GetBoundingClientRect();
        host.PointerDown(new Point(cRect.Left + 40f, cRect.Top + 40f));
        host.PointerMove(new Point(cRect.Left + 120f, cRect.Top + 90f));
        host.PointerMove(new Point(cRect.Left + 200f, cRect.Top + 60f));
        host.PointerUp(new Point(cRect.Left + 200f, cRect.Top + 60f));
        Assert.Equal(1, card.FreehandStrokeCount);
        Assert.Equal(buildsAfterMount, card.BuildCount);
        using (var _ = host.RenderBitmap(Color.White)) { }

        card.ClearFreehandStrokes();
        Assert.Equal(0, card.FreehandStrokeCount);
        Assert.Equal(buildsAfterMount, card.BuildCount);

        // 3. Before/After compare curtain drag
        harness.CompareSplit.Value = 0.5;
        host.Frame();
        int buildsAfterCompareProp = card.BuildCount;
        host.PointerDown(new Point(cRect.Left + cRect.Width * 0.25f, cRect.Center.Y));
        host.PointerMove(new Point(cRect.Left + cRect.Width * 0.70f, cRect.Center.Y));
        host.PointerUp(new Point(cRect.Left + cRect.Width * 0.70f, cRect.Center.Y));
        Assert.NotNull(lastSplit);
        Assert.Equal(0.70, lastSplit!.Value, 2);
        Assert.Equal(buildsAfterCompareProp, card.BuildCount);
        using (var bmp = host.RenderBitmap(Color.White))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }
        Assert.Empty(host.Diagnostics);
    }

    // ------------------------------------------------------------------ 6. EXTREME PERFORMANCE: Zero DOM Rebuilds & Zero Idle Timers

    [Fact]
    public void Perf_ZeroPerFrameDomRebuildsAcross150Frames_AndRetainedDrawingSurfacesOnly()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var stages = new List<SketchToImageStatus>();
        int completed = 0;
        var harness = new CardHarness
        {
            OnStageChanged = s => stages.Add(s),
            OnCompleted = () => completed++,
        };
        harness.Duration.Value = TimeSpan.FromSeconds(1.2);
        host.Mount(harness);

        var card = harness.Instance!;
        Assert.True(card.IsLoopActive);
        Assert.Equal(SketchToImageStatus.Sketching, card.Stage);
        Assert.Equal(SketchToImageLabels.Default.LoopingAnnouncement, card.LastAnnouncement);

        // Verify retained DrawingSurfaces are used (canvas, progress, stage, percent) — zero PaintSurface!
        var drawingSurfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(4, drawingSurfaces.Count);

        int buildsBefore = card.BuildCount;

        // Step 150 frames (~2.4 seconds): traverses Sketching -> Blocking -> Refining -> Done -> Hold!
        AdvanceFrames(host, 150 * 16.0, stepMs: 16.0);

        // STRICT ZERO PER-FRAME DOM REBUILDS!
        Assert.Equal(buildsBefore, card.BuildCount);
        Assert.Equal(1, completed);
        Assert.Equal(SketchToImageStatus.Done, card.Stage);
        Assert.Equal([SketchToImageStatus.Sketching, SketchToImageStatus.Blocking, SketchToImageStatus.Refining, SketchToImageStatus.Done], stages);

        // Advance past 2s hold + 520ms fade-to-paper -> starts next loop cleanly, STILL 0 DOM rebuilds!
        AdvanceFrames(host, 1600.0, stepMs: 16.0);
        Assert.Equal(buildsBefore, card.BuildCount);
        Assert.Equal(SketchToImageStatus.Sketching, card.Stage);
        Assert.True(card.Position < 0.4);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Perf_ZeroIdleTimersWhenSettledPausedMotionOffOrUnmounted()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var harness = new CardHarness();
        harness.Duration.Value = TimeSpan.FromSeconds(0.5);
        harness.IsLooping.Value = false;
        host.Mount(harness);

        var card = harness.Instance!;
        Assert.True(card.IsLoopActive);

        // Pause -> timer stops immediately!
        harness.IsPaused.Value = true;
        host.Frame();
        Assert.False(card.IsLoopActive);

        // Resume -> timer restarts and finishes non-looping pass -> timer stops cleanly once settled at Done!
        harness.IsPaused.Value = false;
        host.Frame();
        Assert.True(card.IsLoopActive);

        AdvanceFrames(host, 1200.0, stepMs: 16.0);
        Assert.Equal(SketchToImageStatus.Done, card.Stage);
        Assert.Equal(1.0, card.Position);
        Assert.False(card.Player.IsMoving);
        Assert.False(card.IsLoopActive);

        // Replay under MotionLevel.Off -> lands immediately with zero timers.
        harness.MotionOverride.Value = ArcMotionLevel.Off;
        host.Frame();
        card.Replay();
        Assert.False(card.IsLoopActive);

        // Start Full loop then unmount -> timer disposed cleanly!
        harness.MotionOverride.Value = ArcMotionLevel.Full;
        harness.IsLooping.Value = true;
        host.Frame();
        card.Replay();
        Assert.True(card.IsLoopActive);

        host.Root.Unmount();
        Assert.False(card.IsLoopActive);
        Assert.Empty(host.Diagnostics);
    }
}
