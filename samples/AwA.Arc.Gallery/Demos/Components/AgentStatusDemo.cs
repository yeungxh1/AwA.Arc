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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AgentStatus"/>, overriding
/// <c>"agent-status"</c> and its <c>special-ai-agents</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AgentStatusDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("agent-status", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "AgentStatus",
            new SpecialDemoItem(
                "AgentStatus",
                "1:1 Arc live expandable agent status pill & panel: 24 px animated orb, rolling shimmering activity labels, tabular active-time clock, 3 px segmented step progress bar, live step list, and Pause/Resume/Stop/Approve/Deny/Retry/Open run controls.",
                static () => new AgentStatus { Simulation = AgentRunSimulation.CreateCoding(), SettleAfter = null }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AgentStatus",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Coding",
                    Group: "Run",
                    Choices:
                    [
                        new("Coding", "Coding (approval gate)"),
                        new("Research", "Research (fail + retry)"),
                        new("Running", "Static working"),
                        new("NeedsInput", "Static approval needed"),
                        new("Paused", "Static paused"),
                        new("Done", "Static done"),
                        new("Failed", "Static failed"),
                        new("Stopped", "Static stopped"),
                        new("Idle", "Idle (Ready)"),
                    ]),
                new PlaygroundKnob(
                    "Alignment",
                    PlaygroundKnobKind.Choice,
                    "Center",
                    Group: "Panel",
                    Choices:
                    [
                        new("Start", "Start"),
                        new("Center", "Center"),
                        new("End", "End"),
                    ]),
                new PlaygroundKnob("DefaultExpanded", PlaygroundKnobKind.Switch, false, Group: "Panel"),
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
                string scenario = KnobString(values, "Scenario", "Coding");
                var align = ParseAlignment(KnobString(values, "Alignment", "Center"));
                bool expanded = KnobBool(values, "DefaultExpanded", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                return BuildScenarioNode(
                    key: FormattableString.Invariant($"as-pg-{scenario}-{align}-{expanded}-{motion}"),
                    scenario: scenario,
                    alignment: align,
                    defaultExpanded: expanded,
                    motion: motion);
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Coding");
                string align = KnobString(values, "Alignment", "Center");
                bool expanded = KnobBool(values, "DefaultExpanded", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AgentStatus");
                if (scenario is "Coding" or "Research")
                    sb.AppendLine($"    Simulation=\"@AgentRunSimulation.Create{scenario}()\"");
                else
                    sb.AppendLine($"    Status=\"AgentStatusRunState.{MapStateName(scenario)}\"");
                if (align != "Center") sb.AppendLine($"    PanelAlignment=\"AgentStatusPanelAlignment.{align}\"");
                if (expanded) sb.AppendLine("    DefaultExpanded=\"true\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Coding");
                string align = KnobString(values, "Alignment", "Center");
                bool expanded = KnobBool(values, "DefaultExpanded", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AgentStatus");
                sb.AppendLine("{");
                if (scenario is "Coding" or "Research")
                    sb.AppendLine($"    Simulation = AgentRunSimulation.Create{scenario}(),");
                else
                    sb.AppendLine($"    Status = AgentStatusRunState.{MapStateName(scenario)},");
                if (align != "Center") sb.AppendLine($"    PanelAlignment = AgentStatusPanelAlignment.{align},");
                if (expanded) sb.AppendLine("    DefaultExpanded = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live expandable agent status pill",
                    "Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: 40 px pill with 24 px live orb (400°/s spinning arc, OKLab pause crossfade, 440 ms closed ring draw-in, stroked check/cross, NeedsInput dot + ping), rolling shimmering activity labels, tabular active-time clock, and a Smooth spring-expanding step panel.",
                    _ => new InteractiveAgentStatusHero(),
                    """
                    new AgentStatus
                    {
                        Simulation = new AgentRunSimulation(AgentRunScenario.CreateBilling()),
                        OnAction = e => Console.WriteLine($"{e.Action} ({e.State})"),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "All seven lifecycle states",
                    "Idle (Ready), Working (shimmer + live timer), NeedsInput (accent dot + inline Approve/Deny), Paused (frozen arc + muted tone), Done (green closed ring + check), Failed (red cross + inline Retry), and Stopped (square + total duration).",
                    _ => BuildStatesGallery(),
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new AgentStatus { Status = AgentStatusRunState.Working, CurrentActivity = new("Checking specs", ArcIcons.ListChecks, 8, 12) },
                            new AgentStatus { Status = AgentStatusRunState.NeedsInput, CurrentActivity = new("Waiting on you to deploy to staging", ArcIcons.CloudUpload) },
                            new AgentStatus { Status = AgentStatusRunState.Done, CurrentActivity = new("5 files touched") },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Expanded panel & segmented progress",
                    "Press the pill (or mount with DefaultExpanded = true) to inspect the agent header, 3 px segmented step bar with 480 ms left-to-right fills, wrapped step list with live timings, and contextual footer actions.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new AgentStatus
                            {
                                Status = AgentStatusRunState.WaitingApproval,
                                Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
                                CurrentActivity = new AgentStatusActivity("Waiting on you to deploy to staging", ArcIcons.CloudUpload),
                                StartedAt = DateTimeOffset.UtcNow.AddSeconds(-14),
                                DefaultExpanded = true,
                                Steps = BuildStaticSteps(AgentStatusRunState.WaitingApproval),
                            },
                        ],
                    },
                    """
                    new AgentStatus
                    {
                        Status = AgentStatusRunState.WaitingApproval,
                        Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
                        CurrentActivity = new("Waiting on you to deploy to staging", ArcIcons.CloudUpload),
                        DefaultExpanded = true,
                        Steps =
                        [
                            new("scan", "Scanned 9 modules", AgentStatusStepState.Done) { Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
                            new("patch", "Patched lib/dates/parse-due.ts", AgentStatusStepState.Done) { Icon = ArcIcons.FileCode, Duration = TimeSpan.FromMilliseconds(2533) },
                            new("specs", "12 of 12 specs green", AgentStatusStepState.Done) { Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(3316) },
                            new("deploy", "Approval needed to deploy to staging", AgentStatusStepState.Waiting) { Icon = ArcIcons.CloudUpload, StartedAt = DateTimeOffset.UtcNow.AddSeconds(-2) },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Compact mode (< 400 px container)",
                    "Below 400 px container width, inline Approve/Deny/Retry and Open run buttons collapse to crisp 30/36 px icon-only pills and the timer yields room to the request label.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full min-w-0 max-w-[340px] flex justify-center",
                                Children =
                                [
                                    new AgentStatus
                                    {
                                        Status = AgentStatusRunState.WaitingApproval,
                                        Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
                                        CurrentActivity = new AgentStatusActivity("Waiting on you to deploy to staging", ArcIcons.CloudUpload),
                                        StartedAt = DateTimeOffset.UtcNow.AddSeconds(-11),
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "max-w-[340px]",
                        Children = [new AgentStatus { Status = AgentStatusRunState.NeedsInput }],
                    };
                    """),
            ],
            [
                new("Status", "AgentStatusRunState?", "null (simulated)", "Controlled run state (Idle, Running/Working, Paused, WaitingApproval/NeedsInput, Completed/Done, Failed, Stopped)."),
                new("CurrentActivity / Activity", "AgentStatusActivity? / string?", "null", "Present-tense activity with optional 24×24 SVG icon and in-place ticking count ('8 of 12')."),
                new("Steps", "IReadOnlyList<AgentStatusStep>?", "null", "All steps of the run (including Pending so the segmented progress bar knows the total)."),
                new("Agent / AgentName", "AgentStatusModel? / string", "\"Agent\"", "Agent display name, optional 24×24 SVG mark (default Lucide Bot), and optional mark tint color."),
                new("StartedAt / EndedAt", "DateTimeOffset?", "auto", "Run timestamps used by the active-time clock (automatically excludes Paused and Failed stretches)."),
                new("SettleAfter", "TimeSpan?", "4s", "Delay after Completed/Stopped before settling back to Ready; null keeps the result on screen."),
                new("IsExpanded / DefaultExpanded", "bool? / bool", "false", "Controls whether the step details panel is expanded; Escape closes and returns focus to the pill."),
                new("PanelAlignment", "AgentStatusPanelAlignment", "Center", "Edge from which the open panel expands (Start, Center, End)."),
                new("Actions", "AgentStatusActions", "All", "Flags selecting which buttons may appear (Pause, Resume, Stop, Approve, Deny, Retry, OpenRun)."),
                new("Simulation", "AgentRunSimulation?", "null", "Optional scripted simulation (CreateCoding / CreateResearch) driving the pill when no host data is set."),
                new("Labels", "AgentStatusLabels?", "Default", "Complete localization table for status labels, buttons, counters, duration formats, and announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use AgentStatus as a low-chrome header or toolbar pill that stays compact while an agent works, surfaces Approve/Deny or Retry inline when blocked, and expands smoothly into a step trace panel on demand.");
    }

    private sealed partial class InteractiveAgentStatusHero : Component
    {
        private readonly State<int> _scenario = new(0);
        private AgentRunSimulation? _run;

        protected override void OnUnmount() => _run?.Dispose();

        protected override Node Build()
        {
            int selected = _scenario.Value;
            var run = _run ??= new AgentRunSimulation(selected == 0
                ? AgentRunScenario.CreateBilling() : AgentRunScenario.CreateResearchBrief());
            var replay = AiPreview.Action("Replay", ArcIcons.RotateCcw, run.Replay);
            replay.Class = replay.Class.Text + " rounded-[13px] border border-border bg-surface";
            return new Div
            {
                Class = "flex w-full min-w-0 max-w-[720px] flex-col items-center gap-5",
                Children =
                [
                    new Div
                    {
                        Class = "gallery-ai-run-stage flex w-full min-w-0 justify-center items-start",
                        Children =
                        [
                            new AgentStatus
                            {
                                Key = selected,
                                Simulation = run,
                                SettleAfter = null,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex max-w-full flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            AiPreview.Tabs(["Coding", "Research"], selected, choice =>
                            {
                                _run?.Dispose();
                                _run = null;
                                _scenario.Value = choice;
                            }, "Agent run"),
                            replay,
                        ],
                    },
                ],
            };
        }
    }

    private static Node BuildStatesGallery()
    {
        var now = DateTimeOffset.UtcNow;
        var items = new (string Id, string Caption, Node Pill)[]
        {
            ("idle", "Idle (Ready)", new AgentStatus { Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles) }),
            ("working", "Working (shimmer + live count)", new AgentStatus
            {
                Status = AgentStatusRunState.Running,
                Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
                CurrentActivity = new AgentStatusActivity("Checking specs", ArcIcons.ListChecks, 8, 12),
                StartedAt = now.AddSeconds(-9),
            }),
            ("needs", "Needs input (inline actions)", new AgentStatus
            {
                Status = AgentStatusRunState.WaitingApproval,
                Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
                CurrentActivity = new AgentStatusActivity("Waiting on you to deploy to staging", ArcIcons.CloudUpload),
                StartedAt = now.AddSeconds(-14),
            }),
            ("paused", "Paused", new AgentStatus
            {
                Status = AgentStatusRunState.Paused,
                Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
                StartedAt = now.AddSeconds(-22),
            }),
            ("done", "Done (closed ring + check)", new AgentStatus
            {
                Status = AgentStatusRunState.Completed,
                Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
                CurrentActivity = new AgentStatusActivity("5 files touched"),
                StartedAt = now.AddSeconds(-14),
                EndedAt = now,
                SettleAfter = null,
            }),
            ("failed", "Failed (inline Retry)", new AgentStatus
            {
                Status = AgentStatusRunState.Failed,
                Agent = new AgentStatusModel("Atlas Scout 2", ArcIcons.Globe),
                CurrentActivity = new AgentStatusActivity("Fetch failed · 2 pages did not load"),
            }),
            ("stopped", "Stopped", new AgentStatus
            {
                Status = AgentStatusRunState.Stopped,
                Agent = new AgentStatusModel("Atlas Scout 2", ArcIcons.Globe),
                StartedAt = now.AddSeconds(-7),
                EndedAt = now,
                SettleAfter = null,
            }),
        };

        var rows = new NodeList(items.Length);
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            rows.Add(new Div
            {
                Key = "state-row-" + item.Id,
                Class = "flex w-full min-w-0 flex-col items-start gap-1.5",
                Children =
                [
                    new UIText(item.Caption) { Class = "text-[11px] font-medium text-muted" },
                    item.Pill,
                ],
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col gap-4 py-2",
            Children = rows,
        };
    }

    private static AgentStatus BuildScenarioNode(
        string key,
        string scenario,
        AgentStatusPanelAlignment alignment,
        bool defaultExpanded,
        ArcMotionLevel motion)
    {
        var now = DateTimeOffset.UtcNow;
        var pill = new AgentStatus
        {
            Key = key,
            PanelAlignment = alignment,
            DefaultExpanded = defaultExpanded,
            MotionLevelOverride = motion,
            SettleAfter = null,
        };

        switch (scenario)
        {
            case "Coding":
                pill.Simulation = AgentRunSimulation.CreateCoding();
                break;
            case "Research":
                pill.Simulation = AgentRunSimulation.CreateResearch();
                break;
            case "Running":
                pill.Status = AgentStatusRunState.Running;
                pill.Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles);
                pill.CurrentActivity = new AgentStatusActivity("Checking specs", ArcIcons.ListChecks, 8, 12);
                pill.StartedAt = now.AddSeconds(-9);
                pill.Steps = BuildStaticSteps(AgentStatusRunState.Running);
                break;
            case "NeedsInput":
                pill.Status = AgentStatusRunState.WaitingApproval;
                pill.Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles);
                pill.CurrentActivity = new AgentStatusActivity("Waiting on you to deploy to staging", ArcIcons.CloudUpload);
                pill.StartedAt = now.AddSeconds(-14);
                pill.Steps = BuildStaticSteps(AgentStatusRunState.WaitingApproval);
                break;
            case "Paused":
                pill.Status = AgentStatusRunState.Paused;
                pill.Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles);
                pill.StartedAt = now.AddSeconds(-14);
                pill.Steps = BuildStaticSteps(AgentStatusRunState.Paused);
                break;
            case "Done":
                pill.Status = AgentStatusRunState.Completed;
                pill.Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles);
                pill.CurrentActivity = new AgentStatusActivity("5 files touched");
                pill.StartedAt = now.AddSeconds(-14);
                pill.EndedAt = now;
                pill.Steps = BuildStaticSteps(AgentStatusRunState.Completed);
                break;
            case "Failed":
                pill.Status = AgentStatusRunState.Failed;
                pill.Agent = new AgentStatusModel("Atlas Scout 2", ArcIcons.Globe);
                pill.CurrentActivity = new AgentStatusActivity("Fetch failed · 2 pages did not load");
                pill.StartedAt = now.AddSeconds(-7);
                pill.Steps = BuildStaticSteps(AgentStatusRunState.Failed);
                break;
            case "Stopped":
                pill.Status = AgentStatusRunState.Stopped;
                pill.Agent = new AgentStatusModel("Atlas Scout 2", ArcIcons.Globe);
                pill.StartedAt = now.AddSeconds(-7);
                pill.EndedAt = now;
                pill.Steps = BuildStaticSteps(AgentStatusRunState.Stopped);
                break;
            default:
                pill.Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles);
                break;
        }

        return pill;
    }

    private static IReadOnlyList<AgentStatusStep> BuildStaticSteps(AgentStatusRunState state)
    {
        var now = DateTimeOffset.UtcNow;
        return state switch
        {
            AgentStatusRunState.Running =>
            [
                new("scan", "Scanned 9 modules", AgentStatusStepState.Done) { Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
                new("patch", "Patched lib/dates/parse-due.ts", AgentStatusStepState.Done) { Icon = ArcIcons.FileCode, Duration = TimeSpan.FromMilliseconds(2533) },
                new("specs", "Checking specs", AgentStatusStepState.Active) { Icon = ArcIcons.ListChecks, StartedAt = now.AddSeconds(-3) },
                new("deploy", "Deploy build 2.4.1", AgentStatusStepState.Pending) { Icon = ArcIcons.CloudUpload },
            ],
            AgentStatusRunState.WaitingApproval =>
            [
                new("scan", "Scanned 9 modules", AgentStatusStepState.Done) { Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
                new("patch", "Patched lib/dates/parse-due.ts", AgentStatusStepState.Done) { Icon = ArcIcons.FileCode, Duration = TimeSpan.FromMilliseconds(2533) },
                new("specs", "12 of 12 specs green", AgentStatusStepState.Done) { Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(3316) },
                new("deploy", "Approval needed to deploy to staging", AgentStatusStepState.Waiting) { Icon = ArcIcons.CloudUpload, StartedAt = now.AddSeconds(-2) },
            ],
            AgentStatusRunState.Completed =>
            [
                new("scan", "Scanned 9 modules", AgentStatusStepState.Done) { Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
                new("patch", "Patched lib/dates/parse-due.ts", AgentStatusStepState.Done) { Icon = ArcIcons.FileCode, Duration = TimeSpan.FromMilliseconds(2533) },
                new("specs", "12 of 12 specs green", AgentStatusStepState.Done) { Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(3316) },
                new("deploy", "Deployed build 2.4.1", AgentStatusStepState.Done) { Icon = ArcIcons.CloudUpload, Duration = TimeSpan.FromMilliseconds(1440) },
            ],
            AgentStatusRunState.Failed =>
            [
                new("plan", "Drafted 3 sub-questions", AgentStatusStepState.Done) { Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(1433) },
                new("search", "Collected 21 links", AgentStatusStepState.Done) { Icon = ArcIcons.Globe, Duration = TimeSpan.FromMilliseconds(1917) },
                new("read", "2 pages did not load", AgentStatusStepState.Failed) { Icon = ArcIcons.FileText },
                new("write", "Draft summary", AgentStatusStepState.Pending) { Icon = ArcIcons.SquarePen },
            ],
            AgentStatusRunState.Stopped =>
            [
                new("plan", "Drafted 3 sub-questions", AgentStatusStepState.Done) { Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(1433) },
                new("search", "Cancelled at your request", AgentStatusStepState.Skipped) { Icon = ArcIcons.Globe },
                new("read", "Open pages", AgentStatusStepState.Pending) { Icon = ArcIcons.FileText },
            ],
            _ =>
            [
                new("scan", "Scanned 9 modules", AgentStatusStepState.Done) { Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
                new("patch", "Patching lib/dates/parse-due.ts", AgentStatusStepState.Active) { Icon = ArcIcons.FileCode, StartedAt = now.AddSeconds(-4) },
                new("specs", "Check specs", AgentStatusStepState.Pending) { Icon = ArcIcons.ListChecks },
            ],
        };
    }

    private static string MapStateName(string scenario) => scenario switch
    {
        "Running" => "Working",
        "NeedsInput" => "NeedsInput",
        "Paused" => "Paused",
        "Done" => "Done",
        "Failed" => "Failed",
        "Stopped" => "Stopped",
        _ => "Idle",
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is not null ? v.ToString() ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static AgentStatusPanelAlignment ParseAlignment(string value) => value switch
    {
        "Start" => AgentStatusPanelAlignment.Start,
        "End" => AgentStatusPanelAlignment.End,
        _ => AgentStatusPanelAlignment.Center,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
