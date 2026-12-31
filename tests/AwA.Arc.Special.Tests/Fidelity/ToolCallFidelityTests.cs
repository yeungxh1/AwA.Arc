using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ToolCall"/> and
/// <see cref="ToolCallGroup"/> against official <c>TKCode.Arc.Special.Ai.ToolCall</c>:
/// <list type="bullet">
///   <item>Pure duration formatting, row meta breakpoints, group header precedence, and JSON syntax tokenization.</item>
///   <item>Deterministic <see cref="ToolCallSimulation"/> replay beats (225 ms cadence, Retry, Allow, Deny, Stop).</item>
///   <item>All 5 statuses, explicit empty row, Approval/Error actions, custom <see cref="ToolCall.OutputTemplate"/>, and localization.</item>
///   <item>Foldable List (&gt;5 rows), Table (&gt;5 rows), and tinted JSON (&gt;10 lines) wells + Copy → Check 1.9 s morph with 0 DOM rebuilds.</item>
///   <item><see cref="ToolCallGroup"/> overlapping mark stack (max 4 discs), decision auto-open, 450 ms auto-collapse, and touch cancellation.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds across 180+ running/expanding frames, 0 idle timers when settled/unmounted, Full/Reduced/Off motion, Light/Dark OKLCH rendering.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ToolCallFidelityTests
{
    private static (SpecialTestHost Host, ToolCall Call) MountToolCall(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 640f,
        float height = 760f,
        Action<ToolCall>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ToolCall? mounted = null;
        var tc = new ToolCall
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(tc);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [tc],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    [Fact]
    public void ReleaseReviewStartsWithTheSettledThreeCallHeader()
    {
        using var simulation = ToolCallSimulation.CreateRelease();
        var (host, group) = MountGroup(setup: g => g.Simulation = simulation);
        using (host)
        {
            Assert.Equal("Used 3 tools", group.LabelEngine.CurrentText);
            Assert.Equal("1 failed", group.MetaEngine.CurrentText);
            Assert.Equal(1, group.LabelEngine.DrawnCount);
            Assert.Equal(1, group.MetaEngine.DrawnCount);
        }
    }

    [Fact]
    public void ReleaseReview_Expansion_Retry_And_Approval_Keep_Rows_And_Labels_In_Sync()
    {
        using var simulation = ToolCallSimulation.CreateRelease();
        var (host, _) = MountGroup(level: ArcMotionLevel.Off, width: 631, setup: g => g.Simulation = simulation);
        using (host)
        {
            host.Click(host.FindAllBySlot("arc-tool-call-header")[0]);
            host.AdvanceClock(16);
            var input = host.FindBySlot("arc-tool-call-input")!.GetBoundingClientRect();
            var output = host.FindBySlot("arc-tool-call-output")!.GetBoundingClientRect();
            var body = host.FindBySlot("arc-tool-call-body")!.GetBoundingClientRect();
            Assert.Equal(8, output.Top - input.Bottom);
            Assert.Equal(10, body.Bottom - output.Bottom);
            host.Click(host.FindBySlot("arc-tool-call-retry")!);
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);
            Assert.Equal(ToolCallSimulationState.WaitingForApproval, simulation.State);
            var headers = host.FindAllBySlot("arc-tool-call-header");
            Assert.Equal(4, headers.Count);
            Assert.Contains("Checked migrations", headers[2].GetAttribute("aria-label"));
            Assert.Equal(body.Height, host.FindBySlot("arc-tool-call-body")!.GetBoundingClientRect().Height);
            host.Click(host.FindBySlot("arc-tool-call-approve")!);
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);
            Assert.Equal(ToolCallSimulationState.Finished, simulation.State);
            Assert.False(simulation.WasDenied);
            Assert.Empty(host.Diagnostics);
        }
    }

    private static (SpecialTestHost Host, ToolCallGroup Group) MountGroup(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 640f,
        float height = 900f,
        Action<ToolCallGroup>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ToolCallGroup? mounted = null;
        var grp = new ToolCallGroup
        {
            OnReady = g => mounted = g,
        };
        setup?.Invoke(grp);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [grp],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    // ---- 1. Pure Formatting, JSON Tokenization & Output Summary Parity ----

    [Theory]
    [InlineData(0, "0ms")]
    [InlineData(760, "760ms")]
    [InlineData(999, "999ms")]
    [InlineData(1000, "1.0s")]
    [InlineData(1240, "1.2s")]
    [InlineData(2970, "3.0s")]
    [InlineData(60000, "1m 00s")]
    [InlineData(65000, "1m 05s")]
    public void FormatDuration_Matches_Official_TKCode_Rules(double ms, string expected)
    {
        Assert.Equal(expected, ToolCallFormat.FormatDuration(TimeSpan.FromMilliseconds(ms)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Release_Turn_Waits_For_Retry_Then_Simulates_The_Slack_Decision(bool allow)
    {
        var clock = new ToolCallManualScheduler();
        using var simulation = new ToolCallSimulation(ToolCallSimulation.CreateRelease().Script, clock);
        simulation.Start();
        clock.Advance(TimeSpan.Zero);
        Assert.Equal(ToolCallSimulationState.WaitingForRetry, simulation.State);
        Assert.Equal(3, simulation.Items.Count);
        Assert.IsType<ToolCallListOutput>(simulation.Items[0].StructuredOutput);
        Assert.IsType<ToolCallJsonOutput>(simulation.Items[1].StructuredOutput);
        Assert.True(simulation.Retry(simulation.Items[2]));
        clock.Advance(TimeSpan.FromMilliseconds(645));
        Assert.Equal(ToolCallSimulationState.WaitingForApproval, simulation.State);
        Assert.IsType<ToolCallTableOutput>(simulation.Items[2].StructuredOutput);
        Assert.Equal("Slack", simulation.Items[3].ToolName);
        Assert.True(allow ? simulation.Approve(simulation.Items[3]) : simulation.Deny(simulation.Items[3]));
        clock.Advance(TimeSpan.FromMilliseconds(610));
        Assert.Equal(ToolCallSimulationState.Finished, simulation.State);
        Assert.Equal(!allow, simulation.WasDenied);
        Assert.Equal(0, clock.PendingCount);
    }

    [Fact]
    public void Meta_And_GroupHeader_Precedence_Match_Official_Rules()
    {
        var labels = ToolCallLabels.Default;
        var ok = new ToolCallItem("1", "Search", "Searched web", ToolCallStatus.Success, [], Summary: "4 results", DurationMs: 1200);
        Assert.Equal("4 results · 1.2s", ToolCallFormat.MetaText(ok, labels, compact: false, tight: false));
        Assert.Equal("1.2s", ToolCallFormat.MetaText(ok, labels, compact: true, tight: false));
        Assert.Null(ToolCallFormat.MetaText(ok, labels, compact: true, tight: true));

        var denied = new ToolCallItem("2", "Slack", "Post note", ToolCallStatus.Denied, []);
        Assert.Equal("Denied", ToolCallFormat.MetaText(denied, labels));

        var running = new ToolCallItem("3", "DB", "Querying", ToolCallStatus.Running, []);
        var waiting = new ToolCallItem("4", "Slack", "Post", ToolCallStatus.Approval, []);
        var failed = new ToolCallItem("5", "Export", "Read log", ToolCallStatus.Error, [], Message: "504 Timeout", DurationMs: 9000);

        // Waiting for approval wins over active/running
        var hdrWait = ToolCallFormat.Header([running, waiting], isActive: true, labels);
        Assert.Equal("Waiting for approval", hdrWait.Label);
        Assert.False(hdrWait.Shimmers);

        // Active shimmers "Using N tools"
        var hdrRun = ToolCallFormat.Header([ok, running], isActive: null, labels);
        Assert.Equal("Using 2 tools", hdrRun.Label);
        Assert.True(hdrRun.Shimmers);
        Assert.Null(hdrRun.Meta);

        // Failed count overrides duration meta & failed duration excluded from TotalDuration
        var hdrFail = ToolCallFormat.Header([ok, failed], isActive: false, labels);
        Assert.Equal("Used 2 tools", hdrFail.Label);
        Assert.False(hdrFail.Shimmers);
        Assert.Equal("1 failed", hdrFail.Meta);
        Assert.True(hdrFail.MetaIsFailure);
        Assert.Equal(TimeSpan.FromMilliseconds(1200), ToolCallFormat.TotalDuration([ok, failed]));

        // Settled shows summed successful durations
        var ok2 = new ToolCallItem("6", "DB", "Queried", ToolCallStatus.Success, [], DurationMs: 800);
        var hdrDone = ToolCallFormat.Header([ok, ok2, denied], isActive: false, labels);
        Assert.Equal("Used 3 tools", hdrDone.Label);
        Assert.Equal("2.0s", hdrDone.Meta);
        Assert.False(hdrDone.MetaIsFailure);
        Assert.True(ToolCallFormat.IsSettled([ok, ok2, denied], isActive: false));
        Assert.False(ToolCallFormat.IsSettled([ok, failed], isActive: false));
    }

    [Fact]
    public void JsonTokenizer_And_StructuredOutputs_Format_And_Summarize_Accurately()
    {
        var jsonOut = ToolCallJsonOutput.Parse("""{"name":"arc","count":42,"ok":true,"err":null}""");
        Assert.Equal("4 fields", jsonOut.DeriveSummary(ToolCallLabels.Default));

        var lines = ToolCallJson.Tokenize(jsonOut.Json);
        Assert.Equal(6, lines.Length);

        var flat = lines.SelectMany(l => l).ToList();
        Assert.Contains(flat, t => t.Kind == ToolCallJsonTokenKind.Key && t.Text == "\"name\"");
        Assert.Contains(flat, t => t.Kind == ToolCallJsonTokenKind.String && t.Text == "\"arc\"");
        Assert.Contains(flat, t => t.Kind == ToolCallJsonTokenKind.Number && t.Text == "42");
        Assert.Contains(flat, t => t.Kind == ToolCallJsonTokenKind.Literal && t.Text == "true");
        Assert.Contains(flat, t => t.Kind == ToolCallJsonTokenKind.Literal && t.Text == "null");
        Assert.Contains(flat, t => t.Kind == ToolCallJsonTokenKind.Punctuation && t.Text.Contains('{'));

        var list = new ToolCallListOutput([new("#1", "Alpha", "v1"), new("#2", "Beta")]);
        Assert.Equal("2 results", list.DeriveSummary(ToolCallLabels.Default));
        Assert.Equal("#1 Alpha v1\n#2 Beta", list.ToClipboardText());

        var table = new ToolCallTableOutput(["col", "val"], [["a", "1"], ["b", null]]);
        Assert.Equal("2 rows", table.DeriveSummary(ToolCallLabels.Default));
        Assert.Equal("col\tval\na\t1\nb\tnull", table.ToClipboardText());

        string argsJson = ToolCallJson.FormatArguments([new("channel", "#ops"), new("period", "2026-10")]);
        Assert.Contains("\"channel\": \"#ops\"", argsJson, StringComparison.Ordinal);
        Assert.Contains("\"period\": \"2026-10\"", argsJson, StringComparison.Ordinal);
    }

    // ---- 2. Deterministic Simulation Playback Parity ----

    [Fact]
    public void Simulation_Plays_Exact_Beats_Retry_Approve_And_Deny()
    {
        var clock = new ToolCallManualScheduler();
        var sim = ToolCallSimulation.CreateDefault(clock);
        var phases = new List<ToolCallSimulationPhase>();
        sim.Changed += (_, e) => phases.Add(e.Phase);

        sim.Start();
        Assert.Equal(ToolCallSimulationState.Working, sim.State);
        Assert.True(sim.IsWorking);
        Assert.Empty(sim.Items);

        // First call appends at 225 ms
        clock.Advance(TimeSpan.FromMilliseconds(224));
        Assert.Empty(sim.Items);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Single(sim.Items);
        Assert.Equal(ToolCallStatus.Running, sim.Items[0].Status);

        // Succeeds at 640 ms
        clock.Advance(TimeSpan.FromMilliseconds(640));
        Assert.Equal(ToolCallStatus.Success, sim.Items[0].Status);

        // Second call appends at +225 ms, succeeds at +820 ms
        clock.Advance(TimeSpan.FromMilliseconds(225 + 820));
        Assert.Equal(2, sim.Items.Count);
        Assert.Equal(ToolCallStatus.Success, sim.Items[1].Status);

        // Third call appends at +225 ms, fails at +510 ms
        clock.Advance(TimeSpan.FromMilliseconds(225 + 510));
        Assert.Equal(3, sim.Items.Count);
        Assert.Equal(ToolCallStatus.Error, sim.Items[2].Status);
        Assert.Equal(ToolCallSimulationState.WaitingForRetry, sim.State);
        Assert.False(sim.IsWorking);
        Assert.Equal(0, clock.PendingCount);

        // Retry runs 700 ms and succeeds
        Assert.True(sim.Retry(sim.Items[2]));
        Assert.Equal(ToolCallStatus.Running, sim.Items[2].Status);
        clock.Advance(TimeSpan.FromMilliseconds(700));
        Assert.Equal(ToolCallStatus.Success, sim.Items[2].Status);

        // Fourth call appends waiting for approval at +225 ms
        clock.Advance(TimeSpan.FromMilliseconds(225));
        Assert.Equal(4, sim.Items.Count);
        Assert.Equal(ToolCallStatus.Approval, sim.Items[3].Status);
        Assert.Equal(ToolCallSimulationState.WaitingForApproval, sim.State);

        // Deny marks denied and finishes cleanly
        Assert.True(sim.Deny(sim.Items[3]));
        Assert.True(sim.WasDenied);
        Assert.Equal(ToolCallStatus.Denied, sim.Items[3].Status);
        Assert.Equal(ToolCallSimulationState.Finished, sim.State);
        Assert.False(sim.IsWorking);
        Assert.Equal(0, clock.PendingCount);
        Assert.Contains(ToolCallSimulationPhase.Finished, phases);
    }

    // ---- 3. ToolCall Empty State, Actions, Folding & Copy Morph ----

    [Fact]
    public void Empty_ToolCall_Shows_EmptyTitle_Without_Status_And_Does_Not_Expand()
    {
        using var pair = MountDisposable(ArcMotionLevel.Off, setup: tc => tc.Item = null);
        var (host, call) = pair;

        Assert.True(call.IsEmpty);
        Assert.Equal("No tool call", call.TitleTextEngine.CurrentText);
        Assert.False(call.EffectiveExpanded);
        Assert.Equal("true", host.FindBySlot("arc-tool-call")!.GetAttribute("data-empty"));

        call.Toggle();
        Assert.False(call.EffectiveExpanded);
        Assert.Null(host.FindBySlot("arc-tool-call-body"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Approval_Allow_And_Deny_And_Error_Retry_Work_Cleanly()
    {
        // Allow -> Running -> Success
        using (var pair = MountDisposable(ArcMotionLevel.Full))
        {
            var (host, call) = pair;
            bool approved = false;
            call.OnApprove = _ => approved = true;

            Assert.Equal(ToolCallStatus.Approval, call.EffectiveStatus);
            host.Click(host.FindBySlot("arc-tool-call-approve")!);
            Assert.True(approved);
            Assert.Equal(ToolCallStatus.Running, call.EffectiveStatus);

            host.AdvanceClock(700);
            Assert.Equal(ToolCallStatus.Success, call.EffectiveStatus);
            Assert.Empty(host.Diagnostics);
        }

        // Deny -> Denied
        using (var pair = MountDisposable(ArcMotionLevel.Off))
        {
            var (host, call) = pair;
            bool denied = false;
            call.OnDeny = _ => denied = true;

            host.Click(host.FindBySlot("arc-tool-call-deny")!);
            Assert.True(denied);
            Assert.Equal(ToolCallStatus.Denied, call.EffectiveStatus);
            Assert.Equal("Denied", call.MetaText);
            Assert.Empty(host.Diagnostics);
        }

        // Error -> Retry -> Running -> Success
        using (var pair = MountDisposable(ArcMotionLevel.Full, setup: tc =>
        {
            tc.Item = new ToolCallItem("err-1", "Export", "Read export log", ToolCallStatus.Error, [new("id", "9")], Message: "504 Gateway Timeout");
        }))
        {
            var (host, call) = pair;
            bool retried = false;
            call.OnRetry = _ => retried = true;

            host.Click(host.FindBySlot("arc-tool-call-retry")!);
            Assert.True(retried);
            Assert.Equal(ToolCallStatus.Running, call.EffectiveStatus);
            host.AdvanceClock(700);
            Assert.Equal(ToolCallStatus.Success, call.EffectiveStatus);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Fold_Toggle_And_Copy_Morph_Execute_With_Zero_DOM_Rebuilds()
    {
        var longJson = ToolCallJsonOutput.Parse("""
            {
              "a": 1, "b": 2, "c": 3, "d": 4, "e": 5,
              "f": 6, "g": 7, "h": 8, "i": 9, "j": 10,
              "k": 11, "l": 12
            }
            """);
        var item = new ToolCallItem("fold-1", "Export", "Fetched config", ToolCallStatus.Success, [new("env", "prod")], DurationMs: 310)
        {
            StructuredOutput = longJson,
        };

        using var pair = MountDisposable(ArcMotionLevel.Full, setup: tc =>
        {
            tc.Item = item;
            tc.DefaultExpanded = true;
        });
        var (host, call) = pair;

        Assert.True(call.JsonEngine.LineCount > 10);
        int buildsBefore = call.BuildCount;

        // Toggle fold open and animate 40 frames -> 0 DOM rebuilds
        var foldBtn = host.FindBySlot("arc-tool-call-fold");
        Assert.NotNull(foldBtn);
        host.Click(foldBtn!);
        Assert.True(call.IsFoldExpanded);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(buildsBefore, call.BuildCount);

        // Click Copy Output -> morphs Copy to Check, holds 1.9 s, resets -> 0 DOM rebuilds
        var copyOutBtn = host.FindBySlot("arc-tool-call-copy-output");
        Assert.NotNull(copyOutBtn);
        host.Click(copyOutBtn!);
        Assert.True(call.OutputCopyEngine.IsCopied);
        Assert.NotNull(call.LastCopiedOutput);
        Assert.Contains("\"a\": 1", call.LastCopiedOutput!, StringComparison.Ordinal);

        // Advance through animation + 1.9 s hold + morph back (160 frames = 2.56 s)
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);
        Assert.False(call.OutputCopyEngine.IsCopied);
        Assert.Equal(buildsBefore, call.BuildCount);
        Assert.False(call.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Extreme Performance: 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void Running_Spinner_Shimmer_LiveDuration_And_ExpandCollapse_Zero_DOM_Rebuilds_Across_180_Frames()
    {
        var runningItem = new ToolCallItem(
            "perf-1",
            "Search",
            "Searched index",
            ToolCallStatus.Running,
            [new("query", "Q3 close")],
            DurationMs: 420)
        {
            RunningTitle = "Searching index for Q3 close",
        };

        using var pair = MountDisposable(ArcMotionLevel.Full, setup: tc =>
        {
            tc.Item = runningItem;
            tc.DefaultExpanded = false;
            tc.ShowLiveDuration = true;
        });
        var (host, call) = pair;

        int initialBuilds = call.BuildCount;
        Assert.True(call.IsClockRunning);
        Assert.True(call.StatusGlyphEngine.IsSpinning(ArcMotionLevel.Full));
        Assert.True(call.TitleTextEngine.IsShimmering);

        // 100 running frames (spinner turns, shimmer sweeps, live duration updates)
        double startAngle = call.StatusGlyphEngine.Angle;
        for (int i = 0; i < 100; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.NotEqual(startAngle, call.StatusGlyphEngine.Angle);
        Assert.Equal(initialBuilds, call.BuildCount);

        // Expand & collapse while running (80 more frames -> 180 total) -> still 0 DOM rebuilds!
        call.Toggle();
        Assert.True(call.EffectiveExpanded);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        call.Toggle();
        Assert.False(call.EffectiveExpanded);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(initialBuilds, call.BuildCount);

        // Transition to settled Success -> check draws in, then clock stops (0 idle timers!)
        call.Item = runningItem with { Status = ToolCallStatus.Success };
        for (int i = 0; i < 100; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, call.StatusGlyphEngine.Current.Draw, 3);
        Assert.False(call.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionLevels_Full_Reduced_Off_And_Unmount_Stop_Timers_Cleanly()
    {
        var runningItem = new ToolCallItem("m-1", "Search", "Searching", ToolCallStatus.Running, []);

        // Reduced: spinner does not spin, pulses instead; no shimmer sweep band
        using (var pair = MountDisposable(ArcMotionLevel.Reduced, setup: tc => tc.Item = runningItem))
        {
            var (host, call) = pair;
            Assert.False(call.StatusGlyphEngine.IsSpinning(ArcMotionLevel.Reduced));
            Assert.True(call.StatusGlyphEngine.IsPulsing(ArcMotionLevel.Reduced));
            host.AdvanceClock(240);
            Assert.Equal(0.0, call.StatusGlyphEngine.Angle);
            Assert.Equal(0.0, call.TitleTextEngine.Sweep);
        }

        // Off: zero clock running even while status is Running
        using (var pair = MountDisposable(ArcMotionLevel.Off, setup: tc => tc.Item = runningItem))
        {
            var (_, call) = pair;
            Assert.False(call.IsClockRunning);
        }

        // Unmount stops active frame timer
        var (rawHost, rawCall) = MountToolCall(ArcMotionLevel.Full, setup: tc => tc.Item = runningItem);
        Assert.True(rawCall.IsClockRunning);
        rawHost.Dispose();
        Assert.False(rawCall.IsClockRunning);
    }

    // ---- 5. ToolCallGroup Parity: MarkStack, AutoOpen, 450ms AutoCollapse, 0 Per-Frame Rebuilds ----

    [Fact]
    public void ToolCallGroup_MarkStack_AutoCollapse_DecisionOpen_And_Zero_PerFrame_Rebuilds()
    {
        var scheduler = new ToolCallManualScheduler();
        var items = new List<ToolCallItem>
        {
            new("g-1", "Search", "Searched tickets", ToolCallStatus.Running, [], DurationMs: 500) { ToolMark = ArcIcons.Search },
            new("g-2", "Search", "Searched docs", ToolCallStatus.Success, [], DurationMs: 300) { ToolMark = ArcIcons.Search },
            new("g-3", "Postgres", "Queried ledger", ToolCallStatus.Success, [], DurationMs: 400) { ToolMark = ArcIcons.Database },
            new("g-4", "Export", "Fetched snapshot", ToolCallStatus.Success, [], DurationMs: 200) { ToolMark = ArcIcons.Terminal },
            new("g-5", "Slack", "Posted summary", ToolCallStatus.Success, [], DurationMs: 100) { ToolMark = ArcIcons.Send },
            new("g-6", "Extra", "Extra tool", ToolCallStatus.Success, [], DurationMs: 100) { ToolMark = ArcIcons.Globe },
        };

        var (host, group) = MountGroup(ArcMotionLevel.Full, setup: g =>
        {
            g.CollapseSchedulerOverride = scheduler;
            g.Items = items;
            g.AutoCollapse = true;
        });

        using (host)
        {
            // Mark stack deduplicates "Search" and caps at MaxDiscs = 4 -> width = 20 + 3*16 = 68
            Assert.Equal(4, group.MarkStackEngine.Count);
            Assert.Equal(68f, ToolCallMarkStackEngine.WidthFor(4));
            Assert.True(group.EffectiveIsExpanded); // opens by default because g-1 is Running
            Assert.Equal("Using 6 tools", group.LabelEngine.CurrentText);

            // 160 running frames -> 0 DOM rebuilds on ToolCallGroup!
            int groupBuilds = group.BuildCount;
            for (int i = 0; i < 160; i++) host.AdvanceClock(16);
            Assert.Equal(groupBuilds, group.BuildCount);

            // Settle g-1 to Success -> schedules 450 ms AutoCollapse
            var settled = items.ToList();
            settled[0] = settled[0] with { Status = ToolCallStatus.Success };
            group.Items = settled;
            host.AdvanceClock(16); // flush the one structural rebuild for the new Items list
            Assert.True(group.IsCollapsePending);
            Assert.True(group.EffectiveIsExpanded);

            int collapseBuilds = group.BuildCount;
            scheduler.Advance(TimeSpan.FromMilliseconds(449));
            Assert.True(group.EffectiveIsExpanded);
            scheduler.Advance(TimeSpan.FromMilliseconds(1));
            Assert.False(group.EffectiveIsExpanded);

            // Settle collapse spring with 0 DOM rebuilds
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);
            Assert.Equal(collapseBuilds, group.BuildCount);
            Assert.False(group.IsClockRunning);

            // A newly failing call automatically re-opens the folded group
            var withFailure = settled.ToList();
            withFailure[3] = withFailure[3] with { Status = ToolCallStatus.Error, Message = "504 Timeout" };
            group.Items = withFailure;
            Assert.True(group.EffectiveIsExpanded);
            Assert.Equal(1, group.FailedCount);
            Assert.Equal("1 failed", group.MetaEngine.CurrentText);

            // User toggle marks touched and suppresses future AutoCollapse
            group.Toggle();
            Assert.True(group.IsTouched);
            Assert.False(group.EffectiveIsExpanded);
            Assert.False(group.IsCollapsePending);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 6. Light/Dark OKLCH Rendering, Custom OutputTemplate & Localization ----

    [Fact]
    public void Light_And_Dark_Rendering_OutputTemplate_And_Localization_Work_Cleanly()
    {
        var customItem = new ToolCallItem("tpl-1", "Metrics", "Computed latency histogram", ToolCallStatus.Success, [new("window", "1h")], DurationMs: 280);
        var customLabels = new ToolCallLabels { Input = "Parameters", Output = "Result", EmptyTitle = "Idle" };

        int lightPixels;
        using (var pair = MountDisposable(ArcMotionLevel.Off, ArcAppearance.Light, setup: tc =>
        {
            tc.Item = customItem;
            tc.Labels = customLabels;
            tc.OutputTemplate = _ => new UIText("Custom histogram view") { Class = "text-sm text-foreground" };
        }))
        {
            var (host, _) = pair;
            Assert.Contains("Parameters", host.FindBySlot("arc-tool-call-input")!.TextContent, StringComparison.Ordinal);
            Assert.Contains("Custom histogram view", host.FindBySlot("arc-tool-call-output")!.TextContent, StringComparison.Ordinal);
            using var bmp = host.RenderBitmap(Color.White);
            lightPixels = SpecialTestHost.CountNonColorPixels(bmp, Color.White);
            Assert.True(lightPixels > 200);
            Assert.Empty(host.Diagnostics);
        }

        using (var pair = MountDisposable(ArcMotionLevel.Off, ArcAppearance.Dark, setup: tc =>
        {
            tc.Item = customItem;
        }))
        {
            var (host, _) = pair;
            using var bmp = host.RenderBitmap(Color.Black);
            int darkPixels = SpecialTestHost.CountNonColorPixels(bmp, Color.Black);
            Assert.True(darkPixels > 200);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Issue69_CssCustomSizing_HeaderMarkModesAndDedup_AndShowRetry()
    {
        // 1. ToolCall honors external CSS custom properties for font size and icon size
        using (var pair = MountDisposable(ArcMotionLevel.Off, ArcAppearance.Light, setup: tc =>
        {
            tc.Item = new ToolCallItem("css-1", "Search", "Read config.json", ToolCallStatus.Success, [], DurationMs: 120);
            tc.Rest = new AttributeDictionary
            {
                ["style"] = "--arc-tool-call-title-size: 12px; --arc-tool-call-title-line-height: 16px; --arc-tool-call-icon-size: 12px;",
            };
        }))
        {
            var (host, call) = pair;
            var titleEl = host.FindBySlot("arc-tool-call-title")!;
            Assert.Equal(12f, call.TitleTextEngine.FontSize, 0.1f);
            Assert.Equal(16f, titleEl.GetBoundingClientRect().Height, 1.0f);
            Assert.Empty(host.Diagnostics);
        }

        // 2. ToolCallGroup deduplicates identical ToolMarks across different ToolNames, supports Single/None HeaderMarkMode, and hides Retry when OnRetry is null
        var duplicateIconItems = new ToolCallItem[]
        {
            new("d-1", "studio_search_catalog", "Searched catalog", ToolCallStatus.Success, [], DurationMs: 100) { ToolMark = ArcIcons.Search },
            new("d-2", "studio_search_components", "Searched components", ToolCallStatus.Success, [], DurationMs: 120) { ToolMark = ArcIcons.Search },
            new("d-3", "studio_search_samples", "Searched samples", ToolCallStatus.Error, [], Message: "Timeout") { ToolMark = ArcIcons.Search },
            new("d-4", "studio_read_file", "Read file", ToolCallStatus.Success, [], DurationMs: 80) { ToolMark = ArcIcons.FileText },
        };

        using (var host = new SpecialTestHost(width: 640f, height: 520f))
        {
            ToolCallGroup? group = null;
            host.Mount(new Div
            {
                Class = "p-4 w-[580px]",
                Children =
                [
                    new ToolCallGroup
                    {
                        Items = duplicateIconItems,
                        IsExpanded = true,
                        MotionLevelOverride = ArcMotionLevel.Off,
                        OnReady = g => group = g,
                    },
                ],
            });

            Assert.NotNull(group);
            // 3 search tools share ArcIcons.Search -> deduplicated to 1 disc + 1 FileText disc = 2 discs total!
            Assert.Equal(2, group!.MarkStackEngine.Count);
            // No OnRetry and no Simulation -> dead Retry button is omitted on historical failed row
            Assert.Null(host.FindBySlot("arc-tool-call-retry"));

            // Switch to Single header mark mode & None mode
            group.HeaderMarkMode = ToolCallGroupHeaderMarkMode.Single;
            group.HeaderMark = ArcIcons.Wrench;
            host.Frame();
            var stackEl = host.FindBySlot("arc-tool-call-group-stack")!;
            Assert.Equal(16f, stackEl.GetBoundingClientRect().Width, 1.0f);

            group.HeaderMarkMode = ToolCallGroupHeaderMarkMode.None;
            host.Frame();
            Assert.Contains("hidden", host.FindBySlot("arc-tool-call-group-stack")!.GetAttribute("class") ?? "", StringComparison.Ordinal);

            // Setting OnRetry shows the Retry button on the failed row
            group.OnRetry = _ => { };
            group.ShowRetry = true;
            host.Frame();
            Assert.NotNull(host.FindBySlot("arc-tool-call-retry"));
            Assert.Empty(host.Diagnostics);
        }
    }

    private sealed class DisposablePair(SpecialTestHost host, ToolCall call) : IDisposable
    {
        public void Deconstruct(out SpecialTestHost hostOut, out ToolCall callOut)
        {
            hostOut = host;
            callOut = call;
        }
        public void Dispose() => host.Dispose();
    }

    private static DisposablePair MountDisposable(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 640f,
        float height = 760f,
        Action<ToolCall>? setup = null)
    {
        var (host, call) = MountToolCall(level, appearance, width, height, setup);
        return new DisposablePair(host, call);
    }
}
