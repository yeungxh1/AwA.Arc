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
/// 1:1 Fidelity and extreme performance test suite for <see cref="TrainingRun"/> against official
/// <c>TKCode.Arc.Special.Ai/Ai/TrainingRun</c>.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class TrainingRunFidelityTests
{
    private static (SpecialTestHost Host, TrainingRun Card) MountRun(
        Action<TrainingRun>? setup = null,
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 720f)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        TrainingRun? mounted = null;
        var card = new TrainingRun
        {
            OnReady = r => mounted = r,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    [Theory]
    [InlineData(304, 654, 44, 242)]
    [InlineData(346, 654, 44, 242)]
    [InlineData(347, 626, 50, 218)]
    [InlineData(354, 626, 50, 218)]
    [InlineData(355, 678, 44, 242)]
    [InlineData(363, 650, 50, 218)]
    [InlineData(374, 640, 40, 218)]
    [InlineData(482, 640, 40, 218)]
    [InlineData(483, 558, 40, 218)]
    [InlineData(599, 548, 40, 218)]
    [InlineData(640, 548, 40, 218)]
    public void SupportTriage_AdaptsTheTitleStepReadoutAndDatasetToTheAvailableWidth(
        int width, int height, int heading, int chartHeight)
    {
        var (host, card) = MountRun(c =>
        {
            c.Simulation = TrainingRunSimulation.CreateSupportTriage();
            c.AutoPlay = false;
        }, width: width + 32, height: 900);
        using (host)
        {
            card.AdvanceSimulation(5.3);
            host.Frame();
            var surface = host.FindBySlot("arc-training-run")!;
            var head = host.FindBySlot("arc-training-run-head")!;
            var chart = host.FindBySlot("arc-training-run-chart")!;
            Assert.Equal(width, surface.GetBoundingClientRect().Width);
            Assert.Equal(heading, head.GetBoundingClientRect().Height);
            Assert.Equal(chartHeight, chart.GetBoundingClientRect().Height);
            Assert.Equal(height, surface.GetBoundingClientRect().Height);
            Assert.Contains("Training", head.GetAttribute("aria-label"));
            Assert.Contains(" / 1,860", card.ChartEngine.LegendTailText);
            Assert.Equal(width <= 482, card.IsNarrow);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void SupportTriage_QueueLoadingLossAndCompletionMatchTheExample()
    {
        var (host, card) = MountRun(c =>
        {
            c.Simulation = TrainingRunSimulation.CreateSupportTriage();
            c.AutoPlay = false;
        });
        using (host)
        {
            Assert.Equal(1860, card.EffectiveTotalSteps);
            Assert.Equal("Queued", card.StatusText);
            Assert.Equal("Step 0 / 1,860", card.ChartEngine.LegendTailText);
            card.AdvanceSimulation(1.4);
            Assert.True(card.IsStartingUp);
            Assert.Equal("Loading weights · 48,210 examples", card.EffectiveActivity);
            card.AdvanceSimulation(.8 + 440.0 / 1860 * 14);
            Assert.Equal(440, card.EffectiveStep);
            Assert.Equal("0.680", card.ChartEngine.LegendTrainText);
            Assert.Equal("0.812", card.ChartEngine.LegendValidationText);
            Assert.Equal(2, card.EffectiveEvents.Count);
            card.TriggerPause();
            card.AdvanceSimulation(2);
            Assert.Equal(440, card.EffectiveStep);
            Assert.Equal(2, card.EffectiveEvents.Count);
            card.TriggerResume();
            card.AdvanceSimulation(13);
            Assert.Equal(TrainingRunStatus.Completed, card.EffectiveStatus);
            Assert.Equal(187, card.EffectiveLoss.Count);
            Assert.Equal("0.262", card.ChartEngine.LegendTrainText);
            Assert.Equal("0.474", card.ChartEngine.LegendValidationText);
            Assert.Equal("$9.70", card.ComputeDefaultMetrics(card.Labels)[3].Value);
            Assert.Equal("ft:qwen3.8-max:arcwork:support-triage-v3", card.Simulation!.Endpoint);
        }
    }

    [Fact]
    public void SupportTriage_OutOfMemoryResumesFromLastEpochAndPreservesFailure()
    {
        var player = new TrainingRunPlayer(TrainingRunScenario.Oom, TrainingRunSimulation.CreateSupportTriage());
        player.Advance(11);
        Assert.Equal(TrainingRunStatus.Failed, player.Status);
        Assert.Equal(940, player.Step);
        Assert.Equal(TimeSpan.FromSeconds(566), player.Elapsed);
        Assert.Equal(.356, player.Loss[^1].Train!.Value, 3);
        player.Retry();
        Assert.Equal(620, player.Step);
        Assert.Equal(620, player.Loss[^1].Step);
        Assert.Equal("Resumed from checkpoint · epoch 1", player.Events[^1].Label);
        Assert.Equal(TrainingRunEventKind.Error, player.Events[^2].Kind);
        player.Advance(10);
        Assert.Equal(TrainingRunStatus.Completed, player.Status);
        Assert.Equal(1860, player.Step);
        player.Restart();
        Assert.Equal(TrainingRunStatus.Queued, player.Status);
        Assert.Empty(player.Loss);
        Assert.Empty(player.Events);
    }

    // ---- 1. Pure Format & Algorithm 1:1 Parity ----

    [Fact]
    public void Format_Loss_Count_Scientific_Time_AxisTop_Smooth_EpochOf_MatchOfficialSpec()
    {
        Assert.Equal("0.812", TrainingRunFormat.Loss(0.8124));
        Assert.Equal("2,400", TrainingRunFormat.Count(2400));

        var (m1, e1) = TrainingRunFormat.Scientific(0.000184);
        Assert.Equal(1.84, m1);
        Assert.Equal(-4, e1);
        Assert.Equal("1.84e-4", TrainingRunFormat.LearningRate(0.000184));
        Assert.Equal("0.00e0", TrainingRunFormat.LearningRate(0.0));
        Assert.Equal("0.00e0", TrainingRunFormat.LearningRate(double.NaN));

        var labels = TrainingRunLabels.Default;
        Assert.Equal("42s", TrainingRunFormat.Time(TimeSpan.FromSeconds(42), labels));
        Assert.Equal("12m 4s", TrainingRunFormat.Time(TimeSpan.FromMinutes(12).Add(TimeSpan.FromSeconds(4)), labels));
        Assert.Equal("1h 4m", TrainingRunFormat.Time(TimeSpan.FromHours(1).Add(TimeSpan.FromMinutes(4)), labels));
        Assert.Equal("0s", TrainingRunFormat.Time(TimeSpan.FromSeconds(-5), labels));

        // Debiased EMA smoothing (weight = 0.8): first sample equals raw, subsequent samples smooth smoothly
        var smooth = new List<double>();
        TrainingRunFormat.Smooth([2.0, 1.0, 1.0], smooth);
        Assert.Equal(3, smooth.Count);
        Assert.InRange(Math.Abs(smooth[0] - 2.0), 0, 1e-9);
        Assert.True(smooth[1] > 1.0 && smooth[1] < 2.0);
        Assert.True(smooth[2] < smooth[1]);

        // AxisTop: 8% headroom, step 0.1 (<1), 0.2 (<5), 1 (>=5)
        Assert.InRange(Math.Abs(TrainingRunFormat.AxisTop(2.3) - 2.6), 0, 1e-9);
        Assert.InRange(Math.Abs(TrainingRunFormat.AxisTop(0.5) - 0.6), 0, 1e-9);
        Assert.InRange(Math.Abs(TrainingRunFormat.AxisTop(6.0) - 7.0), 0, 1e-9);
        Assert.Equal("2.4", TrainingRunFormat.AxisLabel(2.4));
        Assert.Equal("0", TrainingRunFormat.AxisLabel(0.0));
        Assert.Equal("12", TrainingRunFormat.AxisLabel(12.3));

        // EpochOf: 1-based clamped
        Assert.Equal(1, TrainingRunFormat.EpochOf(0, 2400, 3));
        Assert.Equal(1, TrainingRunFormat.EpochOf(799, 2400, 3));
        Assert.Equal(2, TrainingRunFormat.EpochOf(800, 2400, 3));
        Assert.Equal(3, TrainingRunFormat.EpochOf(2399, 2400, 3));
        Assert.Equal(3, TrainingRunFormat.EpochOf(2400, 2400, 3));
    }

    // ---- 2. Deterministic TrainingRunPlayer 1:1 Parity ----

    [Fact]
    public void Player_HealthyScenario_ProgressesFromQueuedToCompletedDeterministically()
    {
        var player = new TrainingRunPlayer(TrainingRunScenario.Healthy);
        Assert.Equal(TrainingRunStatus.Queued, player.Status);
        Assert.Contains("2nd in queue", player.Activity, StringComparison.Ordinal);
        Assert.Empty(player.Loss);

        // Mid-queue -> next in queue
        player.Advance(1.5);
        Assert.Equal(TrainingRunStatus.Queued, player.Status);
        Assert.Contains("next in queue", player.Activity, StringComparison.Ordinal);

        // Enter Starting phase
        player.Advance(1.5);
        Assert.Equal(TrainingRunStatus.Running, player.Status);
        Assert.Empty(player.Loss);
        Assert.Contains("Loading the base model", player.Activity, StringComparison.Ordinal);

        // Finish Startup -> training begins
        player.Advance(2.0);
        Assert.Equal(TrainingRunStatus.Running, player.Status);
        Assert.Null(player.Activity);
        Assert.True(player.Step > 0);
        Assert.NotEmpty(player.Loss);
        Assert.NotEmpty(player.Events);
        Assert.Equal(TrainingRunEventKind.Start, player.Events[0].Kind);

        // Run to completion
        player.Advance(60.0);
        Assert.Equal(TrainingRunStatus.Completed, player.Status);
        Assert.Equal(TrainingRunPlayer.TotalSteps, player.Step);
        Assert.Null(player.Eta);
        Assert.False(player.IsMoving);
        Assert.Equal(240, player.Loss.Count);
        Assert.Equal(TrainingRunEventKind.Done, player.Events[^1].Kind);
        Assert.Contains(player.Events, e => e.Kind == TrainingRunEventKind.Warning && e.Step == TrainingRunPlayer.SpikeStep);
        Assert.Contains(player.Events, e => e.Kind == TrainingRunEventKind.Checkpoint && e.Step == 400);
        Assert.Contains(player.Events, e => e.Kind == TrainingRunEventKind.Epoch && e.Step == 800);
    }

    [Fact]
    public void Player_OomScenario_FailsAt940_AndRetryRollsBackToCheckpoint800ThenCompletes()
    {
        var player = new TrainingRunPlayer(TrainingRunScenario.Oom);
        player.Advance(30.0);

        Assert.Equal(TrainingRunStatus.Failed, player.Status);
        Assert.Equal(TrainingRunPlayer.OomStep, player.Step);
        Assert.Contains("CUDA out of memory", player.ErrorText, StringComparison.Ordinal);
        Assert.Equal(TrainingRunEventKind.Error, player.Events[^1].Kind);
        Assert.False(player.IsMoving);

        // Retry rolls back to checkpoint 800 and drops post-800 samples
        player.Retry();
        Assert.Equal(TrainingRunStatus.Running, player.Status);
        Assert.Equal(800, player.Step);
        Assert.Null(player.ErrorText);
        Assert.All(player.Loss, p => Assert.True(p.Step <= 800));
        Assert.Contains("800", player.Events[^1].Label, StringComparison.Ordinal);

        // Runs cleanly past 940 to Completed without failing a second time
        player.Advance(60.0);
        Assert.Equal(TrainingRunStatus.Completed, player.Status);
        Assert.Equal(TrainingRunPlayer.TotalSteps, player.Step);
    }

    // ---- 3. Interactive Actions: Pause, Resume, Two-Step Confirm Cancel, Retry, Restart, Deploy ----

    [Fact]
    public void Actions_TwoStepConfirmCancel_RevertsAfter3Seconds_AndCancelsOnSecondPress()
    {
        int cancelCount = 0;
        TrainingRunStatus? lastStatus = null;
        using var pair = Wrap(MountRun(r =>
        {
            r.AutoPlay = false;
            r.OnCancelRequested = () => cancelCount++;
            r.OnStatusChanged = s => lastStatus = s;
        }));
        var (host, card) = pair;

        card.AdvanceSimulation(6.0);
        host.Frame();
        Assert.Equal(TrainingRunStatus.Running, card.EffectiveStatus);

        var cancelBtn = host.FindBySlot("arc-training-run-cancel");
        Assert.NotNull(cancelBtn);

        // First press enters confirm window
        host.Click(cancelBtn!);
        Assert.True(card.IsConfirmingCancel);
        Assert.Equal(0, cancelCount);
        Assert.Contains("Confirm cancel", card.LastAnnouncement, StringComparison.Ordinal);

        // Wait 3.1s -> reverts automatically
        host.AdvanceClock(3100);
        Assert.False(card.IsConfirmingCancel);
        Assert.Equal(TrainingRunStatus.Running, card.EffectiveStatus);
        Assert.Equal(0, cancelCount);

        // Press twice within 3s -> cancels
        host.Click(host.FindBySlot("arc-training-run-cancel")!);
        Assert.True(card.IsConfirmingCancel);
        host.Click(host.FindBySlot("arc-training-run-cancel")!);
        Assert.False(card.IsConfirmingCancel);
        Assert.Equal(1, cancelCount);
        Assert.Equal(TrainingRunStatus.Cancelled, card.EffectiveStatus);
        Assert.Equal(TrainingRunStatus.Cancelled, lastStatus);
        Assert.NotNull(host.FindBySlot("arc-training-run-restart"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Actions_Pause_Resume_OomRetry_And_SimulatedDeployWithCopyEndpoint()
    {
        string? deployedEndpoint = null;
        string? copiedEndpoint = null;
        using var pair = Wrap(MountRun(r =>
        {
            r.Scenario = TrainingRunScenario.Oom;
            r.AutoPlay = false;
            r.OnDeployed = ep => deployedEndpoint = ep;
            r.OnCopyEndpoint = ep => copiedEndpoint = ep;
        }));
        var (host, card) = pair;

        // Advance into training
        card.AdvanceSimulation(8.0);
        host.Frame();
        Assert.Equal(TrainingRunStatus.Running, card.EffectiveStatus);

        // Pause -> let chart ease (~0.78s), 160ms status crossfade & 240ms event slide settle -> zero idle timers -> Resume
        host.Click(host.FindBySlot("arc-training-run-pause")!);
        Assert.Equal(TrainingRunStatus.Paused, card.EffectiveStatus);
        for (int f = 0; f < 65; f++) host.AdvanceClock(16);
        Assert.False(card.HasActiveTimer);
        host.Click(host.FindBySlot("arc-training-run-resume")!);
        Assert.Equal(TrainingRunStatus.Running, card.EffectiveStatus);

        // Advance to OOM at 940 -> click Retry -> roll back to 800
        card.AdvanceSimulation(25.0);
        host.Frame();
        Assert.Equal(TrainingRunStatus.Failed, card.EffectiveStatus);
        Assert.StartsWith("error:", card.FooterInfoEngine.FooterKey, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-training-run-retry")!);
        Assert.Equal(TrainingRunStatus.Running, card.EffectiveStatus);
        Assert.Equal(800, card.EffectiveStep);

        // Complete run -> completion metrics shown -> Deploy -> Copy endpoint
        card.AdvanceSimulation(60.0);
        host.Frame();
        Assert.Equal(TrainingRunStatus.Completed, card.EffectiveStatus);
        Assert.True(card.StatsEngine.ShowsMetrics);
        Assert.Equal("Train loss", card.StatsEngine.MetricAt(0)!.Label);
        Assert.Equal("Validation loss", card.StatsEngine.MetricAt(1)!.Label);
        Assert.Equal("Steps", card.StatsEngine.MetricAt(2)!.Label);
        Assert.Equal("Duration", card.StatsEngine.MetricAt(3)!.Label);

        var deployBtn = host.FindBySlot("arc-training-run-deploy");
        Assert.NotNull(deployBtn);
        host.Click(deployBtn!);
        Assert.Equal(TrainingRun.DeployState.Deploying, card.CurrentDeployState);

        // Advance clock past simulated 1.6s deploy duration
        host.AdvanceClock(1700);
        Assert.Equal(TrainingRun.DeployState.Deployed, card.CurrentDeployState);
        Assert.NotNull(deployedEndpoint);
        Assert.StartsWith("deployed:", card.FooterInfoEngine.FooterKey, StringComparison.Ordinal);

        var copyBtn = host.FindBySlot("arc-training-run-copy-endpoint");
        Assert.NotNull(copyBtn);
        host.Click(copyBtn!);
        Assert.Equal(deployedEndpoint, copiedEndpoint);

        // Run again resets deploy and restarts from Queued
        host.Click(host.FindBySlot("arc-training-run-restart")!);
        Assert.Equal(TrainingRunStatus.Queued, card.EffectiveStatus);
        Assert.Equal(TrainingRun.DeployState.Idle, card.CurrentDeployState);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task DeployHandler_FailureShowsRetryDeploy_AndSubsequentSuccessDeploys()
    {
        int attempt = 0;
        var tcs1 = new TaskCompletionSource<string?>();
        var tcs2 = new TaskCompletionSource<string?>();

        using var pair = Wrap(MountRun(r =>
        {
            r.Status = TrainingRunStatus.Completed;
            r.Step = 1200;
            r.TotalSteps = 1200;
            r.Epochs = 3;
            r.Curve = [new(100, 1.8, 1.9), new(1200, 0.52, 0.64)];
            r.DeployHandler = _ => ++attempt == 1 ? tcs1.Task : tcs2.Task;
        }, level: ArcMotionLevel.Off));
        var (host, card) = pair;

        host.Click(host.FindBySlot("arc-training-run-deploy")!);
        Assert.Equal(TrainingRun.DeployState.Deploying, card.CurrentDeployState);

        tcs1.SetException(new InvalidOperationException("Quota exceeded"));
        await Task.Yield();
        host.Frame();

        Assert.Equal(TrainingRun.DeployState.Failed, card.CurrentDeployState);
        Assert.Equal("Quota exceeded", card.DeployError);
        Assert.Contains("Quota exceeded", card.FooterInfoEngine.FooterKey, StringComparison.Ordinal);

        // Retry deploy succeeds
        host.Click(host.FindBySlot("arc-training-run-deploy")!);
        tcs2.SetResult("https://api.example/v1/ft-01");
        await Task.Yield();
        host.Frame();

        Assert.Equal(TrainingRun.DeployState.Deployed, card.CurrentDeployState);
        Assert.Equal("https://api.example/v1/ft-01", card.Endpoint);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Chart Crosshair Scrubbing, Keyboard Inspection & Floating Tooltip (0 DOM Rebuilds!) ----

    [Fact]
    public void Chart_PointerScrubbingAndKeyboardInspection_UpdateLegendWithZeroDomRebuilds()
    {
        int? lastInspected = null;
        using var pair = Wrap(MountRun(r =>
        {
            r.AutoPlay = false;
            r.OnInspectedChanged = idx => lastInspected = idx;
        }, level: ArcMotionLevel.Off));
        var (host, card) = pair;

        card.AdvanceSimulation(20.0);
        host.Frame();
        Assert.True(card.ChartEngine.Points.Count >= 50);

        var chartEl = host.FindBySlot("arc-training-run-chart");
        Assert.NotNull(chartEl);
        int buildsBefore = card.BuildCount;

        // Pointer scrub across multiple x coordinates
        var rect = chartEl!.GetBoundingClientRect();
        for (int i = 1; i <= 10; i++)
        {
            float px = rect.X + 40f + (rect.Width - 60f) * (i / 10f);
            host.MoveTo(new Point(px, rect.Y + 90f));
        }

        Assert.NotNull(card.ChartEngine.InspectedIndex);
        Assert.NotNull(lastInspected);
        Assert.StartsWith("step ", card.ChartEngine.LegendTailText, StringComparison.Ordinal);
        Assert.Equal("true", host.FindBySlot("arc-training-run")!.GetAttribute("data-inspecting"));

        // Keyboard ArrowLeft, Shift+ArrowLeft, Home, End, Escape
        host.KeyDown(chartEl, PhysicalKey.Home);
        Assert.Equal(0, card.ChartEngine.InspectedIndex);
        host.KeyDown(chartEl, PhysicalKey.ArrowRight);
        Assert.Equal(1, card.ChartEngine.InspectedIndex);
        host.KeyDown(chartEl, PhysicalKey.ArrowRight, mods: KeyModifiers.Shift);
        Assert.Equal(11, card.ChartEngine.InspectedIndex);
        host.KeyDown(chartEl, PhysicalKey.End);
        Assert.Equal(card.ChartEngine.Points.Count - 1, card.ChartEngine.InspectedIndex);
        host.KeyDown(chartEl, PhysicalKey.Escape);
        Assert.Null(card.ChartEngine.InspectedIndex);
        Assert.StartsWith("Epoch ", card.ChartEngine.LegendTailText, StringComparison.Ordinal);

        // STRICT 0 DOM rebuilds across all pointer scrubbing & keyboard inspection!
        Assert.Equal(buildsBefore, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Apply(TrainingRunProgress) Streaming & Event Slide Spring ----

    [Fact]
    public void Apply_StreamsUpdatesAndSlidesSingleNewEventWithZeroDomRebuilds()
    {
        using var pair = Wrap(MountRun(r =>
        {
            r.Status = TrainingRunStatus.Running;
            r.TotalSteps = 1000;
            r.Epochs = 2;
            r.AddEvent(new TrainingRunEvent("e1", TrainingRunEventKind.Start, "Started", 0));
        }, level: ArcMotionLevel.Full));
        var (host, card) = pair;

        int buildsBefore = card.BuildCount;

        for (int i = 1; i <= 25; i++)
        {
            int step = i * 20;
            card.Apply(new TrainingRunProgress
            {
                Step = step,
                LearningRate = 2e-4 * (1.0 - step / 1200.0),
                Elapsed = TimeSpan.FromSeconds(step * 0.5),
                Eta = TimeSpan.FromSeconds((1000 - step) * 0.5),
                Loss = new TrainingRunLossPoint(step, 2.2 * Math.Exp(-step / 300.0) + 0.4, step % 100 == 0 ? 2.3 * Math.Exp(-step / 310.0) + 0.45 : null),
            });
        }

        // Single new event triggers 0.24s spring slide
        card.Apply(new TrainingRunProgress
        {
            Event = new TrainingRunEvent("e2", TrainingRunEventKind.Checkpoint, "Checkpoint saved", 500),
        });
        Assert.Equal(0.0, card.EventListEngine.SlideProgress);
        Assert.Equal("Checkpoint saved", card.EventListEngine.RowText(0));
        Assert.Equal("Started", card.EventListEngine.RowText(1));

        // Advance spring to settle
        for (int f = 0; f < 30; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(card.EventListEngine.SlideProgress > 0.99);

        // 0 DOM rebuilds across 25 streamed progress updates + 30 animation frames!
        Assert.Equal(buildsBefore, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds Over 180+ Frames & Zero Idle Timers ----

    [Fact]
    public void Performance_ZeroDomRebuildsAcross180LiveTrainingFrames_AndZeroIdleTimersWhenSettled()
    {
        using var pair = Wrap(MountRun(r =>
        {
            r.Scenario = TrainingRunScenario.Healthy;
            r.AutoPlay = true;
        }, level: ArcMotionLevel.Full));
        var (host, card) = pair;

        // Advance past Queued -> Running so we measure 180+ continuous live training frames
        card.AdvanceSimulation(5.0);
        host.Frame();
        Assert.Equal(TrainingRunStatus.Running, card.EffectiveStatus);
        Assert.True(card.HasActiveTimer);

        int buildCountBefore = card.BuildCount;
        int stepBefore = card.EffectiveStep;

        // Run 180 consecutive 16 ms frames (2.88 s of live training, curve easing, rolling KPI wheels, spinner & head pulse)
        for (int frame = 0; frame < 180; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.True(card.EffectiveStep > stepBefore + 100, $"Expected training steps to advance, before={stepBefore}, after={card.EffectiveStep}");
        Assert.Equal(buildCountBefore, card.BuildCount);

        // Software rasterization check during live training
        using (var bmp = host.RenderBitmap(Color.White))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 2000);
        }

        // Pausing immediately stops the clock (zero idle timers)
        card.IsPaused = true;
        host.Frame();
        Assert.False(card.HasActiveTimer);

        // Unpause, complete the run, let chart exponential easing (tau=0.12s over ~2200 steps -> ~1.1s) and crossfades settle -> zero idle timers!
        card.IsPaused = false;
        card.AdvanceSimulation(60.0);
        for (int frame = 0; frame < 85; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(TrainingRunStatus.Completed, card.EffectiveStatus);
        Assert.False(card.HasActiveTimer);

        // Unmounting guarantees no dangling timers
        host.Root.Unmount();
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 7. Responsive Narrow Layout, Light/Dark OKLCH Rendering & Motion Levels ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void Visual_LightDarkAndMotionLevels_RasterizeCleanly(ArcAppearance appearance, ArcMotionLevel motion)
    {
        Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var pair = Wrap(MountRun(r =>
        {
            r.AutoPlay = false;
        }, level: motion, appearance: appearance));
        var (host, card) = pair;

        card.AdvanceSimulation(18.0);
        host.Frame();
        host.AdvanceClock(32);

        using var bmp = host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 1500, $"Expected rich painted pixels in {appearance}/{motion}, got {painted}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Responsive_NarrowCardBelow440px_UsesValLegendAnd2x2Stats()
    {
        using var pair = Wrap(MountRun(r =>
        {
            r.ContainerWidthOverride = 400;
            r.AutoPlay = false;
        }, level: ArcMotionLevel.Off, width: 480f));
        var (host, card) = pair;

        card.AdvanceSimulation(15.0);
        host.Frame();

        Assert.True(card.IsNarrow);
        Assert.Equal("Val", card.ChartEngine.LegendValidationLabel);
        Assert.Equal("true", host.FindBySlot("arc-training-run")!.GetAttribute("data-narrow"));
        Assert.True(card.StatsEngine.Measure(368f).Height > TrainingRunTokens.StatRowHeight * 1.5f);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 8. 100% Backward Compatibility with Legacy API ----

    [Fact]
    public void BackwardCompatibility_LegacyRecordAndPropertyApiWorksSeamlessly()
    {
        TrainingRunLossPoint[] legacyCurve =
        [
            new(0, 2.42, 2.48),
            new(400, 1.18, 1.29),
            new(800, 0.76, 0.89),
            new(1200, 0.54, 0.72),
        ];
        TrainingRunEvent[] legacyEvents =
        [
            new(0, "Job started"),
            new(400, "Epoch 1 completed"),
            new(800, "Loss spike warning", IsWarning: true),
        ];

        Assert.Equal(2.42, legacyCurve[0].TrainLoss);
        Assert.Equal(2.48, legacyCurve[0].ValidationLoss);
        Assert.Equal("Loss spike warning", legacyEvents[2].Message);
        Assert.True(legacyEvents[2].IsWarning);

        using var pair = Wrap(MountRun(r =>
        {
            r.JobName = "legacy-job";
            r.BaseModel = "llama-3.3-8b";
            r.DatasetName = "org/legacy-ds";
            r.TotalSteps = 1200;
            r.Epochs = 3;
            r.Curve = legacyCurve;
            r.Events = legacyEvents;
            r.AutoPlay = false;
        }, level: ArcMotionLevel.Off));
        var (host, card) = pair;

        Assert.NotNull(host.FindBySlot("arc-training-run"));
        Assert.NotNull(host.FindBySlot("arc-training-run-chart"));
        Assert.NotNull(host.FindBySlot("arc-training-run-events"));
        Assert.Equal("legacy-job", card.DisplayName);
        Assert.Equal("llama-3.3-8b", card.DisplayModel!.Name);
        Assert.Equal("org/legacy-ds", card.DisplayDataset!.Name);
        Assert.Equal(4, card.ChartEngine.Points.Count);
        Assert.Equal("Loss spike warning", card.EventListEngine.RowText(0));
        Assert.Equal(TrainingRunEventKind.Warning, card.EventListEngine.RowKind(0));
        Assert.Empty(host.Diagnostics);
    }

    private sealed class DisposablePair(SpecialTestHost host, TrainingRun card) : IDisposable
    {
        public void Deconstruct(out SpecialTestHost hostOut, out TrainingRun cardOut)
        {
            hostOut = host;
            cardOut = card;
        }

        public void Dispose() => host.Dispose();
    }

    private static DisposablePair Wrap((SpecialTestHost Host, TrainingRun Card) pair) => new(pair.Host, pair.Card);
}
