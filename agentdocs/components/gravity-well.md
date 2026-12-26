# Gravity well

> Orbital particle canvas with gravitational lensing pull and click shockwaves.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Cursor`
- Class: `AwA.Arc.Special.GravityWell`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/gravity-well
- Canonical markdown: https://awaui.com/arc/components/gravity-well.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need orbital particle canvas with gravitational lensing pull and click shockwaves.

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

new GravityWell();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Columns` | `int` | `0` | `set` | `configuration` | Fixed column count; 0 (the default with Children) fits as many columns as MinTileSize allows (CSS `repeat(auto-fill, minmax(MinTileSize, 1fr))`). |
| `Gap` | `double` | `8` | `set` | `configuration` | Gap between adjacent tiles in logical pixels (default 8). |
| `Height` | `float` | `268` | `set` | `configuration` | Optional height in logical pixels for standalone mode (default 268). When Children are provided, height is determined naturally by the square tile rows. |
| `Label` | `string` | `"Gravity well"` | `set` | `configuration` | Accessible name of the gravity well grid (default "Gravity well"). |
| `MinTileSize` | `double` | `56` | `set` | `configuration` | Smallest tile width in logical pixels when Columns is 0 (default 56). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the active theme's ArcMotionLevel). |
| `Radius` | `double` | `150` | `set` | `configuration` | Reach of the gravitational well in logical pixels (default 150). |
| `Rows` | `int` | `4` | `set` | `configuration` | Row count in standalone fallback mode when no Children are provided (default 4). |
| `Strength` | `double` | `1` | `set` | `configuration` | Pull strength multiplier, 0 to about 1.5 (default 1.0). |
| `TileCornerRadius` | `float` | `12` | `set` | `configuration` | Corner radius of each tile in logical pixels (default 12, matching `RadiusStep12`). |
| `Width` | `float` | `440` | `set` | `configuration` | Optional width in logical pixels (defaults to 440 in standalone mode; when Children are provided, fills its container width unless explicitly set). |
| `OnPulse` | `Action<GravityWellPulseEventArgs>?` | `null` | `set` | `callback` | Typed event callback invoked whenever a shockwave pulse originates in the grid. |
| `OnPulsed` | `Action<Point>?` | `null` | `set` | `callback` | Invoked whenever a shockwave pulse originates at a point in the grid. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Arbitrary child nodes; each child becomes one square tile in the gravity well grid. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline CSS styles appended onto the root container. |
| `ColumnCount` | `int` | `not extracted` | `get` | `read-only` | Read-only column count state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current index state exposed by the component. |
| `TileSize` | `double` | `not extracted` | `get` | `read-only` | Read-only tile size state exposed by the component. |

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

### `GravityWellPulseEventArgs` (class)

The origin of a GravityWell shockwave, in logical pixels from the top-left of the grid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Origin` | `Point` | `` | Where the shockwave started, in logical pixels from the top-left of the grid. |

## Implementation notes

A grid of square tiles that bends toward the pointer like spacetime around a heavy mass (1:1 port of `TKCode.Arc.GravityWell` + `GravityWellSimulation`). Tiles near the critically damped gravitational well lean in, shrink, dim, and sink under shallower neighbors on their own underdamped springs; a click, tap, Space, or Enter sends a 900 px/s shockwave outward that kicks each tile once as its front passes and flashes its 2 px accent ring. Animates with ZERO per-frame DOM rebuilds via imperative SetStyleOverride and DrawingSurface + InvalidatePaint.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Tiles near the critically damped gravitational well lean in, shrink, dim, and sink under shallower neighbors on their own underdamped springs; a click, tap, Space, or Enter sends a 900 px/s shockwave outward that kicks each tile once as its front passes and flashes its 2 px accent ring.
- Animates with ZERO per-frame DOM rebuilds via imperative SetStyleOverride and DrawingSurface + InvalidatePaint.

## Responsive and platform behavior

- A grid of square tiles that bends toward the pointer like spacetime around a heavy mass (1:1 port of `TKCode.Arc.GravityWell` + `GravityWellSimulation`).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### GravityWell

Orbital particle canvas with gravitational lensing pull and click shockwaves.

````csharp
using AwA.Arc.Special;

new GravityWell();
````

## Related

- [Cursor trail draw](https://awaui.com/arc/components/cursor-trail-draw.md): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](https://awaui.com/arc/components/dot-grid.md): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](https://awaui.com/arc/components/gesture-onboarding.md): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Image trail](https://awaui.com/arc/components/image-trail.md): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](https://awaui.com/arc/components/ink-fluid.md): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source and validation

- `src/AwA.Arc.Special.Motion/Cursor/GravityWell.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
