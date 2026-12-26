# Activity terrain

> A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.ActivityTerrain`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/activity-terrain
- Canonical markdown: https://awaui.com/arc/blocks/activity-terrain.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.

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

new ActivityTerrain
{
    PlayIntro = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `InitialMetricId` | `string?` | `first metric` | `set` | `configuration` | Initial metric key selected on mount. |
| `InitialViewMode` | `string` | `"perspective"` | `set` | `configuration` | Starting camera mode: "perspective" or "top". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `PlayIntro` | `bool` | `false` | `set` | `configuration` | Plays the official 3D swoop-in & diagonal bar rise intro on mount. |
| `Subtitle` | `string` | `"Hourly visits, builds and incidents for Mar 2 to 8, 2026, server time."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Weekly rhythm"` | `set` | `configuration` | Primary title displayed by the component. |
| `Days` | `IReadOnlyList<ActivityDaySeries>?` | `null` | `set` | `data` | Optional single custom 7×24 dataset. |
| `Metrics` | `IReadOnlyList<ActivityTerrainMetric>` | `DefaultMetrics (3)` | `set` | `data` | Visits, Builds, and Incidents (7×24 weekly metrics with OKLab tone & HigherIsBetter). |
| `OnReady` | `Action<ActivityTerrain>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDayIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active day index state exposed by the component. |
| `ActiveHourIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active hour index state exposed by the component. |
| `ActiveMetricId` | `string` | `not extracted` | `get` | `read-only` | Read-only active metric id state exposed by the component. |
| `ActiveOrbitDeg` | `double` | `not extracted` | `get` | `read-only` | Read-only active orbit deg state exposed by the component. |
| `ActiveViewMode` | `string` | `not extracted` | `get` | `read-only` | Read-only active view mode state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ActivityDaySeries` (record)

One day of 24 hourly activity buckets rendered by ActivityTerrain.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Day` | `string` | `` | Text data supplied by the consuming application. |
| `Hours` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |

### `ActivityTerrainMetric` (record)

Metric dataset selectable inside ActivityTerrain.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Unit` | `string` | `` | Text data supplied by the consuming application. |
| `Days` | `IReadOnlyList<ActivityDaySeries>` | `` | Collection data supplied by the consuming application. |
| `Tone` | `ActivityTerrainTone` | `` | Structured data supplied by the consuming application. |
| `HigherIsBetter` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `PreviousValues` | `double[]?` | `` | Collection data supplied by the consuming application. |

### `ActivityTerrainTone` (enum)

Tone palette for an ActivityTerrainMetric.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` |  |
| `Neutral` | `` | `1` |  |
| `Success` | `` | `2` |  |
| `Warning` | `` | `3` |  |
| `Danger` | `` | `4` |  |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Interactive 7×24 hourly 3D activity terrain matching official `uiarc.dev/components/blocks/activity-terrain`: pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves, drag-to-orbit with inertia &amp; pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔ top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills, spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.

## Accessibility and interaction

- Interactive 7×24 hourly 3D activity terrain matching official `uiarc.dev/components/blocks/activity-terrain`: pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves, drag-to-orbit with inertia &amp; pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔ top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills, spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.

## Motion

- Interactive 7×24 hourly 3D activity terrain matching official `uiarc.dev/components/blocks/activity-terrain`: pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves, drag-to-orbit with inertia &amp; pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔ top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills, spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.

## Responsive and platform behavior

- A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- Interactive 7×24 hourly 3D activity terrain matching official `uiarc.dev/components/blocks/activity-terrain`: pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves, drag-to-orbit with inertia &amp; pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔ top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills, spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Activity terrain

A week of hourly visits, builds, and incidents in 3D pinhole perspective: drag to orbit with inertia, hover any hour for crosshair bands, X-ray outline, axis pills, and a 24-hour histogram card, click a bar to fly in, or press flat into a top-view heat map.

````csharp
using AwA.Arc.Blocks;

new ActivityTerrain
{
    PlayIntro = true,
};
````

### Heat map

Start directly in Top view to compare the full 7×24 week as a flat, high-contrast heat map; switch back to Perspective at any time.

````csharp
new ActivityTerrain
{
    InitialViewMode = "top",
};
````

### Incidents

Danger tone with HigherIsBetter = false so rising incident counts turn red in both the terrain scale and the week-over-week delta.

````csharp
new ActivityTerrain
{
    InitialMetricId = "incidents",
};
````

### Live data

Swap the 7×24 dataset on the fly and watch all 168 bars morph in a diagonal wave across height and OKLab color.

````csharp
terrain.Metrics = nextWeekMetrics;
terrain.RefreshData();
````

### Narrow container

Under 560px the toolbar stacks, the rest yaw shifts to 50°, and the summary blocks stack cleanly.

````csharp
new ActivityTerrain
{
    CompactLayout = true,
};
````

## Related

- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ActivityTerrain.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
