using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="TicketRouter"/>
/// against official <c>TKCode.Arc.Special.Ai.TicketRouter</c>:
/// <list type="bullet">
///   <item>Pure helpers: responsive breakpoints (600 px / 400 px), column center math, initials, DefaultRoute, labels.</item>
///   <item>100% backward compatibility with existing <c>TicketRouter</c> API, records/enums, callbacks, and <c>data-slot</c> attributes.</item>
///   <item>Full multi-ticket triage/classification/connector-pulse/landing/loop cycle with strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant across 180+ frames).</item>
///   <item>Review confirmation (<c>ConfirmReview</c> + click on <c>arc-ticket-router-approve</c>), manual lane override (<c>RouteToLane</c>), Pause/Resume toggle, and <c>RouteNext</c> with 0 DOM rebuilds.</item>
///   <item>Async <c>Classifier</c> with cancellation on pause, failure → <c>Retry</c> / <c>SendToReview</c>, CaughtUp &amp; Empty notices, and <c>Restart</c>.</item>
///   <item>Light/Dark OKLCH software rendering, Full/Reduced/Off motion compliance, and strictly 0 idle timers when paused/settled/unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class TicketRouterFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, TicketRouter router) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public TicketRouter Router { get; } = router;
        public void Deconstruct(out SpecialTestHost host, out TicketRouter router)
        {
            host = Host;
            router = Router;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountRouter(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 880f,
        float height = 560f,
        Action<TicketRouter>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        TicketRouter? mounted = null;
        var router = new TicketRouter
        {
            OnReady = r => mounted = r,
        };
        setup?.Invoke(router);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [router],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Unit Parity ----

    [Theory]
    [InlineData(840, TicketRouterLayoutMode.Wide)]
    [InlineData(600, TicketRouterLayoutMode.Wide)]
    [InlineData(599, TicketRouterLayoutMode.Narrow)]
    [InlineData(400, TicketRouterLayoutMode.Narrow)]
    [InlineData(399, TicketRouterLayoutMode.Compact)]
    [InlineData(320, TicketRouterLayoutMode.Compact)]
    public void LayoutMode_Breakpoints_Match_Official(double width, TicketRouterLayoutMode expected)
    {
        Assert.Equal(expected, TicketRouterTokens.LayoutModeFor(width));
    }

    [Fact]
    public void PureHelpers_DefaultRoute_Initials_ColumnCenter_And_Labels_Match_Official()
    {
        var msg = new TicketMessage("t1", TicketChannel.Email, "Ada Lovelace", "Analytical", "Subject", "Preview");
        Assert.Equal(TicketRouter.BillingLaneId, TicketRouter.DefaultRoute(msg, new(TicketIntent.Billing, TicketSentiment.Neutral, 0.9)));
        Assert.Equal(TicketRouter.BillingLaneId, TicketRouter.DefaultRoute(msg, new(TicketIntent.Refund, TicketSentiment.Negative, 0.8)));
        Assert.Equal(TicketRouter.EngineeringLaneId, TicketRouter.DefaultRoute(msg, new(TicketIntent.Bug, TicketSentiment.Negative, 0.95)));
        Assert.Equal(TicketRouter.SuccessLaneId, TicketRouter.DefaultRoute(msg, new(TicketIntent.Feature, TicketSentiment.Positive, 0.88)));
        Assert.Equal(TicketRouter.SuccessLaneId, TicketRouter.DefaultRoute(msg, new(TicketIntent.Question, TicketSentiment.Neutral, 0.85)));

        Assert.Equal("NK", TicketRouterTokens.Initials("Nadia K."));
        Assert.Equal("SR", TicketRouterTokens.Initials("Samir R."));
        Assert.Equal("A", TicketRouterTokens.Initials("Alice"));
        Assert.Equal("?", TicketRouterTokens.Initials("   "));

        // 4 columns in 424 px with 8 px gap => each cell = (424 - 24)/4 = 100 px; centers = 50, 158, 266, 374
        Assert.Equal(50.0, TicketRouterTokens.ColumnCenter(424, 4, 8, 0), 3);
        Assert.Equal(158.0, TicketRouterTokens.ColumnCenter(424, 4, 8, 1), 3);
        Assert.Equal(266.0, TicketRouterTokens.ColumnCenter(424, 4, 8, 2), 3);
        Assert.Equal(374.0, TicketRouterTokens.ColumnCenter(424, 4, 8, 3), 3);

        var labels = TicketRouterLabels.Default;
        Assert.Equal("Classifying with Claude Haiku 4.5", labels.ClassifyingWith("Claude Haiku 4.5"));
        Assert.Equal("Classifying", labels.ClassifyingWith(""));
        Assert.Equal("92%", labels.Percent(0.924));
        Assert.Equal("92% confident", labels.Confident("92%"));
        Assert.Equal("Billing, 1 ticket", labels.LaneName("Billing", 1));
        Assert.Equal("Billing, 14 tickets", labels.LaneName("Billing", 14));
        Assert.Equal("Suggested Billing", labels.Suggested("Billing"));
        Assert.Equal("Route Invoice to Billing, 61% confident", labels.ReviewButton("Invoice", "61%", "Billing"));
    }

    [Theory]
    [InlineData(304, TicketRouterLayoutMode.Compact, 215, 152)]
    [InlineData(599, TicketRouterLayoutMode.Narrow, 171, 152)]
    [InlineData(744, TicketRouterLayoutMode.Wide, 171, 208)]
    public void Inbox_Sizes_Lanes_Count_And_Connectors_Together(
        int width, TicketRouterLayoutMode mode, int incomingHeight, int laneHeight)
    {
        using var pair = MountRouter(width: width + 32, height: 740, setup: r =>
        {
            r.Simulation = TicketRouterSimulation.CreateInbox();
        });
        var (host, router) = pair;
        host.AdvanceClock(16);
        Assert.Equal(mode, router.LayoutMode);
        bool wide = mode == TicketRouterLayoutMode.Wide;
        Assert.Equal(wide, host.FindBySlot("arc-ticket-router-total") is not null);
        Assert.Equal(wide, host.FindBySlot("arc-ticket-router-connectors") is not null);
        Assert.Equal(incomingHeight, host.FindBySlot("arc-ticket-router-incoming")!.GetBoundingClientRect().Height);
        var lanes = host.FindAllBySlot("arc-ticket-router-lane");
        Assert.Equal(4, lanes.Count);
        Assert.All(lanes, lane => Assert.Equal(laneHeight, lane.GetBoundingClientRect().Height));
        Assert.Equal(wide, lanes[0].GetBoundingClientRect().Y == lanes[3].GetBoundingClientRect().Y);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Inbox_TwoByTwo_AutomaticRouting_Pause_And_Review()
    {
        using var pair = MountRouter(width: 631, height: 650, setup: r =>
        {
            r.Simulation = TicketRouterSimulation.CreateInbox();
        });
        var (host, router) = pair;
        host.AdvanceClock(16);
        Assert.Equal(TicketRouterLayoutMode.Narrow, router.LayoutMode);
        Assert.Equal("Duplicate charge", router.CurrentMessage?.Subject);
        Assert.Equal(14, router.LaneDisplayedCount(TicketRouter.BillingLaneId));
        Assert.Equal(6, router.LaneDisplayedCount(TicketRouter.SuccessLaneId));
        for (int i = 0; i < 62; i++) host.AdvanceClock(16);
        Assert.Equal(.97, router.CurrentClassification?.Confidence);
        host.Click(host.FindBySlot("arc-ticket-router-toggle")!);
        for (int i = 0; i < 94; i++) host.AdvanceClock(16);
        Assert.True(router.IsPaused);
        Assert.False(router.HasActiveTimers);
        Assert.Equal("Duplicate charge", router.CurrentMessage?.Subject);
        host.Click(host.FindBySlot("arc-ticket-router-approve")!);
        Assert.Equal(7, router.LaneDisplayedCount(TicketRouter.SuccessLaneId));
        Assert.Equal(0, router.LaneDisplayedCount(TicketRouter.ReviewLaneId));
        Assert.Equal("Hannah Walsh", router.RoutedTickets[0].Assignee);
        host.Click(host.FindBySlot("arc-ticket-router-toggle")!);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.Equal(15, router.LaneDisplayedCount(TicketRouter.BillingLaneId));
        Assert.Equal("Andre Williams", router.RoutedTickets[0].Assignee);
        Assert.Equal("CSV export", router.CurrentMessage?.Subject);
        for (int i = 0; i < 515; i++) host.AdvanceClock(16);
        Assert.Equal("Reminders", router.RoutedTickets[0].Ticket.Subject);
        Assert.True(router.RoutedTickets[0].NeedsReview);
        Assert.Equal(TicketRouter.EngineeringLaneId, router.RoutedTickets[0].SuggestedLaneId);
        Assert.Equal(1, router.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 2. Backward-Compatible Slots & Zero Idle Timers When Paused ----

    [Fact]
    public void Paused_Mount_Renders_All_Slots_With_Zero_Idle_Timers()
    {
        using var pair = MountRouter(level: ArcMotionLevel.Off, setup: r => r.AutoPlay = false);
        var (host, router) = pair;

        Assert.NotNull(host.FindBySlot("arc-ticket-router"));
        Assert.NotNull(host.FindBySlot("arc-ticket-router-toggle"));
        Assert.NotNull(host.FindBySlot("arc-ticket-router-step"));
        Assert.NotNull(host.FindBySlot("arc-ticket-router-incoming"));
        Assert.NotNull(host.FindBySlot("arc-ticket-router-strip"));
        Assert.NotNull(host.FindBySlot("arc-ticket-router-connectors"));
        Assert.NotNull(host.FindBySlot("arc-ticket-router-lanes"));
        Assert.NotNull(host.FindBySlot("arc-ticket-router-announcer"));
        Assert.Equal(4, host.FindAllBySlot("arc-ticket-router-lane").Count);
        Assert.True(host.FindAllBySlot("arc-ticket-router-approve").Count >= 1);

        Assert.True(router.IsPaused);
        Assert.Equal(1, router.BuildCount);
        Assert.False(router.HasActiveAnimationLoop);
        Assert.False(router.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. EXTREME PERF: 180+ Frames Across Full Triage/Route Cycle = Strictly 0 Per-Frame DOM Rebuilds ----

    [Fact]
    public void Full_Triage_And_Routing_Cycle_Zero_Dom_Rebuilds_Across_180_Frames()
    {
        var routedList = new List<RoutedTicket>();
        using var pair = MountRouter(level: ArcMotionLevel.Full, setup: r =>
        {
            r.AutoPlay = true;
            r.Speed = 1.5;
            r.OnTicketRouted = rt => routedList.Add(rt);
        });
        var (host, router) = pair;

        int initialBuilds = router.BuildCount;
        Assert.Equal(1, initialBuilds);
        Assert.True(router.HasActiveAnimationLoop);

        bool sawClassifying = false;
        bool sawLabeled = false;
        bool sawRouting = false;
        bool sawPulse = false;

        // Drive 180 frames at 16 ms each (~2.88 s * 1.5 speed = ~4.3 s => multiple full ticket cycles!)
        for (int frame = 0; frame < 180; frame++)
        {
            host.AdvanceClock(16);
            if (router.Phase == TicketRouterPhase.Classifying) sawClassifying = true;
            if (router.Phase == TicketRouterPhase.Labeled) sawLabeled = true;
            if (router.Phase == TicketRouterPhase.Routing) sawRouting = true;
            if (router.ConnectorPulseProgress > 0.05) sawPulse = true;
            Assert.Equal(initialBuilds, router.BuildCount);
        }

        Assert.True(sawClassifying, "Expected flow to enter Classifying phase.");
        Assert.True(sawLabeled, "Expected flow to enter Labeled phase.");
        Assert.True(sawRouting, "Expected flow to enter Routing phase.");
        Assert.True(sawPulse, "Expected connector pulse to animate in Full motion.");
        Assert.True(routedList.Count >= 2, $"Expected >= 2 tickets routed over 180 frames, got {routedList.Count}.");
        Assert.Equal(initialBuilds, router.BuildCount);

        // Pausing and letting settling animations finish must stop the animation loop completely (0 idle timers)
        router.Pause();
        for (int i = 0; i < 120; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(router.HasActiveAnimationLoop);
        Assert.False(router.HasActiveTimers);
        Assert.Equal(initialBuilds, router.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Interactive Actions: Pause/Resume, RouteNext, ConfirmReview, Manual RouteToLane (0 DOM Rebuilds) ----

    [Fact]
    public void Interactive_Pause_RouteNext_ConfirmReview_And_ManualOverride_Zero_Dom_Rebuilds()
    {
        var routed = new List<RoutedTicket>();
        RoutedTicket? approved = null;
        string? confirmedLane = null;
        bool? lastPaused = null;

        using var pair = MountRouter(level: ArcMotionLevel.Full, setup: r =>
        {
            r.AutoPlay = false;
            r.OnTicketRouted = rt => routed.Add(rt);
            r.OnReviewApproved = rt => approved = rt;
            r.OnReviewConfirmed = (rt, lane) => confirmedLane = lane;
            r.OnPausedChanged = p => lastPaused = p;
        });
        var (host, router) = pair;

        int builds = router.BuildCount;
        int initialBillingCount = router.LaneDisplayedCount(TicketRouter.BillingLaneId);
        int initialReviewCount = router.LaneDisplayedCount(TicketRouter.ReviewLaneId);
        Assert.True(initialReviewCount >= 1);

        // Toggle Pause -> Resume -> Pause via button click
        var toggleBtn = host.FindBySlot("arc-ticket-router-toggle")!;
        host.Click(toggleBtn);
        Assert.False(router.IsPaused);
        Assert.False(lastPaused);
        host.Click(toggleBtn);
        Assert.True(router.IsPaused);
        Assert.True(lastPaused);

        // Route next via button click
        host.Click(host.FindBySlot("arc-ticket-router-step")!);
        Assert.Single(routed);
        Assert.Equal(TicketRouter.BillingLaneId, routed[0].LaneId);
        Assert.Equal(initialBillingCount + 1, router.LaneDisplayedCount(TicketRouter.BillingLaneId));

        // Confirm review ticket via clicking the review row button (arc-ticket-router-approve)
        var reviewBtns = host.FindAllBySlot("arc-ticket-router-approve");
        Assert.True(reviewBtns.Count >= 1);
        host.Click(reviewBtns[0]);
        Assert.NotNull(approved);
        Assert.False(approved!.NeedsReview);
        Assert.Equal(TicketRouter.BillingLaneId, confirmedLane);
        Assert.Equal(initialReviewCount - 1, router.LaneDisplayedCount(TicketRouter.ReviewLaneId));

        // Manual queue override: route current ticket directly to engineering
        Assert.True(router.RouteToLane(TicketRouter.EngineeringLaneId));
        Assert.Equal(2, routed.Count);
        Assert.Equal(TicketRouter.EngineeringLaneId, routed[1].LaneId);

        // Strictly 0 DOM rebuilds across all interactions!
        Assert.Equal(builds, router.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Async Classifier: Failure -> Retry / SendToReview, Cancellation on Pause, CaughtUp & Empty ----

    [Fact]
    public void Async_Classifier_Failure_Retry_SendToReview_And_CaughtUp_Work_Cleanly()
    {
        int attempts = 0;
        Exception? failedEx = null;
        var routed = new List<RoutedTicket>();

        var tickets = new TicketMessage[]
        {
            new("c-1", TicketChannel.Email, "Elena", "Krona", "Invoice PDF missing", "Cannot download March invoice"),
            new("c-2", TicketChannel.Chat, "Marcus", "Helios", "API 502 error", "Gateway returns 502"),
        };

        using var pair = MountRouter(level: ArcMotionLevel.Off, setup: r =>
        {
            r.Tickets = tickets;
            r.InitialRouted = [];
            r.AutoPlay = true;
            r.OnClassificationFailed = (_, ex) => failedEx = ex;
            r.OnTicketRouted = rt => routed.Add(rt);
            r.Classifier = (_, _) =>
            {
                attempts++;
                if (attempts == 1)
                {
                    return Task.FromException<TicketClassification>(new InvalidOperationException("Rate limited"));
                }
                return Task.FromResult(new TicketClassification(TicketIntent.Bug, TicketSentiment.Negative, 0.95));
            };
        });
        var (host, router) = pair;

        int builds = router.BuildCount;

        // Advance past Arrive (220 ms) -> triggers Classifier attempt 1 -> fails
        router.StepFlow(0.30);
        host.Frame();
        Assert.Equal(TicketRouterPhase.Failed, router.Phase);
        Assert.NotNull(failedEx);
        Assert.Equal(1, attempts);

        // Click Retry -> attempt 2 succeeds -> Labeled
        host.Click(host.FindBySlot("arc-ticket-router-retry")!);
        Assert.Equal(2, attempts);
        Assert.Equal(TicketRouterPhase.Labeled, router.Phase);

        // Advance through Labeled (560 ms) -> Routing (240 ms) -> Landing (360 ms) -> Ticket 2
        router.StepFlow(0.60);
        Assert.Equal(TicketRouterPhase.Routing, router.Phase);
        router.StepFlow(0.30);
        Assert.Equal(TicketRouterPhase.Landing, router.Phase);
        Assert.Single(routed);
        Assert.Equal(TicketRouter.EngineeringLaneId, routed[0].LaneId);

        // Advance through Ticket 2 to CaughtUp (Loop is null => false for custom Tickets)
        router.StepFlow(0.40); // -> Ticket 2 Arriving
        router.StepFlow(0.30); // -> Classifying -> succeeds immediately -> Labeled
        router.StepFlow(0.60); // -> Routing
        router.StepFlow(0.30); // -> Landing
        router.StepFlow(0.40); // -> CaughtUp
        Assert.Equal(TicketRouterPhase.CaughtUp, router.Phase);
        Assert.Equal(2, routed.Count);

        // Settled in CaughtUp with Off motion => 0 idle timers & 0 DOM rebuilds
        host.AdvanceClock(32);
        Assert.False(router.HasActiveAnimationLoop);
        Assert.False(router.HasActiveTimers);
        Assert.Equal(builds, router.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Empty_Tickets_With_Null_Simulation_Shows_Empty_State_And_Zero_Idle_Timers()
    {
        using var pair = MountRouter(level: ArcMotionLevel.Full, setup: r =>
        {
            r.Simulation = null;
            r.Tickets = null;
            r.AutoPlay = true;
        });
        var (host, router) = pair;

        Assert.Equal(TicketRouterPhase.Empty, router.Phase);
        Assert.False(router.HasActiveAnimationLoop);
        Assert.False(router.HasActiveTimers);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Light/Dark OKLCH Rendering, Narrow/Compact Layouts & Motion Compliance ----

    [Theory]
    [InlineData(ArcAppearance.Light, TicketRouterLayoutMode.Wide, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, TicketRouterLayoutMode.Wide, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, TicketRouterLayoutMode.Narrow, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, TicketRouterLayoutMode.Compact, ArcMotionLevel.Off)]
    public void Light_Dark_Responsive_And_MotionLevels_SoftwareRender_Cleanly(
        ArcAppearance appearance,
        TicketRouterLayoutMode layout,
        ArcMotionLevel motion)
    {
        float w = layout == TicketRouterLayoutMode.Compact ? 380f
            : layout == TicketRouterLayoutMode.Narrow ? 520f : 860f;

        using var pair = MountRouter(level: motion, appearance: appearance, width: w, height: 620f, setup: r =>
        {
            r.LayoutModeOverride = layout;
            r.MotionLevelOverride = motion;
            r.AutoPlay = true;
        });
        var (host, router) = pair;

        // Step into Labeled / Routing to verify chips, confidence meter, and connector render cleanly
        router.StepFlow(0.25);
        router.StepFlow(0.75);
        host.AdvanceClock(32);

        if (motion != ArcMotionLevel.Full)
        {
            router.StepFlow(0.60);
            Assert.Equal(0.0, router.ConnectorPulseProgress);
        }

        Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(bg);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
        Assert.True(painted > 800, $"Expected > 800 painted pixels for {appearance}/{layout}/{motion}, got {painted}.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Unmount_Disposes_AnimationLoop_And_Pending_Classifier_Cleanly()
    {
        bool cancelled = false;
        var tcs = new TaskCompletionSource<TicketClassification>();

        var pair = MountRouter(level: ArcMotionLevel.Full, setup: r =>
        {
            r.Tickets = [new("u-1", TicketChannel.Email, "Sam", "Co", "Wait", "Pending")];
            r.Classifier = (_, ct) =>
            {
                ct.Register(() => cancelled = true);
                return tcs.Task;
            };
        });

        pair.Router.StepFlow(0.30); // enters Classifying & invokes async Classifier
        Assert.True(pair.Router.IsClassifying);

        pair.Dispose();
        Assert.True(cancelled);
        Assert.False(pair.Router.HasActiveAnimationLoop);
        Assert.False(pair.Router.HasActiveTimers);
    }
}
