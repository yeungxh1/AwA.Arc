# Image generation

> Diffusion denoising progress preview and prompt bar.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ImageGeneration`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Multimodal`
- Gallery: https://awaui.com/arc/ai/image-generation
- Canonical markdown: https://awaui.com/arc/components/image-generation.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need diffusion denoising progress preview and prompt bar.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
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
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoGenerate` | `bool` | `false` | `set` | `configuration` | Automatically runs an initial batch on mount and picks Image 1 when finished if untouched. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes all animations and simulation ticks cleanly with zero active timers. |
| `Labels` | `ImageGenerationLabels` | `Default` | `set` | `configuration` | Complete localization table for buttons, tile states, footer status, and live announcements. |
| `Layout` | `ImageGenerationLayout` | `Grid` | `set` | `configuration` | Choose a four-image Grid or a large Filmstrip preview with four selectable thumbnails. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Placeholder` | `string` | `"Describe the image you want"` | `set` | `configuration` | Prompt textarea placeholder; defaults to Placeholder. |
| `Prompt` | `string?` | `null` | `set` | `configuration` | Initial or controlled prompt text. When , starts with the simulation's prompt if any. |
| `SelectedAspectId` | `string?` | `null` | `set` | `configuration` | Initial or controlled selected aspect ratio id. |
| `SelectedModelId` | `string?` | `null` | `set` | `configuration` | Initial or controlled selected model id. |
| `Simulation` | `ImageGenerationSimulation?` | `CreateDefault()` | `set` | `configuration` | Built-in deterministic OKLCH painter & diffusion curve played when Generator is null. |
| `AspectRatios` | `IReadOnlyList<ImageGenerationAspect>?` | `null` | `set` | `data` | Available aspect ratios offered as chips; defaults to 1:1, 4:5, and 16:9. |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `null` | `set` | `data` | Available models offered as chips; falls back to the simulation's models. |
| `Suggestions` | `IReadOnlyList<string>?` | `3 built-in prompts` | `set` | `data` | Clickable starter prompt pills centered over the empty 2×2 placeholder grid. |
| `Generator` | `Func<ImageGenerationRequest, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | `set` | `callback` | External per-tile image generator called once per tile in parallel for Generate, Vary, and Retry. Report progress through ImageGenerationContext; throw to mark the tile failed. |
| `OnAspectChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user selects an aspect ratio chip. |
| `OnDownload` | `Action<ImageGenerationDownloadEventArgs>?` | `null` | `set` | `callback` | Invoked when the user clicks Download with the tile index and generated PNG file name. |
| `OnDownloadRequested` | `Action<ImageGenerationImage>?` | `null` | `set` | `callback` | Invoked when the user clicks Download. |
| `OnGenerated` | `Action<ImageGenerationImage>?` | `null` | `set` | `callback` | Invoked when a batch completes (or a tile finishes in a batch) with the first finished image. |
| `OnModelChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user selects a model chip. |
| `OnPromptChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user edits or picks a prompt. |
| `OnReady` | `Action<ImageGeneration>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnSelection` | `Action<ImageGenerationSelectionChangedEventArgs>?` | `null` | `set` | `callback` | Invoked on every selection change including clearing selection (`Index == -1`, `Image == null`). |
| `OnSelectionChanged` | `Action<ImageGenerationImage>?` | `null` | `set` | `callback` | Invoked when the user selects a finished tile (or after an upscale completes on the selected tile). |
| `SaveAsync` | `Func<ImageGenerationDownloadEventArgs, Task<bool>>?` | `null` | `set` | `callback` | Return true once the image is saved. Cancelled file dialogs skip confirmation. |
| `Upscaler` | `Func<ImageGenerationImage, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | `set` | `callback` | External upscaler invoked when the user clicks Upscale on the selected image. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CanGenerate` | `bool` | `not extracted` | `get` | `read-only` | Read-only can generate state exposed by the component. |
| `CurrentPrompt` | `string` | `not extracted` | `get` | `read-only` | Read-only current prompt state exposed by the component. |
| `EffectiveAspect` | `ImageGenerationAspect` | `not extracted` | `get` | `read-only` | Read-only effective aspect state exposed by the component. |
| `EffectiveAspects` | `IReadOnlyList<ImageGenerationAspect>` | `not extracted` | `get` | `read-only` | Read-only effective aspects state exposed by the component. |
| `EffectiveLabels` | `ImageGenerationLabels` | `not extracted` | `get` | `read-only` | Read-only effective labels state exposed by the component. |
| `EffectiveModel` | `ImageGenerationModel` | `not extracted` | `get` | `read-only` | Read-only effective model state exposed by the component. |
| `EffectiveModels` | `IReadOnlyList<ImageGenerationModel>` | `not extracted` | `get` | `read-only` | Read-only effective models state exposed by the component. |
| `EffectiveSuggestions` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only effective suggestions state exposed by the component. |
| `IsExpanded` | `bool` | `not extracted` | `get` | `read-only` | Read-only is expanded state exposed by the component. |
| `IsGenerating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is generating state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `IsSaved` | `bool` | `not extracted` | `get` | `read-only` | Read-only is saved state exposed by the component. |
| `IsUpscaling` | `bool` | `not extracted` | `get` | `read-only` | Read-only is upscaling state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `SelectedImage` | `ImageGenerationImage?` | `not extracted` | `get` | `read-only` | Read-only selected image state exposed by the component. |
| `SelectedIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only selected index state exposed by the component. |
| `StatusText` | `string` | `not extracted` | `get` | `read-only` | Read-only status text state exposed by the component. |
| `UsesSimulation` | `bool` | `not extracted` | `get` | `read-only` | Read-only uses simulation state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `ImageGenerationAspect` (record)

