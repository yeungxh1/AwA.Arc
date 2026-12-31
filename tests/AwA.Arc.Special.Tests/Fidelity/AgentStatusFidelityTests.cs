using System;
using System.Collections.Generic;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="AgentStatus"/> against official
/// <c>TKCode.Arc.Special.Ai.AgentStatus</c>:
/// <list type="bullet">
///   <item>Pure formatting (<c>Timer</c>, <c>Total</c>, <c>TotalSpoken</c>, <c>StepDuration</c>, <c>LiveStepDuration</c>) and <see cref="AgentStatusLabels"/> parity.</item>
///   <item><see cref="AgentStatusRunClock"/> active-time accounting (counts Working &amp; NeedsInput, excludes Paused &amp; Failed stretches, per-step <c>ActiveBetween</c>).</item>
///   <item>Event-driven <see cref="AgentRunSimulation"/> exact Coding &amp; Research beats, live counts, approval gate Approve/Deny, first-attempt failure Retry, Pause/Resume, Stop, and Replay.</item>
///   <item>Host data precedence, SettleAfter auto-settle to Ready, 1600 ms Open run confirmation, Escape collapse, compact &lt; 400 px mode, and Light/Dark OKLCH rendering.</item>
///   <item>Face orb / rolling labels / 400°/s spinner / 480 ms segment fills / step list eviction &amp; Full/Reduced/Off motion parity.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant across 180+ frames and transitions) and 0 idle timers when idle/paused/settled/unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AgentStatusFidelityTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static (SpecialTestHost Host, AgentStatus Status) MountStatus(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 640f,
        Action<AgentStatus>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        AgentStatus? mounted = null;
        var pill = new AgentStatus
        {
            OnReady = p => mounted = p,
        };
        setup?.Invoke(pill);
        host.Mount(new Div
        {
            Class = "p-6 flex items-start justify-center bg-background",
            Children = [pill],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    // ---- 1. Pure Formatting & Labels Parity (1:1 TKCode.Arc AgentStatusFormatTests) ----

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(999, "0:00")]
    [InlineData(1000, "0:01")]
    [InlineData(10_000, "0:10")]
    [InlineData(85_000, "1:25")]
    [InlineData(140_900, "2:20")]
    [InlineData(3_727_000, "1:02:07")]
    public void Timer_Is_Whole_Seconds_Rounded_Down(double ms, string expected)
        => Assert.Equal(expected, AgentStatusFormat.Timer(TimeSpan.FromMilliseconds(ms)));

    [Theory]
    [InlineData(142_940, "2m 23s")]
    [InlineData(13_400, "13s")]
    [InlineData(11_190, "11s")]
    [InlineData(14_450, "14s")]
    [InlineData(59_400, "59s")]
    [InlineData(60_000, "1m 0s")]
    [InlineData(7_000, "7s")]
    [InlineData(3_840_000, "1h 4m")]
    public void Total_Is_Rounded_To_Whole_Seconds(double ms, string expected)
        => Assert.Equal(expected, AgentStatusFormat.Total(TimeSpan.FromMilliseconds(ms)));

    [Theory]
    [InlineData(142_940, "2 minutes 23 seconds")]
    [InlineData(14_450, "14 seconds")]
    [InlineData(1_000, "1 second")]
    [InlineData(60_000, "1 minute")]
    public void Spoken_Totals_Use_Whole_Words(double ms, string expected)
        => Assert.Equal(expected, AgentStatusFormat.TotalSpoken(TimeSpan.FromMilliseconds(ms)));

    [Theory]
    [InlineData(1499, "1.5s")]
    [InlineData(1917, "1.9s")]
    [InlineData(2533, "2.5s")]
    [InlineData(3316, "3.3s")]
    [InlineData(1449, "1.4s")]
    [InlineData(40, "0.0s")]
    public void Step_Durations_Have_One_Decimal(double ms, string expected)
        => Assert.Equal(expected, AgentStatusFormat.StepDuration(TimeSpan.FromMilliseconds(ms)));

    [Theory]
    [InlineData(0, "0s")]
    [InlineData(1999, "1s")]
    [InlineData(129_000, "129s")]
    public void Live_Step_Times_Are_Whole_Seconds_Without_Minutes(double ms, string expected)
        => Assert.Equal(expected, AgentStatusFormat.LiveStepDuration(TimeSpan.FromMilliseconds(ms)));

    [Fact]
    public void Billing_ExpandsWithTwoRows_AndReturnsToThePill()
    {
        var clock = new AgentStatusManualScheduler(T0);
        using var simulation = new AgentRunSimulation(AgentRunScenario.CreateBilling(), clock);
        var (host, status) = MountStatus(ArcMotionLevel.Off, setup: s =>
        {
            s.Scheduler = clock;
            s.Simulation = simulation;
        });
        using (host)
        {
            var surface = host.FindBySlot("arc-agent-status-surface")!;
            var toggle = host.FindBySlot("arc-agent-status-toggle")!;
            clock.Advance(3000);
            host.Frame();
            Assert.Equal("Searching for prorateInvoice", status.Face.LabelText);
            host.Click(toggle);
            Assert.Equal("true", surface.GetAttribute("data-floating"));
            Assert.Equal(384f, surface.BoundingRect.Width);
            Assert.Equal(199f, surface.BoundingRect.Height);
            Assert.Equal(32f, host.FindBySlot("arc-agent-status-pause")!.BoundingRect.Height);
            host.KeyDown(toggle, PhysicalKey.Escape);
            Assert.Equal("false", surface.GetAttribute("data-floating"));
            Assert.Equal(40f, surface.BoundingRect.Height);
        }
    }

    [Fact]
    public void Billing_And_Research_Both_Pause_At_Their_Decision_And_Can_Finish()
    {
        var clock = new AgentStatusManualScheduler(T0);
        using var coding = new AgentRunSimulation(AgentRunScenario.CreateBilling(), clock);
        coding.Start();
        clock.Advance(20_000);
        Assert.Equal(AgentStatusRunState.NeedsInput, coding.Status);
        Assert.Equal("Needs your approval to run git push", coding.Activity?.Label);
        Assert.Equal("Found 4 call sites", coding.Steps[1].Label);
        Assert.Equal("Passed 12 of 12 tests", coding.Steps[4].Label);
        Assert.Equal("Waiting for approval to run git push", coding.Steps[5].Label);
        coding.Approve();
        clock.Advance(1440);
        Assert.Equal("6 files changed", coding.Activity?.Label);
        Assert.Equal("Pushed fix/proration-rounding", coding.Steps[5].Label);

        using var research = new AgentRunSimulation(AgentRunScenario.CreateResearchBrief(), clock);
        research.Start();
        clock.Advance(20_000);
        Assert.Equal(AgentStatusRunState.Failed, research.Status);
        Assert.Equal("Fetch failed · 2 sources timed out", research.Activity?.Label);
        Assert.Equal("2 sources timed out", research.Steps[2].Label);
        research.Retry();
        Assert.Equal(5, research.Activity?.ProgressValue);
        clock.Advance(10_000);
        Assert.Equal("9 sources cited", research.Activity?.Label);
        Assert.Equal(0, clock.PendingCount);
    }

    [Fact]
    public void Labels_Build_Measured_Sentences()
    {
        var labels = new AgentStatusLabels();
        Assert.Equal("Done in 2m 23s · 5 files touched", labels.DoneIn("2m 23s", "5 files touched"));
        Assert.Equal("Done in 7s", labels.DoneIn("7s", null));
        Assert.Equal("Stopped after 7s", labels.StoppedAfter("7s"));
        Assert.Equal("Step 3 of 6", labels.StepOf(3, 6));
        Assert.Equal("6 of 6 steps", labels.StepsFinished(6, 6));
        Assert.Equal("4 of 6 steps finished", labels.ProgressValueText(4, 6));
        Assert.Equal("8 of 12", labels.Count(8, 12));
        Assert.Equal("Atlas: Checking specs 8 of 12, 0:09 elapsed", labels.PillName("Atlas", "Checking specs 8 of 12", "0:09"));
        Assert.Equal("Atlas: Ready", labels.PillName("Atlas", "Ready", null));
        Assert.Equal("Atlas: done in 14 seconds, 5 files touched", labels.Announcement("Atlas", "done in 14 seconds, 5 files touched", null));
        Assert.Equal("Atlas: Paused. Paused. Held.", labels.Announcement("Atlas", "Paused", "Paused. Held."));
    }

    // ---- 2. Active-Time Run Clock Parity ----

    [Fact]
    public void RunClock_Counts_Working_And_Waiting_Excludes_Paused_And_Failed_And_Computes_Step_ActiveBetween()
    {
        var clock = new AgentStatusRunClock();
        clock.SetStartedAt(T0);
        clock.Observe(AgentStatusRunState.Working, T0);
        Assert.Equal(TimeSpan.FromSeconds(10), clock.Elapsed(T0.AddSeconds(10)));

        // WaitingApproval / NeedsInput counts as active time
        clock.Observe(AgentStatusRunState.NeedsInput, T0.AddSeconds(10));
        Assert.Equal(TimeSpan.FromSeconds(40), clock.Elapsed(T0.AddSeconds(40)));

        // Paused stretch is excluded
        clock.Observe(AgentStatusRunState.Paused, T0.AddSeconds(40));
        Assert.Equal(TimeSpan.FromSeconds(40), clock.Elapsed(T0.AddSeconds(140)));

        clock.Observe(AgentStatusRunState.Working, T0.AddSeconds(140));
        Assert.Equal(TimeSpan.FromSeconds(45), clock.Elapsed(T0.AddSeconds(145)));

        // Failed stretch is excluded
        clock.Observe(AgentStatusRunState.Failed, T0.AddSeconds(145));
        Assert.Equal(TimeSpan.FromSeconds(45), clock.Elapsed(T0.AddSeconds(500)));

        clock.Observe(AgentStatusRunState.Working, T0.AddSeconds(500));
        Assert.Equal(TimeSpan.FromSeconds(47), clock.Elapsed(T0.AddSeconds(502)));

        // ActiveBetween excludes paused overlap inside [35s, 145s] -> 5s + 5s = 10s
        Assert.Equal(TimeSpan.FromSeconds(10), clock.ActiveBetween(T0.AddSeconds(35), T0.AddSeconds(145)));

        // Done stops the clock
        clock.Observe(AgentStatusRunState.Done, T0.AddSeconds(502));
        Assert.Equal(TimeSpan.FromSeconds(47), clock.Elapsed(T0.AddMinutes(30)));
    }

    // ---- 3. Event-Driven Simulation Exact Beats ----

    [Fact]
    public void Simulation_Coding_Plays_Exact_Beats_Approval_Deny_Pause_Resume_And_Stop()
    {
        var sched = new AgentStatusManualScheduler(T0);
        var sim = AgentRunSimulation.CreateCoding(sched);

        sim.Start();
        Assert.Equal(AgentStatusRunState.Idle, sim.Status);
        Assert.Empty(sim.Steps);

        // 900ms Ready delay
        sched.Advance(899);
        Assert.Equal(AgentStatusRunState.Idle, sim.Status);
        sched.Advance(1);
        Assert.Equal(AgentStatusRunState.Working, sim.Status);
        Assert.Equal(6, sim.Steps.Count);
        Assert.Equal("Scanning 9 modules", sim.Activity?.Label);

        // Pause & resume preserves exact remaining time
        sched.Advance(500);
        sim.Pause();
        Assert.Equal(AgentStatusRunState.Paused, sim.Status);
        Assert.Equal(0, sched.PendingCount);
        sched.Advance(10_000);
        Assert.Equal(AgentStatusRunState.Paused, sim.Status);
        sim.Resume();
        Assert.Equal(AgentStatusRunState.Working, sim.Status);
        sched.Advance(1417); // completes step 0 (1917ms total)
        Assert.Equal(AgentStatusStepState.Done, sim.Steps[0].State);
        Assert.Equal("Scanned 9 modules", sim.Steps[0].Label);
        Assert.Equal(AgentStatusStepState.Active, sim.Steps[1].State);

        // Advance through steps 1..4 to reach approval gate on step 5 (1499 + 2533 + 1917 + 3316 = 9265ms)
        sched.Advance(9265);
        Assert.Equal(AgentStatusRunState.NeedsInput, sim.Status);
        Assert.Equal("Waiting on you to deploy to staging", sim.Activity?.Label);
        Assert.Equal(AgentStatusStepState.Waiting, sim.Steps[5].State);
        Assert.Equal(0, sched.PendingCount);

        // Approve completes deploy in 1440ms
        sim.Approve();
        Assert.Equal(AgentStatusRunState.Working, sim.Status);
        sched.Advance(1440);
        Assert.Equal(AgentStatusRunState.Done, sim.Status);
        Assert.Equal("5 files touched", sim.Activity?.Label);
        Assert.Equal(AgentStatusStepState.Done, sim.Steps[5].State);
        Assert.Equal(0, sched.PendingCount);

        // Replay & Deny path
        sim.Replay();
        sched.Advance(500 + 1917 + 1499 + 2533 + 1917 + 3316);
        Assert.Equal(AgentStatusRunState.NeedsInput, sim.Status);
        sim.Deny();
        Assert.Equal(AgentStatusRunState.Done, sim.Status);
        Assert.Equal("5 files touched, not deployed", sim.Activity?.Label);
        Assert.Equal(AgentStatusStepState.Skipped, sim.Steps[5].State);

        // Replay & Stop path
        sim.Replay();
        sched.Advance(500 + 400);
        Assert.Equal(AgentStatusRunState.Working, sim.Status);
        sim.Stop();
        Assert.Equal(AgentStatusRunState.Stopped, sim.Status);
        Assert.Equal(AgentStatusStepState.Skipped, sim.Steps[0].State);
        Assert.Equal("Cancelled at your request", sim.Steps[0].Label);
        Assert.Equal(0, sched.PendingCount);
    }

    [Fact]
    public void Simulation_Research_Fails_At_5_Of_9_And_Completes_On_Retry()
    {
        var sched = new AgentStatusManualScheduler(T0);
        var sim = AgentRunSimulation.CreateResearch(sched);
        sim.Start();
        sched.Advance(900);

        // Steps 0 & 1 finish in 1433 + 1917 = 3350ms
        sched.Advance(3350);
        Assert.Equal("Opening pages", sim.Activity?.Label);
        Assert.Equal(1, sim.Activity?.ProgressValue);
        Assert.Equal(9, sim.Activity?.ProgressTotal);

        // FailAtProgress = 5 -> fails at 5 * 363 = 1815ms
        sched.Advance(1815);
        Assert.Equal(AgentStatusRunState.Failed, sim.Status);
        Assert.Equal("Fetch failed · 2 pages did not load", sim.Activity?.Label);
        Assert.Equal(AgentStatusStepState.Failed, sim.Steps[2].State);
        Assert.Equal(0, sched.PendingCount);

        // Retry counts on from 5 to 9 and finishes steps 3 & 4
        sim.Retry();
        Assert.Equal(AgentStatusRunState.Working, sim.Status);
        Assert.Equal(5, sim.Activity?.ProgressValue);
        sched.Advance(1456 + 2217 + 2350);
        Assert.Equal(AgentStatusRunState.Done, sim.Status);
        Assert.Equal("8 pages cited", sim.Activity?.Label);
        Assert.All(sim.Steps, s => Assert.Equal(AgentStatusStepState.Done, s.State));
    }

    // ---- 4. Host Data Precedence, Ready Idle, Settle, OpenRun & Escape ----

    [Fact]
    public void Default_Pill_Rests_At_Ready_With_Zero_Idle_Timers()
    {
        var (host, status) = MountStatus(level: ArcMotionLevel.Full);
        using var _ = host;

        Assert.Null(status.Simulation);
        Assert.Equal(AgentStatusRunState.Idle, status.DisplayState);
        Assert.Equal("Ready", status.Face.LabelText);
        Assert.False(status.IsClockRunning);
        Assert.False(status.HasPendingSettleTimer);
        Assert.False(status.HasPendingOpenTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Host_Data_Wins_Over_Simulation_And_SettleAfter_Returns_Done_To_Ready()
    {
        var sched = new AgentStatusManualScheduler(T0);
        var sim = AgentRunSimulation.CreateCoding(sched);
        bool settled = false;
        var raised = new List<AgentStatusActions>();

        var (host, status) = MountStatus(level: ArcMotionLevel.Off, setup: s =>
        {
            s.Scheduler = sched;
            s.Simulation = sim;
            s.Status = AgentStatusRunState.NeedsInput;
            s.Agent = new AgentStatusModel("Atlas Scout 2", ArcIcons.Globe);
            s.CurrentActivity = new AgentStatusActivity("Needs your approval", ArcIcons.ShieldCheck);
            s.SettleAfter = TimeSpan.FromSeconds(4);
            s.OnAction = e => raised.Add(e.Action);
            s.OnSettled = () => settled = true;
        });
        using var _ = host;

        Assert.False(sim.IsStarted);
        Assert.Equal(AgentStatusRunState.NeedsInput, status.DisplayState);
        Assert.Equal("Needs your approval", status.Face.LabelText);

        // Action reaches callback without starting simulation
        status.InvokeAction(AgentStatusActions.Approve);
        Assert.Equal([AgentStatusActions.Approve], raised);
        Assert.False(sim.IsStarted);

        // Open run flips to "Opened" for 1600ms then reverts
        status.InvokeAction(AgentStatusActions.OpenRun);
        Assert.True(status.HasPendingOpenTimer);
        Assert.Equal("Opened", host.FindBySlot("arc-agent-status-open-run")!.GetAttribute("aria-label"));
        sched.Advance(1600);
        Assert.False(status.HasPendingOpenTimer);
        Assert.Equal("Open run", host.FindBySlot("arc-agent-status-open-run")!.GetAttribute("aria-label"));

        // Transition to Done -> settles after 4s back to Idle / Ready
        status.Status = AgentStatusRunState.Done;
        Assert.Equal(AgentStatusRunState.Done, status.DisplayState);
        Assert.True(status.HasPendingSettleTimer);
        sched.Advance(4000);
        Assert.True(settled);
        Assert.Equal(AgentStatusRunState.Idle, status.DisplayState);
        Assert.Equal("Ready", status.Face.LabelText);
        Assert.False(status.HasPendingSettleTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Escape_Closes_Open_Panel_And_Focuses_Head()
    {
        var (host, status) = MountStatus(level: ArcMotionLevel.Off, setup: s =>
        {
            s.Status = AgentStatusRunState.Running;
            s.DefaultExpanded = true;
        });
        using var _ = host;

        Assert.True(status.IsExpandedState);
        var pauseBtn = host.FindBySlot("arc-agent-status-pause")!;
        host.KeyDown(pauseBtn, PhysicalKey.Escape);
        Assert.False(status.IsExpandedState);
        Assert.Same(host.FindBySlot("arc-agent-status-toggle"), host.Focused);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Orb, Rolling Labels, Segments, StepList & Motion Levels ----

    [Fact]
    public void Face_Motion_Full_Spins_Rolls_And_Pings_While_Reduced_And_Off_Respect_Motion_Contract()
    {
        var sched = new AgentStatusManualScheduler(T0);
        var (host, status) = MountStatus(level: ArcMotionLevel.Full, setup: s =>
        {
            s.Scheduler = sched;
            s.Status = AgentStatusRunState.Running;
            s.CurrentActivity = new AgentStatusActivity("Checking specs", ArcIcons.ListChecks, 1, 12);
            s.StartedAt = T0;
        });
        using var _ = host;

        // Spinning arc rotates at 400°/s (0.9s per revolution)
        double a0 = status.Face.SpinAngle;
        host.AdvanceClock(240);
        Assert.True(status.Face.SpinAngle > a0);

        // Same key count update does NOT trigger label roll
        status.CurrentActivity = status.CurrentActivity!.WithProgress(8);
        Assert.Equal("Checking specs 8 of 12", status.Face.LabelText);
        Assert.Equal(0, status.Face.LeavingCount);

        // Different activity key DOES roll old label out in Full motion
        status.CurrentActivity = new AgentStatusActivity("Deploying build 2.4.1", ArcIcons.CloudUpload);
        Assert.Equal(1, status.Face.LeavingCount);
        host.AdvanceClock(240);
        Assert.Equal(0, status.Face.LeavingCount);

        // NeedsInput triggers accent dot + ping
        status.Status = AgentStatusRunState.NeedsInput;
        host.AdvanceClock(160);
        Assert.True(status.Face.DotOpacity > 0.5);
        Assert.True(status.Face.Ping.Opacity > 0.0);

        // Done draws closed ring + check stroke
        status.Status = AgentStatusRunState.Done;
        host.AdvanceClock(520);
        Assert.Equal(AgentStatusGlyph.Check, status.Face.Glyph);
        Assert.True(status.Face.ClosedProgress > 0.9);
        Assert.True(status.Face.GlyphDraw(AgentStatusGlyph.Check) > 0.9);

        // Switch to Reduced: no spin, no roll
        status.MotionLevelOverride = ArcMotionLevel.Reduced;
        status.Status = AgentStatusRunState.Running;
        status.CurrentActivity = new AgentStatusActivity("Scanning modules", ArcIcons.Search);
        Assert.Equal(0, status.Face.LeavingCount);
        Assert.Equal(0.0, status.Face.SpinAngle);

        // Switch to Off: instant settle, zero animation frames
        status.MotionLevelOverride = ArcMotionLevel.Off;
        status.Status = AgentStatusRunState.Paused;
        Assert.False(status.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Segments_And_StepList_Enforce_MaxSteps_And_Fill_States()
    {
        var steps = new List<AgentStatusStep>
        {
            new("s1", "Step one done", AgentStatusStepState.Done) { Duration = TimeSpan.FromMilliseconds(1200) },
            new("s2", "Step two done", AgentStatusStepState.Done) { Duration = TimeSpan.FromMilliseconds(1500) },
            new("s3", "Step three done", AgentStatusStepState.Done) { Duration = TimeSpan.FromMilliseconds(1800) },
            new("s4", "Step four failed", AgentStatusStepState.Failed),
            new("s5", "Step five skipped", AgentStatusStepState.Skipped),
            new("s6", "Step six running", AgentStatusStepState.Active) { StartedAt = T0 },
            new("s7", "Step seven pending", AgentStatusStepState.Pending),
        };

        var (host, status) = MountStatus(level: ArcMotionLevel.Full, setup: s =>
        {
            s.Status = AgentStatusRunState.Running;
            s.DefaultExpanded = true;
            s.MaxSteps = 4;
            s.Steps = steps;
        });
        using var _ = host;

        // Progress bar counts ALL 7 steps (including Pending); finished = 3 Done + 1 Skipped = 4
        Assert.Equal(7, status.Segments.Count);
        Assert.Equal(4, status.Segments.Finished);
        Assert.Equal("4 of 7 steps finished", status.Segments.ValueText);

        // Step list excludes Pending and caps to latest MaxSteps = 4 (s3, s4, s5, s6)
        Assert.Equal(4, status.StepList.RowCount);
        Assert.Equal("Step three done", status.StepList.LabelOf(0));
        Assert.Equal("Step six running", status.StepList.LabelOf(3));

        host.AdvanceClock(560);
        Assert.True(status.Segments.AmountOf(0) > 0.95);
        Assert.True(status.Segments.AmountOf(3) > 0.95);
        Assert.Equal(0.0, status.Segments.AmountOf(6));
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Light & Dark OKLCH Software Rendering ----

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void SoftwareRender_Paints_Crisp_Pixels_In_Light_And_Dark_Themes(ArcAppearance appearance)
    {
        Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        var (host, status) = MountStatus(level: ArcMotionLevel.Full, appearance: appearance, setup: s =>
        {
            s.Status = AgentStatusRunState.WaitingApproval;
            s.Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles);
            s.CurrentActivity = new AgentStatusActivity("Waiting on you to deploy to staging", ArcIcons.CloudUpload);
            s.DefaultExpanded = true;
            s.Steps =
            [
                new("s1", "Scanned 9 modules", AgentStatusStepState.Done) { Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
                new("s2", "Approval needed to deploy to staging", AgentStatusStepState.Waiting) { Icon = ArcIcons.CloudUpload, StartedAt = T0 },
                new("s3", "Post-deploy smoke suite", AgentStatusStepState.Pending) { Icon = ArcIcons.ListChecks },
            ];
        });
        using var _ = host;

        host.AdvanceClock(240);
        using var bmp = host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 1500, $"Expected > 1500 painted pixels in {appearance}, got {painted}.");
        Assert.Empty(host.Diagnostics);
    }

    // ---- 7. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void Running_Animation_Has_Zero_PerFrame_Dom_Rebuilds_Across_180_Frames_And_Zero_Idle_Timers_When_Stopped()
    {
        var sched = new AgentStatusManualScheduler(T0);
        var sim = AgentRunSimulation.CreateCoding(sched);

        var (host, status) = MountStatus(level: ArcMotionLevel.Full, setup: s =>
        {
            s.Scheduler = sched;
            s.Simulation = sim;
            s.SettleAfter = TimeSpan.FromSeconds(4);
        });
        using var _ = host;

        // Start coding run (900ms Ready -> Working)
        sched.Advance(900);
        Assert.Equal(AgentStatusRunState.Working, status.DisplayState);
        int buildsAfterMount = status.BuildCount;
        Assert.Equal(1, buildsAfterMount);

        // Expand panel, run 180+ frames (~3 seconds of 60fps animation + live timer + shimmer + spinner + segments + steps)
        status.Expand();
        for (int i = 0; i < 185; i++)
        {
            host.AdvanceClock(16);
        }
        // Advance simulation through beats, pause, resume, approval gate, approve, done, settle
        sched.Advance(4000);
        host.AdvanceClock(320);
        status.InvokeAction(AgentStatusActions.Pause);
        host.AdvanceClock(900);
        // Once paused and animations finish, clock must stop (0 idle timers!)
        Assert.False(status.IsClockRunning);

        status.InvokeAction(AgentStatusActions.Resume);
        sched.Advance(10_000);
        host.AdvanceClock(320);
        Assert.Equal(AgentStatusRunState.NeedsInput, status.DisplayState);
        status.InvokeAction(AgentStatusActions.Approve);
        sched.Advance(1500);
        Assert.Equal(AgentStatusRunState.Done, status.DisplayState);

        // Collapse & settle back to Idle -> zero timers!
        status.Collapse();
        sched.Advance(4000);
        Assert.Equal(AgentStatusRunState.Idle, status.DisplayState);
        host.AdvanceClock(1500);
        Assert.False(status.IsClockRunning);
        Assert.False(status.HasPendingSettleTimer);
        Assert.False(status.HasPendingOpenTimer);

        // STRICT INVARIANT: 0 per-frame DOM rebuilds across the entire 185+ frame lifecycle!
        Assert.Equal(buildsAfterMount, status.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Compact_Viewport_Enables_Compact_Mode_And_Hides_Timer_With_Inline_Buttons()
    {
        var (host, status) = MountStatus(level: ArcMotionLevel.Off, width: 340f, height: 320f, setup: s =>
        {
            s.Status = AgentStatusRunState.WaitingApproval;
            s.CurrentActivity = new AgentStatusActivity("Waiting on you to deploy to staging", ArcIcons.CloudUpload);
            s.StartedAt = T0;
        });
        using var _ = host;

        // Trigger a frame so available width is measured from parent container
        host.AdvanceClock(32);
        Assert.True(status.IsCompact);
        Assert.False(status.Face.IsTimerVisible);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 8. Unmount Disposes All Timers Cleanly ----

    [Fact]
    public void Unmount_Disposes_All_Active_Timers_Cleanly()
    {
        var sched = new AgentStatusManualScheduler(T0);
        using var host = new SpecialTestHost();
        AgentStatus? mounted = null;
        host.Mount(new AgentStatus
        {
            Scheduler = sched,
            Status = AgentStatusRunState.Running,
            StartedAt = T0,
            OnReady = s => mounted = s,
        });
        Assert.NotNull(mounted);
        Assert.True(mounted!.IsClockRunning);

        // Unmount by replacing root with empty div
        host.Mount(new Div());
        Assert.False(mounted.IsClockRunning);
        Assert.False(mounted.HasPendingSettleTimer);
        Assert.False(mounted.HasPendingOpenTimer);
        Assert.Empty(host.Diagnostics);
    }
}
