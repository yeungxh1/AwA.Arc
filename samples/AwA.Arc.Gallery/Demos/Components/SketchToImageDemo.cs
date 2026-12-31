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
/// Dedicated 1:1 ArcGallery showcase for <see cref="SketchToImage"/>, overriding <c>"sketch-to-image"</c> via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> and <c>"special-ai-creative-code"</c> via
/// <see cref="ComponentDemoRegistry.RegisterSpecialItem"/>.
/// </summary>
public static partial class SketchToImageDemo
{
    private static readonly PlaygroundChoice[] s_presetChoices =
    [
        new("alpine", "Alpine ridges"),
        new("lighthouse", "Twilight lighthouse"),
        new("botanical", "Botanical glasshouse"),
        new("pavilion", "Dusk pavilion"),
    ];

    private static readonly PlaygroundChoice[] s_statusChoices =
    [
        new("Auto", "Auto loop"),
        new("Idle", "Idle"),
        new("Sketching", "Sketching"),
        new("Blocking", "Blocking"),
        new("Refining", "Refining"),
        new("Done", "Done"),
    ];

    private static readonly PlaygroundChoice[] s_sizeChoices =
    [
        new("Small", "Small (340 px)"),
        new("Medium", "Medium (520 px)"),
        new("Large", "Large (720 px)"),
    ];

