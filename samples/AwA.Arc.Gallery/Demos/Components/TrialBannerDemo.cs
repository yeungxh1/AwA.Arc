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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="TrialBanner"/>,
/// overriding <c>"trial-banner"</c> and its <c>special-ai-platform</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class TrialBannerDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("trial-banner", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "TrialBanner",
            new SpecialDemoItem(
                "TrialBanner",
                "1:1 Arc trial status banner, sidebar card & header pill popover: 0.24 s bounce-free countdown ring, 0.33 s stage morph, calendar-aware snooze menu, async checkout spinner, and 0 per-frame DOM rebuilds.",
                static () => new TrialBanner
                {
                    Variant = TrialBannerVariant.Card,
                    Plan = "Pro",
                    Workspace = "Arc Studio",
                    LossSummary = "SAML SSO and 14 seats",
                    DaysLeft = 4,
                    TrialDays = 14,
                    WarnAt = 5,
                }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "TrialBanner",
            [
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Banner",
                    Group: "Presentation",
                    Choices:
                    [
                        new("Banner", "Banner (Slim Row)"),
                        new("Card", "Card (Sidebar)"),
                        new("Pill", "Pill (Header + Popover)"),
                    ]),
                new PlaygroundKnob(
                    "Stage",
                    PlaygroundKnobKind.Choice,
                    "Active",
                    Group: "Trial State",
                    Choices:
                    [
                        new("Active", "Active (9 days left)"),
                        new("Warning", "Warning (2 days left)"),
                        new("Expired", "Expired (0 days left)"),
                        new("Upgraded", "Upgraded (Payment on file)"),
                        new("Empty", "Empty (No trial)"),
                    ]),
                new PlaygroundKnob(
                    "CollapseTo",
                    PlaygroundKnobKind.Choice,
                    "Pill",
                    Group: "Behavior",
                    Choices:
                    [
                        new("Pill", "Fold to Pill"),
                        new("None", "Render Nothing"),
                    ]),
                new PlaygroundKnob("IsDismissible", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("IsSnoozable", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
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
                var variant = ParseVariant(KnobString(values, "Variant", "Banner"));
                string stage = KnobString(values, "Stage", "Active");
                var collapseTo = KnobString(values, "CollapseTo", "Pill") == "None"
                    ? TrialBannerCollapse.None
                    : TrialBannerCollapse.Pill;
                bool dismissible = KnobBool(values, "IsDismissible", true);
                bool snoozable = KnobBool(values, "IsSnoozable", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                int? daysLeft = stage switch
                {
                    "Active" => 9,
                    "Warning" => 2,
                    "Expired" => 0,
                    "Upgraded" => 9,
                    _ => null,
                };
                bool upgraded = stage == "Upgraded";

                string key = FormattableString.Invariant(
                    $"tb-pg-{variant}-{stage}-{collapseTo}-{dismissible}-{snoozable}-{motion}");

                return new Div
                {
                    Class = "flex w-full justify-center py-2",
                    Children =
                    [
                        new TrialBanner
                        {
                            Key = key,
                            Variant = variant,
                            Plan = "Pro",
                            Workspace = "Arc Studio",
                            LossSummary = "SAML SSO and 14 seats",
                            DaysLeft = daysLeft,
                            TrialDays = 14,
                            WarnAt = 3,
                            IsUpgraded = upgraded,
                            CollapseTo = collapseTo,
                            IsDismissible = dismissible,
                            IsSnoozable = snoozable,
                            MotionLevelOverride = motion,
                        },
                    ],
                };
            },
            values =>
            {
                string variant = KnobString(values, "Variant", "Banner");
                string stage = KnobString(values, "Stage", "Active");
                string collapseTo = KnobString(values, "CollapseTo", "Pill");
                bool dismissible = KnobBool(values, "IsDismissible", true);
                bool snoozable = KnobBool(values, "IsSnoozable", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new TrialBanner");
                sb.AppendLine("{");
                sb.AppendLine($"    Variant = TrialBannerVariant.{variant},");
                sb.AppendLine("    Plan = \"Pro\",");
                sb.AppendLine("    Workspace = \"Arc Studio\",");
                sb.AppendLine("    LossSummary = \"SAML SSO and 14 seats\",");
                if (stage == "Empty") sb.AppendLine("    DaysLeft = null,");
                else if (stage == "Warning") sb.AppendLine("    DaysLeft = 2,");
                else if (stage == "Expired") sb.AppendLine("    DaysLeft = 0,");
                else sb.AppendLine("    DaysLeft = 9,");
                sb.AppendLine("    TrialDays = 14,");
                sb.AppendLine("    WarnAt = 3,");
                if (stage == "Upgraded") sb.AppendLine("    IsUpgraded = true,");
                if (collapseTo == "None") sb.AppendLine("    CollapseTo = TrialBannerCollapse.None,");
                if (!dismissible) sb.AppendLine("    IsDismissible = false,");
                if (!snoozable) sb.AppendLine("    IsSnoozable = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.AppendLine("};");
                return sb.ToString().TrimEnd();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Switch between Banner, Card, and Pill faces, step through Active, Warning, Expired, Upgraded, and Empty states, open the calendar-aware Snooze menu, or run the 900 ms checkout flow — every ring spring, copy crossfade, and stage morph runs with 0 per-frame DOM rebuilds.",
                    _ => new WorkspaceExample(),
                    "TrialBanner.CreateWorkspace();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Four Lifecycle Stages",
                    "Active uses Accent, Warning shifts surface to WarningSubtle and names the end day, Expired swaps the ring mark to a Lock and pauses features, and Upgraded fills the ring in Success with a Check.",
                    _ => BuildStagesShowcase(),
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 9, WarnAt = 3 },
                            new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 2, WarnAt = 3 },
                            new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 0, WarnAt = 3 },
                            new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 9, IsUpgraded = true },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Async Checkout & Error Recovery",
                    "Provide AddPaymentHandler to wire real Stripe/billing checkout. Returning upgrades the banner; throwing enters the Failed phase with Try again recovery and a polite live-region announcement.",
                    _ => new AsyncCheckoutDemo(),
                    """
                    Node BuildExample()
                    {
                        int attempts = 0;
                        return new TrialBanner
                        {
                            Variant = TrialBannerVariant.Card,
                            Plan = "Pro",
                            DaysLeft = 3,
                            WarnAt = 3,
                            AddPaymentHandler = async ct =>
                            {
                                await Task.Delay(700, ct);
                                if (++attempts == 1) throw new InvalidOperationException("Checkout failed.");
                            },
                        };
                    }
                    """),
                new ComponentDemoSection(
                    "Pill Variant & Popover Card",
                    "Compact 30 px header capsule with an 18 px countdown ring; clicking opens the 300 px feature card in a popover directly below.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-start justify-center gap-4 py-2",
                        Children =
                        [
                            new TrialBanner { Key = "pill-active", Variant = TrialBannerVariant.Pill, Plan = "Pro", DaysLeft = 9, TrialDays = 14, WarnAt = 3 },
                            new TrialBanner { Key = "pill-warn", Variant = TrialBannerVariant.Pill, Plan = "Pro", DaysLeft = 2, TrialDays = 14, WarnAt = 3 },
                            new TrialBanner { Key = "pill-exp", Variant = TrialBannerVariant.Pill, Plan = "Pro", DaysLeft = 0, TrialDays = 14, WarnAt = 3 },
                            new TrialBanner { Key = "pill-upg", Variant = TrialBannerVariant.Pill, Plan = "Pro", DaysLeft = 9, TrialDays = 14, IsUpgraded = true },
                        ],
                    },
                    """
                    new TrialBanner { Variant = TrialBannerVariant.Pill, Plan = "Pro", DaysLeft = 2, WarnAt = 3 };
                    """),
            ],
            [
                new("Variant", "TrialBannerVariant", "Card", "Presentation face: Banner (slim row), Card (sidebar card with features), or Pill (header capsule + popover)."),
                new("DaysLeft / EndsAt", "int? / DateTimeOffset?", "4 / null", "Explicit whole days left or calendar end instant counted via TimeProvider. Both null renders the neutral empty state."),
                new("TrialDays / WarnAt", "int / int", "14 / 5", "Total trial length for ring fill ratio and warning threshold that activates WarningSubtle tone."),
                new("Plan / Workspace / LossSummary", "string", "\"Pro\" / \"Arc Studio\" / \"\"", "Copy interpolation values for banner, card, and pill headings and details."),
                new("Features", "IReadOnlyList<TrialFeature>?", "DefaultFeatures", "Feature rows listed in Card variant; marks turn to Lock when Expired and Success when Upgraded."),
                new("AddPaymentHandler", "Func<CancellationToken, Task>?", "null (900 ms sim)", "Async checkout handler. Return to enter Upgraded; throw to show checkout error + Try again."),
                new("CollapseTo / IsDismissible / IsSnoozable", "TrialBannerCollapse / bool", "Pill / true / true", "Controls dismiss/snooze folding into Pill or None and snooze dropdown menu visibility."),
                new("TimeProvider / Labels", "TimeProvider / TrialBannerLabels", "System / Default", "Deterministic clock for local calendar math and full localization table."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static Node BuildStagesShowcase()
    {
        return new Div
        {
            Class = "flex w-full max-w-[720px] flex-col gap-3 py-1",
            Children =
            [
                new TrialBanner { Key = "st-active", Variant = TrialBannerVariant.Banner, Plan = "Pro", LossSummary = "SAML SSO and 14 seats", DaysLeft = 9, TrialDays = 14, WarnAt = 3 },
                new TrialBanner { Key = "st-warn", Variant = TrialBannerVariant.Banner, Plan = "Pro", LossSummary = "SAML SSO and 14 seats", DaysLeft = 2, TrialDays = 14, WarnAt = 3 },
                new TrialBanner { Key = "st-exp", Variant = TrialBannerVariant.Banner, Plan = "Pro", LossSummary = "SAML SSO and 14 seats", DaysLeft = 0, TrialDays = 14, WarnAt = 3 },
                new TrialBanner { Key = "st-upg", Variant = TrialBannerVariant.Banner, Plan = "Pro", LossSummary = "SAML SSO and 14 seats", DaysLeft = 9, TrialDays = 14, WarnAt = 3, IsUpgraded = true },
            ],
        };
    }

    private sealed partial class AsyncCheckoutDemo : Component
    {
        private readonly State<bool> _failNext = new(true);
        private readonly State<string> _status = new("Click Add payment method to test checkout failure & recovery.");

        protected override Node Build()
        {
            bool fail = _failNext.Value;
            return new Div
            {
                Class = "flex w-full max-w-[360px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(_status.Value) { Class = "text-[12px] text-muted" },
                            new UIButton
                            {
                                Class = "rounded-[8px] border border-border bg-surface px-2.5 py-1 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer shrink-0",
                                OnClick = _ => _failNext.Value = !_failNext.Peek(),
                                Children = [new UIText(fail ? "Mode: Fail Once" : "Mode: Succeed")],
                            },
                        ],
                    },
                    new TrialBanner
                    {
                        Variant = TrialBannerVariant.Card,
                        Plan = "Pro",
                        Workspace = "Arc Studio",
                        DaysLeft = 2,
                        TrialDays = 14,
                        WarnAt = 3,
                        AddPaymentHandler = async ct =>
                        {
                            await Task.Delay(550, ct);
                            if (_failNext.Peek())
                            {
                                _failNext.Value = false;
                                _status.Value = "Checkout failed — press Try again to succeed.";
                                throw new InvalidOperationException("Stripe checkout popup blocked.");
                            }
                            _status.Value = "Payment method confirmed — upgraded to Pro.";
                        },
                    },
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private sealed partial class WorkspaceExample : Component
    {
        protected override Node Build()
        {
            var trial = TrialBanner.CreateWorkspace();
            var controls = new TrialControls();
            trial.OnReady = instance => controls.Instance = instance;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-6",
                Children =
                [
                    controls,
                    new Div { Class = "flex w-full min-h-[420px] items-start", Children = [trial] },
                ],
            };
        }
    }

    private sealed partial class TrialControls : Component
    {
        public TrialBanner? Instance { get; set; }
        private readonly State<int> _variant = new(0);
        private readonly State<int> _days = new(0);

        protected override Node Build() => new Div
        {
            Class = "flex w-full flex-wrap items-center justify-center gap-2",
            Children =
            [
                AiPreview.Tabs(["Banner", "Card", "Pill"], _variant.Value, index =>
                {
                    _variant.Value = index;
                    Instance?.SetVariant((TrialBannerVariant)index);
                }, "Variant"),
                AiPreview.Tabs(["9 days", "2 days", "Expired"], _days.Value, index =>
                {
                    _days.Value = index;
                    Instance?.SetDaysLeft(index switch { 0 => 9, 1 => 2, _ => 0 });
                }, "Trial"),
            ],
        };
    }

    private static TrialBannerVariant ParseVariant(string value) => value switch
    {
        "Card" => TrialBannerVariant.Card,
        "Pill" => TrialBannerVariant.Pill,
        _ => TrialBannerVariant.Banner,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
