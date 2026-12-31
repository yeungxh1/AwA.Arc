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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AgentHandoff"/>, overriding
/// <c>"agent-handoff"</c> and its <c>special-ai-agents</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AgentHandoffDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("agent-handoff", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "AgentHandoff",
            new SpecialDemoItem(
                "AgentHandoff",
                "1:1 Arc AI-to-human escalation conversation: crossfading header avatar & status pill, 24 px left timeline rail with animated 1.6 s travelling Accent dot & transfer beam, 140 ms per-chunk streaming text fade, shimmering Thinking & breathing typing dots, spring-animated collapsible context summary, and live scripted simulation.",
                Preview));
    }

    private static Node Preview() => new AiPreview.Scenarios
    {
        Names = ["Available", "Unavailable"],
        Class = "flex w-full min-w-0 flex-col items-center gap-4",
        Example = index => new AgentHandoff
        {
            AssistantName = "Assistant",
            AssistantModel = "Claude Sonnet 5.5",
            AssistantMark = AiMarks.Claude,
            AssistantMarkColor = Color.FromRgb(238, 97, 64),
            ProviderName = "Intercom",
            ProviderMark = AiMarks.Intercom,
            ReplyEstimate = "2 min",
            Title = "Order NW-48213",
            Subtitle = "Northwind",
            Simulation = AgentHandoffSimulation.CreateOrderSupport(index == 0
                ? AgentHandoffScenario.Handoff : AgentHandoffScenario.Unavailable),
            Labels = new AgentHandoffLabels
            {
                AssistantStatus = "Assistant",
                Unavailable = "Unavailable",
                CardTransferring = "Transferring to a person",
                TypicalReply = estimate => "Intercom · typical reply in " + estimate,
                CardConnected = (name, _) => "Transferred to " + name,
                ViaProvider = provider => provider + " · summary read",
                UnavailableHint = "Intercom · the team replies by email",
                SummaryShared = "Shared summary",
                PlaceholderAssistant = "Message the assistant",
                PlaceholderTransferring = "Add details for the team",
                PlaceholderUnavailable = "Leave a message for the team",
            },
        },
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AgentHandoff",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Simulation",
                    Group: "Mode",
                    Choices:
                    [
                        new("Simulation", "Live simulation (Full handoff)"),
                        new("UnavailableSim", "Simulation (No one available)"),
                        new("Assistant", "Assistant (Talk to a person)"),
                        new("Transferring", "Transferring (Travel beam)"),
                        new("Connected", "Connected (Specialist joined)"),
                        new("Resolved", "Resolved (Closed thread)"),
                        new("Unavailable", "Unavailable (Try again)"),
                    ]),
                new PlaygroundKnob("ShowsComposer", PlaygroundKnobKind.Switch, true, Group: "Controls"),
                new PlaygroundKnob("AllowsRequestHuman", PlaygroundKnobKind.Switch, true, Group: "Controls"),
                new PlaygroundKnob("IsSummaryExpanded", PlaygroundKnobKind.Switch, true, Group: "Controls"),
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
                bool showsComposer = KnobBool(values, "ShowsComposer", true);
                bool allowsHuman = KnobBool(values, "AllowsRequestHuman", true);
                bool summaryOpen = KnobBool(values, "IsSummaryExpanded", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var handoff = new AgentHandoff
                {
                    Key = FormattableString.Invariant($"ah-pg-{scenario}-{showsComposer}-{allowsHuman}-{summaryOpen}-{motion}"),
                    Title = "Invoice #INV-4821",
                    Subtitle = "Northwind Labs billing support",
                    ReplyEstimate = "2 min",
                    ShowsComposer = showsComposer,
                    AllowsRequestHuman = allowsHuman,
                    IsSummaryExpanded = summaryOpen,
                    MotionLevelOverride = motion,
                };

                switch (scenario)
                {
                    case "Simulation":
                        handoff.Simulation = AgentHandoffSimulation.CreateDefault(AgentHandoffScenario.Handoff);
                        break;
                    case "UnavailableSim":
                        handoff.Simulation = AgentHandoffSimulation.CreateDefault(AgentHandoffScenario.Unavailable);
                        break;
                    case "Assistant":
                        handoff.Stage = AgentHandoffStage.Assistant;
                        handoff.Messages = BuildAssistantSnapshot();
                        break;
                    case "Transferring":
                        handoff.Stage = AgentHandoffStage.Transferring;
                        handoff.Messages = BuildAssistantSnapshot();
                        handoff.AgentMessages = [new(AgentHandoffSender.Customer, "Card ending in 4242 if that helps match the duplicate.", "10:15")];
                        handoff.Summary = BuildSampleSummary();
                        break;
                    case "Connected":
                        handoff.Stage = AgentHandoffStage.Connected;
                        handoff.Messages = BuildAssistantSnapshot();
                        handoff.AgentMessages = BuildConnectedAgentMessages();
                        handoff.Summary = BuildSampleSummary();
                        handoff.Agent = new AgentHandoffAgent("Elena Park", "Billing Specialist", "10:16");
                        handoff.Typing = AgentHandoffTyping.Agent;
                        break;
                    case "Resolved":
                        handoff.Stage = AgentHandoffStage.Resolved;
                        handoff.Messages = BuildAssistantSnapshot();
                        handoff.AgentMessages = BuildResolvedAgentMessages();
                        handoff.Summary = BuildSampleSummary();
                        handoff.Agent = new AgentHandoffAgent("Elena Park", "Billing Specialist", "10:16");
                        break;
                    case "Unavailable":
                        handoff.Stage = AgentHandoffStage.Unavailable;
                        handoff.Messages = BuildAssistantSnapshot();
                        handoff.Summary = BuildSampleSummary();
                        break;
                }

                return handoff;
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Simulation");
                bool showsComposer = KnobBool(values, "ShowsComposer", true);
                bool allowsHuman = KnobBool(values, "AllowsRequestHuman", true);
                bool summaryOpen = KnobBool(values, "IsSummaryExpanded", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AgentHandoff");
                sb.AppendLine("    Title=\"Invoice #INV-4821\"");
                sb.AppendLine("    Subtitle=\"Northwind Labs billing support\"");
                if (scenario is "Simulation" or "UnavailableSim")
                {
                    string sc = scenario == "UnavailableSim" ? "AgentHandoffScenario.Unavailable" : "AgentHandoffScenario.Handoff";
                    sb.AppendLine($"    Simulation=\"@AgentHandoffSimulation.CreateDefault({sc})\"");
                }
                else
                {
                    sb.AppendLine($"    Stage=\"AgentHandoffStage.{scenario}\"");
                }
                if (!showsComposer) sb.AppendLine("    ShowsComposer=\"false\"");
                if (!allowsHuman) sb.AppendLine("    AllowsRequestHuman=\"false\"");
                if (!summaryOpen) sb.AppendLine("    IsSummaryExpanded=\"false\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Simulation");
                bool showsComposer = KnobBool(values, "ShowsComposer", true);
                bool allowsHuman = KnobBool(values, "AllowsRequestHuman", true);
                bool summaryOpen = KnobBool(values, "IsSummaryExpanded", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AgentHandoff");
                sb.AppendLine("{");
                sb.AppendLine("    Title = \"Invoice #INV-4821\",");
                sb.AppendLine("    Subtitle = \"Northwind Labs billing support\",");
                if (scenario is "Simulation" or "UnavailableSim")
                {
                    string sc = scenario == "UnavailableSim" ? "AgentHandoffScenario.Unavailable" : "AgentHandoffScenario.Handoff";
                    sb.AppendLine($"    Simulation = AgentHandoffSimulation.CreateDefault({sc}),");
                }
                else
                {
                    sb.AppendLine($"    Stage = AgentHandoffStage.{scenario},");
                }
                if (!showsComposer) sb.AppendLine("    ShowsComposer = false,");
                if (!allowsHuman) sb.AppendLine("    AllowsRequestHuman = false,");
                if (!summaryOpen) sb.AppendLine("    IsSummaryExpanded = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live AI-to-human escalation simulation",
                    "Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: watch the assistant stream answers in 3–8 word chunks (140 ms linear fade), hand off with a collapsible summary and animated 1.6 s travelling Accent dot + beam, connect a human specialist with breathing typing dots, and resolve the thread—or jump in at any point with Talk to a person, Cancel, Try again, or the composer.",
                    _ => Preview(),
                    """
                    new AgentHandoff
                    {
                        Title = "Order NW-48213",
                        Subtitle = "Northwind",
                        AssistantName = "Assistant",
                        AssistantModel = "Claude Sonnet 5.5",
                        ProviderName = "Intercom",
                        ReplyEstimate = "2 min",
                        Simulation = AgentHandoffSimulation.CreateOrderSupport(),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Controlled stage switcher & interactive escalation",
                    "Drive every stage from your support backend by setting Stage explicitly. Switch stages below or interact with Talk to a person, Cancel, Try again, summary collapse, and composer send.",
                    _ => new ControlledAgentHandoffDemo(),
                    """
                    Node BuildExample()
                    {
                        var handoff = new AgentHandoff
                        {
                            Stage = AgentHandoffStage.Assistant,
                            Title = "Invoice #INV-4821",
                            Subtitle = "Northwind Home support",
                            Agent = new AgentHandoffAgent("Jordan Reyes", "Support specialist", "14:05"),
                            Summary = new AgentHandoffSummary(
                                "Duplicate $240 charge on invoice #INV-4821.",
                                new AgentHandoffSummaryField("Workspace", "Northwind Labs (Pro)"),
                                new AgentHandoffSummaryField("Priority", "Refund approval")),
                        };
                        handoff.OnHumanRequested = () => handoff.Stage = AgentHandoffStage.Transferring;
                        handoff.OnCancelTransfer = () => handoff.Stage = AgentHandoffStage.Assistant;
                        handoff.OnRetry = () => handoff.Stage = AgentHandoffStage.Transferring;
                        return handoff;
                    }
                    """),
                new ComponentDemoSection(
                    "Compact responsive card (< 400 px)",
                    "Below 400 px card width, header/thread/composer paddings tighten automatically and message bubbles widen from 80% to 92% with zero DOM rebuilds.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[356px]",
                                Children =
                                [
                                    new AgentHandoff
                                    {
                                        CardHeight = 460f,
                                        Title = "Order NW-48213",
                                        Subtitle = "Compact thread",
                                        Stage = AgentHandoffStage.Transferring,
                                        ReplyEstimate = "2 min",
                                        Messages = BuildAssistantSnapshot(),
                                        Summary = BuildSampleSummary(),
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "max-w-[356px]",
                        Children = [new AgentHandoff { Stage = AgentHandoffStage.Transferring, ReplyEstimate = "2 min" }],
                    };
                    """),
            ],
            [
                new("Stage", "AgentHandoffStage?", "null", "Lifecycle stage: Assistant, Transferring, Connected (Human), Resolved, or Unavailable. Leave null to run uncontrolled or play Simulation."),
                new("Simulation", "AgentHandoffSimulation?", "null", "Scripted replay simulation with 3–8 word chunked streaming, Thinking shimmer, Transferring travel beam, breathing typing dots, and Unavailable/Retry."),
                new("Messages / AgentMessages", "IReadOnlyList<AgentHandoffMessage>?", "Default / empty", "Assistant conversation before the handoff card and notes/specialist conversation after the card."),
                new("Summary / SummaryFields", "AgentHandoffSummary? / IReadOnlyList<AgentHandoffSummaryField>?", "Default summary", "Structured issue & key-value facts displayed inside the spring-animated collapsible handoff card."),
                new("Agent / HumanAgentName", "AgentHandoffAgent? / string", "Elena Park", "Specialist profile (name, role, joined time, avatar initials) shown on the join step, handoff card, and header."),
                new("Typing", "AgentHandoffTyping", "None", "Assistant renders the 1.8 s shimmering Thinking line; Agent renders 3 breathing 6 px typing dots."),
                new("Labels", "AgentHandoffLabels", "Default", "Complete localization table for all visible labels, placeholders, card text, and screen-reader announcements."),
                new("OnHumanRequested / OnCancelTransfer / OnRetry / OnSend", "Callbacks", "null", "Interactive callbacks for escalation, transfer cancellation, unavailable retry, and composer sends."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use AgentHandoff whenever an AI support assistant needs to smoothly escalate a conversation to a human specialist while preserving full conversation history, structured context summary, live transfer progress, and seamless specialist takeover.");
    }

    private sealed partial class ControlledAgentHandoffDemo : Component
    {
        private readonly State<AgentHandoffStage> _stage = new(AgentHandoffStage.Assistant);
        private readonly State<string> _eventLog = new("Click 'Talk to a person' inside the thread or switch stages above.");

        protected override Node Build()
        {
            var stage = _stage.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-1.5",
                        Children =
                        [
                            StageChip("Assistant", AgentHandoffStage.Assistant, stage),
                            StageChip("Transferring", AgentHandoffStage.Transferring, stage),
                            StageChip("Connected", AgentHandoffStage.Connected, stage),
                            StageChip("Resolved", AgentHandoffStage.Resolved, stage),
                            StageChip("Unavailable", AgentHandoffStage.Unavailable, stage),
                        ],
                    },
                    new UIText(_eventLog.Value) { Class = "text-xs text-muted" },
                    new AgentHandoff
                    {
                        CardHeight = 480f,
                        Stage = stage,
                        Title = "Order NW-48213",
                        Subtitle = "Northwind Home support",
                        ReplyEstimate = "2 min",
                        Messages = BuildAssistantSnapshot(),
                        AgentMessages = stage switch
                        {
                            AgentHandoffStage.Transferring => [new(AgentHandoffSender.Customer, "Card ending in 4242 if that helps.", "10:15")],
                            AgentHandoffStage.Connected => BuildConnectedAgentMessages(),
                            AgentHandoffStage.Resolved => BuildResolvedAgentMessages(),
                            _ => [],
                        },
                        Typing = stage == AgentHandoffStage.Connected ? AgentHandoffTyping.Agent : AgentHandoffTyping.None,
                        Summary = BuildSampleSummary(),
                        Agent = new AgentHandoffAgent("Jordan Reyes", "Support specialist", "14:05"),
                        OnHumanRequested = () =>
                        {
                            _stage.Value = AgentHandoffStage.Transferring;
                            _eventLog.Value = "OnHumanRequested -> Stage = Transferring";
                        },
                        OnCancelTransfer = () =>
                        {
                            _stage.Value = AgentHandoffStage.Assistant;
                            _eventLog.Value = "OnCancelTransfer -> Stage = Assistant";
                        },
                        OnRetry = () =>
                        {
                            _stage.Value = AgentHandoffStage.Transferring;
                            _eventLog.Value = "OnRetry -> Stage = Transferring";
                        },
                        OnSend = txt => _eventLog.Value = "OnSend -> \"" + txt + "\"",
                    },
                ],
            };
        }

        private UIButton StageChip(string label, AgentHandoffStage target, AgentHandoffStage current)
        {
            bool active = target == current;
            return new UIButton(label)
            {
                Key = "chip-" + label,
                Class = active
                    ? "inline-flex h-7 cursor-pointer items-center rounded-pill border border-accent bg-accent px-3 text-xs font-medium text-accent-foreground"
                    : "inline-flex h-7 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                OnClick = _ =>
                {
                    _stage.Value = target;
                    _eventLog.Value = "Switched controlled stage to " + label;
                },
            };
        }
    }

    private static IReadOnlyList<AgentHandoffMessage> BuildAssistantSnapshot() =>
    [
        new("s-m1", AgentHandoffSender.Customer, "You", "We were double-charged on invoice #INV-4821 after upgrading seats.", "10:14"),
        new("s-m2", AgentHandoffSender.Assistant, "Arc Support AI", "I checked invoice #INV-4821 and confirmed two $240 charges within 4 minutes. Refunds over $200 require a billing specialist—would you like me to hand this off with full context?", "10:14"),
    ];

    private static IReadOnlyList<AgentHandoffMessage> BuildConnectedAgentMessages() =>
    [
        new("s-a1", AgentHandoffSender.Customer, "You", "Card ending in 4242 if that helps match the duplicate.", "10:15"),
        new("s-a2", AgentHandoffSender.Agent, "Elena Park", "Hi! I reviewed the summary from Arc AI and pulled up both authorizations for #INV-4821.", "10:16"),
    ];

    private static IReadOnlyList<AgentHandoffMessage> BuildResolvedAgentMessages() =>
    [
        new("s-a1", AgentHandoffSender.Customer, "You", "Card ending in 4242 if that helps match the duplicate.", "10:15"),
        new("s-a2", AgentHandoffSender.Agent, "Elena Park", "Hi! I reviewed the summary from Arc AI and issued the full $240 refund for #INV-4821.", "10:16"),
        new("s-a3", AgentHandoffSender.Customer, "You", "Thank you!", "10:17"),
        new("s-a4", AgentHandoffSender.Agent, "Elena Park", "Happy to help—I've attached your confirmation receipt and marked this resolved.", "10:17"),
    ];

    private static AgentHandoffSummary BuildSampleSummary() => new(
        "Duplicate $240 charge on invoice #INV-4821 after seat upgrade; refund over $200 requires specialist approval.",
        new AgentHandoffSummaryField("Workspace", "Northwind Labs (Pro)"),
        new AgentHandoffSummaryField("Invoice", "#INV-4821 · $240 duplicate"),
        new AgentHandoffSummaryField("Verification", "Billing admin confirmed"),
        new AgentHandoffSummaryField("Priority", "High · Refund approval"));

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
