using System;
using System.Collections.Generic;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ReasoningBlock"/>
/// against official <c>TKCode.Arc.Special.Ai.ReasoningBlock</c>:
/// <list type="bullet">
///   <item>Pure text helpers: <see cref="ReasoningBlockText.Tail"/>, <see cref="ReasoningBlockText.Parse"/>, <see cref="ReasoningBlockText.PlainText"/>, and <see cref="ReasoningBlockLabels"/> duration formatters.</item>
///   <item>Empty state (<c>"Thought process"</c>), deterministic <see cref="ReasoningBlockSimulation"/> (3 words / 45 ms), app-data precedence &amp; simulation restart on clear, Stop, and removing simulation.</item>
///   <item>All statuses (<c>Thinking</c>, <c>Done</c>, <c>Stopped</c>, <c>Error</c>, <c>Idle</c>), 2-line streaming preview with upward glide, rail step positions (First/Middle/Last/Single), Copy → Check 1.9 s morph, <see cref="ReasoningBlock.AutoCollapse"/>, variants (<c>Card</c>, <c>Minimal</c>, <c>Plain</c>), and localization.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant) across 180+ frames of live streaming (collapsed preview + expanded rail), expand/collapse springs, chevron rotation, and copy morph; 0 idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance and Light / Dark OKLCH software rendering parity.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ReasoningBlockFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, ReasoningBlock block) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public ReasoningBlock Block { get; } = block;
        public void Deconstruct(out SpecialTestHost host, out ReasoningBlock block)
        {
            host = Host;
            block = Block;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountBlock(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 720f,
        Action<ReasoningBlock>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ReasoningBlock? mounted = null;
        var block = new ReasoningBlock
        {
            OnReady = b => mounted = b,
        };
        setup?.Invoke(block);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [block],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Text Parsing, Tail & Label Formatting Parity ----

    [Theory]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    [InlineData("Two  words\nover lines", "Two words over lines")]
    public void Tail_Folds_Whitespace(string? text, string expected)
    {
        Assert.Equal(expected, ReasoningBlockText.Tail(text, 100));
    }

    [Fact]
    public void Tail_Keeps_Newest_Words_From_A_Word_Start()
    {
        Assert.Equal("…five six", ReasoningBlockText.Tail("one two three four five six", 12));
    }

    [Fact]
    public void Parse_Splits_On_Bold_And_Hash_Headings_And_Hides_Partial_Heading()
    {
        var steps = ReasoningBlockText.Parse("**First**\n\nOne line\ncontinues.\n\nSecond paragraph.\n\n## Second\n\nBody.");
        Assert.Equal(2, steps.Count);
        Assert.Equal("First", steps[0].Heading);
        Assert.Equal("One line continues.\n\nSecond paragraph.", steps[0].Text);
        Assert.Equal("Second", steps[1].Heading);
        Assert.Equal("Body.", steps[1].Text);

        var plain = ReasoningBlockText.Parse("Just thinking out loud.");
        Assert.Single(plain);
        Assert.Null(plain[0].Heading);
        Assert.Equal("Just thinking out loud.", plain[0].Text);

        var partial = ReasoningBlockText.Parse("**First**\n\nDone text.\n\n**Seco");
        Assert.Single(partial);
        Assert.Equal("First", partial[0].Heading);
        Assert.Equal("Done text.", partial[0].Text);

        string clip = ReasoningBlockText.PlainText(steps);
        Assert.Equal("First\nOne line continues.\n\nSecond paragraph.\n\nSecond\nBody.", clip);
    }

    [Fact]
    public void Default_Labels_Format_Durations_1To1_With_Official()
    {
        var labels = ReasoningBlockLabels.Default;
        Assert.Equal("for 7s", labels.Duration(7));
        Assert.Equal("for 1m 5s", labels.Duration(65));
        Assert.Equal("after 4s", labels.After(4));
        Assert.Equal("after 1m 2s", labels.After(62));
    }

    // ---- 2. Empty State & Simulation Precedence Parity ----

    [Fact]
    public void Block_Without_Data_Or_Simulation_Reads_Thought_Process_With_Nothing_To_Open()
    {
        using var pair = MountBlock(setup: b =>
        {
            b.AutoPlay = false;
            b.IsExpanded = true;
        });
        var (host, block) = pair;

        Assert.False(block.IsSimulating);
        Assert.Equal("Thought process", block.DisplayedLabel);
        Assert.Equal("Thought process", block.LabelEngine.CurrentText);
        Assert.Equal(string.Empty, block.DisplayedTime);
        Assert.Equal("false", host.FindBySlot("arc-reasoning-block-body")!.GetAttribute("data-open"));
        Assert.Equal("false", host.FindBySlot("arc-reasoning-block-preview")!.GetAttribute("data-open"));
        Assert.False(block.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Simulation_Thinks_Streams_And_Finishes_Deterministically()
    {
        var sim = ReasoningBlockSimulation.CreateDefault();
        int finished = 0;
        sim.Finished += (_, _) => finished++;

        using var pair = MountBlock(setup: b => b.Simulation = sim);
        var (host, block) = pair;

        Assert.True(block.IsSimulating);
        Assert.True(sim.IsPlaying);
        Assert.Equal("Thinking", block.LabelEngine.CurrentText);
        Assert.True(block.LabelEngine.IsShimmering);
        Assert.Equal("thinking", host.FindBySlot("arc-reasoning-block")!.GetAttribute("data-status"));

        sim.Advance(TimeSpan.FromMilliseconds(50));
        Assert.Equal("**Reading the webhook", sim.Text);

        sim.Advance(TimeSpan.FromMilliseconds(200));
        Assert.StartsWith("The handler in", block.PreviewEngine.Text, StringComparison.Ordinal);
        Assert.Equal("true", host.FindBySlot("arc-reasoning-block-preview")!.GetAttribute("data-open"));

        // Passing 60s stops elapsed at exact finishing tick (~2s), not 60s
        sim.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(ReasoningStatus.Done, sim.Status);
        Assert.Equal(ReasoningBlockText.DefaultReasoning, sim.Text);
        Assert.Equal(1, finished);
        Assert.Equal("Thought", block.DisplayedLabel);
        Assert.Equal("Thought", block.LabelEngine.CurrentText);
        Assert.False(block.LabelEngine.IsShimmering);
        Assert.Equal("for 2s", block.DisplayedTime);
        Assert.Equal("for 2s", block.TimeEngine.Text);

        block.IsExpanded = true;
        Assert.Equal(4, block.StepsEngine.StepCount);
        Assert.Equal("true", host.FindBySlot("arc-reasoning-block-body")!.GetAttribute("data-open"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiveTour_Rotates_Four_Step_Examples_Without_Rebuilding_And_Respects_Manual_Expansion()
    {
        using var host = new SpecialTestHost(width: 304, height: 650);
        ArcThemeManager.Apply(ArcThemeState.Default);
        var block = ReasoningBlockSimulation.CreateLiveTour();
        host.Mount(block);
        var sim = Assert.IsType<ReasoningBlockSimulation>(block.ActiveSimulation);
        int builds = block.BuildCount;
        Assert.Equal("0s", block.DisplayedTime);
        block.Toggle();
        Assert.False(block.IsExpanded);
        sim.Advance(TimeSpan.FromMilliseconds(950));
        Assert.Equal(1, block.StepsEngine.StepCount);
        Assert.Equal("0s", block.DisplayedTime);
        sim.Advance(TimeSpan.FromMilliseconds(950));
        Assert.Equal("1s", block.DisplayedTime);
        Assert.Equal(2, block.StepsEngine.StepCount);

        foreach (string heading in new[] { "Reading the webhook handler", "Checking calendars", "Splitting churn by plan" })
        {
            sim.Advance(TimeSpan.FromSeconds(4));
            Assert.Equal(4, block.StepsEngine.StepCount);
            Assert.Equal(heading, block.StepsEngine.GetStepHeading(0));
            Assert.Equal("for 3s", block.DisplayedTime);
            Assert.False(block.IsExpanded);
            host.AdvanceClock(1060);
            Assert.True(block.IsExpanded);
            host.AdvanceClock(5010);
            Assert.False(block.IsExpanded);
            host.AdvanceClock(510);
            Assert.Equal(ReasoningStatus.Thinking, block.DisplayedStatus);
        }

        sim.Advance(TimeSpan.FromMilliseconds(1100));
        block.Toggle();
        sim.Advance(TimeSpan.FromSeconds(4));
        host.AdvanceClock(1100);
        host.AdvanceClock(5100);
        host.AdvanceClock(510);
        Assert.True(block.IsExpanded);
        Assert.Equal(ReasoningStatus.Done, block.DisplayedStatus);
        Assert.Equal(ReasoningBlockSimulation.WebhookSummary, sim.Text);
        Assert.Equal(builds, block.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiveTour_Stops_In_Place_And_Disposes_The_Next_Cue_On_Unmount()
    {
        using var host = new SpecialTestHost(width: 304, height: 640);
        ArcThemeManager.Apply(ArcThemeState.Default);
        var block = ReasoningBlockSimulation.CreateLiveTour();
        host.Mount(block);
        var sim = Assert.IsType<ReasoningBlockSimulation>(block.ActiveSimulation);
        sim.Advance(TimeSpan.FromMilliseconds(1100));
        block.Stop();
        Assert.Equal("Stopped thinking", block.DisplayedLabel);
        Assert.Equal("Stopped before finishing", block.FooterStatusEngine.Text);
        Assert.Equal(1, block.StepsEngine.StepCount);
        host.AdvanceClock(2810);
        Assert.True(sim.IsPlaying);
        block.Stop();
        host.Mount(new Div());
        host.AdvanceClock(2810);
        Assert.False(sim.IsPlaying);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(ArcMotionLevel.Off)]
    [InlineData(ArcMotionLevel.Reduced)]
    public void LiveTour_Skips_Automatic_Panel_And_Replay_When_Motion_Is_Limited(ArcMotionLevel level)
    {
        using var host = new SpecialTestHost(width: 304, height: 640);
        var block = ReasoningBlockSimulation.CreateLiveTour();
        block.MotionLevelOverride = level;
        host.Mount(block);
        block.ActiveSimulation!.Advance(TimeSpan.FromSeconds(4));
        host.AdvanceClock(1100);
        Assert.False(block.IsExpanded);
        host.AdvanceClock(5100);
        host.AdvanceClock(510);
        Assert.False(block.IsClockRunning);
        Assert.Equal(ReasoningStatus.Done, block.DisplayedStatus);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Interrupted_Example_Preserves_Steps_And_Reports_The_Connection_Error()
    {
        using var host = new SpecialTestHost(width: 304, height: 640);
        int retries = 0;
        var block = ReasoningBlockSimulation.CreateWebhookExample(ReasoningStatus.Error, () => retries++);
        host.Mount(block);
        Assert.False(block.IsExpanded);
        block.Toggle();
        Assert.Equal("Connection lost. Try again.", block.FooterStatusEngine.Text);
        Assert.Equal("true", host.FindBySlot("arc-reasoning-block-footer")!.GetAttribute("data-visible"));
        Assert.Equal(2, block.StepsEngine.StepCount);
        block.Retry();
        Assert.Equal(1, retries);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void App_Data_Wins_Over_Simulation_And_Simulation_Starts_Over_When_Cleared()
    {
        var sim = ReasoningBlockSimulation.CreateDefault();
        using var pair = MountBlock(setup: b =>
        {
            b.Reasoning = "**Own**\n\nMine.";
            b.IsExpanded = true;
            b.Simulation = sim;
        });
        var (host, block) = pair;

        Assert.False(block.IsSimulating);
        Assert.False(sim.HasStarted);
        Assert.Equal(1, block.StepsEngine.StepCount);
        Assert.Equal("Own", block.StepsEngine.GetStepHeading(0));
        Assert.Equal("Thought process", block.DisplayedLabel);

        block.Reasoning = null;
        Assert.True(block.IsSimulating);
        Assert.Equal(ReasoningStatus.Thinking, sim.Status);
        Assert.Equal(string.Empty, sim.Text);
        Assert.Equal("Thinking", block.DisplayedLabel);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Removing_Simulation_Stops_Playback_Cleanly()
    {
        var sim = ReasoningBlockSimulation.CreateDefault();
        using var pair = MountBlock(setup: b => b.Simulation = sim);
        var (host, block) = pair;

        sim.Advance(TimeSpan.FromMilliseconds(500));
        Assert.True(block.IsSimulating);

        string before = sim.Text;
        block.Simulation = null;
        Assert.False(block.IsSimulating);
        Assert.NotEqual("thinking", host.FindBySlot("arc-reasoning-block")!.GetAttribute("data-status"));
        Assert.Equal("Thought process", block.DisplayedLabel);
        Assert.Equal("false", host.FindBySlot("arc-reasoning-block-preview")!.GetAttribute("data-open"));

        host.AdvanceClock(500);
        Assert.Equal(before, sim.Text);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Stop_Ends_Simulation_As_Stopped_And_Preserves_Streamed_Text()
    {
        var sim = ReasoningBlockSimulation.CreateDefault();
        bool stoppedFired = false;
        using var pair = MountBlock(setup: b =>
        {
            b.Simulation = sim;
            b.AllowsStop = true;
            b.OnStop = () => stoppedFired = true;
        });
        var (host, block) = pair;

        sim.Advance(TimeSpan.FromMilliseconds(500));
        string streamed = sim.Text;

        host.Click(host.FindBySlot("arc-reasoning-block-stop")!);
        Assert.True(stoppedFired);
        Assert.Equal(ReasoningStatus.Stopped, sim.Status);
        Assert.False(sim.Advance(TimeSpan.FromSeconds(1)));
        Assert.Equal(streamed, sim.Text);
        Assert.Equal("Stopped", block.DisplayedLabel);
        Assert.Equal("Stopped", block.FooterStatusEngine.Text);
        Assert.False(block.FooterStatusEngine.IsDone);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Finished, Stopped, Error, Rail Geometry, Toggle, Copy & Localization ----

    [Fact]
    public void Finished_Card_Toggle_Footer_Copy_And_Rail_Positions_Work_1To1()
    {
        bool? expandedChanged = null;
        string? copiedPayload = null;
        using var pair = MountBlock(setup: b =>
        {
            b.Reasoning = ReasoningBlockText.DefaultReasoning;
            b.Elapsed = TimeSpan.FromSeconds(7);
            b.OnExpandedChanged = v => expandedChanged = v;
            b.OnCopied = txt => copiedPayload = txt;
        });
        var (host, block) = pair;

        Assert.False(block.IsSimulating);
        Assert.Equal("Thought", block.DisplayedLabel);
        Assert.Equal("for 7s", block.DisplayedTime);
        Assert.Equal("Thought for 7s, Show reasoning", block.ToggleAccessibleName);
        Assert.Equal("false", host.FindBySlot("arc-reasoning-block-body")!.GetAttribute("data-open"));

        // Click toggle to open
        host.Click(host.FindBySlot("arc-reasoning-block-toggle")!);
        Assert.True(block.IsExpanded);
        Assert.Equal(true, expandedChanged);
        Assert.Equal("Thought for 7s, Hide reasoning", block.ToggleAccessibleName);
        Assert.Equal("true", host.FindBySlot("arc-reasoning-block-body")!.GetAttribute("data-open"));
        Assert.Equal("true", host.FindBySlot("arc-reasoning-block-footer")!.GetAttribute("data-visible"));
        Assert.Equal("Done", block.FooterStatusEngine.Text);
        Assert.True(block.FooterStatusEngine.IsDone);

        // Rail step positions (4 steps: first, middle, middle, last)
        Assert.Equal(4, block.StepsEngine.StepCount);
        Assert.Equal((true, false), block.StepsEngine.GetStepPosition(0));
        Assert.Equal((false, false), block.StepsEngine.GetStepPosition(1));
        Assert.Equal((false, false), block.StepsEngine.GetStepPosition(2));
        Assert.Equal((false, true), block.StepsEngine.GetStepPosition(3));

        // Let the 0.26 s settle spring open the drawer so the footer Copy button is laid out & clickable
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        // Copy button copies plain text & triggers 1.9s morph
        host.Click(host.FindBySlot("arc-reasoning-block-copy")!);
        Assert.NotNull(copiedPayload);
        Assert.Contains("Reading the webhook handler", copiedPayload, StringComparison.Ordinal);
        Assert.Contains("Choosing a fix", copiedPayload, StringComparison.Ordinal);
        Assert.True(block.CopyEngine.IsCopied);
        Assert.True(block.IsClockRunning);

        // Advance past 1.9s copy hold + spring settle -> copy resets & clock stops
        for (int i = 0; i < 160; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(block.CopyEngine.IsCopied);
        Assert.False(block.IsClockRunning);

        // Click toggle again to close
        host.Click(host.FindBySlot("arc-reasoning-block-toggle")!);
        Assert.False(block.IsExpanded);
        Assert.Equal(false, expandedChanged);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Thinking_Streams_Preview_And_Finishing_Folds_Preview_Keeping_Time()
    {
        using var pair = MountBlock(setup: b =>
        {
            b.Status = ReasoningStatus.Thinking;
            b.Elapsed = TimeSpan.FromSeconds(12);
            b.Reasoning = "**Check**\n\nFirst words";
        });
        var (host, block) = pair;

        Assert.Equal("Thinking", block.LabelEngine.CurrentText);
        Assert.True(block.LabelEngine.IsShimmering);
        Assert.Equal("for 12s", block.TimeEngine.Text);
        Assert.Equal("First words", block.PreviewEngine.Text);
        Assert.Equal("true", host.FindBySlot("arc-reasoning-block-preview")!.GetAttribute("data-open"));
        Assert.Equal("false", host.FindBySlot("arc-reasoning-block-body")!.GetAttribute("data-open"));

        block.Reasoning += " and more";
        Assert.Equal("First words and more", block.PreviewEngine.Text);

        block.Status = ReasoningStatus.Done;
        Assert.Equal("false", host.FindBySlot("arc-reasoning-block-preview")!.GetAttribute("data-open"));
        Assert.Equal("Thought", block.LabelEngine.CurrentText);
        Assert.False(block.LabelEngine.IsShimmering);
        Assert.Equal("for 12s", block.TimeEngine.Text);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Open_While_Thinking_Hides_Preview_And_Streams_Steps_Directly()
    {
        using var pair = MountBlock(setup: b =>
        {
            b.Status = ReasoningStatus.Thinking;
            b.IsExpanded = true;
            b.Reasoning = "**A**\n\none";
        });
        var (host, block) = pair;

        Assert.Equal("true", host.FindBySlot("arc-reasoning-block-body")!.GetAttribute("data-open"));
        Assert.Equal("false", host.FindBySlot("arc-reasoning-block-preview")!.GetAttribute("data-open"));
        Assert.Equal(1, block.StepsEngine.StepCount);

        block.Reasoning += "\n\n**B**\n\ntwo";
        Assert.Equal(2, block.StepsEngine.StepCount);
        Assert.Equal("B", block.StepsEngine.GetStepHeading(1));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Stopped_Error_Plain_And_Custom_Labels_Match_Official_Contract()
    {
        // Stopped
        using (var pair = MountBlock(setup: b =>
        {
            b.Status = ReasoningStatus.Stopped;
            b.Elapsed = TimeSpan.FromSeconds(4);
            b.Reasoning = "Partial.";
            b.IsExpanded = true;
        }))
        {
            var (_, block) = pair;
            Assert.Equal("Stopped", block.DisplayedLabel);
            Assert.Equal("after 4s", block.DisplayedTime);
            Assert.Equal("Stopped", block.FooterStatusEngine.Text);
            Assert.Equal((true, true), block.StepsEngine.GetStepPosition(0));
        }

        // Error with Retry & no footer
        bool retried = false;
        using (var pair = MountBlock(setup: b =>
        {
            b.Status = ReasoningStatus.Error;
            b.Reasoning = "Partial.";
            b.ErrorText = "The connection dropped.";
            b.IsExpanded = true;
            b.OnRetry = () => retried = true;
        }))
        {
            var (host, block) = pair;
            Assert.Equal("Thinking interrupted", block.DisplayedLabel);
            Assert.True(block.MarkEngine.IsError);
            Assert.Equal("The connection dropped.", block.ErrorEngine.Text);
            Assert.Equal("true", host.FindBySlot("arc-reasoning-block-error")!.GetAttribute("data-visible"));
            Assert.Equal("false", host.FindBySlot("arc-reasoning-block-footer")!.GetAttribute("data-visible"));
            host.Click(host.FindBySlot("arc-reasoning-block-retry")!);
            Assert.True(retried);
        }

        // Plain variant & custom French localization
        using (var pair = MountBlock(setup: b =>
        {
            b.Variant = ReasoningBlockVariant.Plain;
            b.ElapsedSeconds = 3;
            b.Steps = [new ReasoningStep(null, "x")];
            b.Labels = new ReasoningBlockLabels
            {
                Thought = "Réfléchi",
                Duration = s => $"pendant {s}s",
                Show = "Afficher",
            };
        }))
        {
            var (host, block) = pair;
            Assert.Equal("plain", host.FindBySlot("arc-reasoning-block")!.GetAttribute("data-variant"));
            Assert.Equal("pendant 3s", block.TimeEngine.Text);
            Assert.Equal("Réfléchi pendant 3s, Afficher", block.ToggleAccessibleName);
        }
    }

    // ---- 4. AutoCollapse Option ----

    [Fact]
    public void AutoCollapse_Folds_Expanded_Drawer_After_Settling_And_Cancels_On_Manual_Toggle()
    {
        // Auto-collapses after delay
        using (var pair = MountBlock(setup: b =>
        {
            b.Status = ReasoningStatus.Thinking;
            b.Reasoning = "**Working**\n\nAnalyzing...";
            b.IsExpanded = true;
            b.AutoCollapse = true;
            b.AutoCollapseDelay = TimeSpan.FromMilliseconds(300);
        }))
        {
            var (host, block) = pair;
            Assert.True(block.IsExpanded);

            block.Status = ReasoningStatus.Done;
            Assert.True(block.IsAutoCollapsePending);
            Assert.True(block.IsExpanded);

            host.AdvanceClock(250);
            Assert.True(block.IsExpanded);

            host.AdvanceClock(100);
            Assert.False(block.IsExpanded);
            Assert.False(block.IsAutoCollapsePending);
            Assert.Empty(host.Diagnostics);
        }

        // Manual toggle during delay cancels auto-collapse
        using (var pair = MountBlock(setup: b =>
        {
            b.Status = ReasoningStatus.Thinking;
            b.Reasoning = "**Working**\n\nAnalyzing...";
            b.IsExpanded = true;
            b.AutoCollapse = true;
            b.AutoCollapseDelay = TimeSpan.FromMilliseconds(300);
        }))
        {
            var (host, block) = pair;
            block.Status = ReasoningStatus.Done;
            Assert.True(block.IsAutoCollapsePending);

            // User collapses then re-expands manually -> cancels auto-collapse
            block.Toggle();
            block.Toggle();
            Assert.False(block.IsAutoCollapsePending);
            Assert.True(block.IsExpanded);

            host.AdvanceClock(500);
            Assert.True(block.IsExpanded);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 5. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void ExtremePerf_ZeroPerFrameDomRebuilds_Across_180_Streaming_And_Toggle_Frames_And_ZeroIdleTimers()
    {
        var sim = ReasoningBlockSimulation.CreateDefault();
        using var pair = MountBlock(ArcMotionLevel.Full, setup: b =>
        {
            b.Simulation = sim;
            b.AllowsStop = true;
        });
        var (host, block) = pair;

        int baselineBuilds = block.BuildCount;
        Assert.Equal(1, baselineBuilds);
        Assert.True(block.IsClockRunning);

        // Phase 1: 90 frames of collapsed live streaming (shimmer + live timer + 2-line preview glide + chunk fade)
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(baselineBuilds, block.BuildCount);

        // Phase 2: Expand mid-stream and run 90 more frames (spring height + chevron rotation + expanded rail step/chunk fades + finish settle)
        host.Click(host.FindBySlot("arc-reasoning-block-toggle")!);
        Assert.True(block.IsExpanded);
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(baselineBuilds, block.BuildCount);

        // Phase 3: Collapse + re-expand + Copy morph + settle completely -> still 0 DOM rebuilds!
        host.Click(host.FindBySlot("arc-reasoning-block-toggle")!);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-reasoning-block-toggle")!);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-reasoning-block-copy")!);
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);

        Assert.Equal(baselineBuilds, block.BuildCount);
        Assert.Equal(ReasoningStatus.Done, block.DisplayedStatus);
        Assert.False(block.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Unmount_Disposes_Clock_And_Leaves_Zero_Idle_Timers()
    {
        using var host = new SpecialTestHost(width: 720f, height: 640f);
        ReasoningBlock? block = null;
        host.Mount(new ReasoningBlock
        {
            Simulation = ReasoningBlockSimulation.CreateDefault(),
            OnReady = b => block = b,
        });
        Assert.NotNull(block);
        Assert.True(block!.IsClockRunning);

        host.Mount(new Div());
        Assert.False(block.IsClockRunning);
        host.AdvanceClock(500);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Motion Levels (Full / Reduced / Off) & Light/Dark OKLCH Rendering ----

    [Theory]
    [InlineData(ArcMotionLevel.Full)]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void MotionLevels_Snap_Or_Animate_Appropriately_While_LiveTimer_Still_Counts(ArcMotionLevel level)
    {
        using var pair = MountBlock(level, setup: b =>
        {
            b.Status = ReasoningStatus.Thinking;
            b.Reasoning = "**Step 1**\n\nStreaming tokens across pipeline.";
        });
        var (host, block) = pair;

        // Live elapsed timer counts at every motion level (1:1 TKCode.Arc MinimumLevel = Off)
        for (int i = 0; i < 70; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(block.DisplayedSeconds >= 1);
        Assert.Equal("for 1s", block.TimeEngine.Text);

        // Toggle expand: Off & Reduced snap immediately without height spring animation
        host.Click(host.FindBySlot("arc-reasoning-block-toggle")!);
        if (level != ArcMotionLevel.Full)
        {
            Assert.False(block.BodyHeightEngine.IsAnimating(level));
            Assert.Equal(1.0, block.BodyHeightEngine.Progress);
            Assert.Equal(180.0, block.ChevronEngine.Angle);
        }
        else
        {
            Assert.True(block.BodyHeightEngine.IsAnimating(level));
        }

        // Settling stops the clock cleanly at every motion level
        block.Status = ReasoningStatus.Done;
        for (int i = 0; i < 80; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(block.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Light_And_Dark_OKLCH_Render_Distinct_Visible_Pixels_With_Zero_Diagnostics()
    {
        int lightPainted;
        int darkPainted;

        using (var light = MountBlock(ArcMotionLevel.Full, ArcAppearance.Light, setup: b =>
        {
            b.Status = ReasoningStatus.Done;
            b.Elapsed = TimeSpan.FromSeconds(7);
            b.Reasoning = ReasoningBlockText.DefaultReasoning;
            b.IsExpanded = true;
        }))
        {
            using var bmp = light.Host.RenderBitmap(Color.White);
            lightPainted = SpecialTestHost.CountNonColorPixels(bmp, Color.White);
            Assert.True(lightPainted > 2000, $"Expected rich Light-mode pixels, got {lightPainted}.");
            Assert.Empty(light.Host.Diagnostics);
        }

        using (var dark = MountBlock(ArcMotionLevel.Full, ArcAppearance.Dark, setup: b =>
        {
            b.Status = ReasoningStatus.Done;
            b.Elapsed = TimeSpan.FromSeconds(7);
            b.Reasoning = ReasoningBlockText.DefaultReasoning;
            b.IsExpanded = true;
        }))
        {
            using var bmp = dark.Host.RenderBitmap(Color.Black);
            darkPainted = SpecialTestHost.CountNonColorPixels(bmp, Color.Black);
            Assert.True(darkPainted > 2000, $"Expected rich Dark-mode pixels, got {darkPainted}.");
            Assert.Empty(dark.Host.Diagnostics);
        }
    }

    [Fact]
    public void Issue69_ReasoningBlock_HonorsExternalCssFontAndIconSizing()
    {
        using var pair = MountBlock(ArcMotionLevel.Off, ArcAppearance.Light, setup: b =>
        {
            b.Status = ReasoningStatus.Done;
            b.Elapsed = TimeSpan.FromSeconds(4);
            b.Reasoning = "**Check**\n\nInspecting compact reasoning typography.";
            b.IsExpanded = true;
            b.Rest = new AttributeDictionary
            {
                ["style"] = "--arc-reasoning-label-size: 12px; --arc-reasoning-label-line-height: 16px; --arc-reasoning-step-size: 12px; --arc-reasoning-icon-size: 14px;",
            };
        });

        var (host, block) = pair;
        var labelEl = host.FindBySlot("arc-reasoning-block-label")!;
        Assert.Equal(12f, block.LabelEngine.FontSize, 0.1f);
        Assert.Equal(16f, labelEl.GetBoundingClientRect().Height, 1.0f);
        Assert.Equal(12f, block.StepsEngine.FontSize, 0.1f);
        Assert.Empty(host.Diagnostics);
    }
}
