# Image reveal

> Progressive blur-to-sharp generated artwork reveal.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ImageReveal`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Multimodal`
- Gallery: https://awaui.com/arc/ai/image-reveal
- Canonical markdown: https://awaui.com/arc/components/image-reveal.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need progressive blur-to-sharp generated artwork reveal.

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
new ImageReveal
{
    Simulation = new ImageRevealSimulation
    {
        Pictures = ImageRevealArtwork.DefaultPictures, // Or provide your photos.
        DecodingDuration = TimeSpan.FromMilliseconds(600),
    },
    Size = ControlSize.Small,
    AspectRatio = 1,
    Duration = TimeSpan.FromSeconds(3),
    QueueDuration = TimeSpan.FromMilliseconds(650),
    ShowDuration = true,
    IsLooping = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | `set` | `configuration` | Shows a keyboard-focusable Retry button in the error state (default true). |
| `AltText` | `string?` | `null` | `set` | `configuration` | The image's accessible name once finished ("Generated image" by default). |
| `AspectRatio` | `float` | `1` | `set` | `configuration` | Canvas width / height ratio (default 1.0). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Simulation and generator: starts a run automatically on mount (default true). |
| `Duration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long one generation takes when progress is not given (default 5.2 s). |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Message shown when ActualStatus is Error. |
| `HoldDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Simulation only: how long the finished image holds before looping (default 2600 ms). |
| `IsLooping` | `bool` | `true` | `set` | `configuration` | Simulation only: loops continuously after HoldDuration (default true). |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes simulation &amp; canvas frame updates in place; resuming continues seamlessly. |
| `Labels` | `ImageRevealLabels` | `Default` | `set` | `configuration` | Full localization table for visible copy, count formatters, and screen-reader announcements. |
| `MaxWidth` | `float` | `560` | `set` | `configuration` | Maximum canvas width in logical pixels (default 560). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `Progress` | `float?` | `null` | `set` | `configuration` | Controlled 0..1 progress smoothed via 200 ms exponential follow; null estimates from Duration up to 94%. |
| `QueueDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Simulation only: how long each run waits in the queue (default 900 ms). |
| `QueueLabel` | `string?` | `null` | `set` | `configuration` | Custom chip label while queued (e.g. "Queued, 2 ahead"); null uses Queued. |
| `RingColor` | `Color?` | `null` | `set` | `configuration` | Progress ring accent color override (defaults to theme Accent). |
| `RunKey` | `object?` | `null` | `set` | `configuration` | Simulation and generator: changing this value blurs the current image back out and starts a fresh run. |
| `Seed` | `int` | `1` | `set` | `configuration` | Seeds the film grain offsets, soft preview drift, and starting simulation picture (default 1). |
| `ShowDuration` | `bool` | `false` | `set` | `configuration` | Use a bottom progress chip and show the configured run duration when complete. |
| `ShowsControls` | `bool` | `false` | `set` | `configuration` | Optional transport strip (Pause/Resume and Replay buttons) below the canvas (default false to match official Arc). |
| `ShowsProgress` | `bool` | `true` | `set` | `configuration` | Shows the translucent floating progress pill (fades out after resolution). |
| `ShowsSheen` | `bool` | `true` | `set` | `configuration` | Sweeps a soft light sheen across the canvas upon completion (Full motion only). |
| `Simulation` | `ImageRevealSimulation?` | `null` | `set` | `configuration` | Looping demo playlist of ImageRevealSimulationPicture scenes (use ImageRevealSimulation.CreateDefault()). |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Small (12 px corners, compact ring+count pill), Medium (18 px), or Large (24 px). |
| `Source` | `Bitmap?` | `null` | `set` | `configuration` | Decoded image to reveal (cover-cropped to AspectRatio). Alone without Status/Generator it rests finished. |
| `StartDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Simulation only: extra queue delay before each run (for staggered grids). |
| `Status` | `ImageRevealStatus?` | `null` | `set` | `configuration` | Idle, Queued, Generating, Complete (Done), Error, or null to run Generator/Source/Simulation. |
| `Steps` | `int` | `30` | `set` | `configuration` | Total diffusion denoising steps shown in the pill (default 30). |
| `Generator` | `ImageRevealGenerator?` | `null` | `set` | `callback` | Async job delegate reporting ImageRevealProgress(progress, preview?) and returning the final Bitmap. |
| `OnCompleted` | `Action?` | `null` | `set` | `callback` | Invoked once per run when the image is fully resolved and crisp. |
| `OnReady` | `Action<ImageReveal>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Retry (or Replay). |
| `OnStatusChanged` | `Action<ImageRevealStatus>?` | `null` | `set` | `callback` | Invoked when the status on screen changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualStatus` | `ImageRevealStatus` | `not extracted` | `get` | `read-only` | Read-only actual status state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |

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

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `ImageRevealLabels` (class)

Every word ImageReveal shows or says, in English by default. Replace the whole object to localize or reword; the counts are format functions. QueueLabel and ErrorMessage override the queued chip and the error message for one job.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Queued` | `string` | `` | The chip while queued. |
| `Decoding` | `string` | `` | The chip after the last simulated step, before the full image appears. |
| `Generating` | `string` | `` | The pill's label while generating (sizes Medium and Large). |
| `Done` | `string` | `` | The pill's label once the image has resolved, beside the check. |
| `Failed` | `string` | `` | The message of the error state when ErrorMessage is not set. |
| `Retry` | `string` | `` | The Retry button in the error state. |
| `Replay` | `string` | `` | The Replay button when optional transport controls are shown. |
| `Pause` | `string` | `` | The Pause button when optional transport controls are shown. |
| `Resume` | `string` | `` | The Resume button when optional transport controls are shown. |
| `GeneratedImage` | `string` | `` | The image's name once done when AltText is not set. |
| `GeneratingImage` | `string` | `` | The canvas name and the announcement while generating. |
| `ImageReady` | `string` | `` | The announcement once the image has resolved. |
| `NoImage` | `string` | `` | The canvas's name while it has nothing to show (no status, generator, image or simulation). |
| `Idle` | `string` | `` | The canvas's name while explicitly idle. |
| `Simulated` | `string` | `` | Appended to announcements while the control plays a Simulation. |
| `Count` | `Func<int, int, string>` | `` | The step count in the pill, from the step and the total: "18 / 30". |
| `StepOf` | `Func<int, int, string>` | `` | The progress bar's spoken value, from the step and the total: "Step 18 of 30". |

### `ImageRevealSimulation` (class)

A simulated image job for an ImageReveal that has no Status, Generator or Source, for demos and prototypes. Each run waits in the queue for QueueDuration (plus StartDelay), generates over Duration and reveals one of Pictures; with IsLooping it holds for HoldDuration, blurs back out and runs again with the next picture. The first run shows the picture Seed picks (seed 1 the first, seed 2 the second, wrapping), so tiles in a grid differ. Announcements say "simulated". Nothing is generated or downloaded. Create one per control: it keeps its place in the pictures.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DecodingDuration` | `TimeSpan` | `` | Time within the run reserved for decoding after all steps have finished. |
| `Pictures` | `IReadOnlyList<ImageRevealSimulationPicture>` | `` | The pictures the runs reveal, in turn. |
| `Index` | `int` | `` | The index in Pictures of the picture the current run reveals. |
| `Current` | `ImageRevealSimulationPicture?` | `` | Structured data supplied by the consuming application. |

### `ImageRevealSimulationPicture` (class)

One picture of an ImageRevealSimulation: the image a simulated run reveals and its name.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `` | The image the run reveals (any Bitmap; it is cover-cropped to the canvas). Without one the run keeps the calm queued look. |
| `AltText` | `string?` | `` | The image's name once it is done (the canvas's accessible name); "Generated image" when null. |

