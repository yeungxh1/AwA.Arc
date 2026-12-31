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
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="AgentPlan"/> against official
/// <c>TKCode.Arc.Special.Ai.AgentPlan</c>:
/// <list type="bullet">
///   <item>Pure formatting, duration parsing, step math, rolling number splitting, and verb-to-icon mapping.</item>
///   <item>Event-driven <see cref="AgentPlanSimulation"/> exact measured beats, mid-run insertion, failure-once Retry/Skip, Pause/Resume remaining time, Keep planning, and Start over.</item>
///   <item>Draft editing (Add, Rename, Move via keyboard &amp; drag, Remove, empty trim on Approve), controlled mode, and chunked suggestion streaming.</item>
///   <item>Measured motion parity: 450°/s spinner, Reduced-motion breath pulse, 45 ms delayed 220 ms check draw, 1.8 s bell-band shimmer, rolling counts, spring progress hairline, 640 ms + 1175 ms wash, and spring activity collapse.</item>
///   <item>Responsive &lt; 420 px narrow layout, localization, Light/Dark OKLCH rendering, Full/Reduced/Off motion, 0 per-frame DOM rebuilds across 180+ frames, and 0 idle timers.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AgentPlanFidelityTests
{
    private sealed class FakeSimulationHost : IAgentPlanSimulationHost
    {
        private readonly List<AgentPlanStep> _steps = new();
        public IReadOnlyList<AgentPlanStep> Steps => _steps;
        public AgentPlanStatus Status { get; private set; } = AgentPlanStatus.Draft;
        public bool Busy { get; private set; }
        public bool CanKeep { get; private set; } = true;
        public List<AgentPlanStatus> History { get; } = new();
        public IAgentPlanScheduler Scheduler { get; }

        public FakeSimulationHost(IAgentPlanScheduler scheduler) => Scheduler = scheduler;

        public void ReplaceSteps(IReadOnlyList<AgentPlanStep> steps)
        {
            _steps.Clear();
            _steps.AddRange(steps);
        }

        public void UpdateStep(string stepId, Func<AgentPlanStep, AgentPlanStep> updater)
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                if (string.Equals(_steps[i].Id, stepId, StringComparison.Ordinal))
                {
                    _steps[i] = updater(_steps[i]);
                    return;
                }
            }
        }

        public void InsertStep(int index, AgentPlanStep step, bool streamSuggestion)
            => _steps.Insert(Math.Clamp(index, 0, _steps.Count), step);

        public void SetSimulatedStatus(AgentPlanStatus status)
        {
            Status = status;
            History.Add(status);
        }

        public void SetPlanning(bool busy, bool canKeepPlanning)
        {
            Busy = busy;
            CanKeep = canKeepPlanning;
        }
    }

    private static (SpecialTestHost Host, AgentPlan Plan) MountPlan(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 680f,
        float height = 840f,
        Action<AgentPlan>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        AgentPlan? mounted = null;
        var plan = new AgentPlan
        {
            OnReady = p => mounted = p,
        };
        setup?.Invoke(plan);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [plan],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    // ---- 1. Pure Formatting, Arithmetic & Activity Icons Parity ----

    [Theory]
    [InlineData(0, "0s")]
    [InlineData(21, "21s")]
    [InlineData(59.4, "59s")]
    [InlineData(60, "1m 00s")]
    [InlineData(63, "1m 03s")]
    [InlineData(71, "1m 11s")]
    [InlineData(241, "4m 01s")]
    [InlineData(305, "5m 05s")]
    public void Durations_Use_Seconds_Then_Minutes_And_Two_Digit_Seconds(double seconds, string expected)
    {
        Assert.Equal(expected, AgentPlanFormat.Duration(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void Rate_Limit_Draft_Inserts_Fallback_Waits_For_Tests_Then_Resets()
    {
        var clock = new AgentPlanManualScheduler();
        var sim = AgentPlanSimulation.CreateRateLimit();
        var host = new FakeSimulationHost(clock);
        sim.Attach(host);
        Assert.Equal(6, host.Steps.Count);
        sim.OnApproved();
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(7, host.Steps.Count);
        Assert.Equal("fallback", host.Steps[3].Id);
        Assert.Equal(AgentPlanStepState.Failed, host.Steps[5].State);
        Assert.Equal(0, clock.PendingCount);
        sim.OnStepAction(AgentPlanStepActionKind.Retry, host.Steps[5]);
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(AgentPlanStatus.Done, host.Status);
        sim.OnStartOver();
        Assert.Equal(6, host.Steps.Count);
        Assert.True(sim.CanKeepPlanning);
        Assert.Equal(0, clock.PendingCount);
    }

    [Fact]
    public void Format_Math_Total_Progress_Position_FailedIndex_And_Splitting()
    {
        var steps = new List<AgentPlanStep>
        {
            new("a", "A", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(21) },
            new("b", "B", State: AgentPlanStepState.Skipped) { Elapsed = TimeSpan.FromSeconds(99) },
            new("c", "C", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(48) },
            new("d", "D", State: AgentPlanStepState.Failed),
            new("e", "E"),
        };

        // Skipped excluded from Total, included in Finished/Progress
        Assert.Equal(TimeSpan.FromSeconds(69), AgentPlanFormat.Total(steps));
        Assert.Equal(3, AgentPlanFormat.Finished(steps));
        Assert.Equal(0.6, AgentPlanFormat.Progress(steps), 6);
        Assert.Equal(4, AgentPlanFormat.Position(steps));
        Assert.Equal(3, AgentPlanFormat.FailedIndex(steps));
        Assert.Equal(1, AgentPlanFormat.Position([]));

        // Position equals count when all finished
        var allDone = new List<AgentPlanStep>
        {
            new("a", "A", State: AgentPlanStepState.Done),
            new("b", "B", State: AgentPlanStepState.Skipped),
        };
        Assert.Equal(2, AgentPlanFormat.Position(allDone));

        // Legacy string duration parsing
        Assert.Equal(TimeSpan.FromSeconds(1.2), AgentPlanFormat.ParseDuration("1.2s"));
        Assert.Equal(TimeSpan.FromSeconds(67), AgentPlanFormat.ParseDuration("1m 07s"));
        Assert.Equal(TimeSpan.FromMilliseconds(450), AgentPlanFormat.ParseDuration("450ms"));

        // Number splitting for rolling counters
        var (before, number, after) = AgentPlanFormat.SplitOne("6 steps", 6);
        Assert.Equal(("", 6, " steps"), (before, number, after));

        var two = AgentPlanFormat.SplitTwo(AgentPlanLabels.Default.Position);
        Assert.NotNull(two);
        Assert.True(two!.Value.FirstComesFirst);
        Assert.Equal(["", " of ", ""], two.Value.Words);

        // Activity icons by leading verb
        Assert.Same(ArcIcons.FileText, AgentPlanActivityIcons.Get("Read 5 files"));
        Assert.Same(ArcIcons.Search, AgentPlanActivityIcons.Get("Searched schema"));
        Assert.Same(ArcIcons.Search, AgentPlanActivityIcons.Get("Found 31 fields"));
        Assert.Same(ArcIcons.FilePlus, AgentPlanActivityIcons.Get("Created index.ts"));
        Assert.Same(AgentPlanIcons.FilePen, AgentPlanActivityIcons.Get("Edited 3 files"));
        Assert.Same(AgentPlanIcons.SquareTerminal, AgentPlanActivityIcons.Get("Ran 14 tests"));
        Assert.Same(ArcIcons.Gauge, AgentPlanActivityIcons.Get("Measured 38 ms p99"));
        Assert.Same(AgentPlanActivityIcons.Fallback, AgentPlanActivityIcons.Get("Deployed canary"));
    }

    // ---- 2. Event-Driven Simulation Exact Measured Beats ----

    [Fact]
    public void Simulation_Plays_Exact_Measured_Beats_Insert_Failure_Retry_Skip_Pause_And_StartOver()
    {
        var clock = new AgentPlanManualScheduler();
        var sim = AgentPlanSimulation.CreateDefault(clock);
        var host = new FakeSimulationHost(clock);
        sim.Attach(host);

        Assert.Equal(6, host.Steps.Count);
        Assert.Equal(AgentPlanStatus.Draft, host.Status);
        Assert.True(sim.CanKeepPlanning);
        Assert.False(sim.IsWaiting);
        Assert.Equal(0, clock.PendingCount);

        // Approve starts step 0 after exact 280 ms
        sim.OnApproved();
        Assert.Equal(AgentPlanStatus.Running, host.Status);
        Assert.All(host.Steps, s => Assert.Equal(AgentPlanStepState.Pending, s.State));

        clock.Advance(Ms(279));
        Assert.Equal(AgentPlanStepState.Pending, host.Steps[0].State);
        clock.Advance(Ms(1));
        Assert.Equal(AgentPlanStepState.Active, host.Steps[0].State);

        // First line at 372 ms, next two at 540 ms, done at 470 ms, next step at 290 ms
        clock.Advance(Ms(371));
        Assert.Null(host.Steps[0].Activities);
        clock.Advance(Ms(1));
        Assert.Single(host.Steps[0].Activities!);
        clock.Advance(Ms(540));
        Assert.Equal(2, host.Steps[0].Activities!.Count);
        clock.Advance(Ms(540));
        Assert.Equal(3, host.Steps[0].Activities!.Count);
        clock.Advance(Ms(469));
        Assert.Equal(AgentPlanStepState.Active, host.Steps[0].State);
        clock.Advance(Ms(1));
        Assert.Equal(AgentPlanStepState.Done, host.Steps[0].State);
        Assert.Equal(TimeSpan.FromSeconds(23), host.Steps[0].Elapsed);

        // Pause preserves remaining timer duration
        clock.Advance(Ms(100));
        sim.OnPauseChanged(true);
        Assert.Equal(AgentPlanStatus.Paused, host.Status);
        Assert.Equal(Ms(190), sim.RemainingWhilePaused);
        Assert.Equal(0, clock.PendingCount);

        // Advancing while paused does nothing
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(AgentPlanStepState.Pending, host.Steps[1].State);

        // Resume continues on exact remaining 190 ms
        sim.OnPauseChanged(false);
        Assert.Equal(AgentPlanStatus.Running, host.Status);
        clock.Advance(Ms(189));
        Assert.Equal(AgentPlanStepState.Pending, host.Steps[1].State);
        clock.Advance(Ms(1));
        Assert.Equal(AgentPlanStepState.Active, host.Steps[1].State);

        // Run until mid-run agent insertion ("fallback" after "cache"'s 2nd line)
        while (host.Steps.Count == 6)
        {
            Assert.True(clock.RunNext());
        }
        Assert.Equal(7, host.Steps.Count);
        Assert.Equal("cache", host.Steps[2].Id);
        Assert.Equal("fallback", host.Steps[3].Id);
        Assert.Equal(AgentPlanNoteKind.AddedByAgent, host.Steps[3].NoteKind);

        // Run until first-attempt failure ("tests")
        while (host.Steps.All(s => s.State != AgentPlanStepState.Failed))
        {
            Assert.True(clock.RunNext());
        }
        var failed = host.Steps.Single(s => s.State == AgentPlanStepState.Failed);
        Assert.Equal("tests", failed.Id);
        Assert.NotNull(failed.Error);
        Assert.False(sim.IsWaiting);
        Assert.Equal(0, clock.PendingCount);

        // Retry appends retry activities and completes the entire run to Done
        sim.OnStepAction(AgentPlanStepActionKind.Retry, failed);
        while (host.Status != AgentPlanStatus.Done && clock.RunNext()) { }

        Assert.Equal(AgentPlanStatus.Done, host.Status);
        Assert.All(host.Steps, s => Assert.Equal(AgentPlanStepState.Done, s.State));
        Assert.False(sim.IsWaiting);
        Assert.Equal(0, clock.PendingCount);

        // Start over restores the original 6 draft steps
        sim.OnStartOver();
        Assert.Equal(AgentPlanStatus.Draft, host.Status);
        Assert.Equal(6, host.Steps.Count);
        Assert.True(sim.CanKeepPlanning);
    }

    // ---- 3. Draft Editing, Empty Plan, Controlled Mode & Keep Planning Streaming ----

    [Fact]
    public void Explicit_Null_Simulation_Shows_Empty_Draft_And_BackwardCompatible_Default_Approves()
    {
        {
            var (host, plan) = MountPlan(setup: p => p.Simulation = null);
            using (host)
            {
                Assert.Equal(AgentPlanStatus.Draft, plan.CurrentStatus);
                Assert.Empty(plan.CurrentSteps);
                Assert.NotNull(host.FindBySlot("arc-agent-plan-empty"));
                Assert.Equal("true", host.FindBySlot("arc-agent-plan")!.GetAttribute("data-empty"));
                Assert.NotNull(host.FindBySlot("arc-agent-plan-approve")!.GetAttribute("disabled"));
                Assert.Empty(host.Diagnostics);
            }
        }

        bool approved = false;
        {
            var (host, plan) = MountPlan(setup: p => p.OnApproved = _ => approved = true);
            using (host)
            {
                Assert.Equal(6, plan.CurrentSteps.Count);
                host.Click(host.FindBySlot("arc-agent-plan-approve")!);
                Assert.True(approved);
                Assert.Equal(AgentPlanStatus.Running, plan.CurrentStatus);
                Assert.Empty(host.Diagnostics);
            }
        }
    }

    [Fact]
    public void RateLimit_DraftMaintainsFocusAndCaretWhileEditingAndReordering()
    {
        var (host, plan) = MountPlan(width: 336, setup: p => p.Simulation = AgentPlanSimulation.CreateRateLimit());
        using var lifetime = host;
        var fields = host.FindAllBySlot("arc-agent-plan-title-input");
        Assert.Equal(6, fields.Count);
        host.Click(host.FindBySlot("arc-agent-plan-add")!);
        var added = host.FindAllBySlot("arc-agent-plan-title-input")[6];
        Assert.True(added.IsFocused);
        host.KeyDown(null, "Backspace");
        Assert.Equal(6, plan.CurrentSteps.Count);
        Assert.True(fields[5].IsFocused);
        InputElement field = Assert.IsAssignableFrom<InputElement>(fields[5]);
        field.SetSelectionRange(3, 3);
        host.KeyDown(null, "ArrowUp", KeyModifiers.Alt);
        Assert.Equal(3, field.SelectionStart);
        Assert.Same(field, host.FindAllBySlot("arc-agent-plan-title-input")[4]);
        Assert.True(field.IsFocused);
        string original = field.Value;
        float initial = field.GetBoundingClientRect().Height;
        field.SetSelectionRange(0, field.Value.Length);
        host.TypeText("Verify the public API and the response headers for every route before deploying the new rate limits");
        Assert.True(field.GetBoundingClientRect().Height > initial);
        host.KeyDown(null, "Escape");
        Assert.Equal(original, field.Value);
        Assert.Equal(original, plan.CurrentSteps[4].Title);
        Assert.Equal(initial, field.GetBoundingClientRect().Height);
        field.SetSelectionRange(0, original.Length);
        host.TypeText("Check the docs");
        host.KeyDown(null, "Enter");
        Assert.True(field.IsFocused);
        Assert.Equal("Check the docs", plan.CurrentSteps[4].Title);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RateLimit_RetryAndRestartRestoresVisibleEditorsAndCanRunAgain()
    {
        var (host, plan) = MountPlan(width: 336, height: 1300, setup: p => p.Simulation = AgentPlanSimulation.CreateRateLimit());
        using var lifetime = host;
        string[] titles = [.. plan.CurrentSteps.Select(step => step.Title)];
        host.AdvanceClock(160);
        var approve = host.FindBySlot("arc-agent-plan-approve")!;
        host.Click(approve);
        Assert.True(plan.CurrentStatus == AgentPlanStatus.Running, $"Plan not approved at {approve.GetBoundingClientRect()}");
        for (int i = 0; i < 48; i++) host.AdvanceClock(600);
        Assert.True(plan.CurrentSteps[5].State == AgentPlanStepState.Failed, string.Join(", ", plan.CurrentSteps.Select(step => $"{step.Id}: {step.State}")));
        var retry = host.FindAllBySlot("arc-agent-plan-retry").Single(el => el.GetBoundingClientRect().Height > 0);
        host.Click(retry);
        for (int i = 0; i < 16; i++) host.AdvanceClock(600);
        Assert.Equal(AgentPlanStatus.Completed, plan.CurrentStatus);
        host.Click(host.FindBySlot("arc-agent-plan-reset")!);
        Assert.Equal(AgentPlanStatus.Draft, plan.CurrentStatus);
        var editors = host.FindAllBySlot("arc-agent-plan-title-input");
        Assert.Equal(6, editors.Count);
        for (int i = 0; i < editors.Count; i++)
        {
            var editor = Assert.IsAssignableFrom<InputElement>(editors[i]);
            Assert.True(editor.GetBoundingClientRect().Width > 0);
            Assert.Equal(titles[i], editor.Value);
        }
        plan.RenameStep(plan.CurrentSteps[0].Id, "Review endpoints");
        Assert.Equal("Review endpoints", ((InputElement)editors[0]).Value);
        host.Click(host.FindBySlot("arc-agent-plan-approve")!);
        host.AdvanceClock(320);
        Assert.Equal(AgentPlanStepState.Running, plan.CurrentSteps[0].State);
        host.Click(host.FindBySlot("arc-agent-plan-pause")!);
        Assert.Equal(AgentPlanStatus.Paused, plan.CurrentStatus);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Draft_Editing_Add_Rename_Move_Remove_Approve_Trim_And_Suggestion_Streaming()
    {
        var changes = new List<AgentPlanChange>();
        IReadOnlyList<AgentPlanStep>? approvedSteps = null;

        var (host, plan) = MountPlan(
            level: ArcMotionLevel.Full,
            setup: p =>
            {
                p.Status = AgentPlanStatus.Draft;
                p.Goal = "Ship the report";
                p.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
                p.Steps =
                [
                    new("s1", "  First step  "),
                    new("s2", "Second step"),
                    new("s3", "   "),
                ];
                p.OnChanged = c => changes.Add(c);
                p.OnApproved = s => approvedSteps = s;
            });
        using var _host = host;

        // Add step
        host.Click(host.FindBySlot("arc-agent-plan-add")!);
        Assert.Equal(4, plan.CurrentSteps.Count);
        Assert.Equal(AgentPlanChangeKind.Add, changes[^1].Kind);

        // Rename step
        plan.RenameStep("s2", "Renamed second");
        Assert.Equal("Renamed second", plan.CurrentSteps[1].Title);
        Assert.Equal(AgentPlanChangeKind.Rename, changes[^1].Kind);

        // Move step up via grip ArrowUp
        var grips = host.FindAllBySlot("arc-agent-plan-grip");
        host.KeyDown(grips[1], "ArrowUp");
        Assert.Equal("s2", plan.CurrentSteps[0].Id);
        Assert.Equal(AgentPlanChangeKind.Move, changes[^1].Kind);

        // Stream a suggestion before the last step
        var suggested = new AgentPlanStep("sug1", "Highlight matched words in the result snippets with context");
        plan.StreamSuggestion(suggested);
        var sugRow = plan.GetRowState("sug1");
        Assert.NotNull(sugRow);
        Assert.True(sugRow!.IsStreaming);
        Assert.True(sugRow.TitleEngine.VisibleLength < suggested.Title.Length);

        // Advance streaming clock to completion
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(sugRow.IsStreaming);
        Assert.Contains(changes, c => c.Kind == AgentPlanChangeKind.SuggestionStreamed);

        // Remove the empty added step via button
        int beforeRemove = plan.CurrentSteps.Count;
        var removes = host.FindAllBySlot("arc-agent-plan-remove");
        host.Click(removes[^1]);
        Assert.Equal(beforeRemove - 1, plan.CurrentSteps.Count);
        Assert.Equal(AgentPlanChangeKind.Remove, changes[^1].Kind);

        // Approve trims titles and drops whitespace-only s3; controlled mode does NOT auto-change Status
        plan.Approve();
        Assert.NotNull(approvedSteps);
        Assert.DoesNotContain(approvedSteps!, s => s.Id == "s3");
        Assert.Equal("First step", approvedSteps!.Single(s => s.Id == "s1").Title);
        Assert.Equal(AgentPlanStatus.Draft, plan.CurrentStatus);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Measured Motion Parity (Spinner, Check Draw, Shimmer, Rolling Counts, Progress, Wash) ----

    [Fact]
    public void Motion_Parity_Spinner_450Deg_CheckDraw_Delay_Shimmer_Wash_And_Reduced_Off()
    {
        // Full motion: 450 deg/s spinner, 45ms delayed 220ms check draw, shimmer, wash hold+fade
        {
            var (host, plan) = MountPlan(
                level: ArcMotionLevel.Full,
                setup: p =>
                {
                    p.Status = AgentPlanStatus.Running;
                    p.Goal = "Goal";
                    p.Model = new AgentPlanModel("Model");
                    p.Steps =
                    [
                        new("s1", "Step 1", State: AgentPlanStepState.Running)
                        {
                            Activities = ["Read 3 files"],
                        },
                        new("s2", "Step 2", State: AgentPlanStepState.Pending),
                    ];
                });
            using (host)
            {
                var row1 = plan.GetRowState("s1")!;
                Assert.True(row1.GlyphEngine.IsSpinning(ArcMotionLevel.Full));
                Assert.True(row1.TitleEngine.IsShimmering);

                double startAngle = row1.GlyphEngine.Angle;
                plan.Advance(0.4); // 400ms * 450 deg/s = 180 deg
                double turned = (row1.GlyphEngine.Angle - startAngle + 360.0) % 360.0;
                Assert.InRange(turned, 175.0, 185.0);

                // Transition s1 to Done -> check waits 45ms then draws over 220ms; progress hairline springs monotonically
                plan.Steps =
                [
                    new("s1", "Step 1", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(3) },
                    new("extra", "Added step", State: AgentPlanStepState.Pending) { NoteKind = AgentPlanNoteKind.AddedByAgent },
                    new("s2", "Step 2", State: AgentPlanStepState.Running),
                ];

                Assert.Equal(AgentPlanGlyphKind.Done, row1.GlyphEngine.Kind);
                Assert.InRange(row1.GlyphEngine.CheckProgress, 0.0, 0.01);

                plan.Advance(0.030);
                Assert.True(row1.GlyphEngine.CheckProgress < 0.01, "Check should wait for 45ms delay.");

                plan.Advance(0.049); // 34 ms into the stroke
                Assert.InRange(row1.GlyphEngine.CheckProgress, 0.53, 0.61);
                plan.Advance(0.033); // 67 ms
                Assert.InRange(row1.GlyphEngine.CheckProgress, 0.84, 0.90);
                plan.Advance(0.140);
                Assert.True(row1.GlyphEngine.CheckProgress < 1.0);
                plan.Advance(0.068);
                Assert.Equal(1.0, row1.GlyphEngine.CheckProgress, 3);

                // Inserted row wash: holding at 500ms, mid-fade at 1000ms, gone at 2000ms
                var extraRow = plan.GetRowState("extra")!;
                Assert.True(extraRow.VisualEngine.WashAmount > 0.99, "Wash holds during 640ms hold window.");
                plan.Advance(0.600); // ~920ms total -> inside 1175ms fade
                Assert.InRange(extraRow.VisualEngine.WashAmount, 0.05, 0.98);
                plan.Advance(1.200); // > 1815ms -> completely faded
                Assert.True(extraRow.VisualEngine.WashAmount < 0.01);

                // Progress hairline settled cleanly at 1/3
                Assert.InRange(plan.HeaderEngine.DrawnProgressFraction, 0.32, 0.35);
                Assert.Empty(host.Diagnostics);
            }
        }

        // Reduced motion: arc pulses instead of spinning, check instant 1.0, no shimmer, no wash
        {
            var (host, plan) = MountPlan(
                level: ArcMotionLevel.Reduced,
                setup: p =>
                {
                    p.Status = AgentPlanStatus.Running;
                    p.Steps = [new("s1", "Step 1", State: AgentPlanStepState.Running)];
                });
            using (host)
            {
                var row1 = plan.GetRowState("s1")!;
                Assert.False(row1.GlyphEngine.IsSpinning(ArcMotionLevel.Reduced));
                Assert.True(row1.GlyphEngine.IsPulsing(ArcMotionLevel.Reduced));
                Assert.False(row1.TitleEngine.IsShimmering);

                plan.Steps =
                [
                    new("s1", "Step 1", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(5) },
                    new("extra", "Added", State: AgentPlanStepState.Pending) { NoteKind = AgentPlanNoteKind.AddedByAgent },
                ];
                Assert.Equal(1.0, row1.GlyphEngine.CheckProgress, 3);
                Assert.Equal(0.0, plan.GetRowState("extra")!.VisualEngine.WashAmount);
                Assert.Empty(host.Diagnostics);
            }
        }
    }

    // ---- 5. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds Across 180+ Frames & 0 Idle Timers ----

    [Fact]
    public void ExtremePerf_Zero_PerFrame_Dom_Rebuilds_Across_180_Running_Frames_And_Zero_Idle_Timers()
    {
        var (host, plan) = MountPlan(
            level: ArcMotionLevel.Full,
            setup: p =>
            {
                p.Status = AgentPlanStatus.Running;
                p.Goal = "Add full-text search to the help center";
                p.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
                p.Steps =
                [
                    new("s1", "Inventory article fields", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
                    new("s2", "Build search index", State: AgentPlanStepState.Running)
                    {
                        Activities = ["Read jobs/publish.ts", "Created search/build-index.ts"],
                    },
                    new("s3", "Cache index in object storage", State: AgentPlanStepState.Pending),
                ];
            });
        using var _host = host;

        Assert.True(plan.IsClockRunning, "Running plan with active spinner & shimmer should run the single UIClock loop.");
        int buildCountBefore = plan.BuildCount;

        // Tick 180+ frames (~3 seconds of spinner rotation, title shimmer sweep, progress spring, layout stability)
        for (int frame = 0; frame < 185; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildCountBefore, plan.BuildCount);

        // Also verify in-place step state/activity progression causes 0 DOM rebuilds!
        plan.Steps =
        [
            new("s1", "Inventory article fields", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
            new("s2", "Build search index", State: AgentPlanStepState.Done)
            {
                Elapsed = TimeSpan.FromSeconds(46),
                Activities = ["Read jobs/publish.ts", "Created search/build-index.ts", "Edited 3 files"],
            },
            new("s3", "Cache index in object storage", State: AgentPlanStepState.Running)
            {
                Activities = ["Read lib/storage.ts"],
            },
        ];

        for (int frame = 0; frame < 60; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildCountBefore, plan.BuildCount);

        // Transition to Done -> wait for summary stream + check draw + progress settle -> clock MUST stop (0 idle timers!)
        plan.Summary = "All steps finished.";
        plan.Steps =
        [
            new("s1", "Inventory article fields", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
            new("s2", "Build search index", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(46) },
            new("s3", "Cache index in object storage", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(35) },
        ];
        plan.Status = AgentPlanStatus.Completed;

        for (int frame = 0; frame < 120; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.False(plan.IsClockRunning, "Settled Completed plan MUST have 0 idle timers!");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Idle_Draft_And_Paused_And_Unmount_Hold_Zero_Timers()
    {
        var (host, plan) = MountPlan(level: ArcMotionLevel.Full);
        using var _host = host;
        Assert.Equal(AgentPlanStatus.Draft, plan.CurrentStatus);
        Assert.False(plan.IsClockRunning, "Idle Draft plan must hold 0 frame timers.");
        Assert.False(plan.ActiveSimulation!.IsWaiting, "Idle Draft simulation must hold 0 pending timers.");

        // Approve -> run -> pause -> settle -> 0 frame timers & 0 simulation timers
        plan.Approve();
        host.AdvanceClock(320);
        Assert.True(plan.IsClockRunning);

        plan.Pause();
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.False(plan.IsClockRunning, "Settled Paused plan must hold 0 frame timers.");
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Narrow Responsive Breakpoint, Localization & Light/Dark OKLCH Rasterization ----

    [Fact]
    public void Responsive_Narrow_Breakpoint_Switches_Without_Dom_Rebuilds()
    {
        var (host, plan) = MountPlan(width: 640f, height: 800f, level: ArcMotionLevel.Off);
        using var _host = host;
        Assert.False(plan.IsNarrow);
        int buildsWide = plan.BuildCount;

        host.Layout(360f, 800f);
        Assert.True(plan.IsNarrow);
        Assert.Equal("true", host.FindBySlot("arc-agent-plan")!.GetAttribute("data-narrow"));
        Assert.Equal(buildsWide, plan.BuildCount);

        host.Layout(640f, 800f);
        Assert.False(plan.IsNarrow);
        Assert.Equal("false", host.FindBySlot("arc-agent-plan")!.GetAttribute("data-narrow"));
        Assert.Equal(buildsWide, plan.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Light_And_Dark_Oklch_Themes_Rasterize_Distinct_Pixels_Across_All_States()
    {
        static int PaintSample(ArcAppearance appearance, AgentPlanStatus status)
        {
            var (host, plan) = MountPlan(
                level: ArcMotionLevel.Full,
                appearance: appearance,
                setup: p =>
                {
                    p.Status = status;
                    p.Goal = "Add full-text search to the help center";
                    p.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
                    p.Summary = "Search covers 31 fields with 14 passing tests.";
                    p.Steps =
                    [
                        new("s1", "Inventory article fields", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
                        new("s2", "Build search index", State: status == AgentPlanStatus.Completed ? AgentPlanStepState.Done : AgentPlanStepState.Running)
                        {
                            Elapsed = TimeSpan.FromSeconds(46),
                            Activities = ["Read jobs/publish.ts", "Edited 3 files"],
                        },
                        new("s3", "Write typo tests", State: status == AgentPlanStatus.Running ? AgentPlanStepState.Failed : AgentPlanStepState.Skipped)
                        {
                            Error = "3 of 14 tests failed",
                        },
                    ];
                });
            using var _host = host;

            host.AdvanceClock(240);
            Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
            using var bmp = host.RenderBitmap(clear);
            Assert.Empty(host.Diagnostics);
            return SpecialTestHost.CountNonColorPixels(bmp, clear);
        }

        Assert.True(PaintSample(ArcAppearance.Light, AgentPlanStatus.Draft) > 1000);
        Assert.True(PaintSample(ArcAppearance.Light, AgentPlanStatus.Running) > 1000);
        Assert.True(PaintSample(ArcAppearance.Dark, AgentPlanStatus.Running) > 1000);
        Assert.True(PaintSample(ArcAppearance.Dark, AgentPlanStatus.Completed) > 1000);
    }

    [Fact]
    public void Failed_Step_Hides_Pause_Fires_Retry_Skip_And_Custom_Labels_Localize_Announcements()
    {
        var actions = new List<AgentPlanStepAction>();
        var customLabels = new AgentPlanLabels
        {
            Heading = "计划",
            Approve = "批准执行",
            Retry = "重试",
            Skip = "跳过",
            AnnounceAdded = "已添加新步骤",
        };

        var (host, plan) = MountPlan(
            level: ArcMotionLevel.Off,
            setup: p =>
            {
                p.Status = AgentPlanStatus.Running;
                p.Labels = customLabels;
                p.Steps =
                [
                    new("s1", "Run suite", State: AgentPlanStepState.Failed)
                    {
                        Activities = ["Ran 14 tests"],
                        Error = "3 tests failed",
                    },
                    new("s2", "Publish docs", State: AgentPlanStepState.Pending),
                ];
                p.OnStepAction = a => actions.Add(a);
            });
        using var _host = host;

        // Pause button is hidden while a step is Failed
        var pauseEl = host.FindBySlot("arc-agent-plan-pause");
        Assert.NotNull(pauseEl);
        Assert.Contains("display:none", pauseEl!.GetAttribute("style") ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        // Retry & Skip click handlers fire OnStepAction cleanly
        host.Click(host.FindBySlot("arc-agent-plan-retry")!);
        host.Click(host.FindBySlot("arc-agent-plan-skip")!);
        Assert.Equal(2, actions.Count);
        Assert.Equal(AgentPlanStepActionKind.Retry, actions[0].Kind);
        Assert.Equal("s1", actions[0].Step.Id);
        Assert.Equal(AgentPlanStepActionKind.Skip, actions[1].Kind);
        Assert.Equal("s1", actions[1].Step.Id);

        // Custom labels localize Draft actions & announcements
        plan.Status = AgentPlanStatus.Draft;
        plan.AddStep();
        Assert.Contains("已添加新步骤", plan.Announcements);
        Assert.Empty(host.Diagnostics);
    }
}
