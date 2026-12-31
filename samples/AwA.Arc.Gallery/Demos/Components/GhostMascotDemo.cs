using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="GhostMascot"/>, matching official <c>TKCode.Arc</c>'s
/// floating spectral mascot: two-wave cubic Hermite hem, clipped form shade, critically damped gazing eyes,
/// pointer follow, tap bounce, all 7 status poses, tones &amp; custom OKLab palettes, compact drawing under 56px,
/// and Full / Reduced / Off motion compliance.
/// </summary>
public static partial class GhostMascotDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ghost-mascot", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-mascots",
            "GhostMascot",
            new SpecialDemoItem(
                "GhostMascot",
                "Floating ghost assistant with two-wave Hermite hem, critically damped gazing eyes, pointer follow, tap bounce, and 400ms velocity-preserving pose blends.",
                static () => new MascotPreview { Kind = MascotKind.Ghost }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "GhostMascot",
            [
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "Auto",
                    Group: "State",
                    Choices:
                    [
                        new("Auto", "Auto (Self-play)"),
                        new("Idle", "Idle"),
                        new("Listening", "Listening"),
                        new("Thinking", "Thinking"),
                        new("Writing", "Writing"),
                        new("Done", "Done"),
                        new("Error", "Error"),
                        new("Sleeping", "Sleeping"),
                    ]),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Accent",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Accent", "Accent"),
                        new("Sheet", "Sheet"),
                        new("Ink", "Ink"),
                        new("Muted", "Muted"),
                    ]),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 96, Group: "Geometry", Min: 24, Max: 160, Step: 8, IsInteger: true),
                new PlaygroundKnob("ShowGround", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("ShowStatusLabel", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("FollowPointer", PlaygroundKnobKind.Switch, true, Group: "Interaction"),
                new PlaygroundKnob("TapBounce", PlaygroundKnobKind.Switch, true, Group: "Interaction"),
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Motion"),
            ],
            (values, _) =>
            {
                string statusChoice = KnobString(values, "Status", "Auto");
                string toneChoice = KnobString(values, "Tone", "Accent");
                int size = KnobInt(values, "Size", 96);
                bool showGround = KnobBool(values, "ShowGround", true);
                bool showLabel = KnobBool(values, "ShowStatusLabel", true);
                bool followPointer = KnobBool(values, "FollowPointer", true);
                bool tapBounce = KnobBool(values, "TapBounce", true);
                bool paused = KnobBool(values, "IsPaused", false);

                return new GhostMascot
                {
                    Status = ParseStatus(statusChoice),
                    Tone = ParseTone(toneChoice),
                    Size = size,
                    ShowGround = showGround,
                    ShowStatusLabel = showLabel,
                    FollowPointer = followPointer,
                    TapBounce = tapBounce,
                    IsPaused = paused,
                };
            },
            values =>
            {
                string statusChoice = KnobString(values, "Status", "Auto");
                string toneChoice = KnobString(values, "Tone", "Accent");
                int size = KnobInt(values, "Size", 96);
                bool showGround = KnobBool(values, "ShowGround", true);
                bool showLabel = KnobBool(values, "ShowStatusLabel", true);
                bool followPointer = KnobBool(values, "FollowPointer", true);
                bool tapBounce = KnobBool(values, "TapBounce", true);
                bool paused = KnobBool(values, "IsPaused", false);

                string attrs = string.Concat(
                    statusChoice != "Auto" ? $"\n             Status=\"GhostMascotStatus.{statusChoice}\"" : "",
                    toneChoice != "Accent" ? $"\n             Tone=\"GhostMascotTone.{toneChoice}\"" : "",
                    size != 96 ? $"\n             Size=\"{size}\"" : "",
                    !showGround ? "\n             ShowGround=\"false\"" : "",
                    !showLabel ? "\n             ShowStatusLabel=\"false\"" : "",
                    !followPointer ? "\n             FollowPointer=\"false\"" : "",
                    !tapBounce ? "\n             TapBounce=\"false\"" : "",
                    paused ? "\n             IsPaused=\"true\"" : "");

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc.Special.Ai

                    <GhostMascot{0} />
                    """,
                    attrs);
            },
            values =>
            {
                string statusChoice = KnobString(values, "Status", "Auto");
                string toneChoice = KnobString(values, "Tone", "Accent");
                int size = KnobInt(values, "Size", 96);
                bool showGround = KnobBool(values, "ShowGround", true);
                bool showLabel = KnobBool(values, "ShowStatusLabel", true);
                bool followPointer = KnobBool(values, "FollowPointer", true);
                bool tapBounce = KnobBool(values, "TapBounce", true);
                bool paused = KnobBool(values, "IsPaused", false);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new GhostMascot
                    {{
                        Status = {0},
                        Tone = GhostMascotTone.{1},
                        Size = {2}f,
                        ShowGround = {3},
                        ShowStatusLabel = {4},
                        FollowPointer = {5},
                        TapBounce = {6},
                        IsPaused = {7},
                    }};
                    """,
                    statusChoice == "Auto" ? "null" : $"GhostMascotStatus.{statusChoice}",
                    toneChoice,
                    size,
                    showGround ? "true" : "false",
                    showLabel ? "true" : "false",
                    followPointer ? "true" : "false",
                    tapBounce ? "true" : "false",
                    paused ? "true" : "false");
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Ghost Mascot",
                    "Hover over the mascot so its critically damped eyes follow your cursor, tap to bounce, or switch statuses to watch every pose value blend over 400ms on a velocity-preserving cubic Hermite with zero per-frame DOM rebuilds.",
                    _ => new MascotPreview { Kind = MascotKind.Ghost },
                    """
                    new GhostMascot { Size = 152, AssistantName = "Atlas", ShowStatusLabel = false };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.Special.Ai

                    <GhostMascot Size="152" AssistantName="Atlas" ShowStatusLabel="false" />
                    """,
                    Playground: playground),

                new ComponentDemoSection(
                    "All Assistant States",
                    "Idle floats and glances, Listening leans forward with wide eyes, Thinking drifts translucent toward an inward spiral swirl, Writing tracks a tiny pen word by word, Done smiles with twin four-point sparkles, Error wobbles once and droops, and Sleeping rests with rising Z marks.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6 py-2",
                        Children =
                        [
                            new GhostMascot { Status = GhostMascotStatus.Idle, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Listening, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Thinking, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Writing, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Done, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Error, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Sleeping, Size = 88f },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new GhostMascot { Status = GhostMascotStatus.Thinking, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Writing, Size = 88f },
                            new GhostMascot { Status = GhostMascotStatus.Done, Size = 88f },
                        ],
                    };
                    """),

                new ComponentDemoSection(
                    "Tones & Custom OKLab Palette",
                    "Choose Accent, classic pale Sheet (with 1px hairline border), Ink, or Muted — or pass any custom SheetColor and let OKLab automatically derive high-contrast eyes and clipped form shade.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-8 py-2",
                        Children =
                        [
                            ToneCard("Accent", new GhostMascot { Status = GhostMascotStatus.Idle, Tone = GhostMascotTone.Accent, Size = 88f, ShowStatusLabel = false }),
                            ToneCard("Sheet", new GhostMascot { Status = GhostMascotStatus.Thinking, Tone = GhostMascotTone.Sheet, Size = 88f, ShowStatusLabel = false }),
                            ToneCard("Ink", new GhostMascot { Status = GhostMascotStatus.Done, Tone = GhostMascotTone.Ink, Size = 88f, ShowStatusLabel = false }),
                            ToneCard("Muted", new GhostMascot { Status = GhostMascotStatus.Listening, Tone = GhostMascotTone.Muted, Size = 88f, ShowStatusLabel = false }),
                            ToneCard("Custom OKLab", new GhostMascot
                            {
                                Status = GhostMascotStatus.Writing,
                                SheetColor = Color.FromRgb(0x63, 0x66, 0xF1),
                                MarkColor = Color.FromRgb(0xF5, 0x9E, 0x0B),
                                Size = 88f,
                                ShowStatusLabel = false,
                            }),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new GhostMascot { Tone = GhostMascotTone.Sheet, Status = GhostMascotStatus.Thinking },
                            new GhostMascot { SheetColor = Color.FromRgb(0x63, 0x66, 0xF1), MarkColor = Color.FromRgb(0xF5, 0x9E, 0x0B) },
                        ],
                    };
                    """),

                new ComponentDemoSection(
                    "Sizes & Compact Mode (< 56 px)",
                    "Below 56 px, GhostMascot switches to its compact framing: 1.2x zoom around the head, 1.35x eye scale, 1.75x mark strokes, gentler motion, and no ground shadow so 24 px inline badges stay crisp.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-end justify-center gap-6 py-2",
                        Children =
                        [
                            SizeCard("24 px (compact)", 24f),
                            SizeCard("36 px (compact)", 36f),
                            SizeCard("48 px (compact)", 48f),
                            SizeCard("64 px (regular)", 64f),
                            SizeCard("96 px (default)", 96f),
                            SizeCard("136 px (hero)", 136f),
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new GhostMascot { Size = 24f, Status = GhostMascotStatus.Thinking, ShowStatusLabel = false },
                            new GhostMascot { Size = 96f, Status = GhostMascotStatus.Thinking },
                        ],
                    };
                    """),

                new ComponentDemoSection(
                    "Motion Levels (Full / Reduced / Off)",
                    "Under Reduced or Off motion, the mascot switches directly to crisp representative poses (half-drawn swirl, half-written line, full sparkle) without floating, blinking, or wobbling, stopping its clock when idle.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-10 py-2",
                        Children =
                        [
                            ToneCard("Full motion", new GhostMascot { Status = GhostMascotStatus.Writing, Size = 88f, MotionLevelOverride = ArcMotionLevel.Full, ShowStatusLabel = false }),
                            ToneCard("Reduced motion", new GhostMascot { Status = GhostMascotStatus.Writing, Size = 88f, MotionLevelOverride = ArcMotionLevel.Reduced, ShowStatusLabel = false }),
                            ToneCard("Off motion", new GhostMascot { Status = GhostMascotStatus.Thinking, Size = 88f, MotionLevelOverride = ArcMotionLevel.Off, ShowStatusLabel = false }),
                        ],
                    },
                    """
                    new GhostMascot { Status = GhostMascotStatus.Writing, MotionLevelOverride = ArcMotionLevel.Reduced };
                    """),
            ],
            [
                new ApiPropSpec("Status", "GhostMascotStatus?", "null", "Explicit pose (Idle, Listening, Thinking, Writing, Done, Error, Sleeping). Null runs the 6-state self-play showcase."),
                new ApiPropSpec("Size", "float", "96f", "Square canvas size in logical px (8..1024). Below 56 px activates the compact drawing."),
                new ApiPropSpec("Tone", "GhostMascotTone", "Accent", "Theme palette: Accent, Sheet (raised + hairline), Ink, Neutral, or Muted."),
                new ApiPropSpec("SheetColor", "Color?", "null", "Custom sheet fill overriding Tone; automatically derives dark OKLab eyes unless EyeColor is set."),
                new ApiPropSpec("EyeColor", "Color?", "null", "Custom color for eyes, happy/sleepy arcs, and smile."),
                new ApiPropSpec("MarkColor", "Color?", "null", "Custom color for thinking swirl, writing pen & line, done sparkle, and sleep Z marks."),
                new ApiPropSpec("ShadeColor", "Color?", "null", "Custom clipped form shade color."),
                new ApiPropSpec("GroundColor", "Color?", "null", "Custom floating drop shadow color."),
                new ApiPropSpec("ShowGround", "bool", "true", "Draws the height-responsive floating ground shadow at 56 px and up."),
                new ApiPropSpec("ShowStatusLabel", "bool", "true", "Shows the compact status pill beneath the mascot (updated via fine-grained text binding with 0 DOM rebuilds)."),
                new ApiPropSpec("FollowPointer", "bool", "true", "Subtly steers the critically damped eyes toward the cursor on hover."),
                new ApiPropSpec("TapBounce", "bool", "true", "Triggers a volume-preserving squash-and-stretch hop when tapped."),
                new ApiPropSpec("IsPaused", "bool", "false", "Freezes the animation clock on the exact current frame and resumes cleanly."),
                new ApiPropSpec("AssistantName", "string", "\"Assistant\"", "Name interpolated into SpokenName / aria-label."),
                new ApiPropSpec("AccessibleName", "string?", "null", "Full accessible name override."),
                new ApiPropSpec("Announce", "bool", "false", "Sets aria-live=\"polite\" when true."),
                new ApiPropSpec("Labels", "GhostMascotLabels", "new()", "Localizable status words and LabelFormat string."),
                new ApiPropSpec("OnStatusChanged", "Action<GhostMascotStatus>?", "null", "Callback raised when self-play advances to a new state."),
            ]);
    }

    private static Node ToneCard(string caption, GhostMascot mascot) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            mascot,
            new UIText(caption) { Class = "text-xs font-medium text-secondary" },
        ],
    };

    private static Node SizeCard(string caption, float size) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            new GhostMascot { Status = GhostMascotStatus.Thinking, Size = size, ShowStatusLabel = false },
            new UIText(caption) { Class = "text-[11px] text-muted" },
        ],
    };

    private static GhostMascotStatus? ParseStatus(string value) => value switch
    {
        "Idle" => GhostMascotStatus.Idle,
        "Listening" => GhostMascotStatus.Listening,
        "Thinking" => GhostMascotStatus.Thinking,
        "Writing" => GhostMascotStatus.Writing,
        "Done" => GhostMascotStatus.Done,
        "Error" => GhostMascotStatus.Error,
        "Sleeping" => GhostMascotStatus.Sleeping,
        _ => null,
    };

    private static GhostMascotTone ParseTone(string value) => value switch
    {
        "Sheet" => GhostMascotTone.Sheet,
        "Ink" => GhostMascotTone.Ink,
        "Muted" => GhostMascotTone.Muted,
        "Neutral" => GhostMascotTone.Neutral,
        _ => GhostMascotTone.Accent,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? v switch
        {
            int i => i,
            double d => (int)Math.Round(d),
            float f => (int)MathF.Round(f),
            _ => fallback,
        } : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;
}