### `ImageRevealStatus` (enum)

Generation reveal lifecycle state for ImageReveal.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Calm idle resting state with no active job or shimmer. |
| `Queued` | `` | `1` | Waiting to start: the calm surface tone with one broad, soft shimmer and a Queued chip. |
| `Generating` | `` | `2` | The model is working: the soft preview sharpens top to bottom behind a soft-edged band. |
| `Complete` | `` | `3` | The image is finished and crisp; the pill fades out after one soft sheen. |
| `Done` | `` | `3` | Official Arc alias for Complete: the image is finished and crisp. |
| `Error` | `` | `4` | The job failed: the sharp layers blur back out and an alert, the message and Retry show. |

## Implementation notes

Progressive AI image generation reveal canvas (1:1 port of official `TKCode.Arc.ImageReveal`): a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an alert, error message, and keyboard-focusable Retry button. Drive it with Status, Progress, and Source (coarse updates are smoothed with a 200 ms exponential follow; without progress it estimates from Duration), hand it an async Generator, pass a Source alone to rest finished, or attach an ImageRevealSimulation for looping demos. Powered by a single retained DrawingSurface driven by UIClock → InvalidatePaint with strictly zero per-frame DOM rebuilds and zero idle timers.

Use ImageReveal for diffusion or progressive image generation feeds. Pass Source as soon as a preview exists so the 6→48 px blur chain samples real palette colors, use ControlSize.Small with staggered StartDelay/Seed for multi-image grids, and bind RunKey to a Generate Again button to blur out smoothly before restarting.

