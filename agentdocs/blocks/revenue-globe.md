# Revenue globe

> A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.RevenueGlobe`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/revenue-globe
- Canonical markdown: https://awaui.com/arc/blocks/revenue-globe.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.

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

new RevenueGlobe
{
    AutoDrift = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoDrift` | `bool` | `false` | `set` | `configuration` | Enables idle ±43° back-and-forth yaw drift (4°/s) and ambient payment arcs. |
| `AutoPlay` | `bool` | `false` | `set` | `configuration` | Starts 24-hour UTC replay automatically. |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `CurrencySymbol` | `string` | `"$"` | `set` | `configuration` | Text value controlling the component's currency symbol content. |
| `HeadquartersLat` | `double` | `39.74` | `set` | `configuration` | Controls the headquarters lat setting. |
| `HeadquartersLon` | `double` | `-104.99` | `set` | `configuration` | Controls the headquarters lon setting. |
| `HeadquartersName` | `string` | `"Denver"` | `set` | `configuration` | Text value controlling the component's headquarters name content. |
| `InitialHour` | `double` | `14.5` | `set` | `configuration` | Controls the initial hour setting. |
| `InitialSelectedCity` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's initial selected city content. |
| `InitialSelectedRegion` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's initial selected region content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"Global payment arcs settling into Denver HQ across 24 UTC hours."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Live revenue"` | `set` | `configuration` | Primary title displayed by the component. |
| `Cities` | `IReadOnlyList<RevenueCityFlow>` | `DefaultCities (41)` | `set` | `data` | Global cities with coordinates, region, and daily volume. |
| `OnReady` | `Action<RevenueGlobe>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCity` | `string?` | `not extracted` | `get` | `read-only` | Read-only active city state exposed by the component. |
| `ActiveHour` | `int` | `not extracted` | `get` | `read-only` | Read-only active hour state exposed by the component. |
| `ActiveRegion` | `string` | `not extracted` | `get` | `read-only` | Read-only active region state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |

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

### `RevenueCityFlow` (record)

One origin city streaming payments toward headquarters in RevenueGlobe.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `City` | `string` | `` | Text data supplied by the consuming application. |
| `Region` | `string` | `` | Text data supplied by the consuming application. |
| `LatDeg` | `double` | `` | Numeric value supplied by the consuming application. |
| `LonDeg` | `double` | `` | Numeric value supplied by the consuming application. |
| `DayUsd` | `double` | `` | Numeric value supplied by the consuming application. |
| `SharePct` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Live global revenue globe matching official `uiarc.dev/components/blocks/revenue-globe`: Natural Earth 1:110m Fibonacci-dotted orthographic globe with 4-tier lifted great-circle payment arcs, geodesic launch &amp; HQ arrival rings, great-circle Slerp flights on city/region selection, ±65° pitch rubber-banding returning to 22° home tilt, ×0.987 release inertia, optional idle drift, 24-hour UTC replay scrubber, region breakdown cards with forecast bars, and top cities list synced with globe rings.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Revenue globe

Natural Earth 1:110m Fibonacci-dotted orthographic globe with 40 global cities streaming lifted 4-tier great-circle payment arcs into Denver HQ, geodesic launch & arrival rings, back-and-forth idle drift, region forecast cards, and top cities synced with globe rings.

````csharp
using AwA.Arc.Blocks;

new RevenueGlobe
{
    AutoDrift = true,
};
````

### Playback & replay

24-hour UTC timeline replay running at 1500× speed with continuous payment arcs, arrival rings, and cumulative regional forecasts.

````csharp
new RevenueGlobe
{
    AutoPlay = true,
    InitialHour = 2.0,
};
````

### Selection & region focus

Selecting a region flies along a great circle to its revenue-weighted centroid, dims other regions, and labels the top three cities with haloed rings.

````csharp
new RevenueGlobe
{
    InitialSelectedRegion = "EMEA",
};
````

### Live feed

Push live orders directly into the globe via AddPayment(city, amount) to launch arcs and increment today's totals.

````csharp
globe.AddPayment("Tokyo", 480);
````

### Reduced motion

Under Reduced motion, drift and flying arcs give way to calm static still arcs.

````csharp
new RevenueGlobe
{
    MotionLevel = ArcMotionLevel.Reduced,
};
````

### Narrow container

Stacks the globe and regional breakdown vertically for narrow viewports.

````csharp
new RevenueGlobe
{
    CompactLayout = true,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/RevenueGlobe.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
