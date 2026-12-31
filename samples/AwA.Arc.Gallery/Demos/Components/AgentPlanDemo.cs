using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AgentPlan"/>, overriding
/// <c>"agent-plan"</c> and its <c>special-ai-agents</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AgentPlanDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("agent-plan", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "AgentPlan",
            new SpecialDemoItem(
                "AgentPlan",
                "1:1 Arc interactive agent execution plan: inline editable draft with drag/keyboard reorder, Keep planning streaming suggestions, 6 live vector status glyphs, 1.8 s bell-band title shimmer, verb-icon activity lines, mid-run agent inserts with 8% Accent wash, Failure Retry/Skip, and rolling tabular counters.",
                static () => new AgentPlan { Simulation = AgentPlanSimulation.CreateRateLimit() }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AgentPlan",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Simulation",
                    Group: "Mode",
                    Choices:
                    [
                        new("Simulation", "Live simulation (Draft -> Run)"),
                        new("Running", "Running mid-flight"),
                        new("FailedStep", "Failed step (Retry / Skip)"),
                        new("Paused", "Paused run"),
                        new("Completed", "Done with summary"),
                        new("Empty", "Empty draft"),
                    ]),
                new PlaygroundKnob("CanKeepPlanning", PlaygroundKnobKind.Switch, true, Group: "Draft"),
                new PlaygroundKnob("IsPlanning", PlaygroundKnobKind.Switch, false, Group: "Draft"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, _) =>
            {
                string scenario = KnobString(values, "Scenario", "Simulation");
                bool canKeep = KnobBool(values, "CanKeepPlanning", true);
                bool isPlanning = KnobBool(values, "IsPlanning", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var plan = new AgentPlan
                {
                    Key = FormattableString.Invariant($"ap-pg-{scenario}-{canKeep}-{isPlanning}-{motion}"),
                    CanKeepPlanning = canKeep,
                    IsPlanning = isPlanning,
                    MotionLevelOverride = motion,
                };

                switch (scenario)
                {
                    case "Running":
                        plan.Status = AgentPlanStatus.Running;
                        plan.Goal = "Add full-text search to the help center";
                        plan.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
                        plan.Steps = BuildRunningSnapshot();
                        break;
                    case "FailedStep":
                        plan.Status = AgentPlanStatus.Running;
                        plan.Goal = "Add full-text search to the help center";
                        plan.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
                        plan.Steps = BuildFailedSnapshot().Value;
                        break;
                    case "Paused":
                        plan.Status = AgentPlanStatus.Paused;
                        plan.Goal = "Add full-text search to the help center";
                        plan.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
                        plan.Steps = BuildRunningSnapshot();
                        break;
                    case "Completed":
                        plan.Status = AgentPlanStatus.Completed;
                        plan.Goal = "Add full-text search to the help center";
                        plan.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
                        plan.Summary = "Search now covers all 31 article fields, with a disk fallback and 14 passing tests.";
                        plan.Steps = BuildCompletedSnapshot().Value;
                        break;
                    case "Empty":
                        plan.Simulation = null;
                        break;
                    default:
                        plan.Simulation = AgentPlanSimulation.CreateDefault();
                        break;
                }

                return plan;
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Simulation");
                bool canKeep = KnobBool(values, "CanKeepPlanning", true);
                bool isPlanning = KnobBool(values, "IsPlanning", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AgentPlan");
                if (scenario == "Empty") sb.AppendLine("    Simulation=\"@null\"");
                else if (scenario is "Running" or "FailedStep") sb.AppendLine("    Status=\"AgentPlanStatus.Running\"");
                else if (scenario == "Paused") sb.AppendLine("    Status=\"AgentPlanStatus.Paused\"");
                else if (scenario == "Completed") sb.AppendLine("    Status=\"AgentPlanStatus.Completed\"");
                if (!canKeep) sb.AppendLine("    CanKeepPlanning=\"false\"");
                if (isPlanning) sb.AppendLine("    IsPlanning=\"true\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Simulation");
                bool canKeep = KnobBool(values, "CanKeepPlanning", true);
                bool isPlanning = KnobBool(values, "IsPlanning", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AgentPlan");
                sb.AppendLine("{");
                if (scenario == "Empty") sb.AppendLine("    Simulation = null,");
                else if (scenario is "Running" or "FailedStep") sb.AppendLine("    Status = AgentPlanStatus.Running,");
                else if (scenario == "Paused") sb.AppendLine("    Status = AgentPlanStatus.Paused,");
                else if (scenario == "Completed") sb.AppendLine("    Status = AgentPlanStatus.Completed,");
                if (!canKeep) sb.AppendLine("    CanKeepPlanning = false,");
                if (isPlanning) sb.AppendLine("    IsPlanning = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive agent execution plan",
                    "Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: edit step titles inline (Enter saves, Escape reverts, Alt+Up/Down reorders), drag by the grip handle, press Keep planning to stream a new suggestion in 3–5 word chunks, or Approve plan to watch the live scripted run with 450°/s spinner, 1.8 s title shimmer, verb-picked activity icons, mid-run agent insertion wash, failure Retry/Skip, and streamed Done summary.",
                    _ => new AgentPlan { Simulation = AgentPlanSimulation.CreateRateLimit() },
                    """
                    new AgentPlan
                    {
                        Simulation = AgentPlanSimulation.CreateRateLimit(),
                        OnApproved = steps => Console.WriteLine($"Approved {steps.Count} steps"),
                        OnStatusChanged = status => Console.WriteLine($"Status: {status}"),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Controlled host with live telemetry",
                    "Set Status explicitly to control every transition from your own agent orchestrator. This demo wires Approve, Pause/Resume, Keep planning, Retry, Skip, and Start over with live event reporting.",
                    _ => new ControlledAgentPlanDemo(),
                    $$"""
                    Node BuildExample()
                    {
                        var plan = new AgentPlan
                        {
                            Status = AgentPlanStatus.Running,
                            Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles),
                            Goal = "Add full-text search to the help center",
                            Steps = {{BuildFailedSnapshot().Code}},
                        };
                        plan.OnPauseChanged = paused => plan.Status = paused ? AgentPlanStatus.Paused : AgentPlanStatus.Running;
                        plan.OnStepAction = action =>
                        {
                            Console.WriteLine(action.Kind);
                            plan.Steps = {{BuildCompletedSnapshot().Code}};
                            plan.Status = AgentPlanStatus.Completed;
                        };
                        return plan;
                    }
                    """),
                new ComponentDemoSection(
                    "Narrow responsive card (< 420 px)",
                    "Below 420 px card width, header/list/footer paddings tighten automatically and Draft footer buttons expand into equal-width columns with zero DOM rebuilds.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[360px]",
                                Children = [new AgentPlan()],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "max-w-[360px]",
                        Children = [new AgentPlan()],
                    };
                    """),
                new ComponentDemoSection(
                    "Done summary & empty draft states",
                    "Completed runs sum only Done step durations (excluding Skipped steps) into the bold Done in prefix and stream the summary; Simulation = null renders the clean empty draft prompt.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new AgentPlan
                            {
                                Status = AgentPlanStatus.Completed,
                                Goal = "Add full-text search to the help center",
                                Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles),
                                Summary = "Search now covers all 31 article fields, with a disk fallback and 14 passing tests.",
                                Steps = BuildCompletedSnapshot().Value,
                            },
                            new AgentPlan { Simulation = null },
                        ],
                    },
                    $$"""
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new AgentPlan { Status = AgentPlanStatus.Completed, Steps = {{BuildCompletedSnapshot().Code}}, Summary = "Controlled run finished cleanly." },
                            new AgentPlan { Simulation = null },
                        ],
                    };
                    """),
            ],
            [
                new("Steps", "IReadOnlyList<AgentPlanStep>?", "null (simulated)", "Ordered plan steps with state, activities, note/noteKind, error, and elapsed duration."),
                new("Status", "AgentPlanStatus?", "null (simulated)", "Explicit lifecycle status (Draft, Running, Paused, Completed/Done, Failed). Leave null to drive via Simulation."),
                new("Simulation", "AgentPlanSimulation?", "CreateDefault()", "Scripted event-driven simulation with exact measured beats, mid-run inserts, and failure-once Retry/Skip. Set null for empty draft."),
                new("Model / ModelName", "AgentPlanModel? / string", "Simulation model", "Agent/model display name, 24×24 SVG mark, and optional accent color."),
                new("Goal / Summary", "string? / string?", "Simulation values", "Plan goal line under the header and one-line summary streamed after Done in."),
                new("Labels", "AgentPlanLabels", "Default", "Complete localization table for headings, counts, positions, buttons, durations, and screen-reader announcements."),
                new("CanKeepPlanning / IsPlanning", "bool / bool", "true / false", "Controls Keep planning availability and in-flight spinner state."),
                new("OnApproved / OnChanged / OnStepAction", "Callbacks", "null", "Lifecycle callbacks for approval, draft edits (Rename/Move/Remove/Add/SuggestionStreamed), and failed step Retry/Skip."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use AgentPlan whenever an agent proposes a multi-step execution plan for human review before running, then transitions the same card into a live checklist with real-time progress, activity traces, failure recovery, and summary.");
    }

    private sealed partial class ControlledAgentPlanDemo : Component
    {
        private readonly State<AgentPlanStatus> _status = new(AgentPlanStatus.Running);
        private readonly State<IReadOnlyList<AgentPlanStep>> _steps = new(() => BuildFailedSnapshot().Value);
        private readonly State<string> _log = new("Step 4 failed — click Retry or Skip to drive the controlled plan.");

        protected override Node Build()
        {
            var status = _status.Value;
            var steps = _steps.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "inline-flex h-8 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                                OnClick = _ =>
                                {
                                    _status.Value = AgentPlanStatus.Running;
                                    _steps.Value = BuildFailedSnapshot().Value;
                                    _log.Value = "Reset controlled snapshot to failed step.";
                                },
                                Children = [new UIText("Reset failure scenario")],
                            },
                            new UIText(_log.Value) { Class = "text-xs text-muted" },
                        ],
                    },
                    new AgentPlan
                    {
                        Status = status,
                        Goal = "Add full-text search to the help center",
                        Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles),
                        Summary = "Controlled run finished cleanly.",
                        Steps = steps,
                        OnPauseChanged = paused =>
                        {
                            _status.Value = paused ? AgentPlanStatus.Paused : AgentPlanStatus.Running;
                            _log.Value = paused ? "Paused by host." : "Resumed by host.";
                        },
                        OnStepAction = action =>
                        {
                            var next = new List<AgentPlanStep>(steps.Count);
                            for (int i = 0; i < steps.Count; i++)
                            {
                                var s = steps[i];
                                if (string.Equals(s.Id, action.Step.Id, StringComparison.Ordinal))
                                {
                                    next.Add(action.Kind == AgentPlanStepActionKind.Retry
                                        ? s with
                                        {
                                            State = AgentPlanStepState.Done,
                                            Error = null,
                                            Elapsed = TimeSpan.FromSeconds(67),
                                            Activities = ["Created search.test.ts", "Ran 14 tests", "Edited search/rank.ts", "Ran 14 tests, all passed"],
                                        }
                                        : s with { State = AgentPlanStepState.Skipped, Error = null });
                                }
                                else if (s.State == AgentPlanStepState.Pending)
                                {
                                    next.Add(s with { State = AgentPlanStepState.Done, Elapsed = TimeSpan.FromSeconds(18) });
                                }
                                else
                                {
                                    next.Add(s);
                                }
                            }
                            _steps.Value = next;
                            _status.Value = AgentPlanStatus.Completed;
                            _log.Value = action.Kind == AgentPlanStepActionKind.Retry
                                ? $"Retried '{action.Step.Title}' -> Completed."
                                : $"Skipped '{action.Step.Title}' -> Completed.";
                        },
                        OnStartOverRequested = () =>
                        {
                            _status.Value = AgentPlanStatus.Running;
                            _steps.Value = BuildFailedSnapshot().Value;
                            _log.Value = "Restarted controlled scenario.";
                        },
                    },
                ],
            };
        }
    }

    private static IReadOnlyList<AgentPlanStep> BuildRunningSnapshot() =>
    [
        new("inventory", "Inventory the article fields the help center stores", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
        new("index", "Build a search index from every published article", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(46) },
        new("cache", "Cache the index in object storage for ten minutes", State: AgentPlanStepState.Running)
        {
            Activities = ["Read lib/storage.ts", "Edited search/build-index.ts"],
        },
        new("fallback", "Rebuild the index from disk when the cache is empty", State: AgentPlanStepState.Pending)
        {
            NoteKind = AgentPlanNoteKind.AddedByAgent,
        },
        new("rank", "Rank results by title match, then by freshness", State: AgentPlanStepState.Pending),
        new("docs", "Describe the search syntax in the help center guide", State: AgentPlanStepState.Pending),
    ];

    private static AiPreview.Example<IReadOnlyList<AgentPlanStep>> BuildFailedSnapshot() =>
        AiPreview.Capture<IReadOnlyList<AgentPlanStep>>([
        new("inventory", "Inventory the article fields the help center stores", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
        new("index", "Build a search index from every published article", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(46) },
        new("rank", "Rank results by title match, then by freshness", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(26) },
        new("tests", "Write tests for typos, stop words and empty queries", State: AgentPlanStepState.Failed)
        {
            Activities = ["Created search.test.ts", "Ran 14 tests"],
            Error = "3 of 14 tests failed: typo matching skips two-letter words",
        },
        new("docs", "Describe the search syntax in the help center guide", State: AgentPlanStepState.Pending),
    ]);

    private static AiPreview.Example<IReadOnlyList<AgentPlanStep>> BuildCompletedSnapshot() =>
        AiPreview.Capture<IReadOnlyList<AgentPlanStep>>([
        new("inventory", "Inventory the article fields the help center stores", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
        new("index", "Build a search index from every published article", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(46) },
        new("cache", "Cache the index in object storage for ten minutes", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(35) },
        new("fallback", "Rebuild the index from disk when the cache is empty", State: AgentPlanStepState.Done)
        {
            NoteKind = AgentPlanNoteKind.AddedByAgent,
            Elapsed = TimeSpan.FromSeconds(31),
        },
        new("tests", "Write tests for typos, stop words and empty queries", State: AgentPlanStepState.Skipped),
        new("docs", "Describe the search syntax in the help center guide", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(18) },
    ]);

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is not null ? v.ToString() ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