## Accessibility and interaction

- Progressive AI image generation reveal canvas (1:1 port of official `TKCode.Arc.ImageReveal`): a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an alert, error message, and keyboard-focusable Retry button.

## Motion

- Progressive blur-to-sharp generated artwork reveal.
- Progressive AI image generation reveal canvas (1:1 port of official `TKCode.Arc.ImageReveal`): a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an alert, error message, and keyboard-focusable Retry button.
- Pass Source as soon as a preview exists so the 6→48 px blur chain samples real palette colors, use ControlSize.Small with staggered StartDelay/Seed for multi-image grids, and bind RunKey to a Generate Again button to blur out smoothly before restarting.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Progressive AI image generation reveal canvas (1:1 port of official `TKCode.Arc.ImageReveal`): a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an alert, error message, and keyboard-focusable Retry button.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Progressive latent-to-sharp reveal

A pre-baked 6→12→24→48 px blur chain sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top-to-bottom behind a feathered opacity-masked focus band, sweeps one soft sheen on completion, and fades out the spring-width progress pill with 0 per-frame DOM rebuilds.

````csharp
new ImageReveal
{
    Simulation = new ImageRevealSimulation
    {
        Pictures = ImageRevealArtwork.DefaultPictures, // Or provide your photos.
        DecodingDuration = TimeSpan.FromMilliseconds(600),
    },
    Size = ControlSize.Small,
    AspectRatio = 1,
    Duration = TimeSpan.FromSeconds(3),
    QueueDuration = TimeSpan.FromMilliseconds(650),
    ShowDuration = true,
    IsLooping = false,
};
````

### Staggered generation grid

ControlSize.Small trims the pill to ring + tabular step count with 12 px corners; distinct Seed and StartDelay values stagger grain, drift, and queue departure across a 2×2 batch.

````csharp
new ImageReveal
{
    Size = ControlSize.Small,
    Seed = 2,
    StartDelay = TimeSpan.FromMilliseconds(350),
    Simulation = ImageRevealSimulation.CreateDefault(),
};
````

### Lifecycle states: Queued, Generating, Done & Error

Drive ImageReveal directly via Status and Progress. Queued sweeps a broad diagonal shimmer; Generating tracks coarse updates with a 200 ms exponential follow; Error blurs sharp layers back out, dims to 40%, and surfaces a keyboard-focusable Retry action.

````csharp
Node BuildExample()
{
    var reveal = new ImageReveal
    {
        Source = ImageRevealArtwork.DesertDunes,
        Status = ImageRevealStatus.Error,
        ErrorMessage = "Model timed out while decoding latents.",
    };
    reveal.OnRetry = () => reveal.Status = ImageRevealStatus.Generating;
    return reveal;
}
````

### Motion levels (Full, Reduced, Off)

Full sweeps the feathered band, grain, shimmer, and completion sheen. Reduced replaces the travelling band with a calm Near→Sharp crossfade and drops shimmer/sheen. Off jumps transitions immediately with zero active idle timers.

````csharp
new Div
{
    Class = "flex w-full min-w-0 flex-col gap-4",
    Children =
    [
        new ImageReveal { MotionLevelOverride = ArcMotionLevel.Reduced, Simulation = ImageRevealSimulation.CreateDefault() },
        new ImageReveal { MotionLevelOverride = ArcMotionLevel.Off, Source = ImageRevealArtwork.DesertDunes, Status = ImageRevealStatus.Generating, Progress = 0.65f },
    ],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageReveal.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
