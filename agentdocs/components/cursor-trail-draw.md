# Cursor trail draw

> Freehand fading ink & laser trail canvas following pointer gestures.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Cursor`
- Class: `AwA.Arc.Special.CursorTrailDraw`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/cursor-trail-draw
- Canonical markdown: https://awaui.com/arc/components/cursor-trail-draw.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need freehand fading ink & laser trail canvas following pointer gestures.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new CursorTrailDraw();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional override color for the accent ink, the laser, and the picked tool; null uses theme Accent. |
| `Height` | `float` | `0` | `set` | `configuration` | Optional fixed canvas height in logical pixels. Leave 0 to follow 16:10 (or 4:5 below 560 px) aspect ratio. |
| `Hint` | `string` | `"Sketch a rough circle, box or line and it tidies itself up."` | `set` | `configuration` | Helper hint displayed centered on an empty board; empty string hides it. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Stops all animation: shapes land at once and the laser shows only its dot. Drawing still works. |
| `IsSnapEnabled` | `bool?` | `null` | `set` | `configuration` | Optional controlled shape-snapping toggle. |
| `Label` | `string` | `"Whiteboard"` | `set` | `configuration` | Heading and accessible name of the board (default "Whiteboard"). |
| `LaserFade` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long laser trails linger before fading out (default 700 ms). |
| `MaxWidth` | `float?` | `904` | `set` | `configuration` | Optional maximum card width in logical pixels (default 904, matching official ArcGallery). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to MotionLevel). |
| `PenSize` | `double` | `4` | `set` | `configuration` | Pen width in logical px at half pressure (default 4.0); strokes thin with speed and taper at both ends. |
| `PlaysIntro` | `bool` | `true` | `set` | `configuration` | Whether the board plays a short sketch once when it starts empty (default true): a rough box and circle snap clean, an accent line joins them, then the laser sweeps under the circle. |
| `SelectedInkId` | `string?` | `null` | `set` | `configuration` | Optional controlled ink id. |
| `Smoothing` | `double` | `0.5` | `set` | `configuration` | How far the ink trails the pointer, from 0 (raw) to 1 (very smooth); default 0.5 (~21 ms). |
| `Speed` | `double` | `1` | `set` | `configuration` | Multiplies the speed of the snap spring, the laser fade, and the intro (default 1.0). |
| `Tool` | `CursorTrailDrawTool?` | `null` | `set` | `configuration` | Optional controlled active tool. |
| `Width` | `float` | `0` | `set` | `configuration` | Optional fixed canvas width in logical pixels. Leave 0 for responsive width up to MaxWidth. |
| `Inks` | `IReadOnlyList<CursorTrailDrawInk>?` | `null` | `set` | `data` | Available ink swatches; defaults to Ink, Accent, and Red. |
| `OnItemsChanged` | `Action<CursorTrailDrawChange, CursorTrailDrawItem, IReadOnlyList<CursorTrailDrawItem>>?` | `null` | `set` | `callback` | Invoked whenever strokes are added, snapped, reverted, undone, or cleared. |
| `OnReady` | `Action<CursorTrailDraw>?` | `null` | `set` | `callback` | Invoked once when this instance is mounted so parents can invoke PlayIntro or SetItems. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Items` | `IReadOnlyList<CursorTrailDrawItem>` | `not extracted` | `get` | `read-only` | Items rendered or managed by the component. |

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

### `CursorTrailDrawChange` (enum)

