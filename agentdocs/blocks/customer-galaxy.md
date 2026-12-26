# Customer galaxy

> Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.CustomerGalaxy`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/customer-galaxy
- Canonical markdown: https://awaui.com/arc/blocks/customer-galaxy.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.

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

new CustomerGalaxy
{
    AutoRotate = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoRotate` | `bool` | `false` | `set` | `configuration` | Enables gentle 0.028 rad/s rotation that pauses smoothly when hovering. |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `InitialFocusCluster` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's initial focus cluster content. |
| `InitialGroupMode` | `string` | `"all"` | `set` | `configuration` | "all", "plan", "region", "health", or "industry". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `SidePanel` | `bool` | `false` | `set` | `configuration` | Places totals and breakdown in a side column beside the stage. |
| `Subtitle` | `string` | `"2,400 accounts sized by monthly revenue and colored by health."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Customer galaxy"` | `set` | `configuration` | Primary title displayed by the component. |
| `Customers` | `IReadOnlyList<GalaxyCustomer>` | `DefaultCustomers (2,400)` | `set` | `data` | Seeded 2,400-account dataset (~$6M MRR). |
| `OnReady` | `Action<CustomerGalaxy>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGroupMode` | `string` | `not extracted` | `get` | `read-only` | Read-only active group mode state exposed by the component. |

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

### `GalaxyCustomer` (record)

One customer account plotted as a luminous star in CustomerGalaxy.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Tier` | `string` | `` | Text data supplied by the consuming application. |
| `HealthBand` | `string` | `` | Text data supplied by the consuming application. |
| `ArrUsd` | `double` | `` | Numeric value supplied by the consuming application. |
| `Seats` | `int` | `` | Numeric value supplied by the consuming application. |
| `AngleRad` | `double` | `` | Numeric value supplied by the consuming application. |
| `RadiusNorm` | `double` | `` | Numeric value supplied by the consuming application. |
| `Region` | `string` | `` | Text data supplied by the consuming application. |
| `Industry` | `string` | `` | Text data supplied by the consuming application. |
| `Owner` | `string` | `` | Text data supplied by the consuming application. |
| `Note` | `string` | `` | Text data supplied by the consuming application. |
| `MrrUsd` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

2,400-account interactive Customer Galaxy matching official `uiarc.dev/components/blocks/customer-galaxy`: tilted 2-armed spiral disc (0.677 squash, 0.028 rad/s slow rotation easing to 0 on hover) morphing on staggered wander + clockwise swirl springs (ω 8.3, ζ 0.85, swirl 0.35) into sunflower-packed Plan, Region, Health, and Industry clusters with ShowpieceCamera2D (1×–9× pointer-anchored zoom, pan with rubber-band, spring cluster fly-in, dimming, hovered dot 1.84× growth + 3px ring + detail card, and synced totals &amp; top accounts).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- 2,400-account interactive Customer Galaxy matching official `uiarc.dev/components/blocks/customer-galaxy`: tilted 2-armed spiral disc (0.677 squash, 0.028 rad/s slow rotation easing to 0 on hover) morphing on staggered wander + clockwise swirl springs (ω 8.3, ζ 0.85, swirl 0.35) into sunflower-packed Plan, Region, Health, and Industry clusters with ShowpieceCamera2D (1×–9× pointer-anchored zoom, pan with rubber-band, spring cluster fly-in, dimming, hovered dot 1.84× growth + 3px ring + detail card, and synced totals &amp; top accounts).

## Responsive and platform behavior

- 2,400-account interactive Customer Galaxy matching official `uiarc.dev/components/blocks/customer-galaxy`: tilted 2-armed spiral disc (0.677 squash, 0.028 rad/s slow rotation easing to 0 on hover) morphing on staggered wander + clockwise swirl springs (ω 8.3, ζ 0.85, swirl 0.35) into sunflower-packed Plan, Region, Health, and Industry clusters with ShowpieceCamera2D (1×–9× pointer-anchored zoom, pan with rubber-band, spring cluster fly-in, dimming, hovered dot 1.84× growth + 3px ring + detail card, and synced totals &amp; top accounts).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Customer galaxy

2,400 accounts (~$6M MRR) arranged in a tilted 2-armed spiral disc rotating at 0.028 rad/s (slowing on hover) that morphs on staggered wander + clockwise swirl springs into sunflower-packed Plan, Region, Health, and Industry clusters.

````csharp
using AwA.Arc.Blocks;

new CustomerGalaxy
{
    AutoRotate = true,
};
````

### Clusters

Grouped by Plan with non-overlapping sunflower discs and floating two-line cluster headers.

````csharp
new CustomerGalaxy
{
    InitialGroupMode = "plan",
};
````

### Focused cluster

Zoomed smoothly into a single cluster while siblings dim to 16% and totals update to match.

````csharp
new CustomerGalaxy
{
    InitialGroupMode = "region",
    InitialFocusCluster = "Meridian",
};
````

### Side panel

Places the totals, breakdown, and largest accounts beside the galaxy stage.

````csharp
new CustomerGalaxy
{
    SidePanel = true,
};
````

### Your data · Strategic accounts

Pass any custom GalaxyCustomer collection while keeping spiral packing, swirl morphing, and pan/zoom.

````csharp
new CustomerGalaxy
{
    Title = "Strategic renewals",
    Customers = strategicAccounts,
};
````

### Narrow container

Responsive single-column stacking below 620px.

````csharp
new CustomerGalaxy
{
    CompactLayout = true,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/CustomerGalaxy.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