Selectable output aspect ratio option offered as a chip on ImageGeneration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Ratio` | `float` | `` | Numeric value supplied by the consuming application. |
| `Width` | `int` | `` | Explicit pixel width a generation returns. When 0 or less, derived from Ratio. |
| `Height` | `int` | `` | Explicit pixel height a generation returns. When 0 or less, derived from Ratio. |
| `EffectiveWidth` | `int` | `` | Numeric value supplied by the consuming application. |
| `EffectiveHeight` | `int` | `` | Numeric value supplied by the consuming application. |
| `HeightOverWidth` | `double` | `` | Height divided by width (matches official `TKCode.Arc.ImageGenerationGrid` ratio convention). |

### `ImageGenerationContext` (class)

Progress and cancellation handle handed to a generator or upscaler.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the user presses Stop, closes the expanded image, or starts a new batch. |

### `ImageGenerationDownloadEventArgs` (record)

Payload describing a download request in ImageGeneration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage` | `` | Structured data supplied by the consuming application. |
| `Index` | `int` | `` | The tile index, 0 to 3. |
| `FileName` | `string` | `` | Text data supplied by the consuming application. |

### `ImageGenerationImage` (record)

Generated artwork variant displayed in ImageGeneration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Prompt` | `string` | `` | The trimmed prompt text. |
| `ModelName` | `string` | `` | Text data supplied by the consuming application. |
| `AspectLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Seed` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsUpscaled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Source` | `Bitmap?` | `` | The rasterized bitmap drawn cropped-to-cover inside the tile (optional for custom metadata-only images). |
| `Description` | `string?` | `` | Accessible description of what the image depicts; defaults to Prompt. |
| `Duration` | `TimeSpan?` | `` | Optional elapsed generation time, displayed alongside the seed. |
| `Width` | `int` | `` | Explicit pixel width a generation returns. When 0 or less, derived from Ratio. |
| `Height` | `int` | `` | Explicit pixel height a generation returns. When 0 or less, derived from Ratio. |
| `EffectiveDescription` | `string` | `` | Text data supplied by the consuming application. |

### `ImageGenerationLabels` (class)

