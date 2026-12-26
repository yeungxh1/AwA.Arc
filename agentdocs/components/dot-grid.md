# Dot grid

> Spring-animated dot matrix with radial lens glow and click shockwave ripples.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Cursor`
- Class: `AwA.Arc.Special.DotGrid`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/dot-grid
- Canonical markdown: https://awaui.com/arc/components/dot-grid.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need spring-animated dot matrix with radial lens glow and click shockwave ripples.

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

new DotGrid();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveDotColor` | `Color?` | `null` | `set` | `configuration` | Lit dot color under the pointer lens and ripple crests; defaults to Accent. |
| `DotColor` | `Color?` | `null` | `set` | `configuration` | Resting dot color; defaults to BorderStrong. |
| `DotSize` | `double` | `1.4` | `set` | `configuration` | Resting dot radius in logical pixels (default 1.4). |
| `Gap` | `double` | `22` | `set` | `configuration` | Spacing between dot centres in logical pixels; lower is denser. Clamped to at least 6 (default 22). |
| `Height` | `float?` | `null` | `set` | `configuration` | Optional fixed height in logical pixels. Leave null to size via MinHeight and content. |
| `IsFadeEnabled` | `bool` | `true` | `set` | `configuration` | Whether the dot field fades smoothly toward its edges via an elliptical falloff (default true). |
| `IsRippleEnabled` | `bool` | `true` | `set` | `configuration` | Whether clicks and taps send a 620 px/s ripple wave through the field (default true). |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional accessible name for the dot field container. When null or whitespace, the field acts as pure decoration while foreground content keeps its own semantics. |
| `MaxWidth` | `float?` | `null` | `set` | `configuration` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | `set` | `configuration` | Minimum height in logical pixels (default 240, matching `DotGridToken.FieldMinHeight`). |
| `Radius` | `double` | `150` | `set` | `configuration` | Radius of the pointer lens in logical pixels (default 150). |
| `Strength` | `double` | `16` | `set` | `configuration` | Maximum radial push of the pointer lens at one-third of Radius, in logical pixels (default 16). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed width in logical pixels. Leave null for responsive/container width. |
| `Child` | `Node?` | `null` | `set` | `slot` | Optional single foreground child rendered when Children is empty. |
| `Content` | `Node?` | `null` | `set` | `slot` | Alias for Child matching Avalonia `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional foreground overlay children seated above the dot field. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS style appended to the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

A field of dots that bulge away from the pointer like a lens on underdamped springs and radiate Gaussian circular ripple shockwaves on every click or tap (1:1 port of `TKCode.Arc.DotGrid`). Content placed inside sits on top and stays interactive while the field listens to pointer events across the entire control. Under reduced motion dots never move (the lens only lights dots near the pointer and clicks never ripple); with motion off the field stays still. Zero DOM rebuilds occur during animation.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- A field of dots that bulge away from the pointer like a lens on underdamped springs and radiate Gaussian circular ripple shockwaves on every click or tap (1:1 port of `TKCode.Arc.DotGrid`).
- Under reduced motion dots never move (the lens only lights dots near the pointer and clicks never ripple); with motion off the field stays still.
- Zero DOM rebuilds occur during animation.

## Responsive and platform behavior

- A field of dots that bulge away from the pointer like a lens on underdamped springs and radiate Gaussian circular ripple shockwaves on every click or tap (1:1 port of `TKCode.Arc.DotGrid`).
- Content placed inside sits on top and stays interactive while the field listens to pointer events across the entire control.
- Under reduced motion dots never move (the lens only lights dots near the pointer and clicks never ripple); with motion off the field stays still.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### DotGrid

Spring-animated dot matrix with radial lens glow and click shockwave ripples.

````csharp
using AwA.Arc.Special;

new DotGrid();
````

## Related

- [Cursor trail draw](https://awaui.com/arc/components/cursor-trail-draw.md): Freehand fading ink & laser trail canvas following pointer gestures.
- [Gesture onboarding](https://awaui.com/arc/components/gesture-onboarding.md): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](https://awaui.com/arc/components/gravity-well.md): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](https://awaui.com/arc/components/image-trail.md): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](https://awaui.com/arc/components/ink-fluid.md): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source and validation

- `src/AwA.Arc.Special.Motion/Cursor/DotGrid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
