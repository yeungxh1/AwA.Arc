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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="SmartFormFill"/>,
/// overriding <c>"smart-form-fill"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class SmartFormFillDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("smart-form-fill", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "SmartFormFill",
            new SpecialDemoItem(
                "SmartFormFill",
                "1:1 Arc AI paste-to-fill form card: sample paste pills, highlighted source text view with hover/focus sync, staggered 140 ms field extraction with 900 ms accent tint breath, confidence & review badges, company monogram logo slot, inline editing, per-field clear, Undo/Reset/Save workflow, and strictly 0 per-frame DOM rebuilds.",
                static () => new SmartFormFill
                {
                    Simulation = SmartFormFillSimulation.CreateDefault(),
                    AutoPlay = true,
                }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "SmartFormFill",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Contact",
                    Group: "Data",
                    Choices:
                    [
                        new("Contact", "Contact · 6 fields"),
                        new("Invoice", "Invoice · 6 fields"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob(
                    "ReviewThreshold",
                    PlaygroundKnobKind.Choice,
                    "0.80",
                    Group: "Behavior",
                    Choices:
                    [
                        new("0.70", "70%"),
                        new("0.80", "80%"),
                        new("0.95", "95%"),
                    ]),
                new PlaygroundKnob(
                    "Layout",
                    PlaygroundKnobKind.Choice,
                    "Auto",
                    Group: "Layout",
                    Choices:
                    [
                        new("Auto", "Auto"),
                        new("SideBySide", "Side"),
                        new("Stacked", "Stack"),
                        new("SingleColumn", "1-col"),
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
                string preset = KnobString(values, "Preset", "Contact");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                double threshold = double.TryParse(KnobString(values, "ReviewThreshold", "0.80"), System.Globalization.CultureInfo.InvariantCulture, out double t) ? t : 0.80;
                string layoutStr = KnobString(values, "Layout", "Auto");
                SmartFormFillLayout? layout = string.Equals(layoutStr, "Auto", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : ParseLayout(layoutStr);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var sim = string.Equals(preset, "Invoice", StringComparison.OrdinalIgnoreCase)
                    ? SmartFormFillSimulation.CreateInvoice()
                    : SmartFormFillSimulation.CreateDefault();

                return new SmartFormFill
                {
                    Key = FormattableString.Invariant($"sff-pg-{preset}-{autoPlay}-{threshold:0.00}-{layoutStr}-{motion}"),
                    Simulation = sim,
                    AutoPlay = autoPlay,
                    ReviewThreshold = threshold,
                    LayoutOverride = layout,
                    MotionLevelOverride = motion == ArcMotionLevel.Full ? null : motion,
                };
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Contact");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string threshold = KnobString(values, "ReviewThreshold", "0.80");
                string layout = KnobString(values, "Layout", "Auto");
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "Invoice"
                    ? "SmartFormFillSimulation.CreateInvoice()"
                    : "SmartFormFillSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<SmartFormFill");
                sb.AppendLine($"    Simulation=\"{simCall}\"");
                if (!autoPlay) sb.AppendLine("    AutoPlay=\"false\"");
                if (threshold != "0.80") sb.AppendLine($"    ReviewThreshold=\"{threshold}\"");
                if (layout != "Auto") sb.AppendLine($"    LayoutOverride=\"SmartFormFillLayout.{layout}\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Contact");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string threshold = KnobString(values, "ReviewThreshold", "0.80");
                string layout = KnobString(values, "Layout", "Auto");
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "Invoice"
                    ? "SmartFormFillSimulation.CreateInvoice()"
                    : "SmartFormFillSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("new SmartFormFill");
                sb.AppendLine("{");
                sb.AppendLine($"    Simulation = {simCall},");
                if (!autoPlay) sb.AppendLine("    AutoPlay = false,");
                if (threshold != "0.80") sb.AppendLine($"    ReviewThreshold = {threshold},");
                if (layout != "Auto") sb.AppendLine($"    LayoutOverride = SmartFormFillLayout.{layout},");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Paste-to-fill AI contact card",
                    "Paste contact details or try a sample. Hover over a field to see its source, then confirm or edit the highlighted values before saving.",
                    _ => new SmartFormFill { Simulation = SmartFormFillSimulation.CreateDefault() },
                    """
                    new SmartFormFill
                    {
                        Simulation = SmartFormFillSimulation.CreateDefault(),
                        AutoPlay = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Invoice & billing extraction",
                    "Custom field schemas work seamlessly with the same extraction, confidence review, and source highlight pipeline. Click any sample pill or paste your own text and press Fill (or Cmd/Ctrl+Enter).",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new SmartFormFill
                            {
                                Simulation = SmartFormFillSimulation.CreateInvoice(),
                                ShowAdditionalActions = true,
                                AutoPlay = false,
                            },
                        ],
                    },
                    """
                    new SmartFormFill
                    {
                        Simulation = SmartFormFillSimulation.CreateInvoice(),
                        ShowAdditionalActions = true,
                        AutoPlay = false,
                    };
                    """),
                new ComponentDemoSection(
                    "Stacked & narrow responsive layouts",
                    "Below 720 px content width the paste well stacks above the 2-column form grid; below 440 px every field spans full width and the footer stacks cleanly.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-wrap items-start justify-center gap-6 py-2",
                        Children =
                        [
                            new SmartFormFill
                            {
                                Simulation = SmartFormFillSimulation.CreateDefault(),
                                AutoPlay = false,
                                LayoutOverride = SmartFormFillLayout.Stacked,
                            },
                            new SmartFormFill
                            {
                                Simulation = SmartFormFillSimulation.CreateDefault(),
                                AutoPlay = false,
                                LayoutOverride = SmartFormFillLayout.SingleColumn,
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new SmartFormFill { LayoutOverride = SmartFormFillLayout.Stacked },
                            new SmartFormFill { LayoutOverride = SmartFormFillLayout.SingleColumn },
                        ],
                    };
                    """),
            ],
            [
                new ApiPropSpec("Title", "string", "\"New contact\"", "Card title (falls back to Simulation.Title when not explicitly set)."),
                new ApiPropSpec("Description", "string", "\"Paste a signature or notes...\"", "Subtitle under the title; empty hides it."),
                new ApiPropSpec("Fields", "IReadOnlyList<SmartFormFillField>?", "ContactFields()", "Form field schema with Kind, Placeholder, and FullSpan."),
                new ApiPropSpec("Samples", "IReadOnlyList<SmartFormFillSample>?", "DefaultContactSamples()", "Sample paste snippets shown as pills and cycled by Try sample."),
                new ApiPropSpec("ReviewThreshold", "double", "0.80", "Confidence threshold below which a field asks for review and blocks Save."),
                new ApiPropSpec("Extractor", "Func<string, IReadOnlyDictionary<string, SmartFormFillValue>>?", "null", "Synchronous extractor callback."),
                new ApiPropSpec("ExtractAsync", "Func<string, CancellationToken, Task<SmartFormFillResult>>?", "null", "Async extractor with cancellation support (Stop/Escape cancels)."),
                new ApiPropSpec("Simulation", "SmartFormFillSimulation?", "null", "Built-in simulation preset played when no extractor is wired."),
                new ApiPropSpec("AutoPlay", "bool?", "null", "Loops paste, fill, review, undo, and clear until user interaction."),
                new ApiPropSpec("ModelName", "string?", "\"Claude Sonnet 4\"", "Model name shown beside the paste well."),
                new ApiPropSpec("Labels", "SmartFormFillLabels", "SmartFormFillLabels.Default", "Localization strings and formatters."),
                new ApiPropSpec("LayoutOverride", "SmartFormFillLayout?", "null", "Overrides responsive layout (SideBySide, Stacked, SingleColumn)."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides theme motion level (Full, Reduced, Off)."),
                new ApiPropSpec("OnFilled", "Action<IReadOnlyDictionary<string, string>>?", "null", "Fired when extraction completes."),
                new ApiPropSpec("OnSubmitted", "Action<IReadOnlyDictionary<string, string>>?", "null", "Fired when the form is saved."),
                new ApiPropSpec("OnUndone", "Action<IReadOnlyDictionary<string, string>>?", "null", "Fired after Undo restores prior values."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is not null ? raw.ToString() ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static SmartFormFillLayout ParseLayout(string raw) => raw switch
    {
        "Stacked" => SmartFormFillLayout.Stacked,
        "SingleColumn" => SmartFormFillLayout.SingleColumn,
        _ => SmartFormFillLayout.SideBySide,
    };

    private static ArcMotionLevel ParseMotion(string raw) => raw switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
