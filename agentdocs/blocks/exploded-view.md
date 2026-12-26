# Exploded view

> A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.ExplodedView`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/exploded-view
- Canonical markdown: https://awaui.com/arc/blocks/exploded-view.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

new ExplodedView();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `InitialStop` | `int` | `3` | `set` | `configuration` | Starting story stop (0 Assembled, 1..5 layer focus, 6 Reassembled). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `ShowSlider` | `bool` | `false` | `set` | `configuration` | Shows continuous 0–100% progress bar and quick percentage presets. |
| `Subtitle` | `string` | `"Lift the training screen apart. Every layer does one job, and together they stay quiet."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Made of layers"` | `set` | `configuration` | Primary title displayed by the component. |
| `Layers` | `IReadOnlyList<ExplodedLayer>` | `DefaultLayers (5)` | `set` | `data` | Stride Ledger: Base, Grid, Data, Controls, Overlay. |
| `OnReady` | `Action<ExplodedView>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnStopChange` | `Action<int>?` | `null` | `set` | `callback` | Invoked after stop changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveExplodePercent` | `int` | `not extracted` | `get` | `read-only` | Read-only active explode percent state exposed by the component. |
| `ActiveLayerId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active layer id state exposed by the component. |
| `ActiveStop` | `int` | `not extracted` | `get` | `read-only` | Read-only active stop state exposed by the component. |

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

### `ExplodedLayer` (record)

One architectural layer rendered in 3D perspective inside ExplodedView.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Badge` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

3D perspective exploded UI layer story matching official `uiarc.dev/components/blocks/exploded-view`: a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered through genuine 3D projective matrices (`perspective 2400`, `rotateX 60°·tilt`, `rotateZ −40°·tilt`, `136px·spread` gap) on GPU perspective layers (PushPerspectiveLayer), driven by continuous progress `0..1` smoothed on the overdamped `ScrollFollow` spring (`k=330, c=60`), with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout tags &amp; leader lines, wheel/slider scrubbing, and 7 interactive story stops.

## Accessibility and interaction

- A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Motion

- 3D perspective exploded UI layer story matching official `uiarc.dev/components/blocks/exploded-view`: a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered through genuine 3D projective matrices (`perspective 2400`, `rotateX 60°·tilt`, `rotateZ −40°·tilt`, `136px·spread` gap) on GPU perspective layers (PushPerspectiveLayer), driven by continuous progress `0..1` smoothed on the overdamped `ScrollFollow` spring (`k=330, c=60`), with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout tags &amp; leader lines, wheel/slider scrubbing, and 7 interactive story stops.

## Responsive and platform behavior

- 3D perspective exploded UI layer story matching official `uiarc.dev/components/blocks/exploded-view`: a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered through genuine 3D projective matrices (`perspective 2400`, `rotateX 60°·tilt`, `rotateZ −40°·tilt`, `136px·spread` gap) on GPU perspective layers (PushPerspectiveLayer), driven by continuous progress `0..1` smoothed on the overdamped `ScrollFollow` spring (`k=330, c=60`), with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout tags &amp; leader lines, wheel/slider scrubbing, and 7 interactive story stops.

## Performance

- 3D perspective exploded UI layer story matching official `uiarc.dev/components/blocks/exploded-view`: a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered through genuine 3D projective matrices (`perspective 2400`, `rotateX 60°·tilt`, `rotateZ −40°·tilt`, `136px·spread` gap) on GPU perspective layers (PushPerspectiveLayer), driven by continuous progress `0..1` smoothed on the overdamped `ScrollFollow` spring (`k=330, c=60`), with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout tags &amp; leader lines, wheel/slider scrubbing, and 7 interactive story stops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Exploded view

Stride Ledger 5-layer mobile screen (Base, Grid, Data, Controls, Overlay) projected through 3D perspective (2400px, rotateX 60°, rotateZ −40°, 136px layer gap) on an overdamped ScrollFollow spring (k=330, c=60) with animated bottom-up callouts and 7 story stops.

````csharp
using AwA.Arc.Blocks;

new ExplodedView();
````

### Slider progress

Scrub continuous 0–100% progress with quick stop presets to see tilt lead separation on open and separation lead tilt on close.

````csharp
new ExplodedView
{
    ShowSlider = true,
    InitialStop = 0,
};
````

### Custom layers · Architecture stack

Supply your own ExplodedLayer strata to explain software runtimes, token systems, or hardware stacks.

````csharp
new ExplodedView
{
    Title = "Runtime architecture stack",
    Layers = architectureLayers,
};
````

### Reduced motion

Discretizes the pose: flat at the two end stops and fully separated at every layer stop with no intermediate motion.

````csharp
new ExplodedView
{
    MotionLevel = ArcMotionLevel.Reduced,
};
````

### Narrow container

Tall composition (rotateX 62°, rotateZ −20°, 150px gap) with stacked story stops below the stage.

````csharp
new ExplodedView
{
    CompactLayout = true,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ExplodedView.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
