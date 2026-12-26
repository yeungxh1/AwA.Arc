# Layout morph

> One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.LayoutMorph`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/layout-morph
- Canonical markdown: https://awaui.com/arc/blocks/layout-morph.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need one set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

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

new LayoutMorph();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `Framed` | `bool` | `true` | `set` | `configuration` | Renders with or without the outer card border frame. |
| `InitialMode` | `string` | `"grid"` | `set` | `configuration` | "grid", "masonry", "list", "stack", "carousel", or "helix". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"The Harbor Lane spring edit: 14 desk pieces from 10 designers. Choose a view and every card glides to its new spot."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"One shelf, six ways to look"` | `set` | `configuration` | Primary title displayed by the component. |
| `Items` | `IReadOnlyList<MorphCardItem>` | `DefaultItems (24)` | `set` | `data` | Harbor Lane spring edit (14 desk pieces + 10 designers). |
| `OnReady` | `Action<LayoutMorph>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMode` | `string` | `not extracted` | `get` | `read-only` | Read-only active mode state exposed by the component. |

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

### `MorphCardItem` (record)

One curated card item rendered across all 6 spatial layouts in LayoutMorph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Metric` | `string` | `` | Text data supplied by the consuming application. |
| `Detail` | `string` | `` | Text data supplied by the consuming application. |
| `PaletteIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `AspectRatio` | `double` | `` | Numeric value supplied by the consuming application. |
| `VisualKind` | `string` | `` | Text data supplied by the consuming application. |
| `ActionText` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Multi-layout 3D spatial gallery matching official `uiarc.dev/components/blocks/layout-morph`: 24 cards flying on staggered 3D perspective springs (`MorphProgress k=100, c=20`, distance stagger 330ms, flight arc lift `0.1·D` + lateral tilt `6.2e-5 rad/px`) across Grid, Masonry, List, Fan (Stack), Carousel, and 3D Helix layouts using GPU perspective layers (PushPerspectiveLayer), drag-to-spin Carousel &amp; Helix with velocity-projected snap (`MorphSnap k=110, c=19.5`), hover lift/pull (`MorphLift k=500, c=49`), and smooth open-to-detail card morphing (`MorphOpen k=130, c=26`).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Multi-layout 3D spatial gallery matching official `uiarc.dev/components/blocks/layout-morph`: 24 cards flying on staggered 3D perspective springs (`MorphProgress k=100, c=20`, distance stagger 330ms, flight arc lift `0.1·D` + lateral tilt `6.2e-5 rad/px`) across Grid, Masonry, List, Fan (Stack), Carousel, and 3D Helix layouts using GPU perspective layers (PushPerspectiveLayer), drag-to-spin Carousel &amp; Helix with velocity-projected snap (`MorphSnap k=110, c=19.5`), hover lift/pull (`MorphLift k=500, c=49`), and smooth open-to-detail card morphing (`MorphOpen k=130, c=26`).

## Responsive and platform behavior

- Multi-layout 3D spatial gallery matching official `uiarc.dev/components/blocks/layout-morph`: 24 cards flying on staggered 3D perspective springs (`MorphProgress k=100, c=20`, distance stagger 330ms, flight arc lift `0.1·D` + lateral tilt `6.2e-5 rad/px`) across Grid, Masonry, List, Fan (Stack), Carousel, and 3D Helix layouts using GPU perspective layers (PushPerspectiveLayer), drag-to-spin Carousel &amp; Helix with velocity-projected snap (`MorphSnap k=110, c=19.5`), hover lift/pull (`MorphLift k=500, c=49`), and smooth open-to-detail card morphing (`MorphOpen k=130, c=26`).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Layout morph

The Harbor Lane spring edit (24 cards: 14 desk pieces and 10 designers) gliding on staggered 3D perspective springs with flight lift & banking tilt across Grid, Masonry, List, Stack, Carousel, and 3D Helix—complete with drag-to-spin physics and open-to-detail sheet morphing.

````csharp
using AwA.Arc.Blocks;

new LayoutMorph();
````

### Catalogue · Carousel

The 14 desk pieces starting in the 3D cylindrical Carousel view—drag or scroll to spin and snap with velocity.

````csharp
new LayoutMorph
{
    Items = pieces,
    InitialMode = "carousel",
};
````

### Team · Stack fan

The 10 designers fanned in a curved Stack deck—hover any card to pull it up and forward along its rotated axes.

````csharp
new LayoutMorph
{
    Items = designers,
    InitialMode = "stack",
};
````

### Helix & flat framing

Unframed (Framed = false) starting in the 3D vertical Helix spiral (10 cards per turn, −0.24 rad camera tilt).

````csharp
new LayoutMorph
{
    InitialMode = "helix",
    Framed = false,
};
````

### Narrow container

Adapts card counts, padding, and stacked detail sheet geometry below 720px / 520px.

````csharp
new LayoutMorph
{
    CompactLayout = true,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/LayoutMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
