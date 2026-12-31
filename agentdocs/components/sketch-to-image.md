# Sketch to image

> Live rough-sketch-to-rendered-image transformation card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.SketchToImage`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Multimodal`
- Gallery: https://awaui.com/arc/ai/sketch-to-image
- Canonical markdown: https://awaui.com/arc/components/sketch-to-image.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need live rough-sketch-to-rendered-image transformation card.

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
new SketchToImage
{
    Scene = SketchToImageSamples.Alpine,
    ShowScanSweep = false,
    Prompt = SketchToImageSamples.AlpinePrompt,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowFreehandSketch` | `bool` | `false` | `set` | `configuration` | Allows dragging on the canvas to sketch freehand vector ink strokes. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Backward-compatible autoplay flag; setting pauses automatic playback. |
| `CanvasHeight` | `float` | `329` | `set` | `configuration` | Optional explicit canvas height override in px (defaults to exact 3:2 ratio of CanvasWidth). |
| `CanvasWidth` | `float` | `494` | `set` | `configuration` | Optional explicit canvas width override in px (defaults to responsive 3:2 within Size max width). |
| `CompareSplit` | `double?` | `null` | `set` | `configuration` | When set in [0, 1], displays a draggable before (wireframe sketch) / after (finished render) split curtain. |
| `Duration` | `TimeSpan` | `9 s` | `set` | `configuration` | Duration of one full 0 → 1 artist pass. |
| `Image` | `Bitmap?` | `null` | `set` | `configuration` | Optional finished Bitmap stretched uniform-to-fill over the canvas, overriding Scene.Image. |
| `InteractiveScrub` | `bool` | `true` | `set` | `configuration` | Allows clicking or dragging the progress bar to scrub the timeline directly. |
| `IsLooping` | `bool` | `true` | `set` | `configuration` | When it plays on its own, holds the picture for two seconds, fades back to blank paper and paints again. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes playback on the current frame and resumes cleanly without jumping. |
| `Labels` | `SketchToImageLabels` | `Default` | `set` | `configuration` | Localizable stage labels, Replay/Progress names, percent formatter, and screen-reader announcements. |
| `Loop` | `bool` | `true` | `set` | `configuration` | Backward-compatible alias for IsLooping. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion override (Full, Reduced, Off). |
| `Progress` | `double?` | `null` | `set` | `configuration` | Explicit target progress in [0, 1] overriding Status stage ends (0.38 / 0.62 / 0.88 / 1.0). |
| `Prompt` | `string?` | `AlpinePrompt` | `set` | `configuration` | One-line muted prompt beneath the stage label with full-text tooltip; null or empty hides it. |
| `Scene` | `SketchToImageScene?` | `Alpine` | `set` | `configuration` | 600 × 400 vector lines, color-blocking regions, warm light position, and optional finished Bitmap. Set null explicitly for blank paper. |
| `ShowScanSweep` | `bool` | `true` | `set` | `configuration` | Draw an additional scan line while refining. Turn off to use only the two photo passes, grain and light. |
| `ShowsPlayToggle` | `bool` | `false` | `set` | `configuration` | Shows an optional Play/Pause toggle button beside Replay. |
| `ShowsReplay` | `bool` | `true` | `set` | `configuration` | Shows the Replay pill button (drops to icon-only below 400 px or in Small size). |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Caps max card width (Small 340 px, Medium 520 px, Large 720 px) and scales pencil weight (1.25 / 1.5 / 1.75 px). |
| `Status` | `SketchToImageStatus?` | `null` | `set` | `configuration` | Controlled generation stage (Idle, Sketching, Blocking, Refining, Done); null plays the full pass and loops. |
| `Tone` | `SketchToImageTone` | `Accent` | `set` | `configuration` | Color of pencil strokes, pen tip, brush outline, stage glyph, and progress line (Accent or Neutral foreground). |
| `OnCompareSplitChanged` | `Action<double>?` | `null` | `set` | `callback` | Invoked when the user drags the before/after compare divider. |
| `OnCompleted` | `Action?` | `null` | `set` | `callback` | Invoked each time the finished picture is fully revealed. |
| `OnReady` | `Action<SketchToImage>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can inspect or drive it programmatically. |
| `OnReplay` | `Action?` | `null` | `set` | `callback` | Invoked when Replay is pressed or Replay is called. |
| `OnStageChanged` | `Action<SketchToImageStatus>?` | `null` | `set` | `callback` | Invoked once each time the stage on screen changes, never per frame. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only announcement history state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build has executed (strictly constant across animation frames). |
| `CanvasFade` | `double` | `not extracted` | `get` | `read-only` | Read-only canvas fade state exposed by the component. |
| `FreehandStrokeCount` | `int` | `not extracted` | `get` | `read-only` | Read-only freehand stroke count state exposed by the component. |
| `IsBusy` | `bool` | `not extracted` | `get` | `read-only` | Read-only is busy state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `IsStageShimmering` | `bool` | `not extracted` | `get` | `read-only` | Read-only is stage shimmering state exposed by the component. |
| `LastAnnouncement` | `string?` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `PercentText` | `string` | `not extracted` | `get` | `read-only` | Read-only percent text state exposed by the component. |
| `Position` | `double` | `not extracted` | `get` | `read-only` | Read-only position state exposed by the component. |
| `Stage` | `SketchToImageStatus` | `not extracted` | `get` | `read-only` | Read-only stage state exposed by the component. |
| `StageText` | `string` | `not extracted` | `get` | `read-only` | Read-only stage text state exposed by the component. |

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

### `SketchToImageLabels` (class)

Every word SketchToImage shows or says, in English by default (1:1 port of official `TKCode.Arc.SketchToImageLabels`). Replace the whole object to localize or reword; the percent, the canvas name and the stage announcement are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `` | The stage label before anything has started. |
| `Sketching` | `string` | `` | The stage label while pencil strokes sketch the scene. |
| `Blocking` | `string` | `` | The stage label while the brush blocks in color. |
| `Refining` | `string` | `` | The stage label while detail, grain and light refine the picture. |
| `Done` | `string` | `` | The stage label once the picture is finished. |
| `Replay` | `string` | `` | The Replay button's text (hidden at the small size and below 400 px, where only its icon shows). |
| `ReplayName` | `string` | `` | The Replay button's accessible name. |
| `PlayName` | `string` | `` | The Play toggle button's accessible name when paused. |
| `PauseName` | `string` | `` | The Pause toggle button's accessible name when playing. |
| `Progress` | `string` | `` | The progress line's accessible name. |
| `Percent` | `Func<int, string>` | `` | The percent beside the progress line, from 0 to 100. |
| `CanvasName` | `Func<string, string, string>` | `` | The canvas's accessible name while it paints, from the stage label and the scene's description ("Sketching: …"). |
| `StageAnnouncement` | `Func<string, string>` | `` | What the status region says when a controlled stage begins, from its label. |
| `LoopingAnnouncement` | `string` | `` | What the status region says once when the card loops on its own. |

### `SketchToImageRegion` (class)

One region of a SketchToImageScene: shapes the brush sweeps in together through one rectangle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Shapes` | `IReadOnlyList<SketchToImageShape>` | `` | The shapes, drawn in order. |
| `Brush` | `Rect` | `` | The rectangle the round brush sweeps back and forth through, on the canvas. Cover every visible part of the shapes. |
| `Tip` | `Color?` | `` | The color of the brush tip; null uses the first shape's flat color. |

### `SketchToImageScene` (class)

What a SketchToImage draws and the picture it resolves into, on a 600 × 400 canvas (1:1 port of official `TKCode.Arc.SketchToImageScene`): the pencil Lines drawn in order, the Regions a brush paints back to front, the point the warm light comes from, and the finished picture. Trace the lines and regions from your picture so the sketch matches it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Alt` | `string` | `` | Describes the picture; it names the canvas for assistive technology. |
| `Lines` | `IReadOnlyList<string>` | `` | The pencil strokes as SVG path data, drawn in this order. Each should be one open or closed figure. |
| `Regions` | `IReadOnlyList<SketchToImageRegion>` | `` | The regions the brush blocks in, back to front. |
| `Light` | `Point?` | `` | Where the warm light of the refining pass comes from, on the canvas; null puts it at the upper right. |
| `Image` | `Bitmap?` | `` | The finished picture, stretched (uniform-to-fill) to cover the canvas. Null paints the regions' Finish brushes instead. |

### `SketchToImageStatus` (enum)

Stage of the SketchToImage painting progression.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Blank paper: nothing has started (a queued request). |
| `Sketching` | `` | `1` | Pencil strokes sketch the scene, a pen tip travelling between them. |
| `Blocking` | `` | `2` | A round brush blocks in flat colors region by region, back to front, over the dimmed sketch. |
| `Refining` | `` | `3` | Soft detail passes, film grain and warm light refine the picture. |
| `Done` | `` | `4` | The finished picture. |

### `SketchToImageTone` (enum)

The color of the pencil lines, pen tip, stage icon and progress line of a SketchToImage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` | The accent color. |
| `Neutral` | `` | `1` | The foreground color. |

## Implementation notes

An image generation visual that paints the way an artist does (1:1 port of official `TKCode.Arc.SketchToImage`): pencil lines sketch the scene stroke by stroke with a pen tip that lifts and travels between strokes, a round brush sweeps flat color blocks in region by region from back to front, two soft blurred detail passes, a luminous diffusion scan sweep, static film grain, and warm light refine it, and it resolves into the finished picture. Under the canvas, a hairline progress bar, crossfading &amp; shimmering stage label with icon, one-line prompt, fixed-width tabular percent, and Replay button keep layout rock-steady. Powered by retained DrawingSurfaces and a single UIClock loop with zero per-frame DOM rebuilds (BuildCount strictly constant across frames), zero idle timers once settled/paused/unmounted, and 0 B steady-state per-frame allocations.

Use SketchToImage to preview image generation pipelines with calm, legible artist pacing instead of generic spinners. Bind Status to real backend job phases so the canvas naturally holds with a shimmering label while waiting for the next phase, and supply a custom Image Bitmap once your real render finishes.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- An image generation visual that paints the way an artist does (1:1 port of official `TKCode.Arc.SketchToImage`): pencil lines sketch the scene stroke by stroke with a pen tip that lifts and travels between strokes, a round brush sweeps flat color blocks in region by region from back to front, two soft blurred detail passes, a luminous diffusion scan sweep, static film grain, and warm light refine it, and it resolves into the finished picture.

## Responsive and platform behavior

- Under the canvas, a hairline progress bar, crossfading &amp; shimmering stage label with icon, one-line prompt, fixed-width tabular percent, and Replay button keep layout rock-steady.

## Performance

- Live rough-sketch-to-rendered-image transformation card.
- Powered by retained DrawingSurfaces and a single UIClock loop with zero per-frame DOM rebuilds (BuildCount strictly constant across frames), zero idle timers once settled/paused/unmounted, and 0 B steady-state per-frame allocations.
- Bind Status to real backend job phases so the canvas naturally holds with a shimmering label while waiting for the next phase, and supply a custom Image Bitmap once your real render finishes.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Overview

Leave Status unset to watch the full 9-second artist pass loop from blank paper: pencil strokes with a lifting pen tip (0–38%), round-brush color blocking (38–62%), two blurred passes with film grain and warm light (62–88%), and the final crossfade to the sharp image (88–100%). Drag the hairline progress bar to scrub directly.

````csharp
new SketchToImage
{
    Scene = SketchToImageSamples.Alpine,
    ShowScanSweep = false,
    Prompt = SketchToImageSamples.AlpinePrompt,
};
````

### Controlled stages & progress

Bind Status (Idle, Sketching, Blocking, Refining, Done) or Progress (0..1) to mirror a live generation pipeline. Each stage paints smoothly to its end and holds with a shimmering label until the next stage arrives; moving backward fades gently to blank paper in 520 ms before repainting.

````csharp
new SketchToImage
{
    Scene = SketchToImageSamples.Lighthouse,
    Prompt = SketchToImageSamples.LighthousePrompt,
    Status = SketchToImageStatus.Sketching,
    OnStageChanged = stage => Console.WriteLine(stage),
};
````

### Before / after compare & freehand sketch

Pass CompareSplit (0..1) to turn the canvas into a draggable wireframe-vs-render split curtain, or enable AllowFreehandSketch to draw custom vector ink strokes directly onto the paper.

````csharp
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
````

### Sizes, neutral tone & motion levels

Small (340 px) and narrow cards (< 400 px) automatically drop Replay to an icon-only pill. Neutral tone draws pencil lines, stage glyph, and progress bar in Foreground ink. Under Reduced motion, stage transitions crossfade cleanly in 160 ms without stroke motion.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new SketchToImage { Size = ControlSize.Small, Tone = SketchToImageTone.Neutral },
        new SketchToImage { Status = SketchToImageStatus.Blocking, MotionLevelOverride = ArcMotionLevel.Reduced },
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

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SketchToImage.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
