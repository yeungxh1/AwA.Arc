# Geo map

> 2D Web Mercator map with pluggable tile providers, offline graticule fallback, marker clustering, polylines/polygons, GeoJSON parsing and toggleable layers.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.GeoMap`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/geo-map
- Canonical markdown: https://awaui.com/arc/components/geo-map.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 2D Web Mercator map with pluggable tile providers, offline graticule fallback, marker clustering, polylines/polygons, GeoJSON parsing and toggleable layers.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new GeoMap
{
    Layers = [new("hubs", "Hubs", true), new("routes", "Routes", true)],
    Markers = markers,
    Polylines = polylines,
    Center = new GeoCoordinate(36.0, -10.0),
    Zoom = 2.0,
    Height = 380f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Geographic map"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Center` | `GeoCoordinate` | `GeoCoordinate` | `set` | `configuration` | Controls the center setting. |
| `ClusterRadiusPx` | `double` | `42` | `set` | `configuration` | Controls the cluster radius px setting. |
| `EnableClustering` | `bool` | `true` | `set` | `configuration` | Enables the clustering behavior when true. |
| `GeoJson` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's geo json content. |
| `Height` | `double` | `—` | `set` | `configuration` | Viewport height in logical pixels. |
| `MaxZoom` | `double` | `18` | `set` | `configuration` | Controls the max zoom setting. |
| `MinZoom` | `double` | `1` | `set` | `configuration` | Controls the min zoom setting. |
| `TileProvider` | `IGeoTileProvider?` | `null` | `set` | `configuration` | Optional tile source; falls back to an offline graticule when null. |
| `Zoom` | `double` | `2` | `set` | `configuration` | Controls the zoom setting. |
| `Layers` | `IReadOnlyList<GeoLayer>?` | `null` | `set` | `data` | Toggleable overlay layer descriptors. |
| `Markers` | `IReadOnlyList<GeoMarker>?` | `null` | `set` | `data` | Collection or structured markers data consumed by the component. |
| `Polygons` | `IReadOnlyList<GeoPolygon>?` | `null` | `set` | `data` | Collection or structured polygons data consumed by the component. |
| `Polylines` | `IReadOnlyList<GeoPolyline>?` | `null` | `set` | `data` | Collection or structured polylines data consumed by the component. |
| `OnClusterClick` | `Action<GeoCluster>?` | `null` | `set` | `callback` | Invoked when the cluster click event occurs; inspect the delegate signature for its event payload. |
| `OnLayerToggle` | `Action<string, bool>?` | `null` | `set` | `callback` | Invoked when the layer toggle event occurs; inspect the delegate signature for its event payload. |
| `OnMapClick` | `Action<GeoCoordinate>?` | `null` | `set` | `callback` | Invoked when the map click event occurs; inspect the delegate signature for its event payload. |
| `OnMarkerClick` | `Action<GeoMarker>?` | `null` | `set` | `callback` | Invoked when the marker click event occurs; inspect the delegate signature for its event payload. |
| `OnMarkerHover` | `Action<GeoMarker>?` | `null` | `set` | `callback` | Invoked when the marker hover event occurs; inspect the delegate signature for its event payload. |
| `OnViewportChange` | `Action<GeoCoordinate, double>?` | `null` | `set` | `callback` | Invoked after viewport changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentCenter` | `GeoCoordinate` | `not extracted` | `get` | `read-only` | Read-only current center state exposed by the component. |
| `CurrentClusters` | `IReadOnlyList<GeoCluster>` | `not extracted` | `get` | `read-only` | Read-only current clusters state exposed by the component. |
| `CurrentZoom` | `double` | `not extracted` | `get` | `read-only` | Read-only current zoom state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GeoCluster` (record)

Single marker or distance-merged cluster produced by ClusterMarkers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Center` | `GeoCoordinate` | `` | Structured data supplied by the consuming application. |
| `ScreenPoint` | `Point` | `` | Structured data supplied by the consuming application. |
| `Members` | `IReadOnlyList<GeoMarker>` | `` | Collection data supplied by the consuming application. |
| `IsCluster` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |

### `GeoCoordinate` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Latitude` | `double` | `` | Numeric value supplied by the consuming application. |
| `Longitude` | `double` | `` | Numeric value supplied by the consuming application. |
| `ClampedLatitude` | `double` | `` | Numeric value supplied by the consuming application. |

### `GeoLayer` (record)

Toggleable named overlay layer in GeoMap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Visible` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Opacity` | `float` | `` | Numeric value supplied by the consuming application. |

### `GeoMarker` (record)

Point marker displayed on GeoMap (participates in distance clustering).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Position` | `GeoCoordinate` | `` | Structured data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `LayerId` | `string?` | `` | Text data supplied by the consuming application. |
| `Radius` | `float` | `` | Numeric value supplied by the consuming application. |
| `Metadata` | `object?` | `` | Structured data supplied by the consuming application. |

### `GeoPolygon` (record)

Polygon overlay (outer ring + optional inner hole rings) rendered on GeoMap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Rings` | `IReadOnlyList<IReadOnlyList<GeoCoordinate>>` | `` | Collection data supplied by the consuming application. |
| `FillColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `StrokeColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `StrokeWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `LayerId` | `string?` | `` | Text data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Metadata` | `object?` | `` | Structured data supplied by the consuming application. |

### `GeoPolyline` (record)

Polyline path overlay rendered on GeoMap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Points` | `IReadOnlyList<GeoCoordinate>` | `` | Collection data supplied by the consuming application. |
| `StrokeColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `StrokeWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `LayerId` | `string?` | `` | Text data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Metadata` | `object?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

2D Web Mercator map control featuring pluggable tile providers (IGeoTileProvider) with clean offline graticule fallback, pan/zoom/FitBounds, distance-based marker clustering, polylines, polygons, AOT-safe GeoJSON parsing, toggleable layers, and click/hover callbacks.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 2D Web Mercator map control featuring pluggable tile providers (IGeoTileProvider) with clean offline graticule fallback, pan/zoom/FitBounds, distance-based marker clustering, polylines, polygons, AOT-safe GeoJSON parsing, toggleable layers, and click/hover callbacks.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Offline-ready Web Mercator map

Renders a clean graticule fallback without network calls, with marker clustering, polylines, toggleable layers, pan/zoom, and AOT-safe GeoJSON parsing.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new GeoMap
{
    Layers = [new("hubs", "Hubs", true), new("routes", "Routes", true)],
    Markers = markers,
    Polylines = polylines,
    Center = new GeoCoordinate(36.0, -10.0),
    Zoom = 2.0,
    Height = 380f,
};
````

## Related

- [Gantt chart](https://awaui.com/arc/components/gantt-chart.md): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](https://awaui.com/arc/components/scheduler.md): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](https://awaui.com/arc/components/kanban-view.md): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](https://awaui.com/arc/components/pivot-grid.md): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](https://awaui.com/arc/components/dashboard-host.md): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

## Source and validation

- `src/AwA.Arc.Planning/GeoMap/GeoMap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
