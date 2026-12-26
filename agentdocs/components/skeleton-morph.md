# Skeleton morph

> Shimmer skeleton smoothly crossfading into loaded content.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.SkeletonMorph`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/skeleton-morph
- Canonical markdown: https://awaui.com/arc/components/skeleton-morph.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need shimmer skeleton smoothly crossfading into loaded content.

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

new SkeletonMorph();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Card` | `bool` | `false` | `set` | `configuration` | Applies official Arc `card` chrome (Surface background, 1 px Border, RadiusPanel 26 px, 20 px padding). |
| `DefaultLoading` | `bool` | `true` | `set` | `configuration` | Initial loading state when IsLoading is `null` (true by default). |
| `IsLoading` | `bool?` | `null` | `set` | `configuration` | Controlled loading flag. When `null`, the region manages its own state starting from DefaultLoading (and displays the built-in toggle bar when ShowToggle is true). |
| `LoadingLabel` | `string` | `"Loading"` | `set` | `configuration` | Status text announced to assistive technologies while loading ("Loading" by default). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for this region (falls back to ArcThemeManager). |
| `PulseMinOpacity` | `double` | `0.55` | `set` | `configuration` | Low point of the synchronized breathing pulse (0.55 by default; top is 1.0). |
| `ShowToggle` | `bool` | `true` | `set` | `configuration` | Shows the built-in toggle header when uncontrolled (IsLoading is `null`). |
| `Stagger` | `TimeSpan?` | `null` | `set` | `configuration` | Time between blocks as they resolve in reading order. When `null`, falls back to StaggerMs (40 ms by default; zero resolves all blocks together). |
| `StaggerMs` | `int` | `40` | `set` | `configuration` | Stagger interval in milliseconds when Stagger is `null` (40 ms default). |
| `Content` | `Node?` | `null` | `set` | `slot` | Single child content node (typically containing MorphBlock descendants). |
| `OnLoadingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when uncontrolled loading toggles via the built-in button or SetLoading. |
| `OnReady` | `Action<SkeletonMorph>?` | `null` | `set` | `callback` | Optional callback fired on mount with this region instance. |
| `OnResolved` | `Action?` | `null` | `set` | `callback` | Raised when every block has finished resolving after loading ended (or immediately if none animated). |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional child node list (alternative to Content). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS/Tailwind classes on the root region (passing `card` also enables card chrome). |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline CSS styles on the root region. |
| `IsResolving` | `bool` | `not extracted` | `get` | `read-only` | Read-only is resolving state exposed by the component. |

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

## Implementation notes

A loading region whose MorphBlock skeletons breathe together in phase and morph into real content, block by block in reading order, instead of abruptly swapping (1:1 port of official `TKCode.Arc.SkeletonMorph`). While loading, blocks occupy exact size-matched skeletons and the region reports itself busy; when loading ends, blocks resolve Stagger apart (40 ms default), each stretching on Smooth from its skeleton box to the content's measured box while the content sharpens out of a 4 px blur. The enclosing shell eases its height smoothly on Smooth and clips only while moving, so card borders never jump and focus rings stay whole at rest.

## Accessibility and interaction

- The enclosing shell eases its height smoothly on Smooth and clips only while moving, so card borders never jump and focus rings stay whole at rest.

## Motion

- A loading region whose MorphBlock skeletons breathe together in phase and morph into real content, block by block in reading order, instead of abruptly swapping (1:1 port of official `TKCode.Arc.SkeletonMorph`).
- While loading, blocks occupy exact size-matched skeletons and the region reports itself busy; when loading ends, blocks resolve Stagger apart (40 ms default), each stretching on Smooth from its skeleton box to the content's measured box while the content sharpens out of a 4 px blur.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### SkeletonMorph

Shimmer skeleton smoothly crossfading into loaded content.

````csharp
using AwA.Arc.Special;

new SkeletonMorph();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/SkeletonMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
