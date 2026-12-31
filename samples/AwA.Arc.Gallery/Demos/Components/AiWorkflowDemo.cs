using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AiWorkflow"/>, overriding
/// <c>"ai-workflow"</c> and its <c>special-ai-agents</c> item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AiWorkflowDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ai-workflow", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "AiWorkflow",
            new SpecialDemoItem(
                "AiWorkflow",
                "1:1 Arc AI automation workflow card: vertical hairline rail with gliding Accent dot, shimmering step activity, 450°/s status spinner, 6 inline output previews with chunked streaming, branching path tabs with gliding pill & crossfade, failure Retry recovery, and command menu.",
                static () => SupportTriage()));
    }

    private static AiPreview.Scenarios SupportTriage() => new()
    {
        Names = ["Passes", "Fails", "Loading", "Empty"],
        Example = index => new AiWorkflow
        {
            Simulation = AiWorkflowSimulation.CreateSupportTriage(failFirstIssue: index == 1, empty: index == 3),
            AutoPlay = index == 0,
            IsLoading = index == 2,
        },
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AiWorkflow",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Default",
                    Group: "Flow",
                    Choices:
                    [
                        new("Default", "Branching support triage"),
                        new("Failure", "Failure & Retry recovery"),
                        new("AutoPlay", "Auto-playing simulation"),
                        new("Empty", "Empty trigger picker"),
                        new("Loading", "Loading skeleton"),
                    ]),
                new PlaygroundKnob("IsEditable", PlaygroundKnobKind.Switch, true, Group: "Editing"),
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
                string scenario = KnobString(values, "Scenario", "Default");
                bool editable = KnobBool(values, "IsEditable", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var wf = new AiWorkflow
                {
                    Key = FormattableString.Invariant($"aw-pg-{scenario}-{editable}-{motion}"),
                    IsEditable = editable,
                    MotionLevelOverride = motion,
                };

                switch (scenario)
                {
                    case "Failure":
                        wf.Simulation = AiWorkflowSimulation.CreateFailureScenario();
                        break;
                    case "AutoPlay":
                        wf.Simulation = AiWorkflowSimulation.CreateDefault();
                        wf.AutoPlay = true;
                        break;
                    case "Empty":
                        wf.Simulation = null;
                        wf.Title = "New automation";
                        wf.Description = "Pick a trigger to start building your workflow";
                        wf.Catalog = AiWorkflowSimulation.CreateDefaultCatalog();
                        break;
                    case "Loading":
                        wf.IsLoading = true;
                        break;
                    default:
                        wf.Simulation = AiWorkflowSimulation.CreateDefault();
                        break;
                }

                return wf;
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Default");
                bool editable = KnobBool(values, "IsEditable", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AiWorkflow");
                if (scenario == "Failure") sb.AppendLine("    Simulation=\"@AiWorkflowSimulation.CreateFailureScenario()\"");
                else if (scenario == "AutoPlay") sb.AppendLine("    AutoPlay=\"true\"");
                else if (scenario == "Empty") sb.AppendLine("    Simulation=\"@null\"");
                else if (scenario == "Loading") sb.AppendLine("    IsLoading=\"true\"");
                if (!editable) sb.AppendLine("    IsEditable=\"false\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Default");
                bool editable = KnobBool(values, "IsEditable", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AiWorkflow");
                sb.AppendLine("{");
                if (scenario == "Failure") sb.AppendLine("    Simulation = AiWorkflowSimulation.CreateFailureScenario(),");
                else if (scenario == "AutoPlay") sb.AppendLine("    AutoPlay = true,");
                else if (scenario == "Empty") sb.AppendLine("    Simulation = null,");
                else if (scenario == "Loading") sb.AppendLine("    IsLoading = true,");
                if (!editable) sb.AppendLine("    IsEditable = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive AI workflow card",
                    "Watch an incoming email move through classification and branching. Switch to Fails and retry the Linear step, or start a new flow with Empty. All actions are simulated.",
                    _ => SupportTriage(),
                    """
                    new AiWorkflow
                    {
                        Simulation = AiWorkflowSimulation.CreateSupportTriage(),
                        AutoPlay = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Real async runner & failure Retry recovery",
                    "Wire RunStep to execute real async logic per node (the Simulated pill hides automatically). Throw from any step to display the inline error block and Retry button, which resumes the workflow from that step while preserving earlier outputs.",
                    _ => new LiveRunnerWorkflowDemo(),
                    """
                    new AiWorkflow
                    {
                        Title = "Production checkout triage",
                        Description = "Live async runner with custom branch routing and Retry",
                        Steps = AiWorkflowSimulation.CreateDefaultSteps(),
                        RunStep = async (step, ctx) =>
                        {
                            await Task.Delay(350, ctx.Cancellation);
                            if (step.Id == "issue" && ctx.Attempt == 1)
                                throw new InvalidOperationException("Tracker API rate limit exceeded");
                            return step.Output;
                        },
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow responsive card (< 480 px)",
                    "Below 480 px card width, header actions stack cleanly, paddings tighten, status slots narrow from 72 px to 64 px, and step rows expand to 44 px with the detail line stacked below the title — all imperatively with zero DOM rebuilds.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[380px]",
                                Children = [new AiWorkflow()],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "max-w-[380px]",
                        Children = [new AiWorkflow()],
                    };
                    """),
                new ComponentDemoSection(
                    "Empty trigger picker & loading skeleton",
                    "With Simulation = null and an empty step list, the card offers the catalog's triggers directly; setting IsLoading = true displays three measured skeleton rows while disabling Run and hiding the footer.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new AiWorkflow
                            {
                                Title = "Start a new workflow",
                                Description = "Choose a trigger to begin",
                                Simulation = null,
                                Catalog = AiWorkflowSimulation.CreateDefaultCatalog(),
                            },
                            new AiWorkflow
                            {
                                Title = "Loading workflow",
                                IsLoading = true,
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new AiWorkflow { Simulation = null, Catalog = AiWorkflowSimulation.CreateDefaultCatalog() },
                            new AiWorkflow { IsLoading = true },
                        ],
                    };
                    """),
            ],
            [
                new("Steps", "IReadOnlyList<AiWorkflowStep>?", "null (simulated)", "Ordered steps; a Branch carries its paths and sits last at top level. Null plays Simulation; empty list shows the trigger picker."),
                new("Catalog", "IReadOnlyList<AiWorkflowCatalogItem>?", "Simulation catalog", "Entries for the empty trigger picker and Add step command menu (search, Up/Down/Enter/Escape, 1–9 shortcuts)."),
                new("RunStep", "AiWorkflowStepRunner?", "null (simulated)", "Async delegate executing each step for real. Null runs the built-in step simulation and shows the Simulated badge."),
                new("Simulation", "AiWorkflowSimulation?", "CreateDefault()", "Built-in branching workflow played when Steps is null. Set explicitly to null for the empty state."),
                new("AutoPlay", "bool", "false", "Automatically plays and repeats simulated runs while on screen until the user interacts with the card."),
                new("IsEditable / IsLoading", "bool / bool", "true / false", "Controls Add step & Remove buttons, or displays the 3-row loading skeleton."),
                new("Labels", "AiWorkflowLabels", "Default", "Complete localization table for buttons, statuses, route phrases, footer summary, and screen-reader announcements."),
                new("OnStepsChanged / OnRunCompleted", "Callbacks", "null", "Backward-compatible and detailed (OnStepsChangedDetail / OnRunCompletedDetail) lifecycle callbacks."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use AiWorkflow to visualize, edit, and test-run multi-step AI automation pipelines with branching routes, streaming model outputs, and failure recovery.");
    }

    private sealed partial class LiveRunnerWorkflowDemo : Component
    {
        private readonly State<string> _status = new("Press Test run — the workflow routes live and fails once on Create issue so you can test Retry.");
        private readonly State<bool> _routeToOther = new(false);

        protected override Node Build()
        {
            bool other = _routeToOther.Value;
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
                                OnClick = _ => _routeToOther.Value = !other,
                                Children = [new UIText(other ? "Branch route: Everything else" : "Branch route: Urgent")],
                            },
                            new UIText(_status.Value) { Class = "text-xs text-muted" },
                        ],
                    },
                    new AiWorkflow
                    {
                        Key = other ? "live-other" : "live-urgent",
                        Title = "Production support automation",
                        Description = "Live async RunStep handler (not simulated)",
                        Steps = AiWorkflowSimulation.CreateDefaultSteps(),
                        Catalog = AiWorkflowSimulation.CreateDefaultCatalog(),
                        RunStep = async (step, ctx) =>
                        {
                            await Task.Delay(260, ctx.Cancellation);
                            if (string.Equals(step.Id, "route", StringComparison.Ordinal))
                            {
                                return other
                                    ? new AiWorkflowRouteOutput { PathId = "other", Note = "Routine question routed to reply draft" }
                                    : new AiWorkflowRouteOutput { PathId = "urgent", Note = "Label is Urgent" };
                            }
                            if (string.Equals(step.Id, "issue", StringComparison.Ordinal) && ctx.Attempt == 1)
                            {
                                throw new InvalidOperationException("Tracker API rate limit exceeded — click Retry");
                            }
                            return step.Output;
                        },
                        OnRunCompletedDetail = e =>
                        {
                            _status.Value = e.Status == AiWorkflowRunStatus.Passed
                                ? $"Live run passed in {AiWorkflowLabels.Default.Duration(e.Duration)} ({e.Outputs.Count} outputs)."
                                : $"Stopped on failed step '{e.FailedStepId}' — press Retry to continue.";
                        },
                    },
                ],
            };
        }
    }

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
