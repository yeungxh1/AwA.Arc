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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ToneTuner"/>,
/// overriding <c>"tone-tuner"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ToneTunerDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("tone-tuner", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "ToneTuner",
            new SpecialDemoItem(
                "ToneTuner",
                "1:1 Arc brand-voice & tone tuner: Friendly / Confident / Empathetic voice chips, 3-stop Formality & Detail spring sliders, per-sentence crossfade message surface with WordDiff highlights & height reservation, shimmering status line, Changes switch, Reset, and Copy → Check morph.",
                static () => ToneTuner.CreateBillingExample()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "ToneTuner",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Release",
                    Group: "Content",
                    Choices:
                    [
                        new("Release", "Release update"),
                        new("Support", "Billing apology"),
                    ]),
                new PlaygroundKnob("ShowChanges", PlaygroundKnobKind.Switch, true, Group: "Display"),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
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
                string scenario = KnobString(values, "Scenario", "Release");
                bool showChanges = KnobBool(values, "ShowChanges", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var sim = string.Equals(scenario, "Support", StringComparison.OrdinalIgnoreCase)
                    ? ToneTunerSimulation.CreateSupportReply()
                    : ToneTunerSimulation.CreateDefault();

                return new ToneTuner
                {
                    Key = FormattableString.Invariant($"tt-pg-{scenario}-{showChanges}-{autoPlay}-{motion}"),
                    Simulation = sim,
                    ShowChanges = showChanges,
                    AutoPlay = autoPlay,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Release");
                bool showChanges = KnobBool(values, "ShowChanges", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");
                string simCall = scenario == "Support"
                    ? "ToneTunerSimulation.CreateSupportReply()"
                    : "ToneTunerSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<ToneTuner");
                sb.AppendLine($"    Simulation=\"{simCall}\"");
                if (!showChanges) sb.AppendLine("    ShowChanges=\"false\"");
                if (autoPlay) sb.AppendLine("    AutoPlay=\"true\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Release");
                bool showChanges = KnobBool(values, "ShowChanges", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");
                string simCall = scenario == "Support"
                    ? "ToneTunerSimulation.CreateSupportReply()"
                    : "ToneTunerSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("new ToneTuner");
                sb.AppendLine("{");
                sb.AppendLine($"    Simulation = {simCall},");
                if (!showChanges) sb.AppendLine("    ShowChanges = false,");
                if (autoPlay) sb.AppendLine("    AutoPlay = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive brand-voice & tone tuner",
                    "Watch a billing reply change tone, then adjust the voice, formality and detail. Changes highlights new words against the original.",
                    _ => ToneTuner.CreateBillingExample(),
                    "ToneTuner.CreateBillingExample();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Customer support apology (multi-paragraph crossfade)",
                    "Crafted multi-paragraph versions where unchanged sentences stay completely still while changed sentences crossfade in place (100 ms out → atomic swap → 160 ms in) with rounded WordDiff highlights.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new ToneTuner
                            {
                                Simulation = ToneTunerSimulation.CreateSupportReply(),
                                AutoPlay = false,
                                Value = new ToneSettings(1, 2, ToneVoice.Empathetic),
                            },
                        ],
                    },
                    """
                    new ToneTuner
                    {
                        Simulation = ToneTunerSimulation.CreateSupportReply(),
                        AutoPlay = false,
                        Value = new ToneSettings(1, 2, ToneVoice.Empathetic),
                    };
                    """),
                new ComponentDemoSection(
                    "Compact & stacked narrow card",
                    "Below 520 px the Formality and Detail sliders stack vertically and voice chips fill one uniform row; below 400 px chip icons, the header word count, and Copy's text label drop cleanly.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new ToneTuner
                            {
                                Simulation = ToneTunerSimulation.CreateDefault(),
                                AutoPlay = false,
                                ContainerWidthOverride = 380,
                                Class = "max-w-[380px]",
                            },
                        ],
                    },
                    """
                    new ToneTuner
                    {
                        Simulation = ToneTunerSimulation.CreateDefault(),
                        AutoPlay = false,
                        ContainerWidthOverride = 380,
                        Class = "max-w-[380px]",
                    };
                    """),
            ],
            [
                new("Text", "string?", "null", "Original draft to rewrite; takes precedence over Simulation and OriginalText."),
                new("Simulation", "ToneTunerSimulation?", "null", "Offline demo session with recipient, model, crafted versions, and simulated latency."),
                new("Value", "ToneSettings", "Default (1, 1, Neutral)", "Current Formality (0–2), Detail (0–2), and Voice settings."),
                new("ShowChanges", "bool", "true", "Highlights words inserted relative to the original draft via WordDiff."),
                new("Rewrite", "Func<ToneRewriteRequest, CancellationToken, Task<string>>?", "null", "Async model rewrite callback; automatically cancelled when superseded."),
                new("Presets", "IReadOnlyList<TonePreset>?", "Friendly / Confident / Empathetic", "Voice preset chips shown above the sliders."),
                new("Debounce", "TimeSpan", "220 ms", "Quiet period after the last dial change before starting a rewrite."),
                new("AutoPlay", "bool?", "null", "Tours voice presets automatically while Simulation plays until first user interaction."),
                new("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides ArcThemeManager.MotionLevel (Full / Reduced / Off)."),
            ],
            "Interactive AI writing tone & brand-voice tuner with voice preset chips, Formality/Detail spring sliders, per-sentence crossfade preview, WordDiff highlights, and Copy → Check morph.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out object? v) && v is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out object? v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
