# Image trail

> Kinetic stack of preview frames trailing behind cursor movement.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Cursor`
- Class: `AwA.Arc.Special.ImageTrail`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/image-trail
- Canonical markdown: https://awaui.com/arc/components/image-trail.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need kinetic stack of preview frames trailing behind cursor movement.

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

new ImageTrail();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Height` | `float` | `250` | `set` | `configuration` | Optional fixed height in logical pixels (defaults to 250 in standalone mode, or sizes via MinHeight when Children are provided without an explicit height). |
| `Hint` | `string` | `"Glide cursor across the canvas"` | `set` | `configuration` | Centered prompt text visible behind the trail in standalone mode when no children are supplied. |
| `ImageCornerRadius` | `float` | `12` | `set` | `configuration` | Corner radius of every picture in logical pixels (default 12, matching `RadiusStep12`). |
| `ImageSize` | `float` | `140` | `set` | `configuration` | The longer side of each picture on the trail in logical pixels (default 140). |
| `Label` | `string` | `"Image trail"` | `set` | `configuration` | Accessible name of the image trail group (default `"Image trail"`). |
| `Lifetime` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long a picture rests on the trail before sinking away (default 900ms). |
| `MaxImages` | `int` | `14` | `set` | `configuration` | Maximum simultaneous pictures on the trail; oldest gives way first (default 14). |
| `MaxWidth` | `float?` | `null` | `set` | `configuration` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | `set` | `configuration` | Minimum height in logical pixels (default 240, matching `ImageTrailToken.SurfaceMinHeight`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the active theme's ArcMotionLevel). |
| `ShowDemoSweep` | `bool?` | `null` | `set` | `configuration` | Controls visibility of the standalone bottom-right `Demo sweep` button (`arc-image-trail-burst`). Defaults to `true` when no Children/Child/Content are supplied, and `false` in rich content mode. |
| `Spacing` | `double` | `72` | `set` | `configuration` | Pointer travel distance in logical pixels between consecutive pictures (default 72). |
| `Width` | `float` | `440` | `set` | `configuration` | Optional fixed width in logical pixels (defaults to 440 in standalone mode when no Children, MaxWidth, or width class is supplied). |
| `Cards` | `IReadOnlyList<ImageTrailCard>?` | `null` | `set` | `data` | Backwards-compatible stylized gradient artwork cards (used when Sources is null). |
| `Sources` | `IReadOnlyList<ImageTrailPicture>?` | `null` | `set` | `data` | Pictures the trail cycles through in order (1:1 with `TKCode.Arc.ImageTrail.Sources`). When null and Cards is null, defaults to the twelve curated editorial landscapes from official ArcGallery (DefaultPhotos). Pass an empty list (`[]`) to suppress dropping any pictures. |
| `Child` | `Node?` | `null` | `set` | `slot` | Optional single foreground child rendered when Children is empty. |
| `Content` | `Node?` | `null` | `set` | `slot` | Alias for Child matching Avalonia `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional foreground children rendered underneath the trail (never blocked by the trail layer). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline CSS styles appended to the root container. |
| `DroppedCount` | `int` | `not extracted` | `get` | `read-only` | Read-only dropped count state exposed by the component. |
| `VisibleImages` | `int` | `not extracted` | `get` | `read-only` | Read-only visible images state exposed by the component. |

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

### `ImageTrailCard` (record)

One stylized artwork card dropped along an ImageTrail.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `StartColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `EndColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `Tag` | `string` | `` | Text data supplied by the consuming application. |

### `ImageTrailPicture` (record)

A picture displayed along an ImageTrail. May supply a Bitmap, an official built-in editorial landscape SceneIndex, a custom Painter, or none of the above to render as a muted theme placeholder while loading.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `` | Optional bitmap drawn via DrawImage(Bitmap, Rect, ImageSampling, float). |
| `SceneIndex` | `int?` | `` | Optional built-in editorial landscape scene index (0..11) from official ArcGallery. |
| `Painter` | `Action<DrawingContext, Rect>?` | `` | Optional custom vector/pixel painter invoked inside the clipped rounded frame. |
| `AspectRatio` | `float` | `` | Natural width/height aspect ratio (default 4:3, matching `TKCode.Arc.ImageTrailLayer`). When Image is provided, its pixel aspect ratio takes precedence. |
| `Alt` | `string?` | `` | Optional descriptive alt text. |
| `EffectiveAspectRatio` | `float` | `` | Effective width/height ratio used to fit the longer side to ImageSize. |

## Implementation notes

A surface that leaves a trail of pictures behind the pointer: every Spacing px of movement a picture pops in where the pointer is with an overshoot spring curve, tilted slightly toward the horizontal direction of travel, rests for Lifetime, and sinks smoothly away, cycling through Sources (1:1 port of `TKCode.Arc.ImageTrail`).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A surface that leaves a trail of pictures behind the pointer: every Spacing px of movement a picture pops in where the pointer is with an overshoot spring curve, tilted slightly toward the horizontal direction of travel, rests for Lifetime, and sinks smoothly away, cycling through Sources (1:1 port of `TKCode.Arc.ImageTrail`).

## Responsive and platform behavior

- A surface that leaves a trail of pictures behind the pointer: every Spacing px of movement a picture pops in where the pointer is with an overshoot spring curve, tilted slightly toward the horizontal direction of travel, rests for Lifetime, and sinks smoothly away, cycling through Sources (1:1 port of `TKCode.Arc.ImageTrail`).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ImageTrail

Kinetic stack of preview frames trailing behind cursor movement.

````csharp
using AwA.Arc.Special;

new ImageTrail();
````

## Related

- [Cursor trail draw](https://awaui.com/arc/components/cursor-trail-draw.md): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](https://awaui.com/arc/components/dot-grid.md): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](https://awaui.com/arc/components/gesture-onboarding.md): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](https://awaui.com/arc/components/gravity-well.md): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Ink fluid](https://awaui.com/arc/components/ink-fluid.md): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source and validation

- `src/AwA.Arc.Special.Motion/Cursor/ImageTrail.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
