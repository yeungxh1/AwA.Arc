using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ImageGeneration"/>, overriding
/// <c>"image-generation"</c> and its <c>special-ai-creative-code</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ImageGenerationDemo
{
    private static readonly (string Key, string Label, string Prompt)[] s_presets =
    [
        ("lake", "Mountain Lake", "A quiet mountain lake at golden hour, mist over the water, pines on the far shore, soft film grain"),
        ("neon", "Neon Rain City", "A neon city street after rain at night, cyan and magenta reflections on wet asphalt"),
        ("ceramic", "Sunlit Ceramic", "Minimalist ceramic vase on a sunlit windowsill, warm morning studio light and soft shadows"),
        ("courtyard", "Concrete Courtyard", "Architectural concrete courtyard with geometric sunlight beams and clean shadows"),
        ("nook", "Botanical Nook", "A cosy pastel reading nook with an arched window and botanical plant silhouettes"),
    ];

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("image-generation", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "ImageGeneration",
            new SpecialDemoItem(
                "ImageGeneration",
                "1:1 Arc AI image generation studio: prompt composer, collapsing model chips, aspect-ratio shape chips, retained 2×2 5-level pixel-mosaic diffusion with diagonal shimmer, 2× expand-and-sweep upscaling, variations, and download slugging.",
                static () => new TravelStudio()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "ImageGeneration",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "lake",
                    Group: "Prompt",
                    Choices:
                    [
                        new("lake", "Mountain Lake"),
                        new("neon", "Neon Rain City"),
                        new("ceramic", "Sunlit Ceramic"),
                        new("courtyard", "Concrete Courtyard"),
                        new("nook", "Botanical Nook"),
                    ]),
                new PlaygroundKnob(
                    "Model",
                    PlaygroundKnobKind.Choice,
                    "flux-pro",
                    Group: "Generation",
                    Choices:
                    [
                        new("flux-pro", "Flux 1.1 Pro"),
                        new("gpt-image", "GPT Image 1"),
                        new("imagen-4", "Imagen 4"),
                    ]),
                new PlaygroundKnob(
                    "Aspect",
                    PlaygroundKnobKind.Choice,
                    "1:1",
                    Group: "Generation",
                    Choices:
                    [
                        new("1:1", "1:1 (1024×1024)"),
                        new("4:5", "4:5 (896×1120)"),
                        new("16:9", "16:9 (1344×756)"),
                    ]),
                new PlaygroundKnob("AutoGenerate", PlaygroundKnobKind.Switch, true, Group: "Generation"),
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
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Motion"),
            ],
            (values, _) =>
            {
                string presetKey = KnobString(values, "Preset", "lake");
                string prompt = ResolvePresetPrompt(presetKey);
                string modelId = KnobString(values, "Model", "flux-pro");
                string aspectId = KnobString(values, "Aspect", "1:1");
                bool autoGen = KnobBool(values, "AutoGenerate", true);
                ArcMotionLevel motion = ParseMotion(KnobString(values, "Motion", "Full"));
                bool paused = KnobBool(values, "IsPaused", false);

                return new ImageGeneration
                {
                    Key = FormattableString.Invariant($"pg-{presetKey}-{modelId}-{aspectId}-{autoGen}-{motion}"),
                    Prompt = prompt,
                    SelectedModelId = modelId,
                    SelectedAspectId = aspectId,
                    AutoGenerate = autoGen,
                    MotionLevelOverride = motion,
                    IsPaused = paused,
                };
            },
            values =>
            {
                string prompt = ResolvePresetPrompt(KnobString(values, "Preset", "lake"));
                string modelId = KnobString(values, "Model", "flux-pro");
                string aspectId = KnobString(values, "Aspect", "1:1");
                bool autoGen = KnobBool(values, "AutoGenerate", true);
                string motion = KnobString(values, "Motion", "Full");
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<ImageGeneration");
                sb.AppendLine($"    Prompt=\"{prompt}\"");
                if (modelId != "flux-pro") sb.AppendLine($"    SelectedModelId=\"{modelId}\"");
                if (aspectId != "1:1") sb.AppendLine($"    SelectedAspectId=\"{aspectId}\"");
                if (autoGen) sb.AppendLine("    AutoGenerate=\"true\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                if (paused) sb.AppendLine("    IsPaused=\"true\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string prompt = ResolvePresetPrompt(KnobString(values, "Preset", "lake"));
                string modelId = KnobString(values, "Model", "flux-pro");
                string aspectId = KnobString(values, "Aspect", "1:1");
                bool autoGen = KnobBool(values, "AutoGenerate", true);
                string motion = KnobString(values, "Motion", "Full");
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("new ImageGeneration");
                sb.AppendLine("{");
                sb.AppendLine($"    Prompt = \"{prompt}\",");
                if (modelId != "flux-pro") sb.AppendLine($"    SelectedModelId = \"{modelId}\",");
                if (aspectId != "1:1") sb.AppendLine($"    SelectedAspectId = \"{aspectId}\",");
                if (autoGen) sb.AppendLine("    AutoGenerate = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                if (paused) sb.AppendLine("    IsPaused = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive 4-tile diffusion studio",
                    "Generate four variations from a prompt, compare them, upscale a selection, or retry a failed image. The local simulation uses four Mediterranean photographs.",
                    _ => new TravelStudio(),
                    """
                    new ImageGeneration
                    {
                        Layout = ImageGenerationLayout.Filmstrip,
                        AutoGenerate = true,
                        Simulation = new ImageGenerationSimulation
                        {
                            Prompt = "Mediterranean summer on 35mm film",
                            Pictures = ImageRevealArtwork.DefaultPictures, // Or provide your photos.
                            Models =
                            [
                                new("gpt", "GPT Image"),
                                new("gemini", "Gemini Image"),
                                new("grok", "Grok Imagine"),
                            ],
                        },
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Empty state & starter suggestions",
                    "Before the first batch runs, the quiet 2×2 coarse placeholder grid centers curated prompt suggestion pills. Choosing any aspect ratio chip springs the empty grid smoothly to preview the framing.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children = [new ImageGeneration { AutoGenerate = false }],
                    },
                    """
                    new ImageGeneration
                    {
                        AutoGenerate = false,
                        Suggestions =
                        [
                            "A ceramic coffee cup on a sunlit windowsill, soft morning shadows",
                            "A neon city street after rain at night, reflections on the asphalt",
                            "A cosy pastel reading nook with an arched window and a plant",
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Widescreen 16:9 aspect framing",
                    "Aspect ratio chips show a proportional 12 px shape glyph and configure pixel dimensions (1344×756 for 16:9). Tall grids cap height at 420 px and stay horizontally centered.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new ImageGeneration
                            {
                                Prompt = "A neon city street after rain at night, reflections on the asphalt",
                                SelectedModelId = "gpt-image",
                                SelectedAspectId = "16:9",
                                AutoGenerate = true,
                            },
                        ],
                    },
                    """
                    new ImageGeneration
                    {
                        Prompt = "A neon city street after rain at night, reflections on the asphalt",
                        SelectedModelId = "gpt-image",
                        SelectedAspectId = "16:9",
                        AutoGenerate = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Motion compliance (Reduced & Off)",
                    "Reduced preserves the informative stepped mosaic progression and ring telemetry while suppressing the continuous diagonal shimmer and hover/press scaling. Off switches immediately with zero active timers once settled.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new UIText("MotionLevelOverride = ArcMotionLevel.Reduced") { Class = "text-xs font-medium text-muted" },
                            new ImageGeneration
                            {
                                Prompt = "Minimalist ceramic vase in warm morning studio light",
                                SelectedAspectId = "16:9",
                                AutoGenerate = true,
                                MotionLevelOverride = ArcMotionLevel.Reduced,
                            },
                        ],
                    },
                    """
                    new ImageGeneration
                    {
                        Prompt = "Minimalist ceramic vase in warm morning studio light",
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        AutoGenerate = true,
                    };
                    """),
            ],
            [
                new("Layout", "ImageGenerationLayout", "Grid", "Choose a four-image Grid or a large Filmstrip preview with four selectable thumbnails."),
                new("SaveAsync", "Func<ImageGenerationDownloadEventArgs, Task<bool>>?", "null", "Return true once the image is saved. Cancelled file dialogs skip confirmation."),
                new("Prompt / Placeholder", "string? / string", "Simulation default", "Prompt text and placeholder. Cmd/Ctrl+Enter triggers generation."),
                new("Models / SelectedModelId", "IReadOnlyList<ImageGenerationModel>? / string?", "3 built-in models", "Collapsing radio chips showing 16 px SVG mark (or monogram) and expanding the selected model name."),
                new("AspectRatios / SelectedAspectId", "IReadOnlyList<ImageGenerationAspect>? / string?", "1:1, 4:5, 16:9", "Output shape chips with 12 px proportional outline glyph and pixel dimensions."),
                new("Suggestions", "IReadOnlyList<string>?", "3 built-in prompts", "Clickable starter prompt pills centered over the empty 2×2 placeholder grid."),
                new("Generator / Upscaler", "Func<Request, Context, Task<Image>>?", "Built-in simulation", "External async per-tile generator and 2× upscaler with CancellationToken & ReportProgress."),
                new("Simulation", "ImageGenerationSimulation?", "CreateDefault()", "Built-in deterministic OKLCH painter & diffusion curve played when Generator is null."),
                new("AutoGenerate / IsPaused", "bool / bool", "false / false", "Automatically starts a batch on mount (picking Image 1 if untouched) and freezes clock loops cleanly."),
                new("Labels", "ImageGenerationLabels?", "Default", "Complete localization table for buttons, tile states, footer status, and live announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
                new("OnGenerated / OnSelectionChanged / OnDownloadRequested", "Action<ImageGenerationImage>?", "null", "Backward-compatible callbacks plus rich OnSelection and OnDownload (with generated PNG filename)."),
            ],
            Guidance: "Use ImageGeneration for interactive multi-variation diffusion workflows. Wire Generator and Upscaler to real image APIs while keeping the 5-level pixel mosaic, expand-and-sweep upscaling, and zero-rebuild DrawingSurface rendering out of the box.");
    }

    private sealed partial class TravelStudio : Component
    {
        private readonly State<bool> _fail = new(false);
        private static readonly ImageGenerationAspect[] Aspects =
        [
            ImageGenerationAspect.FromSize("1:1", "1:1", 1024, 1024),
            ImageGenerationAspect.FromSize("4:5", "4:5", 1024, 1280),
            ImageGenerationAspect.FromSize("16:9", "16:9", 1536, 864),
        ];
        private readonly ImageGenerationSimulation _simulation = new()
        {
            Prompt = "Mediterranean summer on 35mm film",
            Models =
            [
                new("gpt", "GPT Image") { Mark = AiMarks.OpenAi },
                new("gemini", "Gemini Image") { Mark = AiMarks.Gemini },
                new("grok", "Grok Imagine") { Mark = AiMarks.Xai },
            ],
            Pictures =
            [
                PreviewPhotos.Picture(0), PreviewPhotos.Picture(1),
                PreviewPhotos.Picture(2), PreviewPhotos.Picture(3),
            ],
        };

        protected override Node Build() => new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                new ImageGeneration
                {
                    Layout = ImageGenerationLayout.Filmstrip,
                    AutoGenerate = true,
                    AspectRatios = Aspects,
                    Simulation = _simulation,
                    SaveAsync = SavePngAsync,
                },
                AiPreview.Toggle("Fail one image", _fail.Value, enabled =>
                {
                    _simulation.FailIndex = enabled ? 2 : null;
                    _fail.Value = enabled;
                }),
            ],
        };

        private async Task<bool> SavePngAsync(ImageGenerationDownloadEventArgs request)
        {
            if (Root?.Platform.Files is not { IsSupported: true } files) return false;
            var file = await files.SaveFileAsync(new FilePickerOptions { SuggestedFileName = request.FileName });
            if (file is null) return false;
            using var output = request.Image.RenderOutput();
            if (output is null) return false;
            byte[] png = PngCodec.Encode(output);
            await using var stream = await file.OpenWriteAsync();
            await stream.WriteAsync(png);
            return true;
        }
    }

    private static string ResolvePresetPrompt(string key)
    {
        for (int i = 0; i < s_presets.Length; i++)
        {
            if (string.Equals(s_presets[i].Key, key, StringComparison.Ordinal))
            {
                return s_presets[i].Prompt;
            }
        }
        return s_presets[0].Prompt;
    }

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;
}
