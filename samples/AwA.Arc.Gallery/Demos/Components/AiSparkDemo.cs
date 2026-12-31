using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AiSpark"/>, overriding
/// <c>"ai-spark"</c> and its Special.Ai group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AiSparkDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ai-spark", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "AiSpark",
            new SpecialDemoItem(
                "AiSpark",
                "1:1 Arc AI spark mark with 4 primary + 4 diagonal tapered rays, critically damped spring blends, OKLCH luminescence, orbiting satellite sparks, and smooth crossfading/shimmering labels across Mark, Pill, Avatar, Button, and Inline variants.",
                static () => new MascotPreview { Kind = MascotKind.Spark }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AiSpark",
            [
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "Auto",
                    Group: "State",
                    Choices:
                    [
                        new("Auto", "Auto (self-play)"),
                        new("Idle", "Idle"),
                        new("Thinking", "Thinking"),
                        new("Writing", "Writing"),
                        new("Done", "Done"),
                        new("Error", "Error"),
                    ]),
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Pill",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Mark", "Mark"),
                        new("Pill", "Pill"),
                        new("Avatar", "Avatar"),
                        new("Button", "Button"),
                        new("Inline", "Inline"),
                    ]),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Accent",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Accent", "Accent"),
                        new("Foreground", "Foreground"),
                        new("Muted", "Muted"),
                        new("Soft", "Soft"),
                        new("Inherit", "Inherit"),
                    ]),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 0, Group: "Appearance", Min: 0, Max: 96, Step: 4, IsInteger: true),
                new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Motion", Min: 0.5, Max: 3.0, Step: 0.25),
                new PlaygroundKnob("Twinkle", PlaygroundKnobKind.Switch, true, Group: "Motion"),
                new PlaygroundKnob("Luminescence", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Motion"),
            ],
            (values, _) =>
            {
                int rawSize = KnobInt(values, "Size", 0);
                return new AiSpark
                {
                    Status = ParseStatus(KnobString(values, "Status", "Auto")),
                    Variant = ParseVariant(KnobString(values, "Variant", "Pill")),
                    Tone = ParseTone(KnobString(values, "Tone", "Accent")),
                    Size = rawSize > 0 ? rawSize : float.NaN,
                    Speed = KnobDouble(values, "Speed", 1.0),
                    Twinkle = KnobBool(values, "Twinkle", true),
                    Luminescence = KnobBool(values, "Luminescence", true),
                    IsPaused = KnobBool(values, "IsPaused", false),
                };
            },
            values =>
            {
                string status = KnobString(values, "Status", "Auto");
                string variant = KnobString(values, "Variant", "Pill");
                string tone = KnobString(values, "Tone", "Accent");
                int size = KnobInt(values, "Size", 0);
                double speed = KnobDouble(values, "Speed", 1.0);
                bool twinkle = KnobBool(values, "Twinkle", true);
                bool lum = KnobBool(values, "Luminescence", true);
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.Append("<AiSpark");
                if (status != "Auto") sb.Append($" Status=\"AiSparkStatus.{status}\"");
                if (variant != "Mark") sb.Append($" Variant=\"AiSparkVariant.{variant}\"");
                if (tone != "Accent") sb.Append($" Tone=\"AiSparkTone.{tone}\"");
                if (size > 0) sb.Append(CultureInfo.InvariantCulture, $" Size=\"{size}\"");
                if (Math.Abs(speed - 1.0) > 0.01) sb.Append(CultureInfo.InvariantCulture, $" Speed=\"{speed:0.##}\"");
                if (!twinkle) sb.Append(" Twinkle=\"false\"");
                if (!lum) sb.Append(" Luminescence=\"false\"");
                if (paused) sb.Append(" IsPaused=\"true\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                string status = KnobString(values, "Status", "Auto");
                string variant = KnobString(values, "Variant", "Pill");
                string tone = KnobString(values, "Tone", "Accent");
                int size = KnobInt(values, "Size", 0);
                double speed = KnobDouble(values, "Speed", 1.0);
                bool twinkle = KnobBool(values, "Twinkle", true);
                bool lum = KnobBool(values, "Luminescence", true);
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("new AiSpark");
                sb.AppendLine("{");
                if (status != "Auto") sb.AppendLine($"    Status = AiSparkStatus.{status},");
                sb.AppendLine($"    Variant = AiSparkVariant.{variant},");
                if (tone != "Accent") sb.AppendLine($"    Tone = AiSparkTone.{tone},");
                if (size > 0) sb.AppendLine(CultureInfo.InvariantCulture, $"    Size = {size}f,");
                if (Math.Abs(speed - 1.0) > 0.01) sb.AppendLine(CultureInfo.InvariantCulture, $"    Speed = {speed:0.##},");
                if (!twinkle) sb.AppendLine("    Twinkle = false,");
                if (!lum) sb.AppendLine("    Luminescence = false,");
                if (paused) sb.AppendLine("    IsPaused = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive state blend & self-play",
                    "Every state change blends smoothly from the mark's live pose and velocity via a critically damped spring (0.48 s visual duration), with monotonic cubic-Hermite spin glide home, done gather, error shake, and 0 per-frame DOM rebuilds.",
                    _ => new MascotPreview { Kind = MascotKind.Spark },
                    """
                    new AiSpark { Size = 120, Luminescence = false };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "All five variants",
                    "Mark (24 px standalone), Pill (28 px capsule with crossfading & shimmering label), Avatar (32 px OKLab tinted tile with 56% mark ratio), Button (32 px interactive capsule), and Inline (compact text-flow status).",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6 py-2",
                        Children =
                        [
                            Labeled("Mark", new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Thinking }),
                            Labeled("Pill", new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking }),
                            Labeled("Avatar", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Writing }),
                            Labeled("Button", new AiSpark { Variant = AiSparkVariant.Button, Status = AiSparkStatus.Idle, Label = "Ask AI" }),
                            Labeled("Inline", new Div
                            {
                                Class = "inline-flex items-center gap-1.5 text-sm text-foreground",
                                Children =
                                [
                                    new UIText("Assistant:"),
                                    new AiSpark { Variant = AiSparkVariant.Inline, Status = AiSparkStatus.Writing, Label = "drafting reply" },
                                ],
                            }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Thinking },
                            new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking },
                            new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Writing },
                            new AiSpark { Variant = AiSparkVariant.Button, Status = AiSparkStatus.Idle, Label = "Ask AI" },
                            new AiSpark { Variant = AiSparkVariant.Inline, Status = AiSparkStatus.Writing, Label = "drafting reply" },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Optical weight hinting & satellite particles",
                    "Rays automatically thicken below 32 px on a log scale (1.3× at 16 px), diagonals simplify into crisp dots below 18 px, and two orbiting satellite sparks fade in while writing at 40 px and above.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-end justify-center gap-6 py-2",
                        Children =
                        [
                            Labeled("14 px (dots)", new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 14f }),
                            Labeled("18 px", new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 18f }),
                            Labeled("24 px", new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 24f }),
                            Labeled("32 px", new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 32f }),
                            Labeled("48 px (orbit)", new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 48f }),
                            Labeled("72 px (orbit)", new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 72f }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 14f },
                            new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 48f },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Semantic tones & custom MarkColor",
                    "Diagonals, core, luminescence, and avatar tiles are derived automatically in OKLab from Accent, Foreground, Muted, Soft, Inherit, or any explicit MarkColor.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-5 py-2",
                        Children =
                        [
                            Labeled("Accent", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Idle, Tone = AiSparkTone.Accent, Size = 40f }),
                            Labeled("Foreground", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Idle, Tone = AiSparkTone.Foreground, Size = 40f }),
                            Labeled("Muted", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Idle, Tone = AiSparkTone.Muted, Size = 40f }),
                            Labeled("Soft", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Idle, Tone = AiSparkTone.Soft, Size = 40f }),
                            Labeled("Violet", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Thinking, MarkColor = Color.Parse("#7C3AED"), Size = 40f }),
                            Labeled("Emerald", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Writing, MarkColor = Color.Parse("#10B981"), Size = 40f }),
                            Labeled("Error", new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Error, Size = 40f }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new AiSpark { Variant = AiSparkVariant.Avatar, Tone = AiSparkTone.Accent, Size = 40f },
                            new AiSpark { Variant = AiSparkVariant.Avatar, MarkColor = Color.FromRgb(0x7C, 0x3A, 0xED), Size = 40f },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Motion levels (Full, Reduced, Off)",
                    "Full runs continuous loops, spin, gather, shake, particles, and shimmer. Reduced uses calm still poses with a 200 ms ease-out blend and no spin/shake. Off switches immediately with zero active timers.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6 py-2",
                        Children =
                        [
                            Labeled("Full", new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Full }),
                            Labeled("Reduced", new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Reduced }),
                            Labeled("Off", new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Off }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Reduced },
                            new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Off },
                        ],
                    };
                    """),
            ],
            [
                new("Status", "AiSparkStatus?", "null", "Idle, Thinking, Writing (Generating), Done, Error, or null for automatic self-play."),
                new("Variant", "AiSparkVariant", "Mark", "Mark (24 px), Pill (28 px capsule), Avatar (32 px tile), Button (32 px interactive), or Inline (14 px text flow)."),
                new("Size", "float", "NaN (auto)", "Mark or tile side in px; NaN uses the variant's designed default (24 / 32 / 16 / 16 / 14)."),
                new("Tone", "AiSparkTone", "Accent", "Accent, Foreground, Muted, Soft, or Inherit. Error always eases in OKLab toward a muted danger tone."),
                new("MarkColor / InheritColor", "Color?", "null", "Explicit color override for the mark or for Inherit tone."),
                new("Label / Labels", "string? / AiSparkLabels?", "null", "Custom status label override or full localization table for labels and spoken phrases."),
                new("Speed / Twinkle / IsPaused", "double / bool / bool", "1.0 / true / false", "Loop & spin speed multiplier, idle diagonal twinkle toggle, and phase-preserving pause."),
                new("Luminescence", "bool", "true", "Enables soft OKLCH radial and conic luminescence behind the rays."),
                new("Announce / AccessibleName", "bool / string?", "true / null", "Polite live-region announcements for explicit status changes and accessible name override."),
                new("MotionLevelOverride", "ArcMotionLevel?", "null", "Optional per-instance motion override (Full, Reduced, Off)."),
                new("OnStatusChanged / OnClick", "Action<AiSparkStatus>? / Action?", "null", "Callbacks for status changes and interactive activation."),
            ],
            Guidance: "Use AiSpark as a compact 16–24 px mark inside chat messages or headers, Pill for live status updates with crossfading shimmering labels, Avatar for round assistant badges, Button for AI action triggers, and Inline inside prose.");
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

    private static AiSparkStatus? ParseStatus(string value) => value switch
    {
        "Idle" => AiSparkStatus.Idle,
        "Thinking" => AiSparkStatus.Thinking,
        "Writing" => AiSparkStatus.Writing,
        "Done" => AiSparkStatus.Done,
        "Error" => AiSparkStatus.Error,
        _ => null,
    };

    private static AiSparkVariant ParseVariant(string value) => value switch
    {
        "Pill" => AiSparkVariant.Pill,
        "Avatar" => AiSparkVariant.Avatar,
        "Button" => AiSparkVariant.Button,
        "Inline" => AiSparkVariant.Inline,
        _ => AiSparkVariant.Mark,
    };

    private static AiSparkTone ParseTone(string value) => value switch
    {
        "Foreground" => AiSparkTone.Foreground,
        "Muted" => AiSparkTone.Muted,
        "Soft" => AiSparkTone.Soft,
        "Inherit" => AiSparkTone.Inherit,
        _ => AiSparkTone.Accent,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string key, int fallback)
        => values.TryGetValue(key, out var raw) ? raw switch
        {
            int i => i,
            double d => (int)Math.Round(d),
            float f => (int)MathF.Round(f),
            _ => fallback,
        } : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
        => values.TryGetValue(key, out var raw) ? raw switch
        {
            double d => d,
            float f => f,
            int i => i,
            _ => fallback,
        } : fallback;
}
