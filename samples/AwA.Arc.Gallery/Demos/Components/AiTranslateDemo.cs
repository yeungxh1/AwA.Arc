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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AiTranslate"/>,
/// overriding <c>"ai-translate"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AiTranslateDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ai-translate", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "AiTranslate",
            new SpecialDemoItem(
                "AiTranslate",
                "1:1 Arc inline AI translator: auto-detected source language badge, language pill switcher with 0.24 s gliding highlight, in-place chunked streaming paragraph with per-chunk fades & sentence retirement, critically damped height spring, Original ↔ Translated toggle, and Copy → Check spring morph.",
                static () => new OfflineMessage()));
    }

    private sealed partial class OfflineMessage : Component
    {
        private readonly AiTranslateSimulation _message = AiTranslateSimulation.CreateOfflineMessage();
        private readonly State<bool> _fail = new(false);

        protected override Node Build()
        {
            _message.OnFailure = () => _fail.Value = false;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4",
                Children =
                [
                    new AiTranslate { Simulation = _message, AutoPlay = true },
                    AiPreview.Toggle("Simulate failure", _fail.Value, enabled =>
                    {
                        _message.FailNextRequest = enabled;
                        _fail.Value = enabled;
                    }),
                ],
            };
        }
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AiTranslate",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Release",
                    Group: "Content",
                    Choices:
                    [
                        new("Release", "English · Release"),
                        new("French", "French · Multi-sentence"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("HideAuthor", PlaygroundKnobKind.Switch, false, Group: "Layout"),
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
                string preset = KnobString(values, "Preset", "Release");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool hideAuthor = KnobBool(values, "HideAuthor", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var sim = string.Equals(preset, "French", StringComparison.OrdinalIgnoreCase)
                    ? AiTranslateSimulation.CreateFrenchMultiSentence()
                    : AiTranslateSimulation.CreateDefault();

                return new AiTranslate
                {
                    Key = FormattableString.Invariant($"ait-pg-{preset}-{autoPlay}-{hideAuthor}-{motion}"),
                    Simulation = sim,
                    AutoPlay = autoPlay,
                    HideAuthor = hideAuthor,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Release");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool hideAuthor = KnobBool(values, "HideAuthor", false);
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "French"
                    ? "AiTranslateSimulation.CreateFrenchMultiSentence()"
                    : "AiTranslateSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AiTranslate");
                sb.AppendLine($"    Simulation=\"{simCall}\"");
                if (autoPlay) sb.AppendLine("    AutoPlay=\"true\"");
                if (hideAuthor) sb.AppendLine("    HideAuthor=\"true\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Release");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool hideAuthor = KnobBool(values, "HideAuthor", false);
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "French"
                    ? "AiTranslateSimulation.CreateFrenchMultiSentence()"
                    : "AiTranslateSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("new AiTranslate");
                sb.AppendLine("{");
                sb.AppendLine($"    Simulation = {simCall},");
                if (autoPlay) sb.AppendLine("    AutoPlay = true,");
                if (hideAuthor) sb.AppendLine("    HideAuthor = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Inline AI translator with gliding language pills",
                    "Translate Chloé’s message, compare it with the French original or retry after a simulated failure.",
                    _ => new OfflineMessage(),
                    """
                    new AiTranslate { Simulation = AiTranslateSimulation.CreateOfflineMessage(), AutoPlay = true };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Multi-sentence French auto-detection & height spring",
                    "When SourceLanguage is null, AiTranslate detects the language automatically (Detected · French). Switching between French, English, and Japanese demonstrates sentence-by-sentence old-text retirement and the critically damped height spring.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new AiTranslate
                            {
                                Simulation = AiTranslateSimulation.CreateFrenchMultiSentence(),
                                AutoPlay = false,
                            },
                        ],
                    },
                    """
                    new AiTranslate
                    {
                        Simulation = AiTranslateSimulation.CreateFrenchMultiSentence(),
                        AutoPlay = false,
                    };
                    """),
                new ComponentDemoSection(
                    "Compact width & Reduced motion",
                    "Below 470 px the status line drops under the action controls and padding tightens; below 380 px the source chip condenses to just the language name. Under Reduced motion, springs and crossfades settle immediately.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[360px]",
                                Children =
                                [
                                    new AiTranslate
                                    {
                                        Simulation = AiTranslateSimulation.CreateDefault(),
                                        AutoPlay = false,
                                        ContainerWidthOverride = 360,
                                        MotionLevelOverride = ArcMotionLevel.Reduced,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new AiTranslate
                    {
                        Simulation = AiTranslateSimulation.CreateDefault(),
                        AutoPlay = false,
                        ContainerWidthOverride = 360,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Text", "string?", "null", "Original message text; changing it clears cached translations."),
                new ApiPropSpec("SourceLanguage", "AiTranslateLanguage?", "null", "Explicit source language (Written in), or null to auto-detect (Detected)."),
                new ApiPropSpec("Languages", "IReadOnlyList<AiTranslateLanguage>?", "null", "Offered languages in order; defaults to all 6 with source included."),
                new ApiPropSpec("Value", "AiTranslateLanguage?", "null", "Controlled target language; null or source shows the original."),
                new ApiPropSpec("Translator", "Func<AiTranslateRequest, IAsyncEnumerable<string>>?", "null", "Async streaming translator receiving text, source, target, and CancellationToken."),
                new ApiPropSpec("Translations", "IReadOnlyDictionary<AiTranslateLanguage, string>?", "null", "Pre-computed translations streamed by the built-in simulation."),
                new ApiPropSpec("Simulation", "AiTranslateSimulation?", "null", "Self-playing message, byline, translations, and autoplay tour."),
                new ApiPropSpec("AutoPlay", "bool?", "null", "Tours languages automatically until first user pointer/key interaction."),
                new ApiPropSpec("Author", "AiTranslateAuthor?", "null", "Author name, role, and optional avatar shown in the byline."),
                new ApiPropSpec("ModelName", "string?", "\"Arc Translate · Sonnet\"", "Model credited in the idle status line."),
                new ApiPropSpec("Labels", "AiTranslateLabels", "AiTranslateLabels.Default", "Localization and screen-reader wording for all labels."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides theme motion level (Full, Reduced, Off)."),
                new ApiPropSpec("OnLanguageChanged", "Action<AiTranslateLanguage, bool>?", "null", "Fired when the reader picks a language or toggles original."),
                new ApiPropSpec("OnTranslated", "Action<AiTranslateLanguage, string>?", "null", "Fired when a translation finishes streaming and is cached."),
                new ApiPropSpec("OnTranslationFailed", "Action<AiTranslateFailedEvent>?", "null", "Fired when a translation fails (never for cancelled requests)."),
                new ApiPropSpec("OnCopy", "Action<string>?", "null", "Fired when the Copy button is clicked with the visible text."),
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