Reason the items on a CursorTrailDraw board changed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Added` | `` | `0` | A freehand stroke landed. |
| `Snapped` | `` | `1` | A stroke landed and snapped to a clean shape. |
| `KeptAsDrawn` | `` | `2` | A snapped shape went back to the stroke as drawn. |
| `Undone` | `` | `3` | The last item was removed. |
| `Cleared` | `` | `4` | Every item was removed. |

### `CursorTrailDrawInk` (record)

Ink swatch definition for CursorTrailDraw. Without Color, an ink named `accent` uses the board accent, `red` uses danger, and any other ink uses the theme foreground.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Heading and accessible name of the board (default "Whiteboard"). |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Whether this ink can be picked in the toolbar (default true). |
| `IsVisible` | `bool` | `` | Whether this ink is shown in the toolbar (default true). Items drawn with a hidden ink keep their color. |

### `CursorTrailDrawItem` (record)

One committed stroke or snapped geometric shape on CursorTrailDraw. Coordinates are board units: the board is always 1000 units wide so saved sketches scale cleanly.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Shape` | `CursorTrailDrawShape` | `` | Structured data supplied by the consuming application. |
| `InkId` | `string` | `` | Text data supplied by the consuming application. |
| `Width` | `double` | `` | Optional fixed canvas width in logical pixels. Leave 0 for responsive width up to MaxWidth. |
| `Points` | `IReadOnlyList<Point>` | `` | Collection data supplied by the consuming application. |

### `CursorTrailDrawShape` (enum)

Recognized or freehand geometry type on a CursorTrailDraw board.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Stroke` | `` | `0` | Freehand ink, kept as drawn. |
| `Line` | `` | `1` | A straight line (two points). |
| `Circle` | `` | `2` | A circle (its outline as points). |
| `Ellipse` | `` | `3` | An ellipse (its outline as points). |
| `Rectangle` | `` | `4` | A rectangle (four corners). |
| `Square` | `` | `5` | A square (four corners). |
| `Triangle` | `` | `6` | A triangle (three corners). |
| `Quad` | `` | `7` | Any other four-sided shape (four corners). |

### `CursorTrailDrawTool` (enum)

Active drawing tool for CursorTrailDraw.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pen` | `` | `0` | Ink that stays on the board; rough shapes snap clean when snapping is on. |
| `Laser` | `` | `1` | A pointer that leaves a short trail which fades on its own; nothing is added to the board. |

## Implementation notes

Interactive whiteboard for quick sketches and live walkthroughs (1:1 port of `TKCode.Arc.CursorTrailDraw`). Ink follows the pointer with sub-stepped exponential smoothing and takes its width from pen pressure or pointer velocity (thinning with speed and tapering at both ends); the laser pointer leaves a thinning, self-fading trail; and rough circles, ellipses, rectangles, squares, triangles, quads, and straight lines spring into clean shapes on release with a floating chip offering "Keep original". All per-frame animation renders directly onto DrawingSurface via `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Ink follows the pointer with sub-stepped exponential smoothing and takes its width from pen pressure or pointer velocity (thinning with speed and tapering at both ends); the laser pointer leaves a thinning, self-fading trail; and rough circles, ellipses, rectangles, squares, triangles, quads, and straight lines spring into clean shapes on release with a floating chip offering "Keep original".
- All per-frame animation renders directly onto DrawingSurface via `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Freehand fading ink & laser trail canvas following pointer gestures.
- Ink follows the pointer with sub-stepped exponential smoothing and takes its width from pen pressure or pointer velocity (thinning with speed and tapering at both ends); the laser pointer leaves a thinning, self-fading trail; and rough circles, ellipses, rectangles, squares, triangles, quads, and straight lines spring into clean shapes on release with a floating chip offering "Keep original".

## Performance

- All per-frame animation renders directly onto DrawingSurface via `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### CursorTrailDraw

Freehand fading ink & laser trail canvas following pointer gestures.

````csharp
using AwA.Arc.Special;

new CursorTrailDraw();
````

## Related

- [Dot grid](https://awaui.com/arc/components/dot-grid.md): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](https://awaui.com/arc/components/gesture-onboarding.md): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](https://awaui.com/arc/components/gravity-well.md): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](https://awaui.com/arc/components/image-trail.md): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](https://awaui.com/arc/components/ink-fluid.md): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source and validation

- `src/AwA.Arc.Special.Motion/Cursor/CursorTrailDraw.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
