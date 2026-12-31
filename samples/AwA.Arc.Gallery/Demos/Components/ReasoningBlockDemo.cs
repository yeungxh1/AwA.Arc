using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ReasoningBlock"/>,
/// overriding <c>"reasoning-block"</c> and its <c>special-ai-agents</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ReasoningBlockDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("reasoning-block", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "ReasoningBlock",
            new SpecialDemoItem(
                "ReasoningBlock",
                "1:1 Arc collapsible chain-of-thought block: shimmering Thinking label with Lift swap & live elapsed timer, 2-line gliding streaming preview, 0.26 s spring drawer with vertical hairline rail & hollow dots, Stop/Retry/Copy morph, AutoCollapse, and 0 per-frame DOM rebuilds.",
                static () => new ReasoningLiveShowcase()));
    }

    private static string ExampleReasoning(string status) =>
        status switch
        {
            "Thinking" => "**Inspecting webhook handler**\n\n" +
                "The billing endpoint verifies the Stripe signature, then invokes fulfillOrder synchronously while rendering the receipt PDF before returning HTTP 200.\n\n" +
                "**Evaluating idempotency path**\n\n" +
                "Checking processed_events table constraints and retry backoff windows across worker replicas.",
            "Stopped" => "**Reading the webhook handler**\n\nThe handler in api/billing/webhook.ts checks the signature and then calls fulfillOrder for every invoice.paid event.\n\n" +
                "**Checking when Stripe retries**\n\nStripe sends an event again when the endpoint times out or answers with an error.",
            "Error" => "**Reading the webhook handler**\n\nThe handler in api/billing/webhook.ts checks the signature and calls fulfillOrder synchronously.",
            _ => ReasoningBlockText.DefaultReasoning,
        };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ReasoningBlock",
            [
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "Simulation",
                    Group: "State",
                    Choices:
                    [
                        new("Simulation", "Live Simulation"),
                        new("Thinking", "Thinking (live timer)"),
                        new("Done", "Done (Thought for 7s)"),
                        new("Stopped", "Stopped (after 4s)"),
                        new("Error", "Error (Interrupted)"),
                        new("Empty", "Empty (Thought process)"),
                    ]),
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Card",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Card", "Card (16 px frame)"),
                        new("Plain", "Plain (flush inline)"),
                        new("Minimal", "Minimal (subtle panel)"),
                    ]),
                new PlaygroundKnob("IsExpanded", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("AllowsStop", PlaygroundKnobKind.Switch, true, Group: "Actions"),
                new PlaygroundKnob("AutoCollapse", PlaygroundKnobKind.Switch, false, Group: "Actions"),
                new PlaygroundKnob("ShowReplay", PlaygroundKnobKind.Switch, true, Group: "Actions"),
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
                string statusKey = KnobString(values, "Status", "Simulation");
                var variant = ParseVariant(KnobString(values, "Variant", "Card"));
                bool expanded = KnobBool(values, "IsExpanded", false);
                bool allowsStop = KnobBool(values, "AllowsStop", true);
                bool autoCollapse = KnobBool(values, "AutoCollapse", false);
                bool showReplay = KnobBool(values, "ShowReplay", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var block = new ReasoningBlock
                {
                    Key = FormattableString.Invariant($"rb-pg-{statusKey}-{variant}-{expanded}-{allowsStop}-{autoCollapse}-{showReplay}-{motion}"),
                    Variant = variant,
                    IsExpanded = expanded,
                    AllowsStop = allowsStop,
                    AutoCollapse = autoCollapse,
                    ShowReplay = showReplay,
                    MotionLevelOverride = motion,
                };

                switch (statusKey)
                {
                    case "Thinking":
                        block.Status = ReasoningStatus.Thinking;
                        block.Reasoning = ExampleReasoning(statusKey);
                        break;
                    case "Done":
                        block.Status = ReasoningStatus.Done;
                        block.Elapsed = TimeSpan.FromSeconds(7);
                        block.Reasoning = ReasoningBlockText.DefaultReasoning;
                        break;
                    case "Stopped":
                        block.Status = ReasoningStatus.Stopped;
                        block.Elapsed = TimeSpan.FromSeconds(4);
                        block.Reasoning = ExampleReasoning(statusKey);
                        break;
                    case "Error":
                        block.Status = ReasoningStatus.Error;
                        block.Reasoning = ExampleReasoning(statusKey);
                        block.ErrorText = "Upstream reasoning stream closed unexpectedly (HTTP 504 after 11.2s).";
                        break;
                    case "Empty":
                        block.AutoPlay = false;
                        break;
                    default:
                        block.Simulation = ReasoningBlockSimulation.CreateDefault();
                        break;
                }

                return new Div
                {
                    Class = "mx-auto flex w-full max-w-2xl justify-center py-2",
                    Children = [block],
                };
            },
            values =>
            {
                string statusKey = KnobString(values, "Status", "Simulation");
                string variant = KnobString(values, "Variant", "Card");
                bool expanded = KnobBool(values, "IsExpanded", false);
                bool allowsStop = KnobBool(values, "AllowsStop", true);
                bool autoCollapse = KnobBool(values, "AutoCollapse", false);
                bool showReplay = KnobBool(values, "ShowReplay", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new ReasoningBlock");
                sb.AppendLine("{");
                if (statusKey == "Simulation")
                {
                    sb.AppendLine("    Simulation = ReasoningBlockSimulation.CreateDefault(),");
                }
                else if (statusKey == "Empty")
                {
                    sb.AppendLine("    AutoPlay = false,");
                }
                else
                {
                    sb.AppendLine($"    Status = ReasoningStatus.{statusKey},");
                    if (statusKey == "Done") sb.AppendLine("    Elapsed = TimeSpan.FromSeconds(7),");
                    if (statusKey == "Stopped") sb.AppendLine("    Elapsed = TimeSpan.FromSeconds(4),");
                    if (statusKey == "Error") sb.AppendLine("    ErrorText = \"Upstream reasoning stream closed unexpectedly (HTTP 504 after 11.2s).\",");
                    string reasoning = statusKey == "Done" ? "ReasoningBlockText.DefaultReasoning" : AiPreview.Quote(ExampleReasoning(statusKey));
                    sb.AppendLine($"    Reasoning = {reasoning},");
                }
                if (variant != "Card") sb.AppendLine($"    Variant = ReasoningBlockVariant.{variant},");
                if (expanded) sb.AppendLine("    IsExpanded = true,");
                if (!allowsStop) sb.AppendLine("    AllowsStop = false,");
                if (autoCollapse) sb.AppendLine("    AutoCollapse = true,");
                if (showReplay) sb.AppendLine("    ShowReplay = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live streaming chain-of-thought",
                    "Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: a 1.8 s bell-band shimmering label counts whole seconds while the latest reasoning glides upward in a fixed 2-line preview, then settles into \"Thought for Ns\" with a spring-animated vertical rail and Copy confirmation morph.",
                    _ => new ReasoningLiveShowcase(),
                    """
                    ReasoningBlockSimulation.CreateWebhookExample(ReasoningStatus.Done);
                    """,
                    IsHero: true,
                    Playground: playground),

                new ComponentDemoSection(
                    "Settled multi-step rail & footer",
                    "Expanded finished block showing the 16 px vertical hairline rail with 7 px hollow dots (first line starts at the dot center, last ends at the dot center), medium headings over wrapped secondary prose, and the 32 px Done footer with an icon-only Copy → Check button.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl justify-center py-2",
                        Children =
                        [
                            new ReasoningBlock
                            {
                                Status = ReasoningStatus.Done,
                                Elapsed = TimeSpan.FromSeconds(7),
                                Reasoning = ReasoningBlockText.DefaultReasoning,
                                IsExpanded = true,
                            },
                        ],
                    },
                    """
                    new ReasoningBlock
                    {
                        Status = ReasoningStatus.Done,
                        Elapsed = TimeSpan.FromSeconds(7),
                        Reasoning = ReasoningBlockText.DefaultReasoning,
                        IsExpanded = true,
                    };
                    """),

                new ComponentDemoSection(
                    "Stopped, Error & Empty states",
                    "Every lifecycle outcome matches TKCode.Arc: Stopped preserves partial reasoning with \"Stopped after 4s\" and a square status mark; Error swaps the sparkle for a Danger alert glyph with Retry and inline reason text (no footer); an empty block reads \"Thought process\" with nothing to expand.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl flex-col gap-3 py-2",
                        Children =
                        [
                            new ReasoningBlock
                            {
                                Status = ReasoningStatus.Stopped,
                                Elapsed = TimeSpan.FromSeconds(4),
                                Reasoning = "**Reading the webhook handler**\n\nChecked signature verification before stopping.",
                                IsExpanded = true,
                            },
                            new ReasoningBlock
                            {
                                Status = ReasoningStatus.Error,
                                Reasoning = "**Checking when Stripe retries**\n\nLogs show fulfillOrder taking 11 seconds.",
                                ErrorText = "The connection dropped before reasoning completed.",
                                IsExpanded = true,
                            },
                            new ReasoningBlock
                            {
                                AutoPlay = false,
                            },
                        ],
                    },
                    """
                    new ReasoningBlock
                    {
                        Status = ReasoningStatus.Error,
                        Reasoning = "Partial reasoning...",
                        ErrorText = "The connection dropped before reasoning completed.",
                        IsExpanded = true,
                    };
                    """),

                new ComponentDemoSection(
                    "Plain inline variant & localization",
                    "ReasoningBlockVariant.Plain drops the card border and side padding to sit flush inside an assistant reply bubble, and ReasoningBlockLabels replaces every visible word and duration formatter.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl flex-col gap-4 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "rounded-[16px] border border-border-subtle bg-surface-muted/30 px-4 py-3 flex flex-col gap-2",
                                Children =
                                [
                                    new ReasoningBlock
                                    {
                                        Variant = ReasoningBlockVariant.Plain,
                                        Status = ReasoningStatus.Done,
                                        Elapsed = TimeSpan.FromSeconds(65),
                                        Reasoning = ReasoningBlockText.DefaultReasoning,
                                        IsExpanded = false,
                                    },
                                    new UIText("Record event.id in a processed_events table inside the fulfillment transaction and move PDF generation to an async queue.")
                                    {
                                        Class = "text-sm leading-relaxed text-foreground",
                                    },
                                ],
                            },
                            new ReasoningBlock
                            {
                                Status = ReasoningStatus.Done,
                                Elapsed = TimeSpan.FromSeconds(12),
                                IsExpanded = true,
                                Steps =
                                [
                                    new ReasoningStep("Analyse du webhook", "Vérification de la signature Stripe et détection de l'absence d'idempotence."),
                                    new ReasoningStep("Plan de correction", "Enregistrer event.id dans la même transaction et déporter le rendu PDF."),
                                ],
                                Labels = new ReasoningBlockLabels
                                {
                                    Thought = "Réfléchi",
                                    Duration = static s => FormattableString.Invariant($"pendant {s}s"),
                                    Done = "Terminé",
                                    CopyReasoning = "Copier le raisonnement",
                                    Show = "Afficher le raisonnement",
                                    Hide = "Masquer le raisonnement",
                                },
                            },
                        ],
                    },
                    """
                    new ReasoningBlock
                    {
                        Variant = ReasoningBlockVariant.Plain,
                        Status = ReasoningStatus.Done,
                        Elapsed = TimeSpan.FromSeconds(65),
                        Reasoning = ReasoningBlockText.DefaultReasoning,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Status", "ReasoningStatus?", "null (auto/Done)", "Explicit lifecycle state: Idle, Thinking, Done, Stopped, or Error."),
                new ApiPropSpec("Variant", "ReasoningBlockVariant", "Card", "Visual chrome density: Card (16 px surface), Plain (flush inline), or Minimal."),
                new ApiPropSpec("Reasoning", "string?", "null", "Single growing reasoning string; blank lines split paragraphs and **Heading** / ## Heading start steps."),
                new ApiPropSpec("Steps", "IReadOnlyList<ReasoningStep>?", "null", "Structured chain-of-thought steps rendered on the 16 px vertical hairline rail."),
                new ApiPropSpec("Elapsed / ElapsedSeconds", "TimeSpan? / double?", "null (live)", "Explicit thinking duration; null counts live seconds while thinking and preserves the count after."),
                new ApiPropSpec("IsExpanded", "bool", "false", "Controls whether the full reasoning rail body is expanded."),
                new ApiPropSpec("Simulation", "ReasoningBlockSimulation?", "null", "Deterministic 3 words / 45 ms playback simulation when the block has no own data."),
                new ApiPropSpec("AllowsStop", "bool", "true", "Displays the Stop pill button while thinking and invokes OnStop."),
                new ApiPropSpec("AutoCollapse / AutoCollapseDelay", "bool / TimeSpan", "false / 450 ms", "Automatically folds an expanded drawer after transitioning from Thinking to Done."),
                new ApiPropSpec("ShowReplay", "bool", "false", "Optionally shows a Replay pill button in the head once settled."),
                new ApiPropSpec("ErrorText", "string?", "null", "Reason text rendered at the end of the body when Status is Error."),
                new ApiPropSpec("Mark / MarkColor", "SvgDocument? / Color?", "Sparkles / Accent", "18 px head mark glyph and color (switches to CircleAlert in Danger on Error)."),
                new ApiPropSpec("Labels", "ReasoningBlockLabels", "Default", "All visible copy, duration formatters, and screen-reader labels."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Per-instance Full / Reduced / Off motion compliance override."),
                new ApiPropSpec("OnExpandedChanged / OnStop / OnRetry / OnCopied", "Action callbacks", "null", "Interactive lifecycle callbacks for expand/collapse, Stop, Retry/Replay, and Copy."),
            ],
            "1:1 fidelity Arc collapsible chain-of-thought ReasoningBlock built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.");
    }

    private sealed partial class ReasoningLiveShowcase : Component
    {
        private readonly State<int> _selected = new(1);

        protected override Node Build()
        {
            int selected = _selected.Value;
            var status = selected switch
            {
                0 => ReasoningStatus.Thinking,
                2 => ReasoningStatus.Error,
                _ => ReasoningStatus.Done,
            };
            var block = selected == 0
                ? ReasoningBlockSimulation.CreateLiveTour()
                : ReasoningBlockSimulation.CreateWebhookExample(status, () => _selected.Value = 0);
            block.Key = selected;
            return new Div
            {
                Class = "flex w-full min-w-0 min-h-[372px] flex-col items-center gap-5",
                Children =
                [
                    AiPreview.Tabs(["Live", "Finished", "Interrupted"], selected, i => _selected.Value = i, "Reasoning state"),
                    block,
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ReasoningBlockVariant ParseVariant(string value) => value switch
    {
        "Plain" => ReasoningBlockVariant.Plain,
        "Minimal" => ReasoningBlockVariant.Minimal,
        _ => ReasoningBlockVariant.Card,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
