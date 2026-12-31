using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="BuildingBlocks"/>, overriding
/// <c>"building-blocks"</c> and its Special.Ai group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class BuildingBlocksDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("building-blocks", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-mascots",
            "BuildingBlocks",
            new SpecialDemoItem(
                "BuildingBlocks",
                "1:1 Arc animated mini-app build visual: six geometric blocks fly in on a 520 ms critically damped spring (40 ms stagger), crossfade into neutral content with chart draw-in, and pick up OKLCH semantic styling with zero per-frame DOM rebuilds.",
                static () => BuildExample()));
    }

    private static BuildingBlocks BuildExample() => new()
    {
        ProductImage = PreviewPhotos.Product,
        Portraits = PreviewPhotos.Portraits,
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "BuildingBlocks",
            [
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "Auto",
                    Group: "State",
                    Choices:
                    [
                        new("Auto", "Auto (simulated)"),
                        new("Idle", "Idle"),
                        new("Building", "Building"),
                        new("Done", "Done"),
                    ]),
                new PlaygroundKnob(
                    "Size",
                    PlaygroundKnobKind.Choice,
                    "Medium",
                    Group: "Layout",
                    Choices:
                    [
                        new("Small", "Small (280 px)"),
                        new("Medium", "Medium (400 px)"),
                        new("Large", "Large (560 px)"),
                    ]),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Accent",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Accent", "Accent"),
                        new("Neutral", "Neutral"),
                    ]),
                new PlaygroundKnob("DurationSeconds", PlaygroundKnobKind.Number, 4.8, Group: "Motion", Min: 2.4, Max: 9.0, Step: 0.4),
                new PlaygroundKnob("IsLooping", PlaygroundKnobKind.Switch, true, Group: "Motion"),
                new PlaygroundKnob("IsLabelVisible", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("AllowsReplay", PlaygroundKnobKind.Switch, true, Group: "Actions"),
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Motion"),
            ],
            (values, _) => new BuildingBlocks
            {
                ProductImage = PreviewPhotos.Product,
                Portraits = PreviewPhotos.Portraits,
                Status = ParseStatus(KnobString(values, "Status", "Auto")),
                Size = ParseSize(KnobString(values, "Size", "Medium")),
                Tone = ParseTone(KnobString(values, "Tone", "Accent")),
                DurationSeconds = KnobDouble(values, "DurationSeconds", 4.8),
                IsLooping = KnobBool(values, "IsLooping", true),
                IsLabelVisible = KnobBool(values, "IsLabelVisible", true),
                AllowsReplay = KnobBool(values, "AllowsReplay", true),
                IsPaused = KnobBool(values, "IsPaused", false),
            },
            values =>
            {
                string status = KnobString(values, "Status", "Auto");
                string size = KnobString(values, "Size", "Medium");
                string tone = KnobString(values, "Tone", "Accent");
                double dur = KnobDouble(values, "DurationSeconds", 4.8);
                bool looping = KnobBool(values, "IsLooping", true);
                bool labelVisible = KnobBool(values, "IsLabelVisible", true);
                bool allowsReplay = KnobBool(values, "AllowsReplay", true);
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.Append("<BuildingBlocks");
                if (status != "Auto") sb.Append($" Status=\"BuildingBlocksStatus.{status}\"");
                if (size != "Medium") sb.Append($" Size=\"BuildingBlocksSize.{size}\"");
                if (tone != "Accent") sb.Append($" Tone=\"BuildingBlocksTone.{tone}\"");
                if (Math.Abs(dur - 4.8) > 0.01) sb.Append(CultureInfo.InvariantCulture, $" DurationSeconds=\"{dur:0.#}\"");
                if (!looping) sb.Append(" IsLooping=\"false\"");
                if (!labelVisible) sb.Append(" IsLabelVisible=\"false\"");
                if (allowsReplay) sb.Append(" AllowsReplay=\"true\"");
                if (paused) sb.Append(" IsPaused=\"true\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                string status = KnobString(values, "Status", "Auto");
                string size = KnobString(values, "Size", "Medium");
                string tone = KnobString(values, "Tone", "Accent");
                double dur = KnobDouble(values, "DurationSeconds", 4.8);
                bool looping = KnobBool(values, "IsLooping", true);
                bool labelVisible = KnobBool(values, "IsLabelVisible", true);
                bool allowsReplay = KnobBool(values, "AllowsReplay", true);
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("new BuildingBlocks");
                sb.AppendLine("{");
                if (status != "Auto") sb.AppendLine($"    Status = BuildingBlocksStatus.{status},");
                if (size != "Medium") sb.AppendLine($"    Size = BuildingBlocksSize.{size},");
                if (tone != "Accent") sb.AppendLine($"    Tone = BuildingBlocksTone.{tone},");
                if (Math.Abs(dur - 4.8) > 0.01) sb.AppendLine(CultureInfo.InvariantCulture, $"    DurationSeconds = {dur:0.#},");
                if (!looping) sb.AppendLine("    IsLooping = false,");
                if (!labelVisible) sb.AppendLine("    IsLabelVisible = false,");
                if (allowsReplay) sb.AppendLine("    AllowsReplay = true,");
                if (paused) sb.AppendLine("    IsPaused = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive build lifecycle & phase controls",
                    "Six modular blocks (nav bar, hero card with a product photo, sparkline chart, avatar row with three portraits, settings row with sliding toggle, and pill CTA) fly in on a critically damped 520 ms spring with 0 per-frame DOM rebuilds.",
                    _ => BuildExample(),
                    "new BuildingBlocks();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Preset sizes & proportional scaling",
                    "Small (280 px, narrow 12 px status label), Medium (400 px reference width), and Large (560 px). Frame radii, block radii, strokes, charts, and portraits all scale smoothly with width while never overflowing the container.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-wrap items-start justify-center gap-6 py-2",
                        Children =
                        [
                            Labeled("Small (280 px)", new BuildingBlocks { Size = BuildingBlocksSize.Small, Status = BuildingBlocksStatus.Done }),
                            Labeled("Medium (400 px)", new BuildingBlocks { Size = BuildingBlocksSize.Medium, Status = BuildingBlocksStatus.Done }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new BuildingBlocks { Size = BuildingBlocksSize.Small },
                            new BuildingBlocks { Size = BuildingBlocksSize.Medium },
                            new BuildingBlocks { Size = BuildingBlocksSize.Large },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Semantic tones & custom OKLCH brand Tint",
                    "Switch between Accent, Neutral (Monochrome), or any explicit Tint color. Button foreground ink automatically chooses white or black by WCAG contrast ratio against custom tints.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-wrap items-start justify-center gap-6 py-2",
                        Children =
                        [
                            Labeled("Accent", new BuildingBlocks { Size = BuildingBlocksSize.Small, Tone = BuildingBlocksTone.Accent, Status = BuildingBlocksStatus.Done }),
                            Labeled("Neutral", new BuildingBlocks { Size = BuildingBlocksSize.Small, Tone = BuildingBlocksTone.Neutral, Status = BuildingBlocksStatus.Done }),
                            Labeled("Emerald (#16A34A)", new BuildingBlocks { Size = BuildingBlocksSize.Small, Tint = Color.Parse("#16A34A"), Status = BuildingBlocksStatus.Done }),
                            Labeled("Indigo (#1E3A8A)", new BuildingBlocks { Size = BuildingBlocksSize.Small, Tint = Color.Parse("#1E3A8A"), Status = BuildingBlocksStatus.Done }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new BuildingBlocks { Tone = BuildingBlocksTone.Neutral },
                            new BuildingBlocks { Tint = Color.FromRgb(0x16, 0xA3, 0x4A) },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Custom wording & Replay action",
                    "Supply a BuildingBlocksLabels instance to localize every phase or describe the artifact being generated, paired with AllowsReplay on Ready.",
                    _ => new Div
                    {
                        Class = "flex w-full items-center justify-center py-2",
                        Children =
                        [
                            new BuildingBlocks
                            {
                                Size = BuildingBlocksSize.Medium,
                                Status = BuildingBlocksStatus.Done,
                                AllowsReplay = true,
                                Labels = new BuildingBlocksLabels
                                {
                                    Ready = "Your analytics workspace is ready",
                                    Replay = "Build again",
                                },
                            },
                        ],
                    },
                    """
                    new BuildingBlocks
                    {
                        Status = BuildingBlocksStatus.Done,
                        AllowsReplay = true,
                        Labels = new BuildingBlocksLabels
                        {
                            Ready = "Your analytics workspace is ready",
                            Replay = "Build again",
                        },
                    };
                    """),
                new ComponentDemoSection(
                    "Motion levels (Full, Reduced, Off)",
                    "Full runs staggered bounce-free flights, chart draw-in, sliding toggle, and the 300 ms running mark light. Reduced plays once with calm 240 ms crossfades and no travel. Off settles immediately with zero active timers.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-wrap items-start justify-center gap-6 py-2",
                        Children =
                        [
                            Labeled("Full", new BuildingBlocks { Size = BuildingBlocksSize.Small, MotionLevelOverride = ArcMotionLevel.Full }),
                            Labeled("Reduced", new BuildingBlocks { Size = BuildingBlocksSize.Small, MotionLevelOverride = ArcMotionLevel.Reduced }),
                            Labeled("Off", new BuildingBlocks { Size = BuildingBlocksSize.Small, Status = BuildingBlocksStatus.Done, MotionLevelOverride = ArcMotionLevel.Off }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new BuildingBlocks { MotionLevelOverride = ArcMotionLevel.Full },
                            new BuildingBlocks { MotionLevelOverride = ArcMotionLevel.Reduced },
                            new BuildingBlocks { MotionLevelOverride = ArcMotionLevel.Off },
                        ],
                    };
                    """),
            ],
            [
                new("Status", "BuildingBlocksStatus?", "null", "Idle (dashed slots), Building (phased build), Done (fast-forward to Ready), or null for the simulated loop."),
                new("DurationSeconds / Duration", "double / TimeSpan?", "4.8 / null", "Seconds for one build split evenly across Layout, Components, and Styling (2.4 s floor)."),
                new("IsLooping", "bool", "true", "Replays simulated builds after a 1.6 s Ready hold, or re-assembles Building runs while active (Reduced/Off always play once)."),
                new("Size / StageWidth", "BuildingBlocksSize / float?", "Medium / null", "Small (280 px), Medium (400 px), Large (560 px), or explicit StageWidth; never grows past its container."),
                new("ProductImage / Portraits", "Bitmap? / IReadOnlyList<Bitmap>?", "null", "Provide a product photo and up to three portraits for the styling phase. The caller owns the bitmaps."),
                new("Tone / Tint", "BuildingBlocksTone / Color?", "Accent / null", "Accent, Neutral (Monochrome), or explicit brand tint color with automatic WCAG contrast foreground ink."),
                new("Labels", "BuildingBlocksLabels?", "Default", "Custom wording for Idle, Layout, Components, Styling, Ready, Replay, and simulated accessible description."),
                new("IsLabelVisible / AllowsReplay", "bool / bool", "true / false", "Shows the 28 px status line (mark + crossfading label) and enables Replay on app-driven Ready states."),
                new("IsPaused / MotionLevelOverride", "bool / ArcMotionLevel?", "false / null", "Cleanly pauses all timers or overrides Full/Reduced/Off motion per instance."),
                new("OnPhaseChanged / PhaseChanged", "Action<BuildingBlocksPhase>? / Event", "null", "Notified whenever the displayed build phase changes."),
                new("OnReplay / ReplayRequested", "Action? / Event", "null", "Notified when the user activates the Replay pill button."),
            ],
            Guidance: "Bind Status to your generation request (Idle before submit, Building while streaming, Done when the artifact is ready) so BuildingBlocks fast-forwards cleanly without jarring cuts. Leave Status null for documentation previews and landing-page illustrations.");
    }

    private static Node Labeled(string caption, Node content) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            content,
            new UIText(caption) { Class = "text-[11px] font-medium text-muted" },
        ],
    };

    private static BuildingBlocksStatus? ParseStatus(string value) => value switch
    {
        "Idle" => BuildingBlocksStatus.Idle,
        "Building" => BuildingBlocksStatus.Building,
        "Done" => BuildingBlocksStatus.Done,
        _ => null,
    };

    private static BuildingBlocksSize ParseSize(string value) => value switch
    {
        "Small" => BuildingBlocksSize.Small,
        "Large" => BuildingBlocksSize.Large,
        _ => BuildingBlocksSize.Medium,
    };

    private static BuildingBlocksTone ParseTone(string value) => value switch
    {
        "Neutral" => BuildingBlocksTone.Neutral,
        _ => BuildingBlocksTone.Accent,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
        => values.TryGetValue(key, out var raw) ? raw switch
        {
            double d => d,
            float f => f,
            int i => i,
            _ => fallback,
        } : fallback;
}
