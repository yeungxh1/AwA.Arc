using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AgentCursor"/>, overriding
/// <c>"agent-cursor"</c> and its <c>special-ai-agents</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AgentCursorDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("agent-cursor", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "AgentCursor",
            new SpecialDemoItem(
                "AgentCursor",
                "1:1 Arc autonomous AI cursor gliding across a live editable document: quadratic Bezier arc flights, luminance-adaptive pill badges, line-by-line drag-selection sweep, 3–6 word chunk streaming with 140 ms glyph fades, wavy typo flag, blinking caret, Pause/Take-over/Replay controls, and floating Accept/Undo review bar.",
                static () => BillingLaunch()));
    }

    private static AiPreview.Scenarios BillingLaunch() => new()
    {
        Names = ["Success", "Connection error"],
        Below = true,
        Example = index => new AgentCursor
        {
            Simulation = AgentCursorSimulation.CreateBillingLaunch(connectionError: index == 1),
            ShowPlaybackControls = false,
        },
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "AgentCursor",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Simulation",
                    Group: "Mode",
                    Choices:
                    [
                        new("Simulation", "Live simulation (Rewrite + Insert + Fix)"),
                        new("ManualAsk", "Manual start (AutoPlay off)"),
                        new("CustomDoc", "Custom release notes doc"),
                        new("Empty", "Empty document"),
                    ]),
                new PlaygroundKnob("Collaborator", PlaygroundKnobKind.Switch, true, Group: "Presence"),
                new PlaygroundKnob("PlaybackControls", PlaygroundKnobKind.Switch, true, Group: "Controls"),
                new PlaygroundKnob(
                    "Speed",
                    PlaygroundKnobKind.Choice,
                    "1",
                    Group: "Playback",
                    Choices:
                    [
                        new("0.5", "0.5x"),
                        new("1", "1x"),
                        new("2", "2x"),
                    ]),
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
                bool showCollab = KnobBool(values, "Collaborator", true);
                bool showControls = KnobBool(values, "PlaybackControls", true);
                double speed = double.TryParse(KnobString(values, "Speed", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : 1.0;
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var card = new AgentCursor
                {
                    Key = FormattableString.Invariant($"ac-pg-{scenario}-{showCollab}-{showControls}-{speed:0.##}-{motion}"),
                    IsCollaboratorVisible = showCollab,
                    ShowPlaybackControls = showControls,
                    Speed = speed,
                    MotionLevelOverride = motion,
                };

                switch (scenario)
                {
                    case "ManualAsk":
                        card.AutoPlay = false;
                        card.Simulation = AgentCursorSimulation.CreateDefault();
                        break;
                    case "CustomDoc":
                        card.Blocks = BuildCustomBlocks().Value;
                        card.Edits = BuildCustomEdits().Value;
                        card.Meta = "Jon Park · Target release v2.4";
                        card.Agent = new AgentCursorAgent("Gemini 3.5 Pro", ArcIcons.Sparkles, new Color(0x3B / 255f, 0x82 / 255f, 0xF6 / 255f, 1f));
                        card.Collaborator = new AgentCursorCollaborator("Jon Park");
                        break;
                    case "Empty":
                        card.Simulation = null;
                        break;
                    default:
                        card.Simulation = AgentCursorSimulation.CreateDefault();
                        break;
                }

                return new Div
                {
                    Class = "flex w-full justify-center py-2",
                    Children = [card],
                };
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Simulation");
                bool showCollab = KnobBool(values, "Collaborator", true);
                bool showControls = KnobBool(values, "PlaybackControls", true);
                string speed = KnobString(values, "Speed", "1");
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AgentCursor");
                sb.AppendLine("{");
                if (scenario == "ManualAsk") sb.AppendLine("    AutoPlay = false,");
                else if (scenario == "Empty") sb.AppendLine("    Simulation = null,");
                else if (scenario == "CustomDoc")
                {
                    sb.AppendLine($"    Blocks = {BuildCustomBlocks().Code},");
                    sb.AppendLine($"    Edits = {BuildCustomEdits().Code},");
                    sb.AppendLine("    Meta = \"Jon Park · Target release v2.4\",");
                    sb.AppendLine("    Agent = new AgentCursorAgent(\"Gemini 3.5 Pro\", ArcIcons.Sparkles, Color.FromRgb(0x3B, 0x82, 0xF6)),");
                    sb.AppendLine("    Collaborator = new AgentCursorCollaborator(\"Jon Park\"),");
                }
                if (scenario is "Simulation" or "ManualAsk") sb.AppendLine("    Simulation = AgentCursorSimulation.CreateDefault(),");
                if (!showCollab) sb.AppendLine("    IsCollaboratorVisible = false,");
                if (!showControls) sb.AppendLine("    ShowPlaybackControls = false,");
                if (speed != "1") sb.AppendLine($"    Speed = {speed},");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Autonomous collaborative AI cursor",
                    "Watch Claude rewrite the goals, add a heading and fix a typo. Stop mid-edit, review the changes or try a dropped connection.",
                    _ => BillingLaunch(),
                    """
                    new AgentCursor
                    {
                        Simulation = AgentCursorSimulation.CreateBillingLaunch(),
                        ShowPlaybackControls = false,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Interactive Take-over, Pause & Async Run host",
                    "Wire your own async Run delegate and inspect live phase transitions, Pause/Resume, direct Take-over editing, and Accept/Undo callbacks in real time.",
                    _ => new InteractiveAgentCursorHostDemo(),
                    $$"""
                    new AgentCursor
                    {
                        AutoPlay = false,
                        Blocks = {{BuildCustomBlocks().Code}},
                        Run = _ => Task.FromResult<System.Collections.Generic.IReadOnlyList<AgentCursorEdit>>({{BuildCustomEdits().Code}}),
                        OnPhaseChanged = phase => Console.WriteLine(phase),
                        OnAccepted = blocks => Console.WriteLine($"Accepted {blocks.Count} blocks."),
                        OnDocumentEdited = blocks => Console.WriteLine($"Manual edit ({blocks.Count} blocks)."),
                    };
                    """),
                new ComponentDemoSection(
                    "Compact responsive card (< 480 px)",
                    "Below 480 px width, document padding tightens automatically and the floating review bar drops the agent attribution ('3 changes' instead of '3 changes by Claude Opus 5.5') with zero DOM rebuilds.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[400px]",
                                Children = [new AgentCursor()],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "w-full max-w-[400px]",
                        Children = [new AgentCursor()],
                    };
                    """),
            ],
            [
                new("Blocks", "IReadOnlyList<AgentCursorBlock>?", "null (simulated)", "Document blocks (Title, Heading, Paragraph) with stable IDs. App data wins over Simulation."),
                new("Edits", "IReadOnlyList<AgentCursorEdit>?", "null (simulated)", "Ordered edits (Rewrite, Insert, Fix) played by the cursor; ignored when Run is set."),
                new("Run", "Func<CancellationToken, Task<IReadOnlyList<AgentCursorEdit>>>?", "null", "Async edit fetcher cancelled automatically on Stop; failures show Retry."),
                new("Simulation", "AgentCursorSimulation?", "CreateDefault()", "Built-in looping demo session; set to null for an empty document."),
                new("Agent / AgentName", "AgentCursorAgent? / string", "Simulation agent", "Agent name on cursor pill, 24×24 SVG mark, and cursor/selection/tint color."),
                new("Collaborator / CollaboratorName", "AgentCursorCollaborator? / string", "Simulation teammate", "Second multiplayer cursor with first name, initials disc, read-along, and idle drift."),
                new("AutoPlay / Loop / Speed", "bool / bool? / double", "true / null / 1.0", "Controls automatic start, full-motion teammate-accepted looping, and playback speed multiplier."),
                new("ShowPlaybackControls", "bool", "true", "Shows interactive Pause/Resume and Take over controls in the header."),
                new("OnPhaseChanged / OnAccepted / OnUndone / OnDocumentEdited", "Callbacks", "null", "Lifecycle and live manual Take-over editing callbacks."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use AgentCursor whenever an AI agent edits structured prose alongside a human collaborator so users can follow every rewrite, insertion, and typo fix spatially, take over at any moment, and accept or revert as one atomic review.");
    }

    private sealed partial class InteractiveAgentCursorHostDemo : Component
    {
        private readonly State<string> _log = new("Press Ask or click inside the document to take over and type.");
        private AgentCursor? _card;

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "inline-flex h-8 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                                OnClick = _ => _card?.Replay(),
                                Children = [new UIText("Replay")],
                            },
                            new UIButton
                            {
                                Class = "inline-flex h-8 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                                OnClick = _ => _card?.TogglePause(),
                                Children = [new UIText("Pause / Resume")],
                            },
                            new UIButton
                            {
                                Class = "inline-flex h-8 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                                OnClick = _ =>
                                {
                                    if (_card is null) return;
                                    if (_card.IsTakenOver) _card.HandBack();
                                    else _card.TakeOver();
                                },
                                Children = [new UIText("Toggle Take-over")],
                            },
                            new UIText(_log.Value) { Class = "text-xs text-muted" },
                        ],
                    },
                    new AgentCursor
                    {
                        AutoPlay = false,
                        Blocks = BuildCustomBlocks().Value,
                        Meta = "Jon Park · Target release v2.4",
                        Agent = new AgentCursorAgent("Gemini 3.5 Pro", ArcIcons.Sparkles, new Color(0x3B / 255f, 0x82 / 255f, 0xF6 / 255f, 1f)),
                        Collaborator = new AgentCursorCollaborator("Jon Park"),
                        Run = _ => Task.FromResult<IReadOnlyList<AgentCursorEdit>>(BuildCustomEdits().Value),
                        OnReady = c => _card = c,
                        OnPhaseChanged = p => _log.Value = "Phase -> " + p,
                        OnAccepted = blocks => _log.Value = FormattableString.Invariant($"Accepted {blocks.Count} blocks."),
                        OnUndone = () => _log.Value = "Undid all staged edits.",
                        OnDocumentEdited = blocks => _log.Value = FormattableString.Invariant($"Manual edit ({blocks.Count} blocks)."),
                    },
                ],
            };
        }
    }

    private static AiPreview.Example<IReadOnlyList<AgentCursorBlock>> BuildCustomBlocks() =>
        AiPreview.Capture<IReadOnlyList<AgentCursorBlock>>([
        new("title", AgentCursorBlockKind.Title, "Release brief: Real-time sync"),
        new("summary-h", AgentCursorBlockKind.Heading, "Overview"),
        new("summary", AgentCursorBlockKind.Paragraph,
            "Real-time sync keeps workspace edits consistent across browser tabs and desktop clients. In this milestone we are replacing polling with a compact binary delta stream."),
        new("notes", AgentCursorBlockKind.Paragraph,
            "Canary tenants switch on Monday morning and full rollout follows after telemetry confirms recieve latency stays under 40ms."),
    ]);

    private static AiPreview.Example<IReadOnlyList<AgentCursorEdit>> BuildCustomEdits() =>
        AiPreview.Capture<IReadOnlyList<AgentCursorEdit>>([
        AgentCursorEdit.Rewrite(
            "summary",
            "Real-time sync keeps edits consistent across every desktop and browser client using a compact binary delta stream instead of polling.",
            "Tightening the overview"),
        AgentCursorEdit.Insert(
            "summary",
            AgentCursorBlockKind.Heading,
            "Rollout",
            "rollout-h",
            "Adding a Rollout heading"),
        AgentCursorEdit.Fix(
            "notes",
            "recieve",
            "receive",
            "Fixing a typo"),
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
