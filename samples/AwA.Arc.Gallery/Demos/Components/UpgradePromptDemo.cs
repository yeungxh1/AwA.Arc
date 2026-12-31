using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="UpgradePrompt"/>,
/// overriding <c>"upgrade-prompt"</c> and its <c>special-ai-platform</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class UpgradePromptDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("upgrade-prompt", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "UpgradePrompt",
            new SpecialDemoItem(
                "UpgradePrompt",
                "1:1 Arc quota-limit upgrade card: clipped spring usage meter, rolling price odometer, gliding Monthly ↔ Yearly toggle with savings badge, constant-height Offer/Success/Reminder panels, async spinner & error recovery, and 0 per-frame DOM rebuilds.",
                static () => UpgradePrompt.CreateExports()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "UpgradePrompt",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "NearLimit",
                    Group: "Usage",
                    Choices:
                    [
                        new("NearLimit", "Near Limit (480 / 500)"),
                        new("AtLimit", "At Limit (500 / 500)"),
                        new("EuroDecimal", "EUR Decimal (€24.50 / €19.50)"),
                        new("Empty", "Empty (Plan = null)"),
                    ]),
                new PlaygroundKnob(
                    "Interval",
                    PlaygroundKnobKind.Choice,
                    "Yearly",
                    Group: "Billing",
                    Choices:
                    [
                        new("Yearly", "Yearly (Save Badge)"),
                        new("Monthly", "Monthly"),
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
                string scenario = KnobString(values, "Scenario", "NearLimit");
                string intervalStr = KnobString(values, "Interval", "Yearly");
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var interval = intervalStr == "Monthly" ? UpgradePromptInterval.Monthly : UpgradePromptInterval.Yearly;
                string key = FormattableString.Invariant($"up-pg-{scenario}-{intervalStr}-{motion}");

                if (scenario == "Empty")
                {
                    return new UpgradePrompt
                    {
                        Key = key,
                        Plan = null,
                        MotionLevelOverride = motion,
                    };
                }

                if (scenario == "EuroDecimal")
                {
                    return new UpgradePrompt
                    {
                        Key = key,
                        Used = 500,
                        Limit = 500,
                        Unit = "generations",
                        ResetsOn = "Dec 1",
                        Interval = interval,
                        Plan = BuildEuroPlan().Value,
                        MotionLevelOverride = motion,
                    };
                }

                bool atLimit = scenario == "AtLimit";
                return new UpgradePrompt
                {
                    Key = key,
                    Used = atLimit ? 500 : 480,
                    Limit = 500,
                    Unit = "AI credits",
                    ResetsOn = "Nov 1",
                    Interval = interval,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "NearLimit");
                string intervalStr = KnobString(values, "Interval", "Yearly");
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new UpgradePrompt");
                sb.AppendLine("{");
                if (scenario == "Empty")
                {
                    sb.AppendLine("    Plan = null,");
                }
                else if (scenario == "EuroDecimal")
                {
                    sb.AppendLine("    Used = 500,");
                    sb.AppendLine("    Limit = 500,");
                    sb.AppendLine("    Unit = \"generations\",");
                    sb.AppendLine("    ResetsOn = \"Dec 1\",");
                    sb.AppendLine($"    Plan = {BuildEuroPlan().Code},");
                }
                else
                {
                    sb.AppendLine(scenario == "AtLimit" ? "    Used = 500," : "    Used = 480,");
                    sb.AppendLine("    Limit = 500,");
                    sb.AppendLine("    Unit = \"AI credits\",");
                    sb.AppendLine("    ResetsOn = \"Nov 1\",");
                }
                if (intervalStr != "Yearly") sb.AppendLine("    Interval = UpgradePromptInterval.Monthly,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Compare billing intervals after reaching the export limit. Try the simulated upgrade or choose Maybe later.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children = [UpgradePrompt.CreateExports()],
                    },
                    "UpgradePrompt.CreateExports();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Async UpgradeHandler & Error Recovery",
                    "Demonstrates a real async UpgradeHandler: toggle simulated payment failure to see the Danger CircleAlert message appear in the reserved billing-note slot without shifting card height, then retry cleanly.",
                    _ => new AsyncUpgradeErrorDemo(),
                    """
                    Node BuildExample()
                    {
                        int attempts = 0;
                        return new UpgradePrompt
                        {
                            Used = 500,
                            Limit = 500,
                            UpgradeHandler = async (selection, ct) =>
                            {
                                await Task.Delay(700, ct);
                                if (++attempts == 1) throw new InvalidOperationException("Card was declined. Update billing details.");
                            },
                        };
                    }
                    """),
            ],
            [
                new("Used / Limit", "double", "480 / 500", "Current usage and limit driving the clipped spring meter bar and Warning/Accent tone."),
                new("Unit / ResetsOn", "string", "\"AI credits\" / \"Nov 1\"", "Plural unit name and reset date used in the header, meter, reminder, and live announcements."),
                new("Plan", "UpgradePromptPlan?", "Default Pro plan", "Offered plan with monthly/yearly prices, currency, unlocks, and new limits. Set explicitly to null for the empty state."),
                new("Interval", "UpgradePromptInterval", "Yearly", "Active billing cadence (Monthly or Yearly) driving the gliding pill and rolling price odometer."),
                new("UpgradeHandler", "Func<UpgradePromptSelection, CancellationToken, Task>?", "null (simulated)", "Async upgrade handler; throwing displays the error in the reserved billing-note slot with Try again."),
                new("SimulatedDuration", "TimeSpan", "1100 ms", "Duration of the built-in simulated upgrade when UpgradeHandler is null."),
                new("Labels", "UpgradePromptLabels", "Default", "Complete localization table for all copy, notes, buttons, and polite screen-reader announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static AiPreview.Example<UpgradePromptPlan> BuildEuroPlan() =>
        AiPreview.Capture<UpgradePromptPlan>(new(
        "Studio",
        24.50m,
        19.50m,
        2500.0,
        [
            new("e-1", "2,500 high-resolution generations / month", ArcIcons.Sparkles),
            new("e-2", "Commercial license & priority GPU queue", ArcIcons.Zap),
            new("e-3", "Shared team brand kits & webhooks", ArcIcons.Check),
        ],
        CurrencySymbol: "€",
        Limits:
        [
            new("Generations", "2,500 / month"),
            new("GPU queue", "Priority"),
            new("Team seats", "Up to 10"),
        ],
        Currency: "EUR"));

    private sealed partial class AsyncUpgradeErrorDemo : Component
    {
        private readonly State<bool> _failNext = new(true);
        private UpgradePrompt? _prompt;

        protected override Node Build()
        {
            bool fail = _failNext.Value;
            return new Div
            {
                Class = "flex flex-col items-center gap-4 w-full",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                                OnClick = _ => _failNext.Value = !fail,
                                Children = [new UIText(fail ? "Handler mode: Fail (Declined)" : "Handler mode: Succeed")],
                            },
                            new UIButton
                            {
                                Class = "rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                                OnClick = _ => _prompt?.Reset(),
                                Children = [new UIText("Reset card")],
                            },
                        ],
                    },
                    new UpgradePrompt
                    {
                        Used = 500,
                        Limit = 500,
                        Unit = "AI credits",
                        ResetsOn = "Nov 1",
                        OnReady = p => _prompt = p,
                        UpgradeHandler = async (_, ct) =>
                        {
                            await Task.Delay(550, ct);
                            if (_failNext.Peek())
                            {
                                throw new InvalidOperationException("Card was declined. Update payment method and try again.");
                            }
                        },
                    },
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
