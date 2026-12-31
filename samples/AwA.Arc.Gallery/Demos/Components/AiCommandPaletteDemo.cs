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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AiCommandPalette"/>,
/// overriding <c>"ai-command-palette"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AiCommandPaletteDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ai-command-palette", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "AiCommandPalette",
            new SpecialDemoItem(
                "AiCommandPalette",
                "Search a billing workspace, ask a question and try a suggested action.",
                static () => new BillingDemo()));
    }

    private sealed partial class BillingDemo : Component
    {
        private readonly State<bool> _fail = new(false);

        protected override Node Build()
        {
            bool fail = _fail.Value;
            var workspace = AiCommandPaletteSimulation.CreateBilling();
            workspace.SimulateFailures = fail;
            return new Div
            {
                Class = "flex w-full min-w-0 flex-col items-end gap-4",
                Children =
                [
                    new AiCommandPalette
                    {
                        Key = fail ? "errors" : "success",
                        Class = "self-center",
                        Simulation = workspace,
                        AutoPlay = !fail,
                    },
                    AiPreview.Toggle("Simulate failures", fail, next => _fail.Value = next),
                ],
            };
        }
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AiCommandPalette",
            [
                new PlaygroundKnob(
                    "DefaultMode",
                    PlaygroundKnobKind.Choice,
                    "Search",
                    Group: "Mode",
                    Choices:
                    [
                        new("Search", "Search"),
                        new("Ask", "Ask AI"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("IsElevated", PlaygroundKnobKind.Switch, false, Group: "Surface"),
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
                string modeStr = KnobString(values, "DefaultMode", "Search");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool elevated = KnobBool(values, "IsElevated", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var mode = string.Equals(modeStr, "Ask", StringComparison.OrdinalIgnoreCase)
                    ? AiCommandPaletteMode.Ask
                    : AiCommandPaletteMode.Search;

                return new AiCommandPalette
                {
                    Key = FormattableString.Invariant($"acp-pg-{mode}-{autoPlay}-{elevated}-{motion}"),
                    Simulation = AiCommandPaletteSimulation.CreateBilling(),
                    DefaultMode = mode,
                    AutoPlay = autoPlay,
                    IsElevated = elevated,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string modeStr = KnobString(values, "DefaultMode", "Search");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool elevated = KnobBool(values, "IsElevated", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AiCommandPalette");
                sb.AppendLine("    Simulation=\"AiCommandPaletteSimulation.CreateBilling()\"");
                if (modeStr != "Search") sb.AppendLine($"    DefaultMode=\"AiCommandPaletteMode.{modeStr}\"");
                if (autoPlay) sb.AppendLine("    AutoPlay=\"true\"");
                if (elevated) sb.AppendLine("    IsElevated=\"true\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string modeStr = KnobString(values, "DefaultMode", "Search");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool elevated = KnobBool(values, "IsElevated", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AiCommandPalette");
                sb.AppendLine("{");
                sb.AppendLine("    Simulation = AiCommandPaletteSimulation.CreateBilling(),");
                if (modeStr != "Search") sb.AppendLine($"    DefaultMode = AiCommandPaletteMode.{modeStr},");
                if (autoPlay) sb.AppendLine("    AutoPlay = true,");
                if (elevated) sb.AppendLine("    IsElevated = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Search & Ask AI command palette",
                    "Search for an invoice or ask why renewals failed. Inspect a citation or try a suggested action. Turn on simulated failures to try the retry controls.",
                    _ => new BillingDemo(),
                    """
                    new AiCommandPalette
                    {
                        Simulation = AiCommandPaletteSimulation.CreateBilling(),
                        AutoPlay = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Ask AI mode with suggested questions",
                    "Starting directly in Ask AI mode displays curated workspace questions. Press Enter or click any suggestion to stream a cited answer with interactive [n] citations and one-click follow-up actions.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[680px]",
                                Children =
                                [
                                    new AiCommandPalette
                                    {
                                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                                        DefaultMode = AiCommandPaletteMode.Ask,
                                        AutoPlay = false,
                                        IsElevated = true,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new AiCommandPalette
                    {
                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                        DefaultMode = AiCommandPaletteMode.Ask,
                        IsElevated = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Compact width & Reduced motion",
                    "Below 540 px the footer automatically hides the ↑ ↓ Navigate hint to keep keyboard hints legible. Under Reduced motion, streaming reveals in large 24-word steps without per-chunk fades.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[460px]",
                                Children =
                                [
                                    new AiCommandPalette
                                    {
                                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                                        ResultsHeight = 320f,
                                        MotionLevelOverride = ArcMotionLevel.Reduced,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new AiCommandPalette
                    {
                        Simulation = AiCommandPaletteSimulation.CreateDefault(),
                        ResultsHeight = 320f,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Items", "IReadOnlyList<AiCommandPaletteItem>?", "null", "Searchable command & navigation items; falls back to Simulation or default items."),
                new ApiPropSpec("SuggestedQuestions", "IReadOnlyList<string>?", "null", "Questions shown when Ask AI is open and empty."),
                new ApiPropSpec("DefaultMode", "AiCommandPaletteMode", "Search", "Initial palette mode (Search or Ask)."),
                new ApiPropSpec("Responder", "Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer?>>?", "null", "Async streaming responder with SetSources/Append and follow-up actions."),
                new ApiPropSpec("Simulation", "AiCommandPaletteSimulation?", "null", "Deterministic simulated workspace for demos, prototypes, and tests."),
                new ApiPropSpec("AutoPlay", "bool?", "null", "Plays a looping walkthrough under Full motion until first user input."),
                new ApiPropSpec("ResultsHeight", "float", "392", "Fixed results viewport height in px; never resizes while typing or streaming."),
                new ApiPropSpec("IsElevated", "bool", "false", "Applies floating elevation shadow for dialog/popover presentation."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides theme motion level (Full, Reduced, Off)."),
                new ApiPropSpec("OnModeChanged", "Action<AiCommandPaletteMode>?", "null", "Raised when switching between Search and Ask AI."),
                new ApiPropSpec("OnItemInvoked", "Action<AiCommandPaletteItem>?", "null", "Raised when a command row is activated."),
                new ApiPropSpec("OnActionCompleted", "Action<AiCommandPaletteAction>?", "null", "Raised when a suggested follow-up action completes."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var v) && v is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
