using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="AiMascot"/>, overriding <c>"ai-mascot"</c> via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> and <c>"special-ai-mascots"</c> via
/// <see cref="ComponentDemoRegistry.RegisterSpecialItem"/>.
/// </summary>
public static partial class AiMascotDemo
{
    private static readonly PlaygroundChoice[] s_statusChoices =
    [
        new("Tour", "Tour (auto)"),
        new("Idle", "Idle"),
        new("Listening", "Listening"),
        new("Thinking", "Thinking"),
        new("Writing", "Writing"),
        new("Done", "Done"),
        new("Error", "Error"),
    ];

    private static readonly PlaygroundChoice[] s_toneChoices =
    [
        new("Accent", "Accent"),
        new("Ink", "Ink"),
        new("Soft", "Soft"),
    ];

    private static readonly PlaygroundChoice[] s_followChoices =
    [
        new("Hover", "Hover"),
        new("Page", "Page"),
        new("Never", "Never"),
    ];

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ai-mascot", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-mascots",
            "AiMascot",
            new SpecialDemoItem(
                "AiMascot",
                "Expressive animated Arc AI pebble mascot with pill eyes, analytical form shade, critically damped 420 ms status blends, gaze tracking, and zero-DOM-rebuild DrawingSurface rendering.",
                static () => new MascotPreview { Kind = MascotKind.Pebble }));
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Overview",
                "Leave Status unset to play through every state on a loop, or pick any status to watch the 420 ms critically damped pose blend. Move the pointer across the mascot for spring-driven gaze tracking, or click it for a tactile bounce.",
                _ => new MascotPreview { Kind = MascotKind.Pebble },
                """
                AiMascotSamples.CreateAtlas();
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "All states",
                "Each assistant phase has its own continuous kinematics: Idle breathing & glances, Listening voice-level pulse, Thinking dual-layer orbit, seamless Writing pen cycle, Done happy squint & sparkle, and Error decaying shake with worried brows.",
                _ => new StatesGridDemo(),
                """
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new AiMascot { Status = AiMascotStatus.Idle, Size = 84f },
                        new AiMascot { Status = AiMascotStatus.Listening, Size = 84f },
                        new AiMascot { Status = AiMascotStatus.Thinking, Size = 84f },
                        new AiMascot { Status = AiMascotStatus.Writing, Size = 84f },
                        new AiMascot { Status = AiMascotStatus.Done, Size = 84f },
                        new AiMascot { Status = AiMascotStatus.Error, Size = 84f },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Sizes & compact framing",
                "The mascot is a fixed square of Size px that never reflows its parent. Below 56 px the compact framing takes over: tighter crop around the body, enlarged eyes/dot/sparkle, and no ground shadow.",
                _ => new SizesDemo(),
                """
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new AiMascot { Status = AiMascotStatus.Idle, Size = 24f },   // inline compact
                        new AiMascot { Status = AiMascotStatus.Thinking, Size = 40f }, // compact
                        new AiMascot { Status = AiMascotStatus.Writing, Size = 56f },  // regular threshold
                        new AiMascot { Status = AiMascotStatus.Listening, Size = 96f },
                        new AiMascot { Status = AiMascotStatus.Done, Size = 144f },    // empty-state hero
                    ],
                };
                """),
            new ComponentDemoSection(
                "Tones & custom colors",
                "Choose Accent, Ink, or Soft (muted surface with a 1 px hairline border), or pass BodyColor to automatically derive high-contrast OKLab dark-mixed eyes.",
                _ => new TonesDemo(),
                """
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new AiMascot { Status = AiMascotStatus.Idle, Tone = AiMascotTone.Accent },
                        new AiMascot { Status = AiMascotStatus.Idle, Tone = AiMascotTone.Ink },
                        new AiMascot { Status = AiMascotStatus.Idle, Tone = AiMascotTone.Soft },
                        new AiMascot { Status = AiMascotStatus.Done, BodyColor = Color.FromRgb(0x77, 0x47, 0xFF) },
                        new AiMascot
                        {
                            Status = AiMascotStatus.Thinking,
                            BodyColor = Color.FromRgb(0x14, 0xB8, 0xA6),
                            EyeColor = Color.White,
                            DotColor = Color.FromRgb(0xF5, 0x9E, 0x0B),
                        },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Pointer gaze & reduced motion",
                "Eyes follow the pointer on a critically damped spring (except during Thinking and Writing, which keep their own focus). Under Reduced motion, each state snaps in place to its crisp still representative pose.",
                _ => new GazeAndMotionDemo(),
                """
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new AiMascot { Status = AiMascotStatus.Idle, FollowPointer = AiMascotPointerFollow.Page },
                        new AiMascot { Status = AiMascotStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Reduced },
                    ],
                };
                """),
        ],
        [
            new("Status", "AiMascotStatus?", "null", "Current assistant state (Idle, Listening, Thinking, Writing, Done, Error); null plays the self-playing tour."),
            new("Size", "float", "96", "Fixed square width & height in logical px (>= 8). Below 56 px compact framing takes over."),
            new("Tone", "AiMascotTone", "Accent", "Body palette source: Accent, Ink, or Soft (muted fill with 1 px border)."),
            new("BodyColor", "Color?", "null", "Custom body color; automatically derives dark OKLab-mixed eyes unless EyeColor is set."),
            new("EyeColor", "Color?", "null", "Custom color for pill eyes, happy squint arcs, and worried brows."),
            new("DotColor", "Color?", "null", "Custom color for the companion dot and done sparkle."),
            new("FollowPointer", "AiMascotPointerFollow", "Hover", "When eyes follow the pointer: Hover, Page, or Never (touch ignored; Thinking/Writing keep their own gaze)."),
            new("ShowCompanion", "bool", "true", "Shows the companion dot / done sparkle."),
            new("ShowGround", "bool", "true", "Shows the soft contact shadow and writing line at 56 px and up."),
            new("IsPaused", "bool", "false", "Freezes the mascot on the current frame and resumes without a jump."),
            new("AssistantName", "string?", "null", "Assistant name used in AccessibleLabel (defaults to Labels.DefaultName = \"Assistant\")."),
            new("Label", "string?", "null", "Overrides the entire accessible label."),
            new("Labels", "AiMascotLabels?", "Default", "Localizable status words and accessible label formatter."),
            new("Announce", "bool", "false", "Announces status transitions in a polite live region."),
            new("BlendDuration", "TimeSpan?", "420 ms", "Duration of the critically damped spring blend between statuses."),
            new("MotionLevelOverride", "ArcMotionLevel?", "null", "Optional per-instance motion level override (Full, Reduced, Off)."),
            new("OnStatusChanged / StatusChanged", "Action / Event", "null", "Fired when the self-playing tour advances to the next state."),
        ],
        Guidance: "Use AiMascot to communicate live AI assistant phases without cluttering the layout. Keep Announce enabled only on the primary status-bearing mascot, and prefer compact sizes (< 56 px) inline next to chat messages.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "AiMascot",
        [
            new PlaygroundKnob("Status", PlaygroundKnobKind.Choice, "Tour", Group: "State", Choices: s_statusChoices),
            new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 96.0, Group: "Appearance", Min: 24, Max: 160, Step: 4, IsInteger: true),
            new PlaygroundKnob("Tone", PlaygroundKnobKind.Choice, "Accent", Group: "Appearance", Choices: s_toneChoices),
            new PlaygroundKnob("FollowPointer", PlaygroundKnobKind.Choice, "Hover", Group: "Behavior", Choices: s_followChoices),
            new PlaygroundKnob("ShowCompanion", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowGround", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "State"),
        ],
        (knobs, _) =>
        {
            var status = ParseStatus(GetString(knobs, "Status", "Tour"));
            float size = (float)GetDouble(knobs, "Size", 96.0);
            var tone = ParseTone(GetString(knobs, "Tone", "Accent"));
            var follow = ParseFollow(GetString(knobs, "FollowPointer", "Hover"));
            bool companion = GetBool(knobs, "ShowCompanion", true);
            bool ground = GetBool(knobs, "ShowGround", true);
            bool paused = GetBool(knobs, "IsPaused", false);

            return new AiMascot
            {
                Status = status,
                Size = size,
                Tone = tone,
                FollowPointer = follow,
                ShowCompanion = companion,
                ShowGround = ground,
                IsPaused = paused,
            };
        },
        knobs =>
        {
            string status = GetString(knobs, "Status", "Tour");
            double size = GetDouble(knobs, "Size", 96.0);
            string tone = GetString(knobs, "Tone", "Accent");
            string follow = GetString(knobs, "FollowPointer", "Hover");
            bool companion = GetBool(knobs, "ShowCompanion", true);
            bool ground = GetBool(knobs, "ShowGround", true);
            bool paused = GetBool(knobs, "IsPaused", false);

            var parts = new List<string>();
            if (status != "Tour") parts.Add($"Status=\"AiMascotStatus.{status}\"");
            if (Math.Abs(size - 96.0) > 0.1) parts.Add(string.Create(CultureInfo.InvariantCulture, $"Size=\"{size:0}\""));
            if (tone != "Accent") parts.Add($"Tone=\"AiMascotTone.{tone}\"");
            if (follow != "Hover") parts.Add($"FollowPointer=\"AiMascotPointerFollow.{follow}\"");
            if (!companion) parts.Add("ShowCompanion=\"false\"");
            if (!ground) parts.Add("ShowGround=\"false\"");
            if (paused) parts.Add("IsPaused=\"true\"");
            return "@using AwA.Arc.Special.Ai\n\n<AiMascot" + (parts.Count > 0 ? " " + string.Join(" ", parts) : "") + " />";
        },
        knobs =>
        {
            string status = GetString(knobs, "Status", "Tour");
            double size = GetDouble(knobs, "Size", 96.0);
            string tone = GetString(knobs, "Tone", "Accent");
            string follow = GetString(knobs, "FollowPointer", "Hover");
            bool companion = GetBool(knobs, "ShowCompanion", true);
            bool ground = GetBool(knobs, "ShowGround", true);
            bool paused = GetBool(knobs, "IsPaused", false);

            var lines = new List<string>();
            if (status != "Tour") lines.Add($"    Status = AiMascotStatus.{status},");
            if (Math.Abs(size - 96.0) > 0.1) lines.Add(string.Create(CultureInfo.InvariantCulture, $"    Size = {size:0}f,"));
            if (tone != "Accent") lines.Add($"    Tone = AiMascotTone.{tone},");
            if (follow != "Hover") lines.Add($"    FollowPointer = AiMascotPointerFollow.{follow},");
            if (!companion) lines.Add("    ShowCompanion = false,");
            if (!ground) lines.Add("    ShowGround = false,");
            if (paused) lines.Add("    IsPaused = true,");
            return lines.Count == 0
                ? "new AiMascot();"
                : "new AiMascot\n{\n" + string.Join("\n", lines) + "\n};";
        });

    private static double GetDouble(IReadOnlyDictionary<string, object> knobs, string key, double fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToDouble(val, CultureInfo.InvariantCulture) : fallback;

    private static bool GetBool(IReadOnlyDictionary<string, object> knobs, string key, bool fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToBoolean(val, CultureInfo.InvariantCulture) : fallback;

    private static string GetString(IReadOnlyDictionary<string, object> knobs, string key, string fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToString(val, CultureInfo.InvariantCulture) ?? fallback : fallback;

    private static AiMascotStatus? ParseStatus(string name) => name switch
    {
        "Idle" => AiMascotStatus.Idle,
        "Listening" => AiMascotStatus.Listening,
        "Thinking" => AiMascotStatus.Thinking,
        "Writing" => AiMascotStatus.Writing,
        "Done" => AiMascotStatus.Done,
        "Error" => AiMascotStatus.Error,
        _ => null,
    };

    private static AiMascotTone ParseTone(string name) => name switch
    {
        "Ink" => AiMascotTone.Ink,
        "Soft" => AiMascotTone.Soft,
        _ => AiMascotTone.Accent,
    };

    private static AiMascotPointerFollow ParseFollow(string name) => name switch
    {
        "Page" => AiMascotPointerFollow.Page,
        "Never" => AiMascotPointerFollow.Never,
        _ => AiMascotPointerFollow.Hover,
    };

    // ------------------------------------------------------------------ Interactive Demo Views

    private sealed partial class StatesGridDemo : Component
    {
        private static readonly AiMascotStatus[] s_all =
        [
            AiMascotStatus.Idle,
            AiMascotStatus.Listening,
            AiMascotStatus.Thinking,
            AiMascotStatus.Writing,
            AiMascotStatus.Done,
            AiMascotStatus.Error,
        ];

        protected override Node Build()
        {
            var cards = new NodeList(s_all.Length);
            foreach (var status in s_all)
            {
                cards.Add(new Div
                {
                    Key = status.ToString(),
                    Class = "flex flex-col items-center gap-2 rounded-panel border border-border-subtle bg-surface/60 px-4 py-3",
                    Children =
                    [
                        new AiMascot { Key = "mascot-" + status, Status = status, Size = 84f },
                        new UIText(status.ToString()) { Class = "text-xs font-medium text-secondary" },
                    ],
                });
            }

            return new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-3",
                Children = cards,
            };
        }
    }

    private sealed partial class SizesDemo : Component
    {
        private static readonly (float Size, AiMascotStatus Status, string Caption)[] s_sizes =
        [
            (24f, AiMascotStatus.Idle, "24 px · compact"),
            (40f, AiMascotStatus.Thinking, "40 px · compact"),
            (56f, AiMascotStatus.Writing, "56 px · regular"),
            (96f, AiMascotStatus.Listening, "96 px · default"),
            (136f, AiMascotStatus.Done, "136 px · hero"),
        ];

        protected override Node Build()
        {
            var items = new NodeList(s_sizes.Length);
            foreach (var (size, status, caption) in s_sizes)
            {
                items.Add(new Div
                {
                    Key = caption,
                    Class = "flex flex-col items-center gap-2",
                    Children =
                    [
                        new AiMascot { Status = status, Size = size },
                        new UIText(caption) { Class = "text-[11px] text-muted" },
                    ],
                });
            }

            return new Div
            {
                Class = "flex flex-wrap items-end justify-center gap-6 py-2",
                Children = items,
            };
        }
    }

    private sealed partial class TonesDemo : Component
    {
        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-6 py-2",
                Children =
                [
                    Tile("Accent", new AiMascot { Status = AiMascotStatus.Idle, Size = 88f, Tone = AiMascotTone.Accent }),
                    Tile("Ink", new AiMascot { Status = AiMascotStatus.Idle, Size = 88f, Tone = AiMascotTone.Ink }),
                    Tile("Soft", new AiMascot { Status = AiMascotStatus.Idle, Size = 88f, Tone = AiMascotTone.Soft }),
                    Tile("BodyColor OKLab", new AiMascot { Status = AiMascotStatus.Done, Size = 88f, BodyColor = Color.FromRgb(0x77, 0x47, 0xFF) }),
                    Tile("Custom trio", new AiMascot
                    {
                        Status = AiMascotStatus.Thinking,
                        Size = 88f,
                        BodyColor = Color.FromRgb(0x14, 0xB8, 0xA6),
                        EyeColor = Color.White,
                        DotColor = Color.FromRgb(0xF5, 0x9E, 0x0B),
                    }),
                ],
            };
        }

        private static Node Tile(string label, AiMascot mascot) => new Div
        {
            Class = "flex flex-col items-center gap-2",
            Children =
            [
                mascot,
                new UIText(label) { Class = "text-xs text-secondary" },
            ],
        };
    }

    private sealed partial class GazeAndMotionDemo : Component
    {
        private AiMascot? _pageMascot;
        private readonly State<AiMascotStatus> _reducedStatus = new(AiMascotStatus.Thinking);

        protected override Node Build()
        {
            var reduced = _reducedStatus.Value;
            return new Div
            {
                Class = "flex flex-wrap items-stretch justify-center gap-6 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-[240px] flex-col items-center justify-center gap-3 rounded-panel border border-border-subtle bg-surface/60 p-6",
                        OnPointerMove = e => _pageMascot?.TrackClientPointer(e.Position, e.PointerType),
                        OnPointerLeave = _ => _pageMascot?.SetPointer(null),
                        Children =
                        [
                            new AiMascot
                            {
                                Status = AiMascotStatus.Idle,
                                Size = 96f,
                                FollowPointer = AiMascotPointerFollow.Page,
                                OnReady = m => _pageMascot = m,
                            },
                            new UIText("Move pointer anywhere in this card") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex min-w-[240px] flex-col items-center justify-center gap-3 rounded-panel border border-border-subtle bg-surface/60 p-6",
                        Children =
                        [
                            new AiMascot
                            {
                                Status = reduced,
                                Size = 96f,
                                MotionLevelOverride = ArcMotionLevel.Reduced,
                            },
                            new UIButton
                            {
                                Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                                OnClick = _ => _reducedStatus.Value = (AiMascotStatus)(((int)reduced + 1) % 6),
                                Children = [new UIText($"Reduced · {reduced} (next)")],
                            },
                        ],
                    },
                ],
            };
        }
    }
}
