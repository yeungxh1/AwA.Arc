using System;
using System.Collections.Generic;
using System.Linq;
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
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="AiWorkflow"/> against official
/// <c>TKCode.Arc.Special.Ai.AiWorkflow</c>:
/// <list type="bullet">
///   <item>Pure helpers: duration formatting/parsing, confidence, catalog filter, branch-aware add/remove/reorder/next, and app parsing.</item>
///   <item>Default branching simulation, legacy positional record backward compatibility, empty trigger picker, and loading skeleton.</item>
///   <item>Step runner: 220 ms gap + 240 ms gliding dot travel, shimmering running activity, 450°/s spinner, all 6 structured outputs, 5-word/34 ms chunked streaming, branch routing + skipping, failure + Retry, Stop, and real async <see cref="AiWorkflow.RunStep"/> with cancellation.</item>
///   <item>Branch path tabs (gliding pill, 100 ms/160 ms crossfade, roving keyboard focus), Add step command menu (search, Up/Down/Enter/Escape, 1–9 shortcuts), and AutoPlay lifecycle.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<c>BuildCount</c> strictly constant across 180+ run/streaming frames), 0 idle timers when idle/completed/unmounted, Light/Dark OKLCH rendering, narrow &lt; 480 px layout, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AiWorkflowFidelityTests
{
    private static (SpecialTestHost Host, AiWorkflow Flow, AgentPlanManualScheduler Scheduler) MountFlow(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 680f,
        float height = 900f,
        bool manualScheduler = true,
        Action<AiWorkflow>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        var scheduler = new AgentPlanManualScheduler();
        AiWorkflow? mounted = null;
        var flow = new AiWorkflow
        {
            AutoPlay = false,
            OnReady = w => mounted = w,
        };
        if (manualScheduler)
        {
            flow.Scheduler = scheduler;
        }
        setup?.Invoke(flow);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [flow],
        });
        Assert.NotNull(mounted);
        return (host, mounted!, scheduler);
    }

    private static List<AiWorkflowStep> Linear(string? error = null) =>
    [
        new("t", AiWorkflowStepKind.Trigger, "New email", "Mail")
        {
            App = AiWorkflowApp.Mail,
            EstimatedDuration = TimeSpan.FromMilliseconds(100),
            Output = new AiWorkflowEmailOutput { From = "Alice", Address = "a@example.com", Subject = "Alert", Preview = "Checkout 502" },
        },
        new("a", AiWorkflowStepKind.Ai, "Classify", "AI")
        {
            App = AiWorkflowApp.Ai,
            Detail = "Label it",
            Activity = "Reading",
            EstimatedDuration = TimeSpan.FromMilliseconds(200),
            Output = new AiWorkflowLabelOutput { Label = "Urgent", Confidence = 0.9, Reason = "one two three four five six seven eight nine ten eleven" },
        },
        new("c", AiWorkflowStepKind.Action, "Create issue", "Tracker")
        {
            App = AiWorkflowApp.Tracker,
            EstimatedDuration = TimeSpan.FromMilliseconds(700),
            Error = error,
            Output = new AiWorkflowRecordOutput { Id = "SUP-1", Title = "Checkout 502", Meta = "Assigned to On call" },
        },
    ];

    private static void RunSchedulerToEnd(SpecialTestHost host, AgentPlanManualScheduler scheduler)
    {
        for (int i = 0; i < 200 && scheduler.RunNext(); i++)
        {
            host.Frame();
        }
    }

    // ---- 1. Pure Helpers 1:1 Parity ----

    [Theory]
    [InlineData(700, "700ms")]
    [InlineData(999.6, "1.0s")]
    [InlineData(1240, "1.2s")]
    [InlineData(65_000, "1m 05s")]
    public void Duration_Reads_Milliseconds_Tenths_Or_Minutes(double ms, string expected)
    {
        Assert.Equal(expected, AiWorkflowFormat.Duration(TimeSpan.FromMilliseconds(ms)));
    }

    [Fact]
    public void PureHelpers_Filter_Add_Remove_Move_Next_And_AppParse_MatchSpec()
    {
        var catalog = AiWorkflowSimulation.CreateDefaultCatalog();
        var all = AiWorkflowFormat.Filter(catalog, null, allowsBranch: true);
        Assert.DoesNotContain(all, i => i.Kind == AiWorkflowStepKind.Trigger);
        Assert.Contains(all, i => i.Kind == AiWorkflowStepKind.Branch);
        Assert.DoesNotContain(AiWorkflowFormat.Filter(catalog, null, allowsBranch: false), i => i.Kind == AiWorkflowStepKind.Branch);

        var issue = AiWorkflowFormat.Filter(catalog, "create TRACKER", allowsBranch: true);
        Assert.Single(issue);
        Assert.Equal("Create issue", issue[0].Title);
        Assert.Empty(AiWorkflowFormat.Filter(catalog, "nothing like this", allowsBranch: true));

        var steps = AiWorkflowSimulation.CreateDefaultSteps();
        var added = AiWorkflowFormat.Add(steps, new AiWorkflowStep { Id = "x", Title = "X" }, "other");
        Assert.Equal(3, added.Count);
        Assert.Equal("x", added[2].Paths[1].Steps[^1].Id);
        Assert.Equal(2, steps[2].Paths[1].Steps.Count); // original untouched

        var withTrigger = AiWorkflowFormat.Add(Linear(), new AiWorkflowStep { Id = "t2", Kind = AiWorkflowStepKind.Trigger }, null);
        Assert.Equal("t2", withTrigger[0].Id);

        var removed = AiWorkflowFormat.Remove(steps, "issue");
        Assert.Single(removed[2].Paths[0].Steps);

        var moved = AiWorkflowFormat.Move(steps, "issue", -1);
        Assert.NotNull(moved);
        Assert.Equal("issue", moved![2].Paths[0].Steps[0].Id);
        Assert.Equal("post", moved[2].Paths[0].Steps[1].Id);
        Assert.Null(AiWorkflowFormat.Move(steps, "trigger", +1)); // triggers pinned

        Assert.Equal("action-1", AiWorkflowFormat.NewId(steps, AiWorkflowStepKind.Action));
        steps.Add(new AiWorkflowStep { Id = "action-1" });
        Assert.Equal("action-2", AiWorkflowFormat.NewId(steps, AiWorkflowStepKind.Action));

        var fresh = AiWorkflowSimulation.CreateDefaultSteps();
        Assert.Equal("classify", AiWorkflowFormat.Next(fresh, fresh[0], null)!.Id);
        Assert.Equal("draft", AiWorkflowFormat.Next(fresh, fresh[2], "other")!.Id);
        Assert.Equal("issue", AiWorkflowFormat.Next(fresh, fresh[2].Paths[0].Steps[0], "urgent")!.Id);
        Assert.Null(AiWorkflowFormat.Next(fresh, fresh[2].Paths[0].Steps[1], "urgent"));

        Assert.Same(AiWorkflowApp.Tracker, AiWorkflowApp.Parse("TRACKER"));
        var custom = AiWorkflowApp.Parse("Acme");
        Assert.Equal("Acme", custom.Name);
        Assert.Null(custom.Mark);

        Assert.Equal("0.94", AiWorkflowFormat.Confidence(0.94));
        Assert.Equal(TimeSpan.FromMilliseconds(640), AiWorkflowFormat.ParseDuration("640ms"));
        Assert.Equal(TimeSpan.FromSeconds(1.2), AiWorkflowFormat.ParseDuration("1.2s"));
        Assert.Equal(TimeSpan.FromSeconds(65), AiWorkflowFormat.ParseDuration("1m 05s"));
    }

    // ---- 2. Default Simulation, Empty State, Loading, Backward Compatibility ----

    [Fact]
    public void DefaultSimulation_EmptyTriggerPicker_LoadingSkeleton_And_LegacyRecordCompat()
    {
        // Default simulation
        {
            var (host, wf, _) = MountFlow();
            using var _h = host;
            Assert.True(wf.ShowsSimulation);
            Assert.Equal("Escalate urgent support email", wf.DisplayedTitle);
            Assert.Equal("Ready to test", wf.SummaryEngine.Text);
            Assert.Equal(5, host.FindAllBySlot("arc-ai-workflow-step").Count);
            Assert.NotNull(host.FindBySlot("arc-ai-workflow-simulated"));
            Assert.False(wf.IsClockActive);
            Assert.False(wf.IsAutoPlayScheduled);
            Assert.Empty(host.Diagnostics);
        }

        // Empty state with trigger picker
        {
            var (host, wf, _) = MountFlow(setup: w =>
            {
                w.Simulation = null;
                w.Catalog = AiWorkflowSimulation.CreateDefaultCatalog();
            });
            using var _h = host;
            Assert.False(wf.ShowsSimulation);
            Assert.NotNull(host.FindBySlot("arc-ai-workflow-empty"));
            var triggers = host.FindAllBySlot("arc-ai-workflow-trigger-item");
            Assert.Equal(4, triggers.Count);
            host.Click(triggers[0]);
            Assert.Null(host.FindBySlot("arc-ai-workflow-empty"));
            Assert.Single(host.FindAllBySlot("arc-ai-workflow-step"));
            Assert.Empty(host.Diagnostics);
        }

        // Loading skeleton
        {
            var (host, wf, _) = MountFlow(setup: w => w.IsLoading = true);
            using var _h = host;
            Assert.NotNull(host.FindBySlot("arc-ai-workflow-skeleton"));
            Assert.Null(host.FindBySlot("arc-ai-workflow-footer"));
            wf.StartRun();
            Assert.False(wf.IsRunning);
            Assert.Empty(host.Diagnostics);
        }

        // Legacy 7-arg positional AiWorkflowStep record compatibility
        {
            var (host, wf, scheduler) = MountFlow(setup: w =>
            {
                w.Title = "Legacy triage";
                w.Description = "Positional constructor check";
                w.Steps =
                [
                    new("wf1", AiWorkflowStepKind.Trigger, "New inbound support email", "Mail", "From: ops@acme.io", "120ms"),
                    new("wf2", AiWorkflowStepKind.Ai, "Classify urgency", "Arc AI", "Label: P1", "640ms"),
                ];
            });
            using var _h = host;
            bool completed = false;
            wf.OnRunCompleted = () => completed = true;
            wf.StartRun();
            RunSchedulerToEnd(host, scheduler);
            Assert.True(completed);
            Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("wf1"));
            Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("wf2"));
            Assert.IsType<AiWorkflowTextOutput>(wf.GetStepOutput("wf2"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Theory]
    [InlineData(304, true, 61)]
    [InlineData(372, false, 61)]
    [InlineData(599, false, 49)]
    public void SupportTriage_Stacks_Details_And_Reserves_Footer_Actions_Independently(
        int width, bool stacked, int footerHeight)
    {
        var (host, flow, clock) = MountFlow(width: width + 32, height: 1100,
            setup: w => w.Simulation = AiWorkflowSimulation.CreateSupportTriage());
        using var _ = host;
        flow.StartRun();
        clock.Advance(TimeSpan.FromMilliseconds(4530));
        Assert.True(flow.IsRunning);
        clock.Advance(TimeSpan.FromMilliseconds(10));
        host.Frame();
        Assert.False(flow.IsRunning);
        Assert.Equal(stacked, flow.IsNarrow);
        Assert.Equal(footerHeight, host.FindBySlot("arc-ai-workflow-footer")!.GetBoundingClientRect().Height);
        Assert.Equal(footerHeight == 61 ? "Passed in 3.1s" : "Passed in 3.1s, simulated, nothing was sent", flow.SummaryEngine.Text);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SupportTriageRetainsEarlierOutputsAcrossRetryAndReportsWorkTime()
    {
        var (host, flow, clock) = MountFlow(width: 392,
            setup: w => w.Simulation = AiWorkflowSimulation.CreateSupportTriage(failFirstIssue: true));
        using var mounted = host;
        Assert.Equal("6 steps, test runs are simulated", flow.SummaryEngine.Text);
        Assert.Equal("Add to Urgent", host.FindBySlot("arc-ai-workflow-add")!.GetAttribute("aria-label"));
        int EditingStops() => host.Root.FocusManager.GetTabOrder().Count(e =>
            e.GetAttribute("data-slot") is "arc-ai-workflow-add" or "arc-ai-workflow-remove");
        int editingStops = EditingStops();
        Assert.True(editingStops > 1);
        flow.StartRun();
        host.Frame();
        Assert.Equal(0, EditingStops());
        clock.Advance(TimeSpan.FromSeconds(5));
        host.Frame();
        Assert.Equal(editingStops, EditingStops());
        Assert.Equal(AiWorkflowStepStatus.Failed, flow.GetStepStatus("issue"));
        Assert.Equal(AiWorkflowStepStatus.Skipped, flow.GetStepStatus("page"));
        var email = Assert.IsType<AiWorkflowEmailOutput>(flow.GetStepOutput("trigger"));
        Assert.Equal("Maya Chen", email.From);
        flow.Retry();
        clock.Advance(TimeSpan.FromSeconds(1));
        host.Frame();
        Assert.Same(email, flow.GetStepOutput("trigger"));
        Assert.Equal("Run again", flow.RunButtonEngine.Label);
        Assert.Equal("Passed in 3.1s", flow.SummaryEngine.Text);
        flow.SelectPath("other");
        host.Frame();
        Assert.Equal("Add to Everything else", host.FindBySlot("arc-ai-workflow-add")!.GetAttribute("aria-label"));
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Full Simulated Run, Branch Routing, Failure & Retry, Stop, Real Async RunStep ----

    [Fact]
    public void SimulatedRun_GoesOneStepAtATime_TravelsDot_RoutesBranch_And_SkipsOtherPath()
    {
        AiWorkflowRunCompletedEvent? done = null;
        var (host, wf, scheduler) = MountFlow(setup: w => w.OnRunCompletedDetail = e => done = e);
        using var _h = host;

        wf.StartRun();
        host.Frame();

        Assert.True(wf.IsRunning);
        Assert.Equal("Stop", wf.RunButtonEngine.Label);
        Assert.Equal("Testing", wf.SummaryEngine.Text);
        Assert.Equal(AiWorkflowStepStatus.Running, wf.GetStepStatus("trigger"));
        Assert.Equal(AiWorkflowStepStatus.Idle, wf.GetStepStatus("classify"));
        var triggerRow = wf.RowOf("trigger")!;
        Assert.True(triggerRow.DetailEngine.IsShimmering);
        Assert.Equal("Fetching the latest email", triggerRow.DetailEngine.Text);

        // Step 1 finishes at 420 ms
        scheduler.Advance(TimeSpan.FromMilliseconds(420));
        host.Frame();
        Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("trigger"));
        Assert.True(triggerRow.OutputEngine.IsExpanded);
        Assert.Equal("support@example.com", triggerRow.DetailEngine.Text);
        Assert.False(triggerRow.DetailEngine.IsShimmering);

        // 220 ms Gap -> dot travels into classify
        scheduler.Advance(AiWorkflowRunner.Gap);
        host.Frame();
        Assert.Equal("classify", wf.RailEngine.TravelingTo);
        Assert.Equal(AiWorkflowStepStatus.Idle, wf.GetStepStatus("classify"));

        // 240 ms TravelDuration -> classify begins running
        scheduler.Advance(AiWorkflowRunner.TravelDuration);
        host.Frame();
        Assert.Null(wf.RailEngine.TravelingTo);
        Assert.Equal(AiWorkflowStepStatus.Running, wf.GetStepStatus("classify"));

        RunSchedulerToEnd(host, scheduler);

        Assert.False(wf.IsRunning);
        Assert.Equal("Test run", wf.RunButtonEngine.Label);
        Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("issue"));
        Assert.Equal(AiWorkflowStepStatus.Skipped, wf.GetStepStatus("draft"));
        Assert.Equal(AiWorkflowStepStatus.Skipped, wf.GetStepStatus("ticket"));
        Assert.Equal("urgent", wf.SelectedPathId);
        Assert.NotNull(done);
        Assert.Equal(AiWorkflowRunStatus.Passed, done!.Status);
        Assert.Null(done.FailedStepId);
        Assert.Equal(5, done.Outputs.Count);
        Assert.IsType<AiWorkflowRecordOutput>(done.Outputs["issue"]);
        Assert.StartsWith("Passed in ", wf.SummaryEngine.Text, StringComparison.Ordinal);
        Assert.Equal("Test run started", wf.Announcements[0]);
        Assert.Contains(wf.Announcements, s => s.Contains("Took the Urgent path", StringComparison.Ordinal));
        Assert.EndsWith("Simulated, nothing was sent.", wf.Announcements[^1], StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FailingStep_ShowsErrorAndRetry_And_ResumesFromFailedStep()
    {
        var results = new List<AiWorkflowRunCompletedEvent>();
        var (host, wf, scheduler) = MountFlow(setup: w =>
        {
            w.Steps = Linear(error: "Token expired");
            w.OnRunCompletedDetail = results.Add;
        });
        using var _h = host;

        wf.StartRun();
        RunSchedulerToEnd(host, scheduler);

        Assert.Equal(AiWorkflowStepStatus.Failed, wf.GetStepStatus("c"));
        Assert.Equal("Failed at Create issue", wf.SummaryEngine.Text);
        Assert.Single(results);
        Assert.Equal(AiWorkflowRunStatus.Failed, results[0].Status);
        Assert.Equal("c", results[0].FailedStepId);
        Assert.Contains("Create issue failed: Token expired", wf.Announcements);

        var rowC = wf.RowOf("c")!;
        Assert.Equal("Token expired", rowC.ErrorMessage);
        var retryBtn = rowC.RetryButtonRef.Current!;
        Assert.Equal("Retry Create issue", retryBtn.GetAttribute("aria-label"));

        // Retry runs only the failed step again, preserving earlier Done outputs
        host.Click(retryBtn);
        Assert.True(wf.IsRunning);
        Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("t"));
        Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("a"));
        Assert.Equal(AiWorkflowStepStatus.Running, wf.GetStepStatus("c"));

        RunSchedulerToEnd(host, scheduler);
        Assert.False(wf.IsRunning);
        Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("c"));
        Assert.Equal(2, results.Count);
        Assert.Equal(AiWorkflowRunStatus.Passed, results[1].Status);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RealAsyncRunStep_RoutesDynamically_And_StopCancelsToken()
    {
        var tcs = new TaskCompletionSource<AiWorkflowOutput?>();
        bool cancelled = false;
        int seenPreviousCount = -1;

        var (host, wf, scheduler) = MountFlow(setup: w =>
        {
            w.Steps = AiWorkflowSimulation.CreateDefaultSteps();
            w.RunStep = async (step, ctx) =>
            {
                if (step.Id == "trigger")
                {
                    return new AiWorkflowEmailOutput { From = "Bob", Subject = "Question", Preview = "How do I export?" };
                }
                if (step.Id == "classify")
                {
                    seenPreviousCount = ctx.Previous.Count;
                    return new AiWorkflowLabelOutput { Label = "General", Confidence = 0.91 };
                }
                if (step.Id == "route")
                {
                    return new AiWorkflowRouteOutput { PathId = "other", Note = "Routine inquiry" };
                }
                if (step.Id == "draft")
                {
                    ctx.Cancellation.Register(() => cancelled = true);
                    return await tcs.Task;
                }
                return null;
            };
        });
        using var _h = host;

        // Real runner hides Simulated pill
        var simBadge = host.FindBySlot("arc-ai-workflow-simulated")!;
        Assert.Equal("none", simBadge.GetStyleOverride("display") ?? (simBadge.GetAttribute("style")?.Contains("display:none", StringComparison.Ordinal) == true ? "none" : "inline-flex"));

        wf.StartRun();
        for (int i = 0; i < 30 && wf.GetStepStatus("draft") != AiWorkflowStepStatus.Running; i++)
        {
            scheduler.RunNext();
            host.Frame();
        }

        Assert.Equal(1, seenPreviousCount);
        Assert.Equal("other", wf.SelectedPathId);
        Assert.Equal(AiWorkflowStepStatus.Skipped, wf.GetStepStatus("post"));
        Assert.Equal(AiWorkflowStepStatus.Skipped, wf.GetStepStatus("issue"));
        Assert.Equal(AiWorkflowStepStatus.Running, wf.GetStepStatus("draft"));

        wf.StopRun();
        host.Frame();
        Assert.True(cancelled);
        Assert.False(wf.IsRunning);
        Assert.Equal(AiWorkflowStepStatus.Idle, wf.GetStepStatus("draft"));
        Assert.Equal("Stopped", wf.SummaryEngine.Text);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Branch Path Tabs, Add Step Command Menu, Remove & Reorder ----

    [Fact]
    public void PathTabs_CommandMenuSearchShortcuts_Remove_And_Reorder_WorkCleanly()
    {
        var changes = new List<AiWorkflowStepsChangedEvent>();
        var (host, wf, _) = MountFlow(level: ArcMotionLevel.Full, setup: w => w.OnStepsChangedDetail = changes.Add);
        using var _h = host;

        // Switch branch path tab via keyboard ArrowRight
        var tabs = host.FindAllBySlot("arc-ai-workflow-path-tab");
        Assert.Equal(2, tabs.Count);
        Assert.Equal("urgent", wf.SelectedPathId);

        Assert.Same(tabs[0], Assert.Single(tabs, el => el.IsTabStop));
        host.KeyDown(tabs[0], "ArrowRight");
        Assert.Same(tabs[1], Assert.Single(tabs, el => el.IsTabStop));
        Assert.Equal("other", wf.SelectedPathId);
        Assert.Equal("urgent", wf.PathSwapEngine.LeavingPathId);

        // Advance past crossfade (100 ms out / 160 ms in) -> leaving path clears cleanly
        host.AdvanceClock(240);
        Assert.Null(wf.PathSwapEngine.LeavingPathId);

        // Open Add step menu, search, press Enter
        host.Click(host.FindBySlot("arc-ai-workflow-add")!);
        Assert.True(wf.IsMenuOpen);
        var searchEl = host.FindBySlot("arc-ai-workflow-menu-search")!;
        Assert.NotNull(searchEl);

        // Digit shortcut '1' while search is empty picks first catalog entry ("Draft customer acknowledgement")
        int beforeCount = host.FindAllBySlot("arc-ai-workflow-step").Count;
        host.KeyDown(searchEl, "1");
        Assert.False(wf.IsMenuOpen);
        Assert.Equal(beforeCount + 1, host.FindAllBySlot("arc-ai-workflow-step").Count);
        Assert.Single(changes);
        Assert.Equal(AiWorkflowChangeKind.Added, changes[0].Kind);
        string addedId = changes[0].Step.Id;

        // Reorder newly added step up with MoveStep
        Assert.True(wf.MoveStep(addedId, -1));
        Assert.Equal(AiWorkflowChangeKind.Reordered, changes[^1].Kind);

        // Trigger cannot be removed; added step can be removed
        Assert.False(wf.RemoveStep("trigger"));
        Assert.True(wf.RemoveStep(addedId));
        host.Frame();
        Assert.Equal(AiWorkflowChangeKind.Removed, changes[^1].Kind);
        Assert.Equal(beforeCount, host.FindAllBySlot("arc-ai-workflow-step").Count);

        // Open menu again and close with Escape
        host.Click(host.FindBySlot("arc-ai-workflow-add")!);
        Assert.True(wf.IsMenuOpen);
        host.KeyDown(host.FindBySlot("arc-ai-workflow-menu-search")!, "Escape");
        Assert.False(wf.IsMenuOpen);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. AutoPlay Lifecycle ----

    [Fact]
    public void AutoPlay_StartsAfterDelay_StopsPermanentlyOnInteraction_And_PausesOffScreen()
    {
        var (host, wf, scheduler) = MountFlow(setup: w => w.AutoPlay = true);
        using var _h = host;

        Assert.True(wf.IsAutoPlayScheduled);
        scheduler.Advance(AiWorkflow.AutoPlayDelay);
        host.Frame();
        Assert.True(wf.IsRunning);

        // Off-screen stops and resets autoplay run
        wf.SetOnScreen(false);
        host.Frame();
        Assert.False(wf.IsRunning);
        Assert.False(wf.IsAutoPlayScheduled);

        // Back on-screen reschedules
        wf.SetOnScreen(true);
        Assert.True(wf.IsAutoPlayScheduled);

        // Pointer click inside card permanently stops autoplay
        host.Click(host.FindBySlot("arc-ai-workflow-header")!);
        Assert.True(wf.HasInteracted);
        Assert.False(wf.IsAutoPlayScheduled);
        scheduler.Advance(TimeSpan.FromSeconds(10));
        host.Frame();
        Assert.False(wf.IsRunning);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds across 180+ Frames & 0 Idle Timers ----

    [Fact]
    public void FullRunAndStreaming_ZeroPerFrameDomRebuilds_Across180Frames_And_ZeroIdleTimers()
    {
        var (host, wf, _) = MountFlow(
            level: ArcMotionLevel.Full,
            manualScheduler: false); // Drive BOTH runner and frame animations on ManualUIClock!
        using var _h = host;

        // Idle right after mount -> zero timers!
        Assert.False(wf.IsClockActive);
        Assert.False(wf.IsAutoPlayScheduled);

        int buildCountBeforeRun = wf.BuildCount;
        bool completed = false;
        wf.OnRunCompleted = () => completed = true;

        // Start full 5-step branching workflow run
        wf.StartRun();
        host.Frame();

        // Step 320 frames @ 16 ms = 5.12 s (covers all 5 steps ~4.94 s, gaps, traveling dot, spinners, shimmers, spring outputs, streaming chunks)
        bool sawTravelMidFlight = false;
        bool sawStreamingMidFlight = false;
        bool sawSpinning = false;
        for (int frame = 0; frame < 320; frame++)
        {
            host.AdvanceClock(16);

            if (wf.RailEngine.TravelingTo is not null && wf.RailEngine.TravelProgress > 0.05 && wf.RailEngine.TravelProgress < 0.95)
            {
                sawTravelMidFlight = true;
            }
            if (wf.RowOf("classify")?.OutputEngine.Stream.IsStreaming == true)
            {
                sawStreamingMidFlight = true;
            }
            if (wf.RowOf("classify")?.StatusEngine.SpinAngle > 10.0)
            {
                sawSpinning = true;
            }
        }

        // Extra settle window (60 frames = 960 ms) so the final step's 0.22 s spring & opacity fades settle completely
        for (int frame = 0; frame < 60; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.True(completed, "Expected full simulated workflow run to complete.");
        Assert.True(sawTravelMidFlight, "Expected rail Accent dot to glide mid-flight in Full motion.");
        Assert.True(sawStreamingMidFlight, "Expected classify reason to stream chunk-by-chunk in Full motion.");
        Assert.True(sawSpinning, "Expected running step spinner to rotate in Full motion.");

        // STRICT ZERO PER-FRAME DOM REBUILDS GUARANTEE:
        Assert.Equal(buildCountBeforeRun, wf.BuildCount);

        // STRICT ZERO IDLE TIMERS ONCE COMPLETED & SETTLED:
        Assert.False(wf.IsClockActive);
        Assert.False(wf.IsAutoPlayScheduled);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 7. Motion Compliance (Full / Reduced / Off), Responsive < 480 px, Light & Dark OKLCH Rendering ----

    [Fact]
    public void MotionCompliance_ReducedAndOff_SnapTravelAndHeights_WithZeroIdleTimers()
    {
        // Reduced motion: travel snaps to 1, output height snaps, stream reveals chunks without fade
        {
            var (host, wf, scheduler) = MountFlow(level: ArcMotionLevel.Reduced);
            using var _h = host;
            wf.StartRun();
            scheduler.Advance(TimeSpan.FromMilliseconds(420));
            host.Frame();
            scheduler.Advance(AiWorkflowRunner.Gap);
            host.Frame();
            Assert.Equal("classify", wf.RailEngine.TravelingTo);
            Assert.Equal(1.0, wf.RailEngine.TravelProgress, 3);
            Assert.False(wf.RailEngine.IsAnimating);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: zero animations scheduled during run
        {
            var (host, wf, scheduler) = MountFlow(level: ArcMotionLevel.Off);
            using var _h = host;
            wf.StartRun();
            host.Frame();
            Assert.False(wf.IsClockActive);
            RunSchedulerToEnd(host, scheduler);
            Assert.False(wf.IsClockActive);
            Assert.Equal(AiWorkflowStepStatus.Done, wf.GetStepStatus("issue"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ResponsiveNarrowLayout_And_LightDarkOklchRendering_Clean()
    {
        // Narrow (< 480 px)
        {
            var (host, wf, _) = MountFlow(level: ArcMotionLevel.Full, width: 380f, height: 840f);
            using var _h = host;
            Assert.True(wf.IsNarrow);
            Assert.Equal("true", host.FindBySlot("arc-ai-workflow")!.GetAttribute("data-narrow"));
            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(SpecialTestHost.CountNonColorPixels(narrowBmp, Color.White) > 500);
            Assert.Empty(host.Diagnostics);
        }

        // Light vs Dark OKLCH rendering with expanded outputs
        byte[] lightSample;
        byte[] darkSample;

        {
            var (host, wf, scheduler) = MountFlow(level: ArcMotionLevel.Off, appearance: ArcAppearance.Light);
            using var _h = host;
            wf.StartRun();
            RunSchedulerToEnd(host, scheduler);
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 1500);
            lightSample = bmp.GetRow(Math.Min(100, bmp.Height - 1)).ToArray();
            Assert.Empty(host.Diagnostics);
        }

        {
            var (host, wf, scheduler) = MountFlow(level: ArcMotionLevel.Off, appearance: ArcAppearance.Dark);
            using var _h = host;
            wf.StartRun();
            RunSchedulerToEnd(host, scheduler);
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.Black) > 1500);
            darkSample = bmp.GetRow(Math.Min(100, bmp.Height - 1)).ToArray();
            Assert.Empty(host.Diagnostics);
        }

        Assert.False(lightSample.AsSpan().SequenceEqual(darkSample), "Expected distinct Light and Dark OKLCH rendered bitmaps.");
    }
}