Every word ImageGeneration shows or announces, in English by default. Replace the whole object to localize or reword; text with numbers comes from format functions. Image numbers start at 1. Mirrors official `TKCode.Arc.ImageGenerationLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Placeholder` | `string` | `` | The prompt field's placeholder. |
| `Prompt` | `string` | `` | The prompt field's accessible name. |
| `Models` | `string` | `` | The accessible name of the model chips. |
| `AspectRatios` | `string` | `` | The accessible name of the aspect chips. |
| `Generate` | `string` | `` | The Generate button. |
| `Stop` | `string` | `` | The Generate button while images are being made. |
| `Upscale` | `string` | `` | The Upscale button. |
| `Upscaling` | `string` | `` | The Upscale button while the image is upscaled. |
| `Upscaled` | `string` | `` | The Upscale button once the image is upscaled. |
| `Vary` | `string` | `` | The Vary button. |
| `Download` | `string` | `` | The Download button. |
| `Saved` | `string` | `` | The Download button for a moment after a download. |
| `Close` | `string` | `` | The button that closes the expanded image. |
| `Suggestions` | `string` | `` | The line above the suggestions in the empty grid. |
| `InProgress` | `string` | `` | The current progress label in the large preview. |
| `Seed` | `string` | `` | Prefix for the identifier of a generation seed. |
| `Failed` | `string` | `` | A tile that failed. |
| `Stopped` | `string` | `` | A tile that was stopped. |
| `Retry` | `string` | `` | The hint under a failed or stopped tile (pressing it tries again). |
| `Simulated` | `string` | `` | Added to announcements while the built-in simulation makes the images. |
| `Image` | `Func<int, string, string>` | `` | A finished tile's name, from its number and the image's description. |
| `ImageRunning` | `Func<int, string>` | `` | A running tile's name, from its number. |
| `ImageFailed` | `Func<int, string>` | `` | A failed tile's name, from its number. |
| `ImageStopped` | `Func<int, string>` | `` | A stopped tile's name, from its number. |
| `Empty` | `string` | `` | The footer before the first generation. |
| `Generating` | `Func<int, string, string>` | `` | The footer and the announcement while a batch runs, from the number of images and the model's name. |
| `Ready` | `Func<int, int, string>` | `` | The footer and the announcement of a finished batch, from the images that finished and the batch's size. |
| `StoppedStatus` | `Func<int, int, string>` | `` | The footer of a stopped batch, from the images that finished and the batch's size. |
| `Selected` | `Func<int, int, int, string>` | `` | The footer with an image picked, from its number, width and height. |
| `UpscalingStatus` | `Func<int, string>` | `` | The footer and the announcement while an image is upscaled, from its number. |
| `UpscaledStatus` | `Func<int, int, int, string>` | `` | The footer and the announcement once an image is upscaled, from its number, width and height. |
| `FailedStatus` | `Func<int, string>` | `` | The announcement of a tile that failed, from its number. |
| `UpscaleFailed` | `Func<int, string>` | `` | The announcement of an upscale that failed, from the image's number. |
| `Downloaded` | `Func<int, string>` | `` | The announcement of a download, from the image's number. |

### `ImageGenerationLayout` (enum)

Presentation of the four variations in an image generation batch.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Grid` | `` | `0` | Four equally sized tiles. |
| `Filmstrip` | `` | `1` | One large preview with a strip of selectable thumbnails below. |

### `ImageGenerationModel` (record)

Selectable image generation model option offered as a chip on ImageGeneration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `` | Optional 16 px SVG mark (24 × 24 stroked glyph). When , the chip draws the first letter of Name as a monogram. |

### `ImageGenerationRequest` (class)

Request passed to Generator for one tile of a batch.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Prompt` | `string` | `` | The trimmed prompt text. |
| `Model` | `ImageGenerationModel` | `` | The selected model. |
| `Aspect` | `ImageGenerationAspect` | `` | The selected aspect ratio. |
| `Index` | `int` | `` | The tile index, 0 to 3. |
| `Batch` | `int` | `` | Zero-based number of the batch. Retrying a tile preserves this value. |
| `VariationOf` | `ImageGenerationImage?` | `` | The reference image Vary started from, or for Generate. |

### `ImageGenerationSelectionChangedEventArgs` (record)

