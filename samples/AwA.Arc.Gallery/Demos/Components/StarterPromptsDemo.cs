using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="StarterPrompts"/>,
/// overriding <c>"starter-prompts"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class StarterPromptsDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("starter-prompts", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "StarterPrompts",
            new SpecialDemoItem(
                "StarterPrompts",
                "1:1 Arc empty-state AI launcher: gliding category filter pills, staggered 2-phase crossfade shuffle deck, spring hover lift & arrow reveal, connected app marks, loading skeleton breathing, and integrated composer with ArrowUp ↔ Stop morph.",
                static () => StarterPrompts.CreateConversation()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "StarterPrompts",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Full24",
                    Group: "Data",
                    Choices:
                    [
                        new("Full24", "24 Starters · 4 Categories"),
                        new("Compact6", "Engineering Compact (6)"),
                        new("Loading", "Loading Skeletons"),
                        new("Empty", "Empty State"),
                    ]),
                new PlaygroundKnob(
                    "VisibleCount",
                    PlaygroundKnobKind.Choice,
                    "4",
                    Group: "Layout",
                    Choices:
                    [
                        new("2", "2 Cards"),
                        new("4", "4 Cards (Default)"),
                        new("6", "6 Cards"),
                    ]),
                new PlaygroundKnob("ShowsComposer", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("ShowModelName", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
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
                string preset = KnobString(values, "Preset", "Full24");
                int count = ParseCount(KnobString(values, "VisibleCount", "4"));
                bool showsComposer = KnobBool(values, "ShowsComposer", true);
                bool showModel = KnobBool(values, "ShowModelName", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant(
                    $"starter-pg-{preset}-{count}-{showsComposer}-{showModel}-{motion}");

                bool isLoading = preset == "Loading";
                IReadOnlyList<StarterPrompt>? prompts = preset switch
                {
                    "Compact6" => StarterPromptsPresets.CompactEngineeringPrompts,
                    "Empty" => [],
                    _ => StarterPromptsPresets.DefaultPrompts,
                };

                return new StarterPrompts
                {
                    Key = key,
                    Greeting = preset == "Empty" ? "Start a new conversation" : "What are we working on, Maya?",
                    Description = preset == "Empty"
                        ? "Ask anything below to begin."
                        : "Pick a starter below or write your own instruction.",
                    Prompts = prompts,
                    Categories = StarterPromptsPresets.DefaultCategories,
                    VisibleCount = count,
                    IsLoading = isLoading,
                    ShowsComposer = showsComposer,
                    ModelName = showModel ? "Model X" : null,
                    Placeholder = "Ask anything, or pick a starter above",
                    MotionLevelOverride = motion,
                };
            },
            BuildCode);

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Pick a suggestion, edit it and send it. The demo simulates sending locally. Shift+Enter starts a new line.",
                    _ => new AiPreview.Scenarios
                    {
                        Names = ["Live", "Loading", "Empty", "Failed"],
                        Below = true,
                        Example = index => StarterPrompts.CreateConversation(index == 1, index == 2, index == 3),
                    },
                    "StarterPrompts.CreateConversation();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Cards-Only Deck (External Composer)",
                    "Disable ShowsComposer to pair the category tabs, shuffle deck, and starter cards with your own custom chat input. Card picks still invoke OnPromptSelected.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new StarterPrompts
                            {
                                Greeting = "Quick starters",
                                Description = "Select any card to populate an external composer.",
                                ShowsComposer = false,
                                VisibleCount = 4,
                            },
                        ],
                    },
                    """
                    new StarterPrompts
                    {
                        Greeting = "Quick starters",
                        ShowsComposer = false,
                        VisibleCount = 4,
                        OnPromptSelected = prompt => Console.WriteLine(prompt),
                    };
                    """),
                new ComponentDemoSection(
                    "Loading Skeleton Rhythm",
                    "While starters are fetched asynchronously, placeholder cards hold the exact grid geometry and breathe gently on a 1.6 s cycle under Full motion.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new StarterPrompts
                            {
                                Greeting = "Preparing your workspace…",
                                Description = "Loading personalized starters from connected apps.",
                                IsLoading = true,
                                ModelName = "Model X",
                            },
                        ],
                    },
                    """
                    new StarterPrompts
                    {
                        Greeting = "Preparing your workspace…",
                        IsLoading = true,
                        ModelName = "Model X",
                    };
                    """),
            ],
            [
                new("Greeting / Description", "string?", "Default copy", "Heading and optional quiet subtitle above the toolbar; null or empty hides them."),
                new("Categories / Prompts", "IReadOnlyList<...>", "24-starter catalog", "Category filter tabs (All is prepended; empty categories are hidden) and starter prompt cards."),
                new("VisibleCount / Count", "int", "4", "Fixed number of card slots (1–12) so category switches and shuffles never jump layout height."),
                new("SelectedCategory", "string", "\"all\"", "Initial active category id; All interleaves categories round-robin."),
                new("IsLoading", "bool", "false", "Shows breathing placeholder skeleton cards and disables Shuffle and card clicks."),
                new("ShowsComposer / Placeholder", "bool / string?", "true / \"Ask anything...\"", "Toggles the integrated composer and configures its placeholder."),
                new("ModelName / ModelMark", "string? / SvgDocument?", "null / Sparkles", "Model badge displayed in the composer footer."),
                new("OnPromptSelected / OnSubmit / OnSubmitAsync", "Callbacks", "null", "Fired on card pick, synchronous submit, or async task-driven submit with cancellation and Retry support."),
                new("Labels", "StarterPromptsLabels", "Default", "Complete localization table for visible copy, accessible card names, and polite announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static int ParseCount(string value) =>
        int.TryParse(value, out int n) ? Math.Clamp(n, 1, 12) : 4;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string BuildCode(IReadOnlyDictionary<string, object> values)
    {
        string preset = KnobString(values, "Preset", "Full24");
        int count = ParseCount(KnobString(values, "VisibleCount", "4"));
        bool showsComposer = KnobBool(values, "ShowsComposer", true);
        bool showModel = KnobBool(values, "ShowModelName", true);
        string motion = KnobString(values, "Motion", "Full");

        var sb = new StringBuilder();
        sb.AppendLine("new StarterPrompts");
        sb.AppendLine("{");
        sb.AppendLine("    Greeting = \"What are we working on, Maya?\",");
        if (preset == "Compact6") sb.AppendLine("    Prompts = StarterPromptsPresets.CompactEngineeringPrompts,");
        else if (preset == "Empty") sb.AppendLine("    Prompts = [],");
        if (preset == "Loading") sb.AppendLine("    IsLoading = true,");
        if (count != 4) sb.AppendLine($"    VisibleCount = {count},");
        if (!showsComposer) sb.AppendLine("    ShowsComposer = false,");
        if (showModel) sb.AppendLine("    ModelName = \"Model X\",");
        if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
        sb.Append("};");
        return sb.ToString();
    }
}
