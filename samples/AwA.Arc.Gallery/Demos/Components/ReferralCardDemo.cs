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

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ReferralCard"/>,
/// overriding <c>"referral-card"</c> and its <c>special-ai-platform</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ReferralCardDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("referral-card", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "ReferralCard",
            new SpecialDemoItem(
                "ReferralCard",
                "1:1 Arc SaaS referral reward card: shareable link with Copy → Check spring morph, email chip composer with validation/spinner/check, 600 ms rolling funnel odometers, 240 ms segmented milestone progress & unlock blend, and in-place stage crossfades — with 0 per-frame DOM rebuilds.",
                static () => new ReferralCard()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ReferralCard",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Default",
                    Group: "Data",
                    Choices:
                    [
                        new("Default", "Active Program (4 Friends)"),
                        new("LiveBeats", "Live Simulation Beats"),
                        new("Unlocked", "Milestone Unlocked (5/5)"),
                        new("Empty", "Empty Program"),
                    ]),
                new PlaygroundKnob(
                    "Reward",
                    PlaygroundKnobKind.Choice,
                    "20",
                    Group: "Program",
                    Choices:
                    [
                        new("20", "$20 Give & Get"),
                        new("50", "$50 Pro Credit"),
                        new("0", "No Monetary Reward"),
                    ]),
                new PlaygroundKnob(
                    "Currency",
                    PlaygroundKnobKind.Choice,
                    "USD",
                    Group: "Program",
                    Choices:
                    [
                        new("USD", "USD ($)"),
                        new("EUR", "EUR (€)"),
                        new("GBP", "GBP (£)"),
                        new("JPY", "JPY (¥)"),
                        new("SEK", "SEK (suffix)"),
                    ]),
                new PlaygroundKnob("ShowMilestone", PlaygroundKnobKind.Switch, true, Group: "Program"),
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
                string preset = KnobString(values, "Preset", "Default");
                int reward = int.TryParse(KnobString(values, "Reward", "20"), out int r) ? r : 20;
                string currency = KnobString(values, "Currency", "USD");
                bool showMilestone = KnobBool(values, "ShowMilestone", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant(
                    $"rc-pg-{preset}-{reward}-{currency}-{showMilestone}-{motion}");

                if (preset == "Empty")
                {
                    return new ReferralCard
                    {
                        Key = key,
                        Reward = reward,
                        Currency = currency,
                        ShowMilestone = showMilestone,
                        Simulation = null,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "Unlocked")
                {
                    return new ReferralCard
                    {
                        Key = key,
                        Reward = reward,
                        Currency = currency,
                        ShowMilestone = showMilestone,
                        Referrals = s_earned.Value,
                        Milestone = s_reward.Value,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "LiveBeats")
                {
                    return new ReferralCard
                    {
                        Key = key,
                        Reward = reward,
                        Currency = currency,
                        ShowMilestone = showMilestone,
                        Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true),
                        MotionLevelOverride = motion,
                    };
                }

                return new ReferralCard
                {
                    Key = key,
                    Reward = reward,
                    Currency = currency,
                    ShowMilestone = showMilestone,
                    MotionLevelOverride = motion,
                };
            },
            BuildCode);

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Copy the referral link to watch the Copy → Check spring morph, press a share button for channel confirmation, type or paste multiple emails separated by commas/spaces/Enter to stage chips (invalid addresses turn danger with an alert glyph), and press Send to watch the spinner, height-spring row reveal, rolling odometers, and milestone fill — all with 0 per-frame DOM rebuilds.",
                    _ => new AiPreview.Scenarios
                    {
                        Names = [],
                        Example = _ => ReferralCard.CreateNorthwind(),
                        ReplayLabel = "Replay",
                        Below = true,
                        Class = "flex w-full flex-col items-center gap-3",
                    },
                    "ReferralCard.CreateNorthwind();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Live Simulation Beats",
                    "Pass ReferralCardSimulation.CreateDefault(includeBeats: true) to watch invited friends sign up and subscribe in place while the earned odometer rolls up and the segmented milestone bar fills smoothly.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new ReferralCard
                            {
                                Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true),
                            },
                        ],
                    },
                    """
                    new ReferralCard
                    {
                        Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true),
                    };
                    """),
                new ComponentDemoSection(
                    "Async InviteHandler with Failure Recovery",
                    "Wire InviteHandler to your backend endpoint. The Send button displays a rotating spinner while awaiting; if the first request fails, staged email chips stay intact with an inline danger alert so the user can retry.",
                    _ =>
                    {
                        int attempts = 0;
                        return new Div
                        {
                            Class = "flex w-full justify-center py-2",
                            Children =
                            [
                                new ReferralCard
                                {
                                    InviteHandler = async (emails, ct) =>
                                    {
                                        await Task.Delay(350, ct);
                                        if (Interlocked.Increment(ref attempts) == 1)
                                        {
                                            throw new InvalidOperationException("Rate limit reached — please retry in a moment.");
                                        }
                                    },
                                },
                            ],
                        };
                    },
                    """
                    Node BuildExample()
                    {
                        int attempts = 0;
                        return new ReferralCard
                        {
                            InviteHandler = async (emails, ct) =>
                            {
                                await Task.Delay(600, ct);
                                if (++attempts == 1) throw new InvalidOperationException("Connection lost. Please retry.");
                            },
                        };
                    }
                    """),
            ],
            [
                new("InviteLink / Link", "string", "\"https://arc.app/r/maya-84k2\"", "Shareable referral URL; domain renders muted and code in full foreground."),
                new("Reward / Currency", "int / string", "20 / \"USD\"", "Whole-unit credit per paid referral and ISO 4217 currency code."),
                new("Title / Description", "string? / string?", "Derived from Reward", "Optional heading and subtitle overrides; null derives \"Give $20, get $20\"."),
                new("Referrals", "IReadOnlyList<ReferralEntry>?", "null (uses Simulation)", "Explicit list of referrals (newest first) driving funnel counts, milestone, and list."),
                new("Milestone / ShowMilestone", "ReferralMilestone? / bool", "5 → 3 months Pro / true", "Segmented progress goal (1–12 segments), reward label, and unlocked detail."),
                new("Simulation / Simulate", "ReferralCardSimulation? / bool?", "Default 4-friend program", "Demo/empty-state program with optional timed stage-progression beats; set null for empty state."),
                new("InviteHandler", "Func<IReadOnlyList<string>, CancellationToken, Task>?", "null (simulated)", "Async send callback with spinner state, cancellation on unmount, and inline error recovery."),
                new("MaxInvites", "int", "10", "Maximum email chips allowed in a single invite batch."),
                new("ShareMessage / EmailSubject / *ShareUrlFormat", "string?", "null", "Channel share metadata used by BuildShareUrl and OnShareRequested."),
                new("Labels", "ReferralCardLabels", "Default", "Complete localization table for visible copy, hints, errors, and polite live announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static readonly AiPreview.Example<IReadOnlyList<ReferralEntry>> s_earned =
        AiPreview.Capture<IReadOnlyList<ReferralEntry>>([
            new("u-1", "elena@northstar.io", ReferralStage.Earned, "Elena Park", "2d ago"),
            new("u-2", "marcus@studio42.dev", ReferralStage.Earned, "Marcus Lin", "4d ago"),
            new("u-3", "priya@kestrel.ai", ReferralStage.Earned, "Priya Nair", "6d ago"),
            new("u-4", "devon@fieldwork.co", ReferralStage.Earned, "Devon Brooks", "1w ago"),
            new("u-5", "hana@meridian.design", ReferralStage.Earned, "Hana Sato", "2w ago"),
        ]);

    private static readonly AiPreview.Example<ReferralMilestone> s_reward = AiPreview.Capture(
        new ReferralMilestone(5, "3 months free Pro", "Applied automatically to your next invoice"));

    private static string BuildCode(IReadOnlyDictionary<string, object> values)
    {
        string preset = KnobString(values, "Preset", "Default");
        string reward = KnobString(values, "Reward", "20");
        string currency = KnobString(values, "Currency", "USD");
        bool showMilestone = KnobBool(values, "ShowMilestone", true);
        string motion = KnobString(values, "Motion", "Full");

        var sb = new StringBuilder();
        sb.AppendLine("new ReferralCard");
        sb.AppendLine("{");
        if (reward != "20") sb.AppendLine($"    Reward = {reward},");
        if (currency != "USD") sb.AppendLine($"    Currency = \"{currency}\",");
        if (!showMilestone) sb.AppendLine("    ShowMilestone = false,");
        if (preset == "Empty") sb.AppendLine("    Simulation = null,");
        else if (preset == "Unlocked")
        {
            sb.AppendLine($"    Referrals = {s_earned.Code},");
            sb.AppendLine($"    Milestone = {s_reward.Code},");
        }
        else if (preset == "LiveBeats") sb.AppendLine("    Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true),");
        if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
        sb.Append("};");
        return sb.ToString();
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
