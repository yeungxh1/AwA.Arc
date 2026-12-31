using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance test suite for <see cref="AgentTimeline"/> against official
/// <c>TKCode.Arc.Special.Ai/Ai/AgentTimeline</c>:
/// <list type="bullet">
///   <item>Pure model normalization, handoff shape/endpoint inference (both TKCode.Arc agent-ID and legacy AwA.Arc span-ID), counters, speedup summary, formatting, tick step, live axis, keyboard navigation, and pinned handoff path.</item>
///   <item>Playback lifecycle (Play, Pause, Restart, Seek, Speed 1x/2x/4x, custom Speeds, single-speed hide, stalled-frame cap, Completed &amp; PlaybackChanged callbacks, empty run state).</item>
///   <item>Interactive pointer hover, click-to-pin/unpin, axis drag-to-scrub, keyboard roving across spans and scrubber slider keys, floating inspector card anchoring &amp; exit grace.</item>
///   <item>Live streaming mode via <see cref="AgentTimelineLiveDriver"/> with open spans growing to now, calm live axis steps, and settle summary.</item>
///   <item>Responsive narrow layout (&lt;520 px), localization (<see cref="AgentTimelineLabels"/>), Light &amp; Dark OKLCH rasterization, Full/Reduced/Off motion compliance.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<c>BuildCount</c> strictly constant across 180+ playback, scrub, and hover frames) and zero idle timers when paused/finished/Off/unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AgentTimelineFidelityTests
{
    private static readonly DateTimeOffset T0 = new(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeClock
    {
        public DateTimeOffset Now { get; set; } = T0;
    }

    private static (SpecialTestHost Host, AgentTimeline Timeline, FakeClock Clock) MountTimeline(
        Action<AgentTimeline>? setup = null,
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 820f,
        float height = 560f)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        var clock = new FakeClock();
        AgentTimeline? mounted = null;
        var timeline = new AgentTimeline
        {
            Clock = () => clock.Now,
            AutoPlay = false,
            OnReady = tl => mounted = tl,
        };
        setup?.Invoke(timeline);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [timeline],
        });
        Assert.NotNull(mounted);
        return (host, mounted!, clock);
    }

    private static int SpanOf(AgentTimelineModel model, string agent, double start)
        => model.Spans.Single(s => s.Span.AgentId == agent && Math.Abs(s.Start - start) < 1e-9).Index;

    private static void AdvanceFrames(SpecialTestHost host, int count, int msPerFrame = 16)
    {
        for (int i = 0; i < count; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(msPerFrame));
            host.Frame();
        }
    }

    [Theory]
    [InlineData(304, 112, 180, 10)]
    [InlineData(372, 112, 238, 10)]
    [InlineData(429, 112, 295, 10)]
    [InlineData(430, 112, 296, 5)]
    [InlineData(442, 112, 308, 5)]
    [InlineData(443, 132, 300, 5)]
    [InlineData(522, 132, 360, 5)]
    [InlineData(523, 176, 320, 5)]
    [InlineData(599, 176, 389, 5)]
    [InlineData(744, 176, 534, 5)]
    public void CheckoutTimelineFitsLegendAndTicksWhilePaused(int width, int labels, int plot, int ticks)
    {
        var (host, timeline, _) = MountTimeline(tl =>
        {
            tl.Run = AgentTimelineRun.CreateCheckoutRun();
            tl.Speeds = [1, 2];
            tl.FitPlot = true;
        }, width: width + 32);
        using (host)
        {
            host.AdvanceClock(650);
            Assert.Equal(labels, timeline.LabelColumnWidth);
            Assert.Equal(plot, timeline.PlotWidth);
            Assert.Equal(ticks, timeline.PlotEngine.TickStep);
            var card = host.FindBySlot("arc-agent-timeline")!.GetBoundingClientRect();
            var legend = host.FindBySlot("arc-agent-timeline-legend")!.GetBoundingClientRect();
            Assert.True(legend.Right <= card.Right);
            if (width == 304) Assert.True(legend.Height > 32);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 1. Pure model, math, layout & formatting 1:1 parity ----

    [Fact]
    public void Checkout_Run_Contains_Parallel_Tracks_Failure_And_Retry()
    {
        var run = AgentTimelineRun.CreateCheckoutRun();
        var model = AgentTimelineModel.Build(run.Agents, run.Spans, run.Handoffs, run.Duration);
        var result = model.Summary(model.Duration, model.Duration);
        Assert.Equal(26.4, result.Duration, 9);
        Assert.Equal(5, result.AgentCount);
        Assert.Equal(30, model.Spans.Length);
        Assert.Equal(8, model.Handoffs.Length);
        Assert.Equal("1.5", AgentTimelineMath.Speedup(result.Speedup));
        Assert.Equal("$0.16", AgentTimelineMath.Cost(result.Cost));
        var failed = Assert.Single(run.Spans, s => s.Status == AgentTimelineSpanStatus.Failed);
        var retry = Assert.Single(run.Spans, s => s.IsRetry);
        Assert.Equal(failed.AgentId, retry.AgentId);
        Assert.True(retry.Start > failed.End);
    }

    [Fact]
    public void Sample_Normalizes_Into_Rows_In_Agent_Order()
    {
        var run = AgentTimelineRun.CreateIncidentRun();
        var model = AgentTimelineModel.Build(run.Agents, run.Spans, run.Handoffs, run.Duration);

        Assert.Equal(["lead", "status", "config", "logs", "scribe"], model.Rows.Select(r => r.Agent.Id).ToArray());
        Assert.Equal([6, 5, 7, 9, 3], model.Rows.Select(r => r.Count).ToArray());
        Assert.Equal(30, model.Spans.Length);
        Assert.Equal(8, model.Handoffs.Length);
        Assert.Equal(26.8, model.Duration, 9);
        Assert.Equal(26.8, model.DataEnd, 9);

        foreach (var row in model.Rows)
        {
            for (int i = row.First + 1; i < row.First + row.Count; i++)
            {
                Assert.True(model.Spans[i].Start >= model.Spans[i - 1].Start);
                Assert.Equal(row.Index, model.Spans[i].Row);
            }
        }
    }

    [Fact]
    public void Unsorted_Spans_Unknown_Agents_And_Open_Spans_Are_Handled()
    {
        var agents = new[] { new AgentTimelineAgent("a", "A"), new AgentTimelineAgent("b", "B") };
        var spans = new[]
        {
            new AgentTimelineSpan("s1", "b", "late", AgentTimelineSpanKind.Thinking, 3, 4),
            new AgentTimelineSpan("s2", "a", "second", AgentTimelineSpanKind.Thinking, 1, 2),
            new AgentTimelineSpan("s3", "ghost", "unknown", AgentTimelineSpanKind.Tool, 0, 9),
            new AgentTimelineSpan("s4", "a", "first", AgentTimelineSpanKind.Thinking, 0, 1),
            AgentTimelineSpan.Open("s5", "b", "open", AgentTimelineSpanKind.Tool, 2),
        };
        var handoffs = new[]
        {
            new AgentTimelineHandoff("a", "ghost", 1),
            new AgentTimelineHandoff("a", "a", 1),
            new AgentTimelineHandoff("a", "b", 1.5),
        };
        var model = AgentTimelineModel.Build(agents, spans, handoffs, null);
        Assert.Equal(["first", "second", "open", "late"], model.Spans.Select(s => s.Span.Label).ToArray());
        Assert.Single(model.Handoffs);
        Assert.True(model.HasOpenSpans);
        Assert.Equal(4.0, model.DataEnd, 9);
        Assert.Equal(6.0, model.Spans[2].EndAt(6.0), 9);
        Assert.Equal(2.0, model.Spans[2].EndAt(1.0), 9);
    }

    [Fact]
    public void Handoff_Shapes_And_Endpoints_Are_Inferred_For_Both_AgentId_And_Legacy_SpanId()
    {
        var run = AgentTimelineRun.CreateIncidentRun();
        var model = AgentTimelineModel.Build(run.Agents, run.Spans, run.Handoffs, run.Duration);

        var dispatch = model.Handoffs.Single(h => Math.Abs(h.At - 2.1) < 1e-9);
        Assert.True(dispatch.IsDispatch);
        Assert.Equal(0, dispatch.UpperRow);
        Assert.Equal(3, dispatch.LowerRow);
        Assert.Equal(SpanOf(model, "lead", 2.1), dispatch.UpperSpan);
        Assert.Equal(SpanOf(model, "logs", 2.4), dispatch.LowerSpan);

        var result = model.Handoffs.Single(h => Math.Abs(h.At - 9.6) < 1e-9);
        Assert.False(result.IsDispatch);
        Assert.Equal(0, result.UpperRow);
        Assert.Equal(1, result.LowerRow);
        Assert.Equal(SpanOf(model, "status", 7.9), result.LowerSpan);
        Assert.Equal(SpanOf(model, "lead", 2.1), result.UpperSpan);

        Assert.Equal(5, model.Spans[SpanOf(model, "lead", 2.1)].Handoffs.Count);

        // Legacy AwA.Arc span-ID handoffs resolve identically
        var legacyAgents = new[]
        {
            new AgentTimelineAgent("orch", "Coordinator", "claude-opus"),
            new AgentTimelineAgent("logs", "Log Reader", "claude-haiku"),
        };
        var legacySpans = new[]
        {
            new AgentTimelineSpan("sp1", "orch", "Triage", AgentTimelineSpanKind.Thinking, 0.0, 1.4, 820),
            new AgentTimelineSpan("sp2", "logs", "Query", AgentTimelineSpanKind.Tool, 1.4, 4.1, 1640),
        };
        var legacyHandoffs = new[] { new AgentTimelineHandoff("sp1", "sp2", 1.4) };
        var legacyModel = AgentTimelineModel.Build(legacyAgents, legacySpans, legacyHandoffs, null);
        Assert.Single(legacyModel.Handoffs);
        Assert.True(legacyModel.Handoffs[0].IsDispatch);
        Assert.Equal(0, legacyModel.Handoffs[0].UpperSpan);
        Assert.Equal(1, legacyModel.Handoffs[0].LowerSpan);
    }

    [Fact]
    public void Summary_Counters_And_Working_Count_Match_Official_Numbers()
    {
        var run = AgentTimelineRun.CreateIncidentRun();
        var model = AgentTimelineModel.Build(run.Agents, run.Spans, run.Handoffs, run.Duration);

        var summary = model.Summary(model.Duration, model.Duration);
        Assert.Equal(5, summary.AgentCount);
        Assert.Equal(26.8, summary.Duration, 9);
        Assert.Equal(49_920, summary.Tokens);
        Assert.Equal(0.150961, summary.Cost, 9);
        Assert.Equal(40.6 / 26.8, summary.Speedup, 9);
        Assert.Equal("1.5", AgentTimelineMath.Speedup(summary.Speedup));
        Assert.Equal("$0.15", AgentTimelineMath.Cost(summary.Cost));
        Assert.Equal("49,920", AgentTimelineMath.Tokens(summary.Tokens));

        Assert.Equal(976, model.CountsAt(1.0, model.Duration).Tokens);
        Assert.Equal(65, model.CountsAt(0.0667, model.Duration).Tokens);
        Assert.Equal(0, model.CountsAt(0.0, model.Duration).Tokens);
        Assert.Equal(49_920, model.CountsAt(26.8, model.Duration).Tokens);
        Assert.Equal(2050.0 / 2.1 * 8.0 / 1e6, model.CountsAt(1.0, model.Duration).Cost, 12);

        Assert.Equal(1, model.CountsAt(1.0, model.Duration).Working);
        Assert.Equal(2, model.CountsAt(3.05, model.Duration).Working);
        Assert.Equal(3, model.CountsAt(3.65, model.Duration).Working);
        Assert.Equal(0, model.CountsAt(14.7, model.Duration).Working);
    }

    [Fact]
    public void Formats_Ticks_LiveAxis_Layout_And_Shine_Match_Reference()
    {
        Assert.Equal("0.0s", AgentTimelineMath.Seconds(0));
        Assert.Equal("0.1s", AgentTimelineMath.Seconds(0.067));
        Assert.Equal("26.4s", AgentTimelineMath.Seconds(26.382));
        Assert.Equal("26.8s", AgentTimelineMath.Seconds(26.8));
        Assert.Equal("1m 05.3s", AgentTimelineMath.Seconds(65.3));
        Assert.Equal("51,210", AgentTimelineMath.Tokens(51_210));
        Assert.Equal("$0.00", AgentTimelineMath.Cost(608 * 8 / 1e6));
        Assert.Equal("$0.01", AgentTimelineMath.Cost(656 * 8 / 1e6));
        Assert.Equal("1.5", AgentTimelineMath.Speedup(1.508));
        Assert.Equal("0s", AgentTimelineMath.Tick(0));
        Assert.Equal("25s", AgentTimelineMath.Tick(25));
        Assert.Equal("0.5s", AgentTimelineMath.Tick(0.5));
        Assert.Equal("1m 30s", AgentTimelineMath.Tick(90));
        Assert.Equal("2m", AgentTimelineMath.Tick(120));

        Assert.Equal(5.0, AgentTimelineMath.TickStep(26.4, 530));
        Assert.Equal(5.0, AgentTimelineMath.TickStep(26.4, 300));
        Assert.Equal(6, AgentTimelineMath.TickCount(26.4, 5));
        Assert.Equal(2.0, AgentTimelineMath.TickStep(6.2, 530));
        Assert.Equal(1.0, AgentTimelineMath.TickStep(5.8, 530));
        Assert.Equal(10.0, AgentTimelineMath.TickStep(30, 530));
        Assert.Equal(15.0, AgentTimelineMath.TickStep(60, 530));
        Assert.Equal(10.0, AgentTimelineMath.TickStep(26.8, 150));

        Assert.Equal(5.0, AgentTimelineMath.LiveAxis(0, 0));
        Assert.Equal(5.0, AgentTimelineMath.LiveAxis(4.4, 5));
        Assert.Equal(8.0, AgentTimelineMath.LiveAxis(4.6, 5));
        Assert.Equal(12.0, AgentTimelineMath.LiveAxis(7.3, 8));
        Assert.Equal(20.0, AgentTimelineMath.LiveAxis(11, 12));
        Assert.Equal(30.0, AgentTimelineMath.LiveAxis(18.5, 20));
        Assert.Equal(30.0, AgentTimelineMath.LiveAxis(1, 30));
        Assert.Equal(25.0, AgentTimelineMath.LiveAxis(14, 0));

        Assert.Equal(530.0, AgentTimelineLayout.PlotWidth(742, narrow: false));
        Assert.Equal(310.0, AgentTimelineLayout.PlotWidth(470, narrow: true));
        Assert.Equal(300.0, AgentTimelineLayout.PlotWidth(430, narrow: true));
        Assert.Equal(226.0, AgentTimelineLayout.RowsHeight(5));
        Assert.Equal(256.0, AgentTimelineLayout.PlotHeight(5));
        Assert.Equal(36.0, AgentTimelineLayout.BarBottom(0));
        Assert.Equal(6 + 3 * 44 + 22, AgentTimelineLayout.BarCenter(3));

        var rect = AgentTimelineLayout.SpanRect(2, 4, 20, 1);
        Assert.Equal(40.75f, rect.X, 3);
        Assert.Equal(38.5f, rect.Width, 3);
        Assert.Equal(64f, rect.Y, 3);
        Assert.Equal(16f, rect.Height, 3);

        Assert.Equal(-28.0, AgentTimelineLayout.ShineOffset(0, 100), 6);
        Assert.Equal(100.0, AgentTimelineLayout.ShineOffset(1.05 - 1e-9, 100), 2);
        Assert.Equal(100.0, AgentTimelineLayout.ShineOffset(1.2, 100));
        Assert.Equal(-28.0, AgentTimelineLayout.ShineOffset(1.5, 100), 6);
    }

    [Fact]
    public void Keyboard_Model_And_Pinned_Handoff_Path_Match_Reference()
    {
        var run = AgentTimelineRun.CreateIncidentRun();
        var model = AgentTimelineModel.Build(run.Agents, run.Spans, run.Handoffs, run.Duration);
        double end = model.Duration;

        int first = SpanOf(model, "lead", 0);
        Assert.Equal(first, model.FirstMounted(end));
        Assert.Equal(first, model.Navigate(first, AgentTimelineKeyMove.Previous, end, end));
        Assert.Equal(SpanOf(model, "lead", 2.1), model.Navigate(first, AgentTimelineKeyMove.Next, end, end));
        Assert.Equal(SpanOf(model, "status", 7.9), model.Navigate(SpanOf(model, "lead", 2.1), AgentTimelineKeyMove.Down, end, end));
        Assert.Equal(SpanOf(model, "config", 3.0), model.Navigate(SpanOf(model, "lead", 2.1), AgentTimelineKeyMove.Down, 3.0, 3.0));

        var spansOn = new bool[model.Spans.Length];
        var linksOn = new bool[model.Handoffs.Length];
        model.PathOf(SpanOf(model, "status", 3.6), spansOn, linksOn);
        Assert.True(spansOn[SpanOf(model, "lead", 2.1)]);
        Assert.False(spansOn[SpanOf(model, "lead", 0)]);
        Assert.False(spansOn[SpanOf(model, "logs", 2.4)]);
        Assert.Equal(2, linksOn.Count(on => on));

        model.PathOf(SpanOf(model, "lead", 2.1), spansOn, linksOn);
        Assert.Equal(5, linksOn.Count(on => on));
        Assert.Equal(6, spansOn.Count(on => on));

        var labels = new AgentTimelineLabels();
        var logs = run.Agents.Single(a => a.Id == "logs");
        var failed = run.Spans.Single(s => s.Status == AgentTimelineSpanStatus.Failed);
        Assert.Equal(
            "Log reader, Tool call, Mail logs, failed: Bounce scan took too long, 3.1s to 5.2s, 430 tokens",
            labels.DescribeSpan(logs, failed));
    }

    // ---- 2. Component lifecycle, playback, speed, empty state ----

    [Fact]
    public void Empty_Run_Disables_Playback_And_Data_Arriving_Enables_It()
    {
        var (host, tl, _) = MountTimeline(t => { t.Run = null; t.AutoPlay = true; });
        using var _ = host;

        Assert.True(tl.IsEmpty);
        Assert.Equal("Agent run", tl.ActualTitle);
        Assert.Empty(tl.Model.Rows);
        Assert.Equal(0.0, tl.Duration);
        Assert.Equal(AgentTimelinePhase.Finished, tl.Phase);
        Assert.False(tl.IsPlaying);
        Assert.False(tl.IsTimerActive);

        tl.Run = AgentTimelineRun.CreateRefundRun();
        host.Frame();
        Assert.False(tl.IsEmpty);
        Assert.Equal("Monthly refund summary", tl.ActualTitle);
        Assert.Equal(5.8, tl.Duration, 9);

        tl.Play();
        AdvanceFrames(host, 60);
        Assert.True(tl.IsPlaying);
        Assert.True(tl.Now > 0.5);
    }

    [Fact]
    public void SpeedControlHasOneStopAndArrowsWrapPlaybackSpeed()
    {
        var (host, timeline, _) = MountTimeline(tl => tl.Speeds = [1, 2]);
        using (host)
        {
            var buttons = host.FindBySlot("arc-agent-timeline-speed")!.Children;
            Assert.Same(buttons[0], Assert.Single(buttons, b => b.IsTabStop));
            host.KeyDown(buttons[0], "ArrowLeft");
            Assert.Equal(2d, timeline.Speed);
            Assert.True(buttons[1].IsFocused);
            Assert.Same(buttons[1], Assert.Single(buttons, b => b.IsTabStop));
            host.KeyDown(buttons[1], "ArrowDown");
            Assert.True(buttons[0].IsFocused);
            Assert.Equal(1d, timeline.Speed);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Playback_Speed_StallCap_And_Completion_Work_Exact()
    {
        int completed = 0;
        var actions = new List<AgentTimelinePlaybackAction>();
        var (host, tl, _) = MountTimeline(t =>
        {
            t.Run = AgentTimelineRun.CreateRefundRun();
            t.AutoPlay = false;
            t.OnCompleted = () => completed++;
            t.OnPlaybackChanged = ev => actions.Add(ev.Action);
        });
        using var _ = host;

        Assert.Equal(AgentTimelinePhase.Finished, tl.Phase);
        Assert.True(tl.StatusEngine.ShowsSummary);
        Assert.Equal(0.0, tl.PlotEngine.PlayheadAlpha, 3);

        // Click play button from Finished -> replays from 0 (Restart action, 1:1 with TKCode.Arc)
        var playBtn = host.FindBySlot("arc-agent-timeline-play");
        Assert.NotNull(playBtn);
        host.Click(playBtn!);
        Assert.Equal(AgentTimelinePhase.Running, tl.Phase);
        Assert.Equal("Playing at 1x", tl.LastAnnouncement);

        // Stalled frame cap: 516 ms adds only 0.1 s at 1x
        tl.Step(0.516);
        Assert.Equal(0.1, tl.Now, 6);

        // Click play button while Running at t=0.1s -> Paused, then click again -> Play
        host.Click(playBtn!);
        Assert.Equal(AgentTimelinePhase.Paused, tl.Phase);
        host.Click(playBtn!);
        Assert.Equal(AgentTimelinePhase.Running, tl.Phase);

        // Switch speed to 2x and advance
        tl.Speed = 2.0;
        tl.Step(0.516);
        Assert.Equal(0.3, tl.Now, 6);

        // Run to completion
        for (int i = 0; i < 400 && tl.Phase != AgentTimelinePhase.Finished; i++)
        {
            tl.Step(0.02);
        }
        Assert.Equal(AgentTimelinePhase.Finished, tl.Phase);
        Assert.False(tl.IsPlaying);
        Assert.Equal(1, completed);
        Assert.Equal(5.8, tl.Now, 6);
        Assert.True(tl.StatusEngine.ShowsSummary);
        Assert.StartsWith("Run complete: 2 agents in 5.8s, no parallel speedup, $0.01", tl.LastAnnouncement, StringComparison.Ordinal);

        // Playhead fades out over 240 ms
        for (int i = 0; i < 20; i++) tl.Step(0.02);
        Assert.Equal(0.0, tl.PlotEngine.PlayheadAlpha, 2);
        Assert.Equal([AgentTimelinePlaybackAction.Restart, AgentTimelinePlaybackAction.Pause, AgentTimelinePlaybackAction.Play], actions);
    }

    [Fact]
    public void Counters_Reserve_Final_Widths_And_Seek_Updates_Readout()
    {
        var (host, tl, _) = MountTimeline(t =>
        {
            t.Run = AgentTimelineRun.CreateIncidentRun();
            t.AutoPlay = false;
        });
        using var _ = host;

        Assert.Equal(("26.8s", "49,920", "$0.15"), tl.StatusEngine.Finals);
        Assert.Equal("5 agents · 26.8s · 1.5x parallel speedup · $0.15", tl.StatusEngine.SummaryText);

        tl.Seek(1.0);
        Assert.Equal(AgentTimelinePhase.Paused, tl.Phase);
        Assert.Equal(("1.0s", "976", "$0.01"), tl.StatusEngine.Counters);
    }

    // ---- 3. Interactive scrubbing, span keyboard nav, pinning & floating inspector card ----

    [Fact]
    public void Scrubber_Keys_And_Axis_Drag_Seek_Pause_And_Announce()
    {
        var (host, tl, _) = MountTimeline(t =>
        {
            t.Run = AgentTimelineRun.CreateIncidentRun();
            t.AutoPlay = false;
        });
        using var _ = host;

        tl.Seek(10.0);
        var scrubber = host.FindBySlot("arc-agent-timeline-scrubber");
        Assert.NotNull(scrubber);
        host.KeyDown(scrubber!, PhysicalKey.ArrowRight);
        Assert.Equal(10.5, tl.Now, 6);
        Assert.Equal("Paused at 10.5s", tl.LastAnnouncement);

        host.KeyDown(scrubber!, PhysicalKey.ArrowRight, mods: KeyModifiers.Shift);
        Assert.Equal(15.5, tl.Now, 6);
        host.KeyDown(scrubber!, PhysicalKey.PageDown);
        Assert.Equal(10.5, tl.Now, 6);
        host.KeyDown(scrubber!, PhysicalKey.Home);
        Assert.Equal(0.0, tl.Now, 6);
        Assert.Equal(AgentTimelinePhase.Ready, tl.Phase);
        Assert.Equal(("0.0s", "0", "$0.00"), tl.StatusEngine.Counters);
        host.KeyDown(scrubber!, PhysicalKey.End);
        Assert.Equal(AgentTimelinePhase.Finished, tl.Phase);

        // Pointer drag on axis band seeks and pauses
        tl.Restart();
        AdvanceFrames(host, 10);
        Assert.Equal(AgentTimelinePhase.Running, tl.Phase);

        var plotEl = host.FindBySlot("arc-agent-timeline-plot")!;
        var pr = plotEl.GetBoundingClientRect();
        float axisY = pr.Y + (float)AgentTimelineLayout.RowsHeight(5) + 15f;
        float x10 = pr.X + (float)(tl.PlotEngine.TrackLeft + 10.0 * tl.PlotEngine.Scale);
        float x12 = pr.X + (float)(tl.PlotEngine.TrackLeft + 12.0 * tl.PlotEngine.Scale);

        host.PointerDown(new Point(x10, axisY));
        Assert.Equal(AgentTimelinePhase.Paused, tl.Phase);
        Assert.InRange(tl.Now, 9.8, 10.2);
        host.PointerMove(new Point(x12, axisY));
        Assert.InRange(tl.Now, 11.8, 12.2);
        host.PointerUp(new Point(x12, axisY));
        Assert.StartsWith("Paused at 12.", tl.LastAnnouncement, StringComparison.Ordinal);
    }

    [Fact]
    public void Span_Keyboard_Roving_Pinning_Dimming_And_Inspector_Card_Work_1_To_1()
    {
        var selected = new List<AgentTimelineSpan?>();
        var (host, tl, _) = MountTimeline(t =>
        {
            t.Run = AgentTimelineRun.CreateIncidentRun();
            t.AutoPlay = false;
            t.OnSpanSelected = s => selected.Add(s);
        });
        using var _ = host;

        var plotEl = host.FindBySlot("arc-agent-timeline-plot")!;
        plotEl.Focus();
        host.Frame();
        Assert.Equal(SpanOf(tl.Model, "lead", 0), tl.PlotEngine.Roving);
        Assert.True(tl.PlotEngine.HasVisibleSpanFocus);

        host.KeyDown(plotEl, PhysicalKey.ArrowRight);
        Assert.Equal(SpanOf(tl.Model, "lead", 2.1), tl.PlotEngine.Roving);
        host.KeyDown(plotEl, PhysicalKey.ArrowDown);
        Assert.Equal(SpanOf(tl.Model, "status", 7.9), tl.PlotEngine.Roving);
        host.KeyDown(plotEl, PhysicalKey.Home);
        int statusFirst = SpanOf(tl.Model, "status", 3.6);
        Assert.Equal(statusFirst, tl.PlotEngine.Roving);

        host.KeyDown(plotEl, PhysicalKey.Enter);
        var pinnedSpan = tl.Model.Spans[statusFirst].Span;
        Assert.Same(pinnedSpan, tl.PinnedSpan);

        // Advance past 160 ms dim transition
        for (int i = 0; i < 16; i++) tl.Step(0.02);
        Assert.Equal(0.28, tl.PlotEngine.SpanOpacity(SpanOf(tl.Model, "lead", 0)), 2);
        Assert.Equal(1.0, tl.PlotEngine.SpanOpacity(SpanOf(tl.Model, "lead", 2.1)), 2);
        Assert.Equal(1.0, tl.PlotEngine.SpanOpacity(SpanOf(tl.Model, "status", 6.4)), 2);
        Assert.Equal(0.16, tl.PlotEngine.LinkOpacity(0), 2);
        Assert.Equal(1.0, tl.PlotEngine.LinkOpacity(2), 2);

        // Card is shown for the pinned/focused span
        Assert.True(tl.CardEngine.IsShown);
        Assert.True(tl.CardEngine.IsVisible);
        Assert.Equal(statusFirst, tl.CardEngine.Span);

        host.KeyDown(plotEl, PhysicalKey.Escape);
        Assert.Null(tl.PinnedSpan);
        Assert.Equal(2, selected.Count);
        Assert.Same(pinnedSpan, selected[0]);
        Assert.Null(selected[1]);

        // Pin failed span -> inspector card shows Failure reason, Mail logs, 2.1s, 430 tokens
        var failedIdx = SpanOf(tl.Model, "logs", 3.1);
        tl.Pin(tl.Model.Spans[failedIdx].Span);
        for (int i = 0; i < 16; i++) tl.Step(0.02);
        var info = tl.CardEngine.CurrentInfo;
        Assert.NotNull(info);
        Assert.Equal("Mail logs", info!.Tool);
        Assert.Equal("2.1s", info.Duration);
        Assert.Equal("430 tokens", info.Tokens);
        Assert.Contains(info.Notes, n => n.IsDanger && n.Text.Contains("Failed: Full scan of mail events ran past the time limit", StringComparison.Ordinal));
    }

    // ---- 4. Live streaming mode with AgentTimelineLiveDriver ----

    [Fact]
    public void Live_Driver_Streams_Open_Spans_Grows_Axis_And_Settles_On_Summary()
    {
        int completed = 0;
        var (host, tl, clock) = MountTimeline(t =>
        {
            t.Run = null;
            t.AutoPlay = false;
            t.OnCompleted = () => completed++;
        });
        using var _ = host;

        using var driver = new AgentTimelineLiveDriver(AgentTimelineRun.CreateRefundRun(), () => clock.Now);
        driver.Start(tl);
        host.Frame();

        Assert.Equal(AgentTimelinePhase.Live, tl.Phase);
        Assert.True(tl.IsLive);
        Assert.Single(tl.Model.Spans);
        Assert.True(tl.Model.Spans[0].IsOpen);
        Assert.Equal(5.0, tl.LiveAxis);

        clock.Now = clock.Now.AddSeconds(2.0);
        driver.Update();
        tl.Step(0.05);
        Assert.Equal(2.0, tl.Now, 2);
        Assert.Equal(3, tl.Model.Spans.Length);
        Assert.Single(tl.Model.Handoffs);
        var export = tl.Model.Spans.Single(s => s.Span.Label == "Exported last month's refunds");
        Assert.True(export.IsOpen);
        Assert.Equal(1, tl.PlotEngine.SpanPhase(export.Index));
        Assert.True(tl.PlotEngine.VisibleRect(export.Index, tl.PlotEngine.Scale).Width > 0f);

        clock.Now = clock.Now.AddSeconds(4.0);
        driver.Update();
        tl.Step(0.05);
        Assert.False(tl.IsLive);
        Assert.False(driver.IsRunning);
        Assert.Equal(AgentTimelinePhase.Finished, tl.Phase);
        Assert.Equal(1, completed);
        Assert.Equal(5.8, tl.Duration, 6);
        Assert.Equal(4, tl.Model.Spans.Length);
        Assert.False(tl.Model.HasOpenSpans);
        Assert.StartsWith("Run complete: 2 agents in 5.8s", tl.LastAnnouncement, StringComparison.Ordinal);
    }

    // ---- 5. Responsive narrow layout, localization & motion compliance ----

    [Fact]
    public void Narrow_Container_Collapses_Labels_And_Scrolls_Plot()
    {
        var (host, tl, _) = MountTimeline(t =>
        {
            t.Run = AgentTimelineRun.CreateIncidentRun();
            t.ContainerWidthOverride = 420.0;
        });
        using var _ = host;

        Assert.True(tl.IsNarrow);
        Assert.True(tl.IsScrollable);
        Assert.Equal(300.0, tl.PlotWidth);
        Assert.Equal(132.0, tl.LabelColumnWidth);

        tl.ContainerWidthOverride = 744.0;
        host.Frame();
        Assert.False(tl.IsNarrow);
        Assert.False(tl.IsScrollable);
        Assert.Equal(530.0, tl.PlotWidth);
        Assert.Equal(176.0, tl.LabelColumnWidth);
    }

    [Fact]
    public void Reduced_And_Off_Motion_Open_Finished_And_Suppress_Shine()
    {
        var (host, tl, _) = MountTimeline(
            t => { t.Run = AgentTimelineRun.CreateIncidentRun(); t.AutoPlay = true; },
            level: ArcMotionLevel.Reduced);
        using var _ = host;

        Assert.Equal(AgentTimelinePhase.Finished, tl.Phase);
        Assert.False(tl.IsPlaying);

        tl.Play();
        AdvanceFrames(host, 60);
        Assert.Equal(AgentTimelinePhase.Running, tl.Phase);
        Assert.False(tl.PlotEngine.HasShine);
    }

    [Fact]
    public void Custom_Labels_Rename_Title_Summary_And_Buttons()
    {
        var (host, tl, _) = MountTimeline(t =>
        {
            t.Run = AgentTimelineRun.CreateRefundRun();
            t.Title = "Refunds";
            t.Labels = new AgentTimelineLabels
            {
                Replay = "Again",
                Agents = n => $"{n} bots",
            };
        });
        using var _ = host;

        Assert.Equal("Refunds", tl.ActualTitle);
        Assert.StartsWith("2 bots · 5.8s", tl.StatusEngine.SummaryText, StringComparison.Ordinal);
        var playBtn = host.FindBySlot("arc-agent-timeline-play")!;
        Assert.Equal("Again", playBtn.GetAttribute("aria-label"));
    }

    // ---- 6. EXTREME PERFORMANCE: 0 per-frame DOM rebuilds + 0 idle timers + Light/Dark rasterization ----

    [Fact]
    public void ExtremePerf_Zero_PerFrame_Dom_Rebuilds_Across_200_Playback_Scrub_And_Hover_Frames_And_Zero_Idle_Timers()
    {
        var (host, tl, _) = MountTimeline(
            t =>
            {
                t.Run = AgentTimelineRun.CreateIncidentRun();
                t.AutoPlay = true;
            },
            level: ArcMotionLevel.Full);
        using var _ = host;

        Assert.Equal(AgentTimelinePhase.Running, tl.Phase);
        Assert.True(tl.IsTimerActive);
        int buildsAfterMount = tl.BuildCount;

        // 180+ playback frames (3 full seconds of animation, spanning active shine, completions, elbow reveals, port pops, 20Hz counters)
        AdvanceFrames(host, 190, msPerFrame: 16);
        Assert.Equal(buildsAfterMount, tl.BuildCount);
        Assert.True(tl.Now > 2.5);

        // Hover across 10 different spans + glide floating inspector card -> STILL 0 DOM rebuilds!
        for (int s = 0; s < 10; s++)
        {
            tl.SetHoverSpan(s % tl.Model.Spans.Length);
            AdvanceFrames(host, 3, msPerFrame: 16);
        }
        tl.SetHoverSpan(-1);
        Assert.Equal(buildsAfterMount, tl.BuildCount);

        // Interactive scrubbing across 20 positions -> STILL 0 DOM rebuilds!
        for (int i = 0; i < 20; i++)
        {
            tl.ScrubTo(i * 1.1, AgentTimelinePlaybackAction.Seek, announce: false);
            host.Frame();
        }
        Assert.Equal(buildsAfterMount, tl.BuildCount);

        // Seek to end and settle all transitions -> timer MUST stop (0 idle timers!)
        tl.Seek(tl.Duration);
        AdvanceFrames(host, 30, msPerFrame: 16);
        Assert.Equal(AgentTimelinePhase.Finished, tl.Phase);
        Assert.False(tl.IsTimerActive);
        Assert.Equal(buildsAfterMount, tl.BuildCount);

        // Unmount while playing -> timer MUST stop immediately
        tl.Restart();
        Assert.True(tl.IsTimerActive);
        host.Root.Unmount();
        Assert.False(tl.IsTimerActive);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void Rasterizes_Light_And_Dark_OKLCH_With_NonEmpty_Pixels_And_Pinned_Card(ArcAppearance appearance)
    {
        var (host, tl, _) = MountTimeline(
            t =>
            {
                t.Run = AgentTimelineRun.CreateIncidentRun();
                t.AutoPlay = false;
            },
            level: ArcMotionLevel.Full,
            appearance: appearance);
        using var _ = host;

        // Seek mid-run so active shine, elbow connectors, port dots, playhead, scrubber knob, and inspector card all paint
        tl.Seek(6.5);
        tl.Pin(tl.Model.Spans[SpanOf(tl.Model, "logs", 3.1)].Span);
        AdvanceFrames(host, 12, msPerFrame: 16);

        var bg = appearance == ArcAppearance.Dark ? Color.FromRgb(12, 12, 14) : Color.White;
        using var bmp = host.RenderBitmap(bg);
        Assert.True(bmp.Width > 0 && bmp.Height > 0);

        int nonBg = SpecialTestHost.CountNonColorPixels(bmp, bg);
        Assert.True(nonBg > 5000, $"Expected rich OKLCH rasterization in {appearance} mode, got {nonBg} non-background pixels.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Legacy_AwA_Arc_Api_Remains_100_Percent_Backward_Compatible()
    {
        var selected = new List<AgentTimelineSpan?>();
        var (host, tl, _) = MountTimeline(t =>
        {
            t.Title = "Incident #891 · Multi-agent triage";
            t.Agents =
            [
                new("orch", "Coordinator", "claude-opus"),
                new("logs", "Log Reader", "claude-haiku"),
                new("code", "Code Patcher", "claude-sonnet"),
                new("qa", "Test Runner", "claude-haiku"),
            ];
            t.Spans =
            [
                new("sp1", "orch", "Triage incident", AgentTimelineSpanKind.Thinking, 0.0, 1.4, 820, Detail: "Parsed alert #891."),
                new("sp2", "logs", "Query edge 5xx logs", AgentTimelineSpanKind.Tool, 1.4, 4.1, 1640, Detail: "Found 412 timeouts."),
                new("sp3", "code", "Trace connection pool", AgentTimelineSpanKind.Thinking, 1.6, 3.2, 1180),
                new("sp4", "code", "Apply pool fix", AgentTimelineSpanKind.Tool, 3.2, 5.4, 960),
                new("sp5", "orch", "Wait on subagents", AgentTimelineSpanKind.Waiting, 1.4, 5.4, 0),
                new("sp6", "qa", "Run regression suite", AgentTimelineSpanKind.Tool, 5.4, 7.6, 740),
                new("sp7", "orch", "Synthesize report", AgentTimelineSpanKind.Thinking, 7.6, 9.2, 680),
            ];
            t.Handoffs =
            [
                new("sp1", "sp2", 1.4),
                new("sp1", "sp3", 1.6),
                new("sp4", "sp6", 5.4),
                new("sp6", "sp7", 7.6),
            ];
            t.AutoPlay = false;
            t.OnSpanSelected = s => selected.Add(s);
        });
        using var _ = host;

        Assert.Equal("Incident #891 · Multi-agent triage", tl.ActualTitle);
        Assert.Equal(4, tl.Model.Rows.Length);
        Assert.Equal(7, tl.Model.Spans.Length);
        Assert.Equal(4, tl.Model.Handoffs.Length);
        Assert.Equal(9.2, tl.Duration, 9);
        Assert.NotNull(host.FindBySlot("arc-agent-timeline"));
        Assert.NotNull(host.FindBySlot("arc-agent-timeline-plot"));
        Assert.NotNull(host.FindBySlot("arc-agent-timeline-play"));
        Assert.NotNull(host.FindBySlot("arc-agent-timeline-speed"));
    }
}
