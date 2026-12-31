using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="GhostText"/>,
/// overriding <c>"ghost-text"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class GhostTextDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ghost-text", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "GhostText",
            new SpecialDemoItem(
                "GhostText",
                "1:1 Arc inline AI autocomplete editor on retained DrawingSurfaces with 0 per-frame DOM rebuilds: unified text + 140 ms per-chunk fading ghost completion, 200 ms OKLab ink-merge on accept, Tab / Cmd+Right / Alt+] / Esc keyboard workflow, shimmering Thinking chip, and deterministic GhostTextSimulation.",
                PullRequest));
    }

    private static Node PullRequest()
    {
        var heading = new Div
        {
            Class = "flex w-full items-start gap-3 border-b border-border-subtle px-4 py-3.5",
            Children =
            [
                new AwAUI.UI.Svg(AiMarks.GitHub) { Class = "mt-0.5 size-4 shrink-0", AriaLabel = "GitHub" },
                new Div
                {
                    Class = "flex min-w-0 flex-col gap-0.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-2 text-[13px] leading-5",
                            Children =
                            [
                                new UIText("Fix duplicate charges") { Class = "font-medium text-foreground" },
                                new UIText("#4127") { Class = "font-mono text-muted" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5 text-xs leading-5 text-muted",
                            Children =
                            [
                                new Div
                                {
                                    Class = "size-4 rounded-full",
                                    Style = "background:linear-gradient(45deg,#9c99fa,#59a5d0,#93f3e8,#5179c2);",
                                },
                                new UIText("Daniel Kim · main"),
                            ],
                        },
                    ],
                },
            ],
        };
        return new Div
        {
            Class = "flex w-full min-w-0 flex-col",
            AriaLabel = "Pull request #4127",
            Children =
            [
                heading,
                new Div
                {
                    Class = "flex w-full flex-col pl-4 pr-1.5 pt-1",
                    Children =
                    [
                        new GhostText
                        {
                            Variant = GhostTextVariant.Plain,
                            Rows = 6,
                            Placeholder = "",
                            Footer = "Type to edit",
                            Model = new GhostTextModel("Claude Haiku 5.5", AiMarks.Claude),
                            Simulation = GhostTextSimulation.CreatePullRequest(),
                            Rest = new AttributeDictionary { ["aria-label"] = "Pull request description" },
                        },
                    ],
                },
            ],
        };
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "GhostText",
            [
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Field",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Field", "Field (Bordered)"),
                        new("Compact", "Compact"),
                        new("Plain", "Plain (Flush)"),
                    ]),
                new PlaygroundKnob(
                    "Mode",
                    PlaygroundKnobKind.Choice,
                    "Multiline",
                    Group: "Layout",
                    Choices:
                    [
                        new("Multiline", "Multiline"),
                        new("SingleLine", "Single-line"),
                    ]),
                new PlaygroundKnob("IsHintVisible", PlaygroundKnobKind.Switch, true, Group: "Layout"),
                new PlaygroundKnob("Simulate", PlaygroundKnobKind.Switch, false, Group: "Playback"),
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
                string variantStr = KnobString(values, "Variant", "Field");
                string modeStr = KnobString(values, "Mode", "Multiline");
                bool hints = KnobBool(values, "IsHintVisible", true);
                bool simulate = KnobBool(values, "Simulate", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var variant = variantStr switch
                {
                    "Compact" => GhostTextVariant.Compact,
                    "Plain" => GhostTextVariant.Plain,
                    _ => GhostTextVariant.Field,
                };
                bool multiline = !string.Equals(modeStr, "SingleLine", StringComparison.OrdinalIgnoreCase);

                return new GhostText
                {
                    Key = FormattableString.Invariant($"gt-pg-{variant}-{multiline}-{hints}-{simulate}-{motion}"),
                    Variant = variant,
                    IsMultiline = multiline,
                    IsHintVisible = hints,
                    Label = multiline ? "Reply draft" : null,
                    Footer = multiline ? "Type through ghost text, Tab to accept, Alt+] next" : null,
                    Model = new GhostTextModel("GPT-4o mini"),
                    Simulation = simulate ? GhostTextSimulation.CreateDefault() : null,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string variantStr = KnobString(values, "Variant", "Field");
                string modeStr = KnobString(values, "Mode", "Multiline");
                bool hints = KnobBool(values, "IsHintVisible", true);
                bool simulate = KnobBool(values, "Simulate", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<GhostText");
                if (variantStr != "Field") sb.AppendLine($"    Variant=\"GhostTextVariant.{variantStr}\"");
                if (modeStr == "SingleLine") sb.AppendLine("    IsMultiline=\"false\"");
                if (!hints) sb.AppendLine("    IsHintVisible=\"false\"");
                if (simulate) sb.AppendLine("    Simulation=\"GhostTextSimulation.CreateDefault()\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string variantStr = KnobString(values, "Variant", "Field");
                string modeStr = KnobString(values, "Mode", "Multiline");
                bool hints = KnobBool(values, "IsHintVisible", true);
                bool simulate = KnobBool(values, "Simulate", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new GhostText");
                sb.AppendLine("{");
                if (variantStr != "Field") sb.AppendLine($"    Variant = GhostTextVariant.{variantStr},");
                if (modeStr == "SingleLine") sb.AppendLine("    IsMultiline = false,");
                if (!hints) sb.AppendLine("    IsHintVisible = false,");
                if (simulate) sb.AppendLine("    Simulation = GhostTextSimulation.CreateDefault(),");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive inline AI autocomplete",
                    "Watch a pull request take shape. Start typing to take over, accept one word at a time, press Tab to complete the suggestion, or dismiss the remainder with Escape.",
                    _ => PullRequest(),
                    """
                    new GhostText
                    {
                        Variant = GhostTextVariant.Plain,
                        Rows = 6,
                        Placeholder = "",
                        Footer = "Type to edit",
                        Model = new GhostTextModel("Claude Haiku 5.5"),
                        Simulation = GhostTextSimulation.CreatePullRequest(),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Scripted live simulation",
                    "Attach GhostTextSimulation.CreateDefault() with empty text to play a looping demonstration: types each line with deterministic cadence, thinks for 520 ms, streams 3–6 word chunks every 90 ms, accepts with Tab and word-by-word, and hands over immediately on click or focus.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new GhostText
                            {
                                Label = "Autonomous preview (click to take over)",
                                Model = new GhostTextModel("Claude 3.7 Sonnet"),
                                Simulation = GhostTextSimulation.CreateDefault(),
                            },
                        ],
                    },
                    """
                    new GhostText
                    {
                        Label = "Autonomous preview (click to take over)",
                        Model = new GhostTextModel("Claude 3.7 Sonnet"),
                        Simulation = GhostTextSimulation.CreateDefault(),
                    };
                    """),
                new ComponentDemoSection(
                    "Single-line & Plain card variants",
                    "Set IsMultiline = false to place the hints and chip inline at the trailing edge of a 44 px single-line field, or Variant = GhostTextVariant.Plain to sit flush inside your own card container.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-2xl flex-col gap-4 py-2",
                        Children =
                        [
                            new GhostText
                            {
                                IsMultiline = false,
                                Text = "We shipped",
                                Model = new GhostTextModel("Autocomplete"),
                            },
                            new Div
                            {
                                Class = "rounded-surface border border-border bg-surface p-4",
                                Children =
                                [
                                    new UIText("Embedded Plain field") { Class = "mb-1 text-xs font-medium text-muted" },
                                    new GhostText
                                    {
                                        Variant = GhostTextVariant.Plain,
                                        Text = "Please review",
                                        Footer = "Flush inside parent card",
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new GhostText
                            {
                                IsMultiline = false,
                                Text = "We shipped",
                            },

                            new GhostText
                            {
                                Variant = GhostTextVariant.Plain,
                                Text = "Please review",
                            },
                        ],
                    };
                    """),
            ],
            [
                new("Text", "string?", "Default starter / empty with Simulation", "Initial or controlled field text."),
                new("Suggest / SuggestAsync", "Func<string, string?>? / GhostTextSuggest?", "Built-in pairs", "Sync resolver or official 1:1 async resolver returning text, Task, IAsyncEnumerable stream, or candidates."),
                new("SuggestCandidates", "Func<string, IReadOnlyList<string>?>?", "null", "Optional multi-candidate resolver enabling Alt+] candidate cycling."),
                new("Delay / DelayMs", "TimeSpan / int", "220 ms", "Debounce pause before requesting a new suggestion."),
                new("MinLength", "int", "3", "Minimum trimmed characters required before requesting."),
                new("IsMultiline", "bool", "true", "Growing multi-line field with label/footer rows, or 44 px single-line field with inline chip."),
                new("Variant", "GhostTextVariant", "Default / Field", "Bordered field, Compact, or Plain flush layout."),
                new("Rows / MaxRows", "int / int", "3 / 10", "Minimum and maximum visible rows in multi-line mode (180 ms bounce-free height tween)."),
                new("Model / ModelName", "GhostTextModel? / string", "\"GPT-4o mini\"", "Model name and optional 12 px SVG mark shown in the pill chip."),
                new("Simulation", "GhostTextSimulation?", "null", "Scripted typing, streaming, and accept loop; clicking or focusing takes over."),
                new("Labels", "GhostTextLabels", "Default", "All localizable chip, keycap, hint, and screen-reader strings."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use GhostText for inline predictive completions where users can type through suggestions naturally, accept with Tab, accept word-by-word with Cmd/Ctrl+Right, cycle alternatives with Alt+], or dismiss with Escape.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var val) && val is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var val) && val is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string raw) => raw switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