    private static readonly PlaygroundChoice[] s_toneChoices =
    [
        new("Accent", "Accent"),
        new("Neutral", "Neutral"),
    ];

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("sketch-to-image", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "SketchToImage",
            new SpecialDemoItem(
                "SketchToImage",
                "Artist-paced 6-layer sketch-to-image card: live vector pencil strokes with lifted pen travel, round-brush flat color blocking, blurred soft/detail passes, luminous diffusion sweep, film grain, warm light, and zero-DOM-rebuild DrawingSurface rendering.",
                static () => AlpineExample()));
    }

    private static SketchToImage AlpineExample() => new()
    {
        Scene = SketchToImageSamples.Alpine,
        Image = PreviewPhotos.Alpine,
        ShowScanSweep = false,
        Prompt = SketchToImageSamples.AlpinePrompt,
    };

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Overview",
                "Leave Status unset to watch the full 9-second artist pass loop from blank paper: pencil strokes with a lifting pen tip (0–38%), round-brush color blocking (38–62%), two blurred passes with film grain and warm light (62–88%), and the final crossfade to the sharp image (88–100%). Drag the hairline progress bar to scrub directly.",
                _ => AlpineExample(),
                """
                new SketchToImage
                {
                    Scene = SketchToImageSamples.Alpine,
                    ShowScanSweep = false,
                    Prompt = SketchToImageSamples.AlpinePrompt,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Controlled stages & progress",
                "Bind Status (Idle, Sketching, Blocking, Refining, Done) or Progress (0..1) to mirror a live generation pipeline. Each stage paints smoothly to its end and holds with a shimmering label until the next stage arrives; moving backward fades gently to blank paper in 520 ms before repainting.",
                _ => new StagesControlDemo(),
                """
                new SketchToImage
                {
                    Scene = SketchToImageSamples.Lighthouse,
                    Prompt = SketchToImageSamples.LighthousePrompt,
                    Status = SketchToImageStatus.Sketching,
                    OnStageChanged = stage => Console.WriteLine(stage),
                };
                """),
            new ComponentDemoSection(
                "Before / after compare & freehand sketch",
                "Pass CompareSplit (0..1) to turn the canvas into a draggable wireframe-vs-render split curtain, or enable AllowFreehandSketch to draw custom vector ink strokes directly onto the paper.",
                _ => new InteractiveCanvasDemo(),
                """
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        // Draggable before/after sketch-to-render curtain
                        new SketchToImage
                        {
                            Scene = SketchToImageSamples.Botanical,
                            Prompt = SketchToImageSamples.BotanicalPrompt,
                            CompareSplit = 0.48,
                        },

                        // Interactive freehand sketch overlay
                        new SketchToImage
                        {
                            Scene = SketchToImageSamples.Pavilion,
                            AllowFreehandSketch = true,
                        },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Sizes, neutral tone & motion levels",
                "Small (340 px) and narrow cards (< 400 px) automatically drop Replay to an icon-only pill. Neutral tone draws pencil lines, stage glyph, and progress bar in Foreground ink. Under Reduced motion, stage transitions crossfade cleanly in 160 ms without stroke motion.",
                _ => new VariantsAndMotionDemo(),
                """
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new SketchToImage { Size = ControlSize.Small, Tone = SketchToImageTone.Neutral },
                        new SketchToImage { Status = SketchToImageStatus.Blocking, MotionLevelOverride = ArcMotionLevel.Reduced },
                    ],
                };
                """),
        ],
        [
            new("Scene", "SketchToImageScene?", "Alpine", "600 × 400 vector lines, color-blocking regions, warm light position, and optional finished Bitmap. Set null explicitly for blank paper."),
            new("Image", "Bitmap?", "null", "Optional finished Bitmap stretched uniform-to-fill over the canvas, overriding Scene.Image."),
            new("Status", "SketchToImageStatus?", "null", "Controlled generation stage (Idle, Sketching, Blocking, Refining, Done); null plays the full pass and loops."),
            new("Progress", "double?", "null", "Explicit target progress in [0, 1] overriding Status stage ends (0.38 / 0.62 / 0.88 / 1.0)."),
            new("Duration", "TimeSpan", "9 s", "Duration of one full 0 → 1 artist pass."),
            new("IsLooping / Loop", "bool", "true", "Holds the finished picture for 2 s, fades to blank paper in 520 ms, and paints again when uncontrolled."),
            new("Size", "ControlSize", "Medium", "Caps max card width (Small 340 px, Medium 520 px, Large 720 px) and scales pencil weight (1.25 / 1.5 / 1.75 px)."),
            new("Tone", "SketchToImageTone", "Accent", "Color of pencil strokes, pen tip, brush outline, stage glyph, and progress line (Accent or Neutral foreground)."),
            new("Prompt", "string?", "AlpinePrompt", "One-line muted prompt beneath the stage label with full-text tooltip; null or empty hides it."),
            new("ShowsReplay", "bool", "true", "Shows the Replay pill button (drops to icon-only below 400 px or in Small size)."),
            new("ShowsPlayToggle", "bool", "false", "Shows an optional Play/Pause toggle button beside Replay."),
            new("InteractiveScrub", "bool", "true", "Allows clicking or dragging the progress bar to scrub the timeline directly."),
            new("AllowFreehandSketch", "bool", "false", "Allows dragging on the canvas to sketch freehand vector ink strokes."),
            new("CompareSplit", "double?", "null", "When set in [0, 1], displays a draggable before (wireframe sketch) / after (finished render) split curtain."),
            new("Labels", "SketchToImageLabels?", "Default", "Localizable stage labels, Replay/Progress names, percent formatter, and screen-reader announcements."),
            new("MotionLevelOverride", "ArcMotionLevel?", "null", "Optional per-instance motion override (Full, Reduced, Off)."),
            new("OnStageChanged / StageChanged", "Action / Event", "null", "Fired once per stage transition (never per frame)."),
            new("OnCompleted / Completed", "Action / Event", "null", "Fired each time the finished image is fully revealed."),
            new("OnReplay / ReplayRequested", "Action / Event", "null", "Fired when Replay is pressed or Replay() is called."),
        ],
        Guidance: "Use SketchToImage to preview image generation pipelines with calm, legible artist pacing instead of generic spinners. Bind Status to real backend job phases so the canvas naturally holds with a shimmering label while waiting for the next phase, and supply a custom Image Bitmap once your real render finishes.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "SketchToImage",
        [
            new PlaygroundKnob("Preset", PlaygroundKnobKind.Choice, "alpine", Group: "Scene", Choices: s_presetChoices),
            new PlaygroundKnob("Status", PlaygroundKnobKind.Choice, "Auto", Group: "State", Choices: s_statusChoices),
            new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_sizeChoices),
            new PlaygroundKnob("Tone", PlaygroundKnobKind.Choice, "Accent", Group: "Appearance", Choices: s_toneChoices),
            new PlaygroundKnob("Duration", PlaygroundKnobKind.Number, 9.0, Group: "Timing", Min: 3, Max: 16, Step: 1, IsInteger: true),
            new PlaygroundKnob("ShowsReplay", PlaygroundKnobKind.Switch, true, Group: "Controls"),
            new PlaygroundKnob("InteractiveScrub", PlaygroundKnobKind.Switch, true, Group: "Controls"),
            new PlaygroundKnob("AllowFreehandSketch", PlaygroundKnobKind.Switch, false, Group: "Controls"),
        ],
        (knobs, _) =>
        {
            var preset = ResolvePreset(GetString(knobs, "Preset", "alpine"));
            var status = ParseStatus(GetString(knobs, "Status", "Auto"));
            var size = ParseSize(GetString(knobs, "Size", "Medium"));
            var tone = ParseTone(GetString(knobs, "Tone", "Accent"));
            double duration = GetDouble(knobs, "Duration", 9.0);
            bool showsReplay = GetBool(knobs, "ShowsReplay", true);
            bool scrub = GetBool(knobs, "InteractiveScrub", true);
            bool freehand = GetBool(knobs, "AllowFreehandSketch", false);

            return new SketchToImage
            {
                Scene = preset.Scene,
                Image = preset.Id == "alpine" ? PreviewPhotos.Alpine : null,
                Prompt = preset.Prompt,
                Status = status,
                Size = size,
                Tone = tone,
                Duration = TimeSpan.FromSeconds(duration),
                ShowsReplay = showsReplay,
                InteractiveScrub = scrub,
                AllowFreehandSketch = freehand,
            };
        },
        knobs =>
        {
            string presetId = GetString(knobs, "Preset", "alpine");
            string status = GetString(knobs, "Status", "Auto");
            string size = GetString(knobs, "Size", "Medium");
            string tone = GetString(knobs, "Tone", "Accent");
            double duration = GetDouble(knobs, "Duration", 9.0);
            bool showsReplay = GetBool(knobs, "ShowsReplay", true);
            bool scrub = GetBool(knobs, "InteractiveScrub", true);
            bool freehand = GetBool(knobs, "AllowFreehandSketch", false);

            var parts = new List<string>();
            if (presetId != "alpine")
            {
                string prop = PresetPropName(presetId);
                parts.Add($"Scene=\"@SketchToImageSamples.{prop}\"");
                parts.Add($"Prompt=\"@SketchToImageSamples.{prop}Prompt\"");
            }
            if (status != "Auto") parts.Add($"Status=\"SketchToImageStatus.{status}\"");
            if (size != "Medium") parts.Add($"Size=\"ControlSize.{size}\"");
            if (tone != "Accent") parts.Add($"Tone=\"SketchToImageTone.{tone}\"");
            if (Math.Abs(duration - 9.0) > 0.1) parts.Add(string.Create(CultureInfo.InvariantCulture, $"Duration=\"@TimeSpan.FromSeconds({duration:0})\""));
            if (!showsReplay) parts.Add("ShowsReplay=\"false\"");
            if (!scrub) parts.Add("InteractiveScrub=\"false\"");
            if (freehand) parts.Add("AllowFreehandSketch=\"true\"");
            return "@using AwA.Arc\n@using AwA.Arc.Special.Ai\n\n<SketchToImage" + (parts.Count > 0 ? " " + string.Join(" ", parts) : "") + " />";
        },
        knobs =>
        {
            string presetId = GetString(knobs, "Preset", "alpine");
            string status = GetString(knobs, "Status", "Auto");
            string size = GetString(knobs, "Size", "Medium");
            string tone = GetString(knobs, "Tone", "Accent");
            double duration = GetDouble(knobs, "Duration", 9.0);
            bool showsReplay = GetBool(knobs, "ShowsReplay", true);
            bool scrub = GetBool(knobs, "InteractiveScrub", true);
            bool freehand = GetBool(knobs, "AllowFreehandSketch", false);

            var lines = new List<string>();
            if (presetId != "alpine")
            {
                string prop = PresetPropName(presetId);
                lines.Add($"    Scene = SketchToImageSamples.{prop},");
                lines.Add($"    Prompt = SketchToImageSamples.{prop}Prompt,");
            }
            if (status != "Auto") lines.Add($"    Status = SketchToImageStatus.{status},");
            if (size != "Medium") lines.Add($"    Size = ControlSize.{size},");
            if (tone != "Accent") lines.Add($"    Tone = SketchToImageTone.{tone},");
            if (Math.Abs(duration - 9.0) > 0.1) lines.Add(string.Create(CultureInfo.InvariantCulture, $"    Duration = TimeSpan.FromSeconds({duration:0}),"));
            if (!showsReplay) lines.Add("    ShowsReplay = false,");
            if (!scrub) lines.Add("    InteractiveScrub = false,");
            if (freehand) lines.Add("    AllowFreehandSketch = true,");
            return lines.Count == 0
                ? "new SketchToImage();"
                : "new SketchToImage\n{\n" + string.Join("\n", lines) + "\n};";
        });

    private static double GetDouble(IReadOnlyDictionary<string, object> knobs, string key, double fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToDouble(val, CultureInfo.InvariantCulture) : fallback;

    private static bool GetBool(IReadOnlyDictionary<string, object> knobs, string key, bool fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToBoolean(val, CultureInfo.InvariantCulture) : fallback;

    private static string GetString(IReadOnlyDictionary<string, object> knobs, string key, string fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToString(val, CultureInfo.InvariantCulture) ?? fallback : fallback;

    private static SketchToImagePreset ResolvePreset(string id)
    {
        foreach (var preset in SketchToImageSamples.All)
        {
            if (string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return preset;
            }
        }
        return SketchToImageSamples.All[0];
    }

    private static string PresetPropName(string id) => id switch
    {
        "lighthouse" => "Lighthouse",
        "botanical" => "Botanical",
        "pavilion" => "Pavilion",
        _ => "Alpine",
    };

    private static SketchToImageStatus? ParseStatus(string name) => name switch
    {
        "Idle" => SketchToImageStatus.Idle,
        "Sketching" => SketchToImageStatus.Sketching,
        "Blocking" => SketchToImageStatus.Blocking,
        "Refining" => SketchToImageStatus.Refining,
        "Done" => SketchToImageStatus.Done,
        _ => null,
    };

    private static ControlSize ParseSize(string name) => name switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private static SketchToImageTone ParseTone(string name) => name switch
    {
        "Neutral" => SketchToImageTone.Neutral,
        _ => SketchToImageTone.Accent,
    };

    // ------------------------------------------------------------------ Interactive Demo Views

    private sealed partial class StagesControlDemo : Component
    {
        private static readonly (string Label, SketchToImageStatus? Status)[] s_stages =
        [
            ("Auto loop", null),
            ("Idle (0%)", SketchToImageStatus.Idle),
            ("Sketching (38%)", SketchToImageStatus.Sketching),
            ("Blocking (62%)", SketchToImageStatus.Blocking),
            ("Refining (88%)", SketchToImageStatus.Refining),
            ("Done (100%)", SketchToImageStatus.Done),
        ];

        private readonly State<SketchToImageStatus?> _status = new((SketchToImageStatus?)SketchToImageStatus.Sketching);

        protected override Node Build()
        {
            var current = _status.Value;
            var pills = new NodeList(s_stages.Length);
            for (int i = 0; i < s_stages.Length; i++)
            {
                var (label, stage) = s_stages[i];
                bool active = current == stage;
                var btn = new UIButton
                {
                    Key = label,
                    Class = TailwindMerge.Cn(
                        "inline-flex h-7 items-center justify-center rounded-pill px-3 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        active
                            ? "bg-foreground text-background shadow-resting"
                            : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => _status.Value = stage,
                    Children = [new UIText(label)],
                };
                btn.Attributes["type"] = "button";
                pills.Add(btn);
            }

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4 py-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-1.5",
                        Children = pills,
                    },
                    new SketchToImage
                    {
                        Scene = SketchToImageSamples.Lighthouse,
                        Prompt = SketchToImageSamples.LighthousePrompt,
                        Status = current,
                    },
                ],
            };
        }
    }

    private sealed partial class InteractiveCanvasDemo : Component
    {
        private SketchToImage? _freehandCard;

        protected override Node Build()
        {
            var clearBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _freehandCard?.ClearFreehandStrokes(),
                Children = [new UIText("Clear freehand ink")],
            };
            clearBtn.Attributes["type"] = "button";

            return new Div
            {
                Class = "flex w-full flex-wrap items-start justify-center gap-6 py-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full max-w-[360px] flex-col items-center gap-2",
                        Children =
                        [
                            new SketchToImage
                            {
                                Scene = SketchToImageSamples.Botanical,
                                Prompt = "Drag the divider left or right to compare sketch vs render",
                                Size = ControlSize.Small,
                                CompareSplit = 0.48,
                                ShowsReplay = false,
                            },
                            new UIText("Before / After compare curtain") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex w-full max-w-[360px] flex-col items-center gap-2",
                        Children =
                        [
                            new SketchToImage
                            {
                                Scene = SketchToImageSamples.Pavilion,
                                Prompt = "Draw freehand ink directly onto the canvas",
                                Size = ControlSize.Small,
                                Status = SketchToImageStatus.Sketching,
                                AllowFreehandSketch = true,
                                OnReady = card => _freehandCard = card,
                            },
                            clearBtn,
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class VariantsAndMotionDemo : Component
    {
        private readonly State<SketchToImageStatus> _reducedStage = new(SketchToImageStatus.Blocking);

        protected override Node Build()
        {
            var stage = _reducedStage.Value;
            var nextBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _reducedStage.Value = (SketchToImageStatus)(((int)stage + 1) % 5),
                Children = [new UIText($"Reduced · {stage} (next)")],
            };
            nextBtn.Attributes["type"] = "button";

            return new Div
            {
                Class = "flex w-full flex-wrap items-start justify-center gap-6 py-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full max-w-[340px] flex-col items-center gap-2",
                        Children =
                        [
                            new SketchToImage
                            {
                                Scene = SketchToImageSamples.Alpine,
                                Image = PreviewPhotos.Alpine,
                                Prompt = SketchToImageSamples.AlpinePrompt,
                                Size = ControlSize.Small,
                                Tone = SketchToImageTone.Neutral,
                            },
                            new UIText("Small (340 px, icon-only Replay) · Neutral tone") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex w-full max-w-[340px] flex-col items-center gap-2",
                        Children =
                        [
                            new SketchToImage
                            {
                                Scene = SketchToImageSamples.Alpine,
                                Image = PreviewPhotos.Alpine,
                                Prompt = SketchToImageSamples.AlpinePrompt,
                                Size = ControlSize.Small,
                                Status = stage,
                                MotionLevelOverride = ArcMotionLevel.Reduced,
                            },
                            nextBtn,
                        ],
                    },
                ],
            };
        }
    }
}
