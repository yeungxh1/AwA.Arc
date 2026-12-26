# Ink fluid

> Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Cursor`
- Class: `AwA.Arc.Special.InkFluid`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/ink-fluid
- Canonical markdown: https://awaui.com/arc/components/ink-fluid.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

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

new InkFluid();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentInkColor` | `Color?` | `null` | `set` | `configuration` | Accent ink color; defaults to Accent. |
| `Force` | `double` | `0.5` | `set` | `configuration` | How hard the pointer stirs the fluid (0..1, default 0.5). |
| `Height` | `float?` | `null` | `set` | `configuration` | Optional fixed height in logical pixels. Leave null to size via MinHeight and content. |
| `InkColor` | `Color?` | `null` | `set` | `configuration` | Neutral ink color; defaults to Foreground. |
| `Intensity` | `double` | `0.5` | `set` | `configuration` | How dark the ink gets (0..1, default 0.5). |
| `IsAmbient` | `bool` | `true` | `set` | `configuration` | Whether a slow ambient stir keeps the ink moving after 1.2s without pointer motion (default true). |
| `IsInteractive` | `bool` | `true` | `set` | `configuration` | Whether pointer motion stirs the fluid (default true). |
| `Label` | `string` | `"Ink fluid"` | `set` | `configuration` | Accessible label for the ink fluid group (default `"Ink fluid"`). |
| `MaxWidth` | `float?` | `null` | `set` | `configuration` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | `set` | `configuration` | Minimum height in logical pixels (default 240, matching `InkFluidToken.FieldMinHeight`). |
| `Quality` | `InkFluidQuality` | `InkFluidQuality.Medium` | `set` | `configuration` | Simulation velocity &amp; ink grid resolution preset (default Medium). |
| `Tint` | `double` | `0.8` | `set` | `configuration` | Share of fresh ink that takes the accent color (0..1, default 0.8); shifts to neutral as it spreads. |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed width in logical pixels. Leave null for responsive/container width. |
| `Child` | `Node?` | `null` | `set` | `slot` | Optional single foreground child rendered when Children is empty. |
| `Content` | `Node?` | `null` | `set` | `slot` | Alias for Child matching Avalonia `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional foreground overlay children rendered above the ink fluid. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS style appended to the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `InkFluidQuality` (enum)

Simulation resolution preset for InkFluid. A field wider or taller than 2.5:1 uses fewer cells on its short side so it costs no more than a 2.5:1 field.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Low` | `` | `0` | 96 velocity cells and 192 ink cells on the short side. |
| `Medium` | `` | `1` | 128 velocity cells and 256 ink cells on the short side. |
| `High` | `` | `2` | 192 velocity cells and 384 ink cells on the short side. |

## Implementation notes

Real-time 2D Eulerian stable-fluids ink surface behind arbitrary foreground content (1:1 port of `TKCode.Arc.InkFluid`). Pointer motion stirs soft ink tinted with the theme accent, which curls through vorticity confinement, shifts toward neutral foreground ink as it spreads, and dissipates gently; after 1.2s of pointer inactivity, a slow Lissajous ambient stir keeps the ink alive. Under reduced or off motion, a deterministic 140-step still frame is composed and cached. Zero DOM rebuilds occur during animation.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Pointer motion stirs soft ink tinted with the theme accent, which curls through vorticity confinement, shifts toward neutral foreground ink as it spreads, and dissipates gently; after 1.2s of pointer inactivity, a slow Lissajous ambient stir keeps the ink alive.
- Under reduced or off motion, a deterministic 140-step still frame is composed and cached.
- Zero DOM rebuilds occur during animation.

## Responsive and platform behavior

- Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.
- Pointer motion stirs soft ink tinted with the theme accent, which curls through vorticity confinement, shifts toward neutral foreground ink as it spreads, and dissipates gently; after 1.2s of pointer inactivity, a slow Lissajous ambient stir keeps the ink alive.

## Performance

- Under reduced or off motion, a deterministic 140-step still frame is composed and cached.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### InkFluid

Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

````csharp
using AwA.Arc.Special;

new InkFluid();
````

## Related

- [Cursor trail draw](https://awaui.com/arc/components/cursor-trail-draw.md): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](https://awaui.com/arc/components/dot-grid.md): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](https://awaui.com/arc/components/gesture-onboarding.md): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](https://awaui.com/arc/components/gravity-well.md): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](https://awaui.com/arc/components/image-trail.md): Kinetic stack of preview frames trailing behind cursor movement.

## Source and validation

- `src/AwA.Arc.Special.Motion/Cursor/InkFluid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
