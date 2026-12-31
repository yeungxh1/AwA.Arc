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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="DesignToCode"/>,
/// overriding <c>"design-to-code"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class DesignToCodeDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("design-to-code", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "DesignToCode",
            new SpecialDemoItem(
                "DesignToCode",
                "Scan a pricing design, stream React and Tailwind code and try the billing switch in the live preview.",
                DesignToCode.CreatePricingCard));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "DesignToCode",
            [
                new PlaygroundKnob(
                    "Target",
                    PlaygroundKnobKind.Choice,
                    "tsx",
                    Group: "Output",
                    Choices:
                    [
                        new("tsx", "React / Tailwind (TSX)"),
                        new("awaui", "AwAUI C#"),
                        new("html", "HTML / CSS"),
                    ]),
                new PlaygroundKnob(
                    "InitialView",
                    PlaygroundKnobKind.Choice,
                    "Code",
                    Group: "Output",
                    Choices:
                    [
                        new("Code", "Code"),
                        new("Preview", "Preview"),
                    ]),
                new PlaygroundKnob("ShowTargetTabs", PlaygroundKnobKind.Switch, true, Group: "Layout"),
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
                string target = KnobString(values, "Target", "tsx");
                string viewStr = KnobString(values, "InitialView", "Code");
                bool showTabs = KnobBool(values, "ShowTargetTabs", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var view = string.Equals(viewStr, "Preview", StringComparison.OrdinalIgnoreCase)
                    ? DesignToCodeView.Preview
                    : DesignToCodeView.Code;

                return new DesignToCode
                {
                    Key = FormattableString.Invariant($"dtc-pg-{target}-{view}-{showTabs}-{autoPlay}-{motion}"),
                    SelectedTargetId = target,
                    View = view,
                    ShowTargetTabs = showTabs,
                    AutoPlay = autoPlay,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string target = KnobString(values, "Target", "tsx");
                string viewStr = KnobString(values, "InitialView", "Code");
                bool showTabs = KnobBool(values, "ShowTargetTabs", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<DesignToCode");
                if (target != "tsx") sb.AppendLine($"    SelectedTargetId=\"{target}\"");
                if (viewStr != "Code") sb.AppendLine($"    View=\"DesignToCodeView.{viewStr}\"");
                if (showTabs) sb.AppendLine("    ShowTargetTabs=\"true\"");
                if (!autoPlay) sb.AppendLine("    AutoPlay=\"false\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string target = KnobString(values, "Target", "tsx");
                string viewStr = KnobString(values, "InitialView", "Code");
                bool showTabs = KnobBool(values, "ShowTargetTabs", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new DesignToCode");
                sb.AppendLine("{");
                if (target != "tsx") sb.AppendLine($"    SelectedTargetId = \"{target}\",");
                if (viewStr != "Code") sb.AppendLine($"    View = DesignToCodeView.{viewStr},");
                if (showTabs) sb.AppendLine("    ShowTargetTabs = true,");
                if (!autoPlay) sb.AppendLine("    AutoPlay = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Design-to-Code pipeline",
                    "Follow the scan from the design to the generated React and Tailwind code. Select a region to see its lines, or open Preview to change billing periods.",
                    _ => DesignToCode.CreatePricingCard(),
                    "DesignToCode.CreatePricingCard();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Empty drop zone & file import workflow",
                    "Setting Source = null opens on the dashed drop zone showing accepted image formats (PNG, JPEG or WebP, up to 10 MB), Choose file, Use sample, and the footer Import design file action.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new DesignToCode
                            {
                                Source = null,
                                AutoPlay = false,
                            },
                        ],
                    },
                    """
                    new DesignToCode
                    {
                        Source = null,
                        AutoPlay = false,
                        AcceptedFileTypes = "image/png,image/jpeg,image/webp",
                        MaxFileSize = 10 * 1024 * 1024,
                    };
                    """),
                new ComponentDemoSection(
                    "Responsive stacked & compact layouts",
                    "Follows the card's own width automatically: side-by-side at ≥ 640 px, stacked below 640 px, icon-only Import & omitted status filename below 520 px, and hidden model/meta captions below 440 px.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[540px]",
                                Children =
                                [
                                    new UIText("Stacked (540 px)") { Class = "mb-1.5 text-xs font-medium text-muted" },
                                    new DesignToCode
                                    {
                                        AutoPlay = false,
                                        ShowTargetTabs = true,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "max-w-[540px]",
                        Children = [new DesignToCode { AutoPlay = false }],
                    };
                    """),
            ],
            [
                new("Source", "DesignToCodeSource?", "Sample pricing card", "Design image bitmap or theme-aware sketch; set null explicitly to open on the drop zone."),
                new("Simulation", "DesignToCodeSimulation?", "Default Pricing Card", "Built-in simulation played when no Generator is wired (sketch, 5 regions, TSX/AwAUI/HTML targets, interactive preview)."),
                new("Generator", "Func<DesignToCodeSource, DesignToCodeContext, Task>?", "null", "Custom async generator calling AddRegion and Write with CancellationToken support."),
                new("View", "DesignToCodeView", "Code", "Active output layer (Code or Preview) with 100 ms / 160 ms crossfade."),
                new("ShowTargetTabs", "bool", "false", "Shows framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS) in the output pane."),
                new("SelectedTargetId", "string?", "\"tsx\"", "Active output framework target id."),
                new("AutoPlay", "bool", "true", "Loops the built-in simulation under Full motion (plays once under Reduced/Off) and stops on first interaction."),
                new("PreviewFactory", "Func<string, DesignToCodeSource, Node?>?", "null", "Custom live preview renderer invoked when the Preview tab opens after a finished run."),
                new("AcceptedFileTypes / MaxFileSize", "string / long", "PNG, JPEG, WebP / 10 MB", "Validation rules displayed in the drop zone and checked by LoadFile."),
                new("Labels", "DesignToCodeLabels", "Default", "All localizable UI strings, status formatters, and screen-reader announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use DesignToCode to visualize screenshot- or frame-to-code pipelines with linked layout regions, OKLCH syntax-highlighted streaming code, and an interactive preview tab.");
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
