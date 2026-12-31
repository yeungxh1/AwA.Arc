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
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="AgentHandoff"/> against official
/// <c>TKCode.Arc.Special.Ai.AgentHandoff</c>:
/// <list type="bullet">
///   <item>Pure thread planner (<see cref="AgentHandoffPlanner"/>), timeline rail connectivity, labels, and exact travel-dot / typing-dot keyframe samplers.</item>
///   <item><see cref="AgentHandoffSimulation"/> 3–8 word chunked streaming, full Handoff loop, Reduced one-shot replay, Unavailable + Retry, RequestHuman, CancelTransfer, and Send.</item>
///   <item>100% backward compatibility (<see cref="AgentHandoffStage.Human"/>, <see cref="AgentHandoffSender.User"/>, <see cref="AgentHandoffSummaryField"/>, <c>arc-agent-handoff-transfer</c> click flow).</item>
///   <item>Controlled mode, collapsible summary drawer spring, composer send/trim/clear, keyboard thread scrolling &amp; pinning, and one-shot screen-reader announcements.</item>
///   <item>EXTREME PERFORMANCE: strictly 0 per-frame DOM rebuilds (<see cref="AgentHandoff.BuildCount"/> constant across 180+ frames of Transferring travel dot/beam + spinner, Thinking shimmer, Agent typing dots, 140 ms streaming chunk fades, summary drawer spring, and compact width switch) and 0 idle timers when settled or unmounted.</item>
///   <item>Light &amp; Dark OKLCH software rasterization across all 5 stages and Full / Reduced / Off motion compliance.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AgentHandoffFidelityTests
{
    private static readonly AgentHandoffScript s_testScript = new()
    {
        CustomerOpening = "Hi, the desk lamp I ordered arrived today and the shade is cracked.",
        AssistantAnswer = "Sorry about that. I found order 1042, the brass desk lamp delivered this morning, and I can send a new shade that usually arrives within three working days.",
        CustomerRequest = "I would rather get my money back. Can I talk to a person?",
        AssistantHandoff = "Of course. I will pass this to our support team with a summary, so you will not have to explain it again.",
        Summary = new AgentHandoffSummary("Lamp arrived with a cracked shade; wants a refund.", new AgentHandoffField("Order", "1042")),
        CustomerNote = "I have a photo of the shade if it helps.",
        Agent = new AgentHandoffAgent("Sam Lee", "Support specialist", "10:05"),
        AgentGreeting = "Hi, I am Sam. I have read the summary.",
        AgentResolution = "I have refunded the lamp in full; it shows on your card in a few days.",
        ResolutionNotice = "Refund sent.",
        CustomerThanks = "Thank you!",
        AgentClosing = "Glad to help. I will close this chat now.",
        AssistantCancelled = "No problem, I have cancelled the transfer.",
        AssistantReply = "Thanks, I can bring in a person whenever you like.",
        AgentReply = "Thanks, I have added that to your case.",
    };

    private static AgentHandoffMessage Customer(string text, string? id = null)
        => new(AgentHandoffSender.Customer, text, id: id);

    private static AgentHandoffMessage Assistant(string text, string? id = null, bool streaming = false)
        => new(AgentHandoffSender.Assistant, text, id: id, isStreaming: streaming);

    private static AgentHandoffMessage Person(string text, string? id = null)
        => new(AgentHandoffSender.Agent, text, id: id);

    private static void RunSim(AgentHandoffSimulation sim, double seconds, Func<bool>? until = null)
    {
        for (double t = 0.0; t < seconds; t += 1.0 / 60.0)
        {
            sim.Advance(1.0 / 60.0);
            if (until?.Invoke() == true) return;
        }
    }

    private static (SpecialTestHost Host, AgentHandoff Handoff) MountHandoff(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 680f,
        float height = 760f,
        Action<AgentHandoff>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        AgentHandoff? mounted = null;
        var handoff = new AgentHandoff
        {
            OnReady = h => mounted = h,
        };
        setup?.Invoke(handoff);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [handoff],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    // ---- 1. Pure Thread Planner, Labels & Exact Keyframe Samplers (1:1 TKCode.Arc) ----

    [Fact]
    public void Plan_Offers_Talk_To_A_Person_Only_Under_Last_Finished_Assistant_Answer()
    {
        var plan = new List<AgentHandoffPlannedRow>();

        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Assistant, [Customer("a"), Assistant("b")], [], AgentHandoffTyping.None, offersHuman: true);
        Assert.Equal("Step,Customer,Assistant,Talk", AgentHandoffPlanner.FormatKinds(plan));

        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Assistant, [Customer("a"), Assistant("b")], [], AgentHandoffTyping.None, offersHuman: false);
        Assert.Equal("Step,Customer,Assistant", AgentHandoffPlanner.FormatKinds(plan));

        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Assistant, [Customer("a"), Assistant("b", streaming: true)], [], AgentHandoffTyping.None, offersHuman: true);
        Assert.Equal("Step,Customer,Assistant", AgentHandoffPlanner.FormatKinds(plan));

        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Assistant, [Customer("a")], [], AgentHandoffTyping.Assistant, offersHuman: true);
        Assert.Equal("Step,Customer,Thinking", AgentHandoffPlanner.FormatKinds(plan));
    }

    [Fact]
    public void Plan_Puts_Card_Join_Step_Typing_And_Timeline_Lines_In_Exact_Order()
    {
        var plan = new List<AgentHandoffPlannedRow>();

        // Transferring: Card carries pending + travelling stretch
        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Transferring, [Customer("a"), Assistant("b")], [Customer("note")], AgentHandoffTyping.None, offersHuman: true);
        Assert.Equal("Step,Customer,Assistant,Card,Customer", AgentHandoffPlanner.FormatKinds(plan));
        Assert.False(plan[0].LineAbove);
        Assert.True(plan[0].LineBelow);
        Assert.True(plan[1].LineAbove && plan[1].LineBelow);
        var cardRow = plan.Single(r => r.Kind == AgentHandoffRowKind.Card);
        Assert.True(cardRow.LineAbove);
        Assert.False(cardRow.LineBelow);
        Assert.True(cardRow.IsPending);
        Assert.True(cardRow.IsTravelling);
        Assert.False(plan[^1].LineAbove);

        // Connected: Join sits before person's first message; card pending clears and connects downward
        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Connected, [Customer("a")], [Customer("note"), Person("hi"), Customer("thanks")], AgentHandoffTyping.Agent, offersHuman: true);
        Assert.Equal("Step,Customer,Card,Customer,Join,Agent,Customer,Dots", AgentHandoffPlanner.FormatKinds(plan));
        cardRow = plan.Single(r => r.Kind == AgentHandoffRowKind.Card);
        Assert.False(cardRow.IsPending);
        Assert.True(cardRow.LineBelow);

        // Connected with no messages yet still renders Join
        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Connected, [], [], AgentHandoffTyping.None, offersHuman: true);
        Assert.Equal("Step,Card,Join", AgentHandoffPlanner.FormatKinds(plan));

        // Resolved appends Resolved step
        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Resolved, [], [Person("done")], AgentHandoffTyping.None, offersHuman: true);
        Assert.Equal("Step,Card,Join,Agent,Resolved", AgentHandoffPlanner.FormatKinds(plan));

        // Unavailable with late assistant typing
        AgentHandoffPlanner.Plan(plan, AgentHandoffStage.Unavailable, [Assistant("b")], [Customer("hello?")], AgentHandoffTyping.Assistant, offersHuman: true);
        Assert.Equal("Step,Assistant,Card,Customer,Thinking", AgentHandoffPlanner.FormatKinds(plan));
    }

    [Fact]
    public void Default_Labels_And_Exact_TravelDot_And_TypingDots_Keyframes()
    {
        var labels = AgentHandoffLabels.Default;
        Assert.Equal("With Jordan", labels.With("Jordan"));
        Assert.Equal("Jordan is typing", labels.IsTyping("Jordan"));
        Assert.Equal("Message Jordan", labels.PlaceholderAgent("Jordan"));
        Assert.Equal("Typical reply 2 min", labels.TypicalReply("2 min"));
        Assert.Equal("Jordan Reyes joined", labels.Joined("Jordan Reyes"));
        var agent = new AgentHandoffAgent("Jordan Reyes");
        Assert.Equal("Jordan", agent.FirstName);
        Assert.Equal("JR", agent.Initials);

        // Travel dot exact keyframes
        var t0 = AgentHandoffMotion.SampleTravelDot(0.0);
        Assert.Equal(0.0, t0.Position, 9);
        Assert.Equal(0.0, t0.Opacity, 9);
        var tMid = AgentHandoffMotion.SampleTravelDot(AgentHandoffMotion.TravelSeconds * 0.5);
        Assert.Equal(0.5, tMid.Position, 9);
        Assert.Equal(1.0, tMid.Opacity, 9);

        // Typing dots exact keyframes
        Assert.Equal(0.35, AgentHandoffMotion.SampleTypingDot(0.0, 1).Opacity, 9);
        Assert.Equal(1.0, AgentHandoffMotion.SampleTypingDot(0.36, 0).Opacity, 9);
        Assert.Equal(2.0, AgentHandoffMotion.SampleTypingDot(0.36 + AgentHandoffMotion.DotsStagger, 1).Lift, 9);
    }

    // ---- 2. AgentHandoffSimulation 1:1 Parity ----

    [Fact]
    public void Simulation_Streams_3_To_8_Word_Chunks_Hands_Off_Connects_Resolves_And_Loops()
    {
        var sim = new AgentHandoffSimulation(AgentHandoffScenario.Handoff, reduced: false, s_testScript);
        sim.Start();

        RunSim(sim, 10.0, () => sim.Messages.Any(m => m.From == AgentHandoffSender.Assistant));
        var firstReply = sim.Messages.Last(m => m.From == AgentHandoffSender.Assistant);
        Assert.True(firstReply.IsStreaming);

        var chunkCounts = new List<int> { firstReply.Text.Split(' ').Length };
        while (sim.Messages.Last(m => m.From == AgentHandoffSender.Assistant).IsStreaming)
        {
            int before = sim.Messages.Last(m => m.From == AgentHandoffSender.Assistant).Text.Split(' ').Length;
            sim.Advance(AgentHandoffMotion.ChunkIntervalSeconds);
            var cur = sim.Messages.Last(m => m.From == AgentHandoffSender.Assistant);
            int added = cur.Text.Split(' ').Length - before;
            if (cur.IsStreaming)
            {
                chunkCounts.Add(added);
            }
        }
        Assert.All(chunkCounts, n => Assert.InRange(n, AgentHandoffMotion.ChunkMinWords, AgentHandoffMotion.ChunkMaxWords));
        Assert.Equal(s_testScript.AssistantAnswer, sim.Messages.Last(m => m.From == AgentHandoffSender.Assistant).Text);

        RunSim(sim, 30.0, () => sim.Stage == AgentHandoffStage.Transferring);
        Assert.Equal(AgentHandoffStage.Transferring, sim.Stage);
        Assert.NotNull(sim.Summary);
        Assert.NotEmpty(sim.Summary!.Fields);

        RunSim(sim, 30.0, () => sim.Stage == AgentHandoffStage.Connected);
        Assert.Equal("Sam Lee", sim.Agent!.Name);
        Assert.Contains(sim.AgentMessages, m => m.Text == s_testScript.CustomerNote);

        RunSim(sim, 30.0, () => sim.Typing == AgentHandoffTyping.Agent);
        Assert.Equal(AgentHandoffTyping.Agent, sim.Typing);

        RunSim(sim, 60.0, () => sim.Stage == AgentHandoffStage.Resolved);
        Assert.Equal(AgentHandoffStage.Resolved, sim.Stage);
        Assert.Equal(s_testScript.ResolutionNotice, sim.Notice);

        // Full motion loops back to Assistant
        RunSim(sim, 10.0, () => sim.Stage == AgentHandoffStage.Assistant);
        Assert.Equal(AgentHandoffStage.Assistant, sim.Stage);
        Assert.Empty(sim.AgentMessages);
    }

    [Fact]
    public void OrderSupport_ChangesSummaryOnEarlyRequest_AndRetriesWithTheFullOrder()
    {
        using var sim = AgentHandoffSimulation.CreateOrderSupport();
        sim.Start();
        RunSim(sim, 2.2);
        sim.RequestHuman();
        RunSim(sim, 2.7);
        Assert.Equal(AgentHandoffStage.Transferring, sim.Stage);
        Assert.Equal("Not decided yet", sim.Summary!.Fields[2].Value);
        sim.CancelTransfer();
        RunSim(sim, 1.8);
        Assert.Equal(AgentHandoffStage.Assistant, sim.Stage);
        Assert.Null(sim.Summary);
        Assert.Contains("still here", sim.Messages[^1].Text);
        sim.Scenario = AgentHandoffScenario.Unavailable;
        RunSim(sim, 9.8);
        Assert.Equal(AgentHandoffStage.Unavailable, sim.Stage);
        Assert.True(sim.IsWaiting);
        Assert.Equal("Full refund", sim.Summary!.Fields[2].Value);
        sim.Retry();
        RunSim(sim, 4.4);
        Assert.Equal(AgentHandoffStage.Connected, sim.Stage);
        Assert.Contains("$499", sim.AgentMessages[0].Text);
        RunSim(sim, 4);
        Assert.Equal(AgentHandoffStage.Resolved, sim.Stage);
        RunSim(sim, 4.4);
        Assert.Equal(AgentHandoffStage.Assistant, sim.Stage);
        Assert.Empty(sim.AgentMessages);
    }

    [Fact]
    public void OrderSupport_Unavailable_Summary_Collapses_And_Retry_Transfers()
    {
        using var sim = AgentHandoffSimulation.CreateOrderSupport(AgentHandoffScenario.Unavailable);
        var (host, _) = MountHandoff(setup: h => h.Simulation = sim);
        using (host)
        {
            RunSim(sim, 2.2);
            host.AdvanceClock(16);
            host.Click(host.FindBySlot("arc-agent-handoff-transfer")!);
            RunSim(sim, 10, () => sim.Stage == AgentHandoffStage.Unavailable);
            host.AdvanceClock(16);
            Assert.Equal(AgentHandoffStage.Unavailable, sim.Stage);
            var expanded = host.FindBySlot("arc-agent-handoff-summary")!.GetBoundingClientRect();
            var drawer = host.FindBySlot("arc-agent-handoff-summary-body")!.GetBoundingClientRect();
            Assert.True(drawer.Height > 0);
            host.Click(host.FindBySlot("arc-agent-handoff-summary-toggle")!);
            host.AdvanceClock(16);
            Assert.Equal(expanded.Height - drawer.Height, host.FindBySlot("arc-agent-handoff-summary")!.GetBoundingClientRect().Height);
            host.Click(host.FindBySlot("arc-agent-handoff-retry")!);
            Assert.Equal(AgentHandoffStage.Transferring, sim.Stage);
            RunSim(sim, 4.4);
            Assert.Equal(AgentHandoffStage.Connected, sim.Stage);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Reduced_And_Unavailable_Simulations_And_Interactive_Actions()
    {
        // Reduced plays replies whole and stops at Resolved
        var reduced = new AgentHandoffSimulation(AgentHandoffScenario.Handoff, reduced: true, s_testScript);
        reduced.Start();
        RunSim(reduced, 10.0, () => reduced.Messages.Any(m => m.From == AgentHandoffSender.Assistant));
        var wholeReply = reduced.Messages.Last(m => m.From == AgentHandoffSender.Assistant);
        Assert.False(wholeReply.IsStreaming);
        Assert.Equal(s_testScript.AssistantAnswer, wholeReply.Text);

        RunSim(reduced, 120.0, () => reduced.Stage == AgentHandoffStage.Resolved);
        RunSim(reduced, 20.0);
        Assert.Equal(AgentHandoffStage.Resolved, reduced.Stage);
        Assert.True(reduced.IsWaiting);

        // Unavailable waits for Retry
        var unavailable = new AgentHandoffSimulation(AgentHandoffScenario.Unavailable, reduced: true, s_testScript);
        unavailable.Start();
        RunSim(unavailable, 60.0, () => unavailable.Stage == AgentHandoffStage.Unavailable);
        RunSim(unavailable, 15.0);
        Assert.Equal(AgentHandoffStage.Unavailable, unavailable.Stage);
        Assert.True(unavailable.IsWaiting);

        unavailable.Retry();
        Assert.Equal(AgentHandoffStage.Transferring, unavailable.Stage);
        RunSim(unavailable, 10.0, () => unavailable.Stage == AgentHandoffStage.Connected);
        Assert.Equal(AgentHandoffStage.Connected, unavailable.Stage);

        // RequestHuman, Send, CancelTransfer
        var interactive = new AgentHandoffSimulation(AgentHandoffScenario.Handoff, reduced: true, s_testScript);
        interactive.Start();
        RunSim(interactive, 10.0, () => interactive.Messages.Any(m => m.From == AgentHandoffSender.Assistant));

        interactive.RequestHuman("Talk to a person");
        Assert.Equal("Talk to a person", interactive.Messages[^1].Text);
        RunSim(interactive, 10.0, () => interactive.Stage == AgentHandoffStage.Transferring);

        interactive.Send("  photos attached  ");
        Assert.Equal("photos attached", interactive.AgentMessages[^1].Text);

        interactive.CancelTransfer();
        Assert.Equal(AgentHandoffStage.Assistant, interactive.Stage);
        Assert.Null(interactive.Summary);
        Assert.Empty(interactive.AgentMessages);
        RunSim(interactive, 5.0, () => interactive.Messages[^1].Text == s_testScript.AssistantCancelled);
        Assert.Equal(s_testScript.AssistantCancelled, interactive.Messages[^1].Text);

        interactive.Send("   ");
        Assert.Equal(s_testScript.AssistantCancelled, interactive.Messages[^1].Text);
        interactive.Send("Where is my order?");
        RunSim(interactive, 5.0, () => interactive.Messages[^1].From == AgentHandoffSender.Assistant);
        Assert.Equal(s_testScript.AssistantReply, interactive.Messages[^1].Text);
    }

    // ---- 3. Backward Compatibility, Controlled Stages, Summary Toggle, Composer & Announcements ----

    [Fact]
    public void Legacy_Api_Compatibility_And_Default_Escalation_Flow_Work_Cleanly()
    {
        bool requested = false;
        var stageHistory = new List<AgentHandoffStage>();
        var (host, handoff) = MountHandoff(
            level: ArcMotionLevel.Full,
            setup: h =>
            {
                h.OnHumanRequested = () => requested = true;
                h.OnStageChanged = s => stageHistory.Add(s);
            });
        using var _host = host;

        // Legacy enum aliases compile & compare equal
        Assert.Equal(AgentHandoffStage.Human, AgentHandoffStage.Connected);
        Assert.Equal(AgentHandoffSender.User, AgentHandoffSender.Customer);
        Assert.Equal(AgentHandoffSender.Human, AgentHandoffSender.Agent);

        // Immediately clickable transfer button on default mount
        var transferBtn = host.FindBySlot("arc-agent-handoff-transfer");
        Assert.NotNull(transferBtn);
        host.Click(transferBtn!);
        Assert.True(requested);
        Assert.Equal(AgentHandoffStage.Transferring, handoff.DisplayedStage);

        // After 1400 ms delay, connects to human specialist
        host.AdvanceClock(1500);
        Assert.Equal(AgentHandoffStage.Human, handoff.DisplayedStage);
        Assert.Contains(AgentHandoffStage.Transferring, stageHistory);
        Assert.Contains(AgentHandoffStage.Connected, stageHistory);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Controlled_Stages_Status_Placeholders_Actions_And_Announcements()
    {
        bool cancelled = false;
        bool retried = false;
        string? sent = null;
        var (host, handoff) = MountHandoff(
            level: ArcMotionLevel.Off,
            setup: h =>
            {
                h.Stage = AgentHandoffStage.Assistant;
                h.Title = "Order NW-48213";
                h.Subtitle = "Northwind Home support";
                h.ReplyEstimate = "2 min";
                h.Summary = new AgentHandoffSummary("Desk arrived with a cracked leg.", new AgentHandoffField("Order", "NW-48213"));
                h.Agent = new AgentHandoffAgent("Jordan Reyes", "Support specialist", "14:05");
                h.Messages = [Customer("My desk arrived broken."), Assistant("Sorry about that.")];
                h.OnCancelTransfer = () => cancelled = true;
                h.OnRetry = () => retried = true;
                h.OnSend = txt => sent = txt;
            });
        using var _host = host;

        Assert.Equal("AI assistant", handoff.DisplayedStatus.Text);
        Assert.Equal("Ask a question", handoff.DisplayedPlaceholder);
        Assert.Empty(handoff.Announcements);

        handoff.Stage = AgentHandoffStage.Transferring;
        host.Frame();
        Assert.Equal((AgentHandoffStatusKind.Transferring, "Transferring"), handoff.DisplayedStatus);
        Assert.Equal("Add a note for the team", handoff.DisplayedPlaceholder);
        Assert.Equal("Transferring you to a person.", handoff.LastAnnouncement);
        host.Click(host.FindBySlot("arc-agent-handoff-cancel")!);
        Assert.True(cancelled);

        handoff.Stage = AgentHandoffStage.Connected;
        host.Frame();
        Assert.Equal("With Jordan", handoff.DisplayedStatus.Text);
        Assert.Equal("Message Jordan", handoff.DisplayedPlaceholder);
        Assert.Equal("Jordan Reyes joined the chat.", handoff.LastAnnouncement);

        handoff.Notice = "Refund issued.";
        Assert.Equal("Refund issued.", handoff.LastAnnouncement);
        int announceCount = handoff.Announcements.Count;
        handoff.Typing = AgentHandoffTyping.Agent;
        Assert.Equal(announceCount, handoff.Announcements.Count);

        handoff.Stage = AgentHandoffStage.Unavailable;
        host.Frame();
        Assert.Equal("No one available", handoff.DisplayedStatus.Text);
        Assert.Equal("Message the assistant", handoff.DisplayedPlaceholder);
        host.Click(host.FindBySlot("arc-agent-handoff-retry")!);
        Assert.True(retried);

        // Composer sends trimmed text & ignores whitespace
        var input = host.FindBySlot("arc-agent-handoff-input")!;
        host.Click(input);
        host.TypeText("   ");
        host.KeyDown(input, "Enter");
        Assert.Null(sent);

        host.TypeText("  Thanks Jordan  ");
        host.KeyDown(input, "Enter");
        Assert.Equal("Thanks Jordan", sent);

        // Summary = null hides summary toggle
        handoff.Summary = null;
        host.Frame();
        Assert.Null(host.FindBySlot("arc-agent-handoff-summary-toggle"));
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void Transferring_Typing_Streaming_And_SummaryDrawer_Cause_Zero_PerFrame_Dom_Rebuilds()
    {
        var streamingId = "stream-1";
        var (host, handoff) = MountHandoff(
            level: ArcMotionLevel.Full,
            setup: h =>
            {
                h.Stage = AgentHandoffStage.Transferring;
                h.ReplyEstimate = "2 min";
                h.Messages = [Customer("Need help"), Assistant("Passing you over now.")];
                h.Summary = new AgentHandoffSummary("Duplicate invoice charge.", new AgentHandoffField("Invoice", "#INV-4821"));
                h.Agent = new AgentHandoffAgent("Elena Park", "Billing Specialist", "10:16");
            });
        using var _host = host;

        Assert.True(handoff.IsClockRunning, "Transferring stage at Full motion must run frame clock for spinner & travel dot.");
        int buildsAfterMount = handoff.BuildCount;

        // 180 frames (~2.88 s) of Transferring: header spinner + pulse ring + card spinner + 1.6 s travel dot & beam
        for (int frame = 0; frame < 180; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterMount, handoff.BuildCount);

        // Toggle summary drawer open/close & spring-animate 60 frames -> 0 DOM rebuilds!
        handoff.ToggleSummary();
        Assert.False(handoff.IsSummaryExpanded);
        for (int frame = 0; frame < 60; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterMount, handoff.BuildCount);
        Assert.True(handoff.SummaryDrawerFactor < 0.05);

        handoff.ToggleSummary();
        Assert.True(handoff.IsSummaryExpanded);
        for (int frame = 0; frame < 60; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterMount, handoff.BuildCount);
        Assert.True(handoff.SummaryDrawerFactor > 0.95);

        // Switch to Connected + Agent typing dots -> 150 frames -> 0 per-frame DOM rebuilds!
        handoff.Stage = AgentHandoffStage.Connected;
        handoff.Typing = AgentHandoffTyping.Agent;
        host.Frame();
        int buildsTyping = handoff.BuildCount;
        Assert.True(handoff.IsClockRunning);
        for (int frame = 0; frame < 150; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsTyping, handoff.BuildCount);

        // Switch to Assistant + Thinking shimmer -> 150 frames -> 0 per-frame DOM rebuilds!
        handoff.Stage = AgentHandoffStage.Assistant;
        handoff.Typing = AgentHandoffTyping.Assistant;
        host.Frame();
        int buildsThinking = handoff.BuildCount;
        Assert.True(handoff.IsClockRunning);
        for (int frame = 0; frame < 150; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsThinking, handoff.BuildCount);

        // Per-chunk streaming fade across 12 consecutive chunk appends on the same message ID -> 0 DOM rebuilds!
        handoff.Typing = AgentHandoffTyping.None;
        var customerMsg = Customer("Help", id: "cust-1");
        handoff.Messages = [customerMsg, Assistant("Checking", id: streamingId, streaming: true)];
        host.Frame();
        int buildsStreaming = handoff.BuildCount;

        string accumulated = "Checking";
        string[] chunks = [" your", " invoice", " ledger", " now", " and", " confirming", " both", " duplicate", " card", " charges", " within", " minutes."];
        for (int i = 0; i < chunks.Length; i++)
        {
            accumulated += chunks[i];
            handoff.Messages = [customerMsg, Assistant(accumulated, id: streamingId, streaming: true)];
            var rt = handoff.GetRowRuntime("msg:" + streamingId);
            Assert.NotNull(rt?.StreamEngine);
            Assert.True(rt!.StreamEngine!.FadingCount > 0, "Full motion streaming chunk must fade in over 140 ms.");
            host.AdvanceClock(32);
        }
        Assert.Equal(buildsStreaming, handoff.BuildCount);

        // Wait for all 140 ms chunk fades to finish -> folds back into single whole pass & clock stops!
        for (int frame = 0; frame < 30; frame++)
        {
            host.AdvanceClock(16);
        }
        var finalRt = handoff.GetRowRuntime("msg:" + streamingId);
        Assert.True(finalRt!.StreamEngine!.DrawsWhole);
        Assert.Equal(0, finalRt.StreamEngine.FadingCount);
        Assert.Equal(buildsStreaming, handoff.BuildCount);
        Assert.False(handoff.IsClockRunning, "Settled streaming bubble with no active animations must hold 0 idle timers!");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Settled_States_Reduced_Off_And_Unmount_Hold_Zero_Idle_Timers()
    {
        // Settled Assistant (no typing, no simulation) -> 0 timers
        var (host, handoff) = MountHandoff(
            level: ArcMotionLevel.Full,
            setup: h =>
            {
                h.Stage = AgentHandoffStage.Assistant;
                h.Messages = [Customer("Hi"), Assistant("Hello!")];
            });
        Assert.False(handoff.IsClockRunning, "Idle Assistant stage must hold 0 timers.");

        // Settled Connected -> wait out header crossfade -> 0 timers
        handoff.Stage = AgentHandoffStage.Connected;
        host.Frame();
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.False(handoff.IsClockRunning, "Settled Connected stage must hold 0 timers.");

        // Settled Resolved -> wait out crossfade -> 0 timers
        handoff.Stage = AgentHandoffStage.Resolved;
        host.Frame();
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.False(handoff.IsClockRunning, "Settled Resolved stage must hold 0 timers.");

        // Settled Unavailable -> wait out crossfade -> 0 timers
        handoff.Stage = AgentHandoffStage.Unavailable;
        host.Frame();
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.False(handoff.IsClockRunning, "Settled Unavailable stage must hold 0 timers.");

        // Motion Off while Transferring -> 0 timers
        handoff.Stage = AgentHandoffStage.Transferring;
        handoff.MotionLevelOverride = ArcMotionLevel.Off;
        host.Frame();
        Assert.False(handoff.IsClockRunning, "MotionLevel.Off must hold 0 timers even while Transferring.");

        // Full motion Transferring -> unmount immediately stops clock
        handoff.MotionLevelOverride = ArcMotionLevel.Full;
        host.Frame();
        Assert.True(handoff.IsClockRunning);
        host.Dispose();
        Assert.False(handoff.IsClockRunning, "Unmounted AgentHandoff must hold 0 timers.");
    }

    // ---- 5. Responsive Compact Breakpoint, Reduced Motion Streaming & Light/Dark OKLCH Rasterization ----

    [Fact]
    public void Compact_Breakpoint_Switches_Below_400px_Without_Dom_Rebuilds()
    {
        var (host, handoff) = MountHandoff(width: 640f, height: 700f, level: ArcMotionLevel.Off);
        using var _host = host;

        Assert.False(handoff.IsCompact);
        Assert.Equal(0.80, handoff.BubbleFraction, 6);
        int buildsWide = handoff.BuildCount;

        host.Layout(360f, 700f);
        Assert.True(handoff.IsCompact);
        Assert.Equal(0.92, handoff.BubbleFraction, 6);
        Assert.Equal("true", host.FindBySlot("arc-agent-handoff")!.GetAttribute("data-compact"));
        Assert.Equal(buildsWide, handoff.BuildCount);

        host.Layout(640f, 700f);
        Assert.False(handoff.IsCompact);
        Assert.Equal(0.80, handoff.BubbleFraction, 6);
        Assert.Equal("false", host.FindBySlot("arc-agent-handoff")!.GetAttribute("data-compact"));
        Assert.Equal(buildsWide, handoff.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Reduced_Motion_Shows_Streamed_Chunks_Instantly_With_Zero_Fades()
    {
        var (host, handoff) = MountHandoff(
            level: ArcMotionLevel.Reduced,
            setup: h =>
            {
                h.Stage = AgentHandoffStage.Assistant;
                h.Messages = [Assistant("First", id: "r1", streaming: true)];
            });
        using var _host = host;

        handoff.Messages = [Assistant("First and more", id: "r1", streaming: true)];
        var rt = handoff.GetRowRuntime("msg:r1");
        Assert.NotNull(rt?.StreamEngine);
        Assert.Equal(0, rt!.StreamEngine!.FadingCount);
        Assert.Equal("First and more", rt.StreamEngine.Shown);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Light_And_Dark_Oklch_Themes_Rasterize_Distinct_Pixels_Across_All_Stages()
    {
        static Bitmap RenderStage(ArcAppearance appearance, AgentHandoffStage stage)
        {
            var (host, _) = MountHandoff(
                level: ArcMotionLevel.Full,
                appearance: appearance,
                setup: h =>
                {
                    h.Stage = stage;
                    h.Title = "Invoice #INV-4821";
                    h.Subtitle = "Northwind Labs billing";
                    h.ReplyEstimate = "2 min";
                    h.Messages = [Customer("Double charged $240."), Assistant("Let me pass you to our billing team.")];
                    h.AgentMessages = stage is AgentHandoffStage.Connected or AgentHandoffStage.Resolved
                        ? [Customer("Card ending in 4242."), Person("Hi! I've issued your $240 refund.")]
                        : [];
                    h.Typing = stage == AgentHandoffStage.Connected ? AgentHandoffTyping.Agent : AgentHandoffTyping.None;
                    h.Summary = new AgentHandoffSummary("Duplicate $240 charge.", new AgentHandoffField("Invoice", "#INV-4821"));
                    h.Agent = new AgentHandoffAgent("Elena Park", "Billing Specialist", "10:16");
                });
            using var _host = host;
            host.AdvanceClock(240);
            Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
            var bmp = host.RenderBitmap(clear);
            Assert.Empty(host.Diagnostics);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, clear) > 1500, $"Expected rich painted pixels for {appearance}/{stage}.");
            return bmp;
        }

        using var lightAssistant = RenderStage(ArcAppearance.Light, AgentHandoffStage.Assistant);
        using var lightTransferring = RenderStage(ArcAppearance.Light, AgentHandoffStage.Transferring);
        using var darkTransferring = RenderStage(ArcAppearance.Dark, AgentHandoffStage.Transferring);
        using var darkConnected = RenderStage(ArcAppearance.Dark, AgentHandoffStage.Connected);
        using var darkResolved = RenderStage(ArcAppearance.Dark, AgentHandoffStage.Resolved);
        using var lightUnavailable = RenderStage(ArcAppearance.Light, AgentHandoffStage.Unavailable);

        // Verify Light and Dark themes render distinctly
        int diff = CountDifferingPixels(lightTransferring, darkTransferring);
        Assert.True(diff > 1000, $"Expected Light vs Dark OKLCH themes to differ significantly, got {diff} pixels.");
    }

    [Fact]
    public void Mounted_Simulation_Plays_Announces_Stops_On_Stage_Override_And_Restarts_When_Cleared()
    {
        var sim = new AgentHandoffSimulation { Script = s_testScript };
        var (host, handoff) = MountHandoff(
            level: ArcMotionLevel.Reduced,
            setup: h => h.Simulation = sim);

        Assert.True(handoff.IsSimulated);
        Assert.Same(sim, handoff.PlayingSimulation);
        Assert.True(sim.IsPlaying);
        Assert.True(sim.IsReduced);
        Assert.Equal(AgentHandoffLabels.Default.SimulatedNotice, handoff.LastAnnouncement);
        Assert.True(handoff.IsClockRunning);

        // Advance simulation via UIClock -> customer opening appears
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Contains(sim.Messages, m => m.Text == s_testScript.CustomerOpening);

        // Explicit Stage overrides and stops simulation
        handoff.Stage = AgentHandoffStage.Assistant;
        host.Frame();
        Assert.False(handoff.IsSimulated);
        Assert.Null(handoff.PlayingSimulation);
        Assert.False(sim.IsPlaying);

        // Clearing Stage restarts simulation from top
        handoff.Stage = null;
        host.Frame();
        Assert.True(handoff.IsSimulated);
        Assert.Same(sim, handoff.PlayingSimulation);
        Assert.True(sim.IsPlaying);
        Assert.Empty(sim.Messages);

        // Unmounting stops simulation and clock
        host.Dispose();
        Assert.Null(handoff.PlayingSimulation);
        Assert.False(sim.IsPlaying);
        Assert.False(handoff.IsClockRunning);
    }

    private static int CountDifferingPixels(Bitmap a, Bitmap b)
    {
        int h = Math.Min(a.Height, b.Height);
        int diff = 0;
        for (int y = 0; y < h; y++)
        {
            var rowA = a.GetRow(y);
            var rowB = b.GetRow(y);
            int len = Math.Min(rowA.Length, rowB.Length);
            for (int i = 0; i + 3 < len; i += 4)
            {
                if (Math.Abs(rowA[i] - rowB[i]) > 4
                    || Math.Abs(rowA[i + 1] - rowB[i + 1]) > 4
                    || Math.Abs(rowA[i + 2] - rowB[i + 2]) > 4)
                {
                    diff++;
                }
            }
        }
        return diff;
    }
}