Payload describing a tile selection change in ImageGeneration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage?` | `` | Structured data supplied by the consuming application. |
| `Index` | `int` | `` | The tile index, 0 to 3. |

### `ImageGenerationSimulation` (class)

Built-in generator and upscaler played by ImageGeneration when no external Generator is supplied. Mirrors official `TKCode.Arc.ImageGenerationSimulation` 1:1, with deterministic Seed, PaintSize, Curve, Hash, and pre-baked Bitmap + ImageGenerationMosaic registration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Prompt` | `string?` | `` | The prompt the card starts with while its own Prompt is null. |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `` | The models on offer (the card's own Models take precedence). |
| `Suggestions` | `IReadOnlyList<string>?` | `` | The suggestions offered in the empty grid (the card's own Suggestions take precedence). |
| `Pictures` | `IReadOnlyList<ImageRevealSimulationPicture>?` | `` | Optional local stills for a photographic batch, one per variation. No network requests. |
| `FailIndex` | `int?` | `` | Zero-based tile to fail on the first attempt of each batch. Retries succeed. |
| `Painter` | `ImageGenerationPainter?` | `` | Paints the pictures; null produces images without a bitmap preview. |

### `ImageRevealSimulationPicture` (class)

One picture of an ImageRevealSimulation: the image a simulated run reveals and its name.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `` | The image the run reveals (any Bitmap; it is cover-cropped to the canvas). Without one the run keeps the calm queued look. |
| `AltText` | `string?` | `` | The image's name once it is done (the canvas's accessible name); "Generated image" when null. |

## Implementation notes

AI image generation studio card ported 1:1 from official `TKCode.Arc.ImageGeneration` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: prompt composer (`min-height: 85px`, Cmd/Ctrl+Enter to generate), collapsing model chips with SVG mark or monogram and roving arrow-key navigation, aspect-ratio shape chips, width-locked stacked `Generate/Stop` button, a 2 × 2 retained mosaic grid (5-level true-average pixel mosaic, center-first coarse fade-in, diagonal stepped shimmer, progress ring pill, 1.02× hover zoom, 0.985× press scale, bounce-free 240 ms expand spring, and left-to-right 2× upscale crispness sweep), empty-grid prompt suggestions, and a crossfading footer with `Upscale`, `Vary`, and `Download`.

Use ImageGeneration for interactive multi-variation diffusion workflows. Wire Generator and Upscaler to real image APIs while keeping the 5-level pixel mosaic, expand-and-sweep upscaling, and zero-rebuild DrawingSurface rendering out of the box.

## Accessibility and interaction

- Use ImageGeneration for interactive multi-variation diffusion workflows.

## Motion

- AI image generation studio card ported 1:1 from official `TKCode.Arc.ImageGeneration` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: prompt composer (`min-height: 85px`, Cmd/Ctrl+Enter to generate), collapsing model chips with SVG mark or monogram and roving arrow-key navigation, aspect-ratio shape chips, width-locked stacked `Generate/Stop` button, a 2 × 2 retained mosaic grid (5-level true-average pixel mosaic, center-first coarse fade-in, diagonal stepped shimmer, progress ring pill, 1.02× hover zoom, 0.985× press scale, bounce-free 240 ms expand spring, and left-to-right 2× upscale crispness sweep), empty-grid prompt suggestions, and a crossfading footer with `Upscale`, `Vary`, and `Download`.

## Responsive and platform behavior

- AI image generation studio card ported 1:1 from official `TKCode.Arc.ImageGeneration` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: prompt composer (`min-height: 85px`, Cmd/Ctrl+Enter to generate), collapsing model chips with SVG mark or monogram and roving arrow-key navigation, aspect-ratio shape chips, width-locked stacked `Generate/Stop` button, a 2 × 2 retained mosaic grid (5-level true-average pixel mosaic, center-first coarse fade-in, diagonal stepped shimmer, progress ring pill, 1.02× hover zoom, 0.985× press scale, bounce-free 240 ms expand spring, and left-to-right 2× upscale crispness sweep), empty-grid prompt suggestions, and a crossfading footer with `Upscale`, `Vary`, and `Download`.

## Performance

- Wire Generator and Upscaler to real image APIs while keeping the 5-level pixel mosaic, expand-and-sweep upscaling, and zero-rebuild DrawingSurface rendering out of the box.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive 4-tile diffusion studio

Generate four variations from a prompt, compare them, upscale a selection, or retry a failed image. The local simulation uses four Mediterranean photographs.

````csharp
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
````

### Empty state & starter suggestions

Before the first batch runs, the quiet 2×2 coarse placeholder grid centers curated prompt suggestion pills. Choosing any aspect ratio chip springs the empty grid smoothly to preview the framing.

````csharp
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
````

### Widescreen 16:9 aspect framing

Aspect ratio chips show a proportional 12 px shape glyph and configure pixel dimensions (1344×756 for 16:9). Tall grids cap height at 420 px and stay horizontally centered.

````csharp
new ImageGeneration
{
    Prompt = "A neon city street after rain at night, reflections on the asphalt",
    SelectedModelId = "gpt-image",
    SelectedAspectId = "16:9",
    AutoGenerate = true,
};
````

### Motion compliance (Reduced & Off)

Reduced preserves the informative stepped mosaic progression and ring telemetry while suppressing the continuous diagonal shimmer and hover/press scaling. Off switches immediately with zero active timers once settled.

````csharp
new ImageGeneration
{
    Prompt = "Minimalist ceramic vase in warm morning studio light",
    MotionLevelOverride = ArcMotionLevel.Reduced,
    AutoGenerate = true,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageGeneration.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
