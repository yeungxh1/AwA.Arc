# Metrics dashboard

> A one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Dashboards`
- Class: `AwA.Arc.Blocks.MetricsDashboard`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Workspace`
- Gallery: https://awaui.com/arc/blocks/metrics-dashboard
- Canonical markdown: https://awaui.com/arc/screens/metrics-dashboard.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new MetricsDashboard();
var byName = BlockRegistry.Create("MetricsDashboard");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultMetric` | `string` | `"visitors"` | `set` | `configuration` | Text value controlling the component's default metric content. |
| `DefaultRange` | `string` | `"30d"` | `set` | `configuration` | Text value controlling the component's default range content. |
| `DefaultSite` | `string` | `"web"` | `set` | `configuration` | Text value controlling the component's default site content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Title` | `string` | `"Metrics dashboard"` | `set` | `configuration` | Primary title displayed by the component. |
| `OnReady` | `Action<MetricsDashboard>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMetricKey` | `string` | `not extracted` | `get` | `read-only` | Read-only active metric key state exposed by the component. |
| `ActiveNavId` | `string` | `not extracted` | `get` | `read-only` | Read-only active nav id state exposed by the component. |
| `ActivePage` | `string` | `not extracted` | `get` | `read-only` | Read-only active page state exposed by the component. |
| `ActiveRange` | `string` | `not extracted` | `get` | `read-only` | Read-only active range state exposed by the component. |
| `ActiveSiteId` | `string` | `not extracted` | `get` | `read-only` | Read-only active site id state exposed by the component. |
| `ComparePrevious` | `bool` | `not extracted` | `get` | `read-only` | Read-only compare previous state exposed by the component. |
| `CurrentSpan` | `MetricsDateSpan` | `not extracted` | `get` | `read-only` | Read-only current span state exposed by the component. |
| `ExcludeInternalTraffic` | `bool` | `not extracted` | `get` | `read-only` | Read-only exclude internal traffic state exposed by the component. |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `not extracted` | `get` | `read-only` | Read-only filters state exposed by the component. |
| `HoveredPointIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only hovered point index state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is zoomed state exposed by the component. |
| `LastExportedCsv` | `string` | `not extracted` | `get` | `read-only` | Read-only last exported csv state exposed by the component. |
| `PreviousSpan` | `MetricsDateSpan` | `not extracted` | `get` | `read-only` | Read-only previous span state exposed by the component. |
| `SavedViews` | `IReadOnlyList<MetricsSavedView>` | `not extracted` | `get` | `read-only` | Read-only saved views state exposed by the component. |
| `SelectedDetail` | `MetricsDetailSelection?` | `not extracted` | `get` | `read-only` | Read-only selected detail state exposed by the component. |
| `SeriesPointCount` | `int` | `not extracted` | `get` | `read-only` | Read-only series point count state exposed by the component. |
| `TableSearch` | `string` | `not extracted` | `get` | `read-only` | Read-only table search state exposed by the component. |
| `TableSortAscending` | `bool` | `not extracted` | `get` | `read-only` | Read-only table sort ascending state exposed by the component. |
| `TableSortKey` | `string` | `not extracted` | `get` | `read-only` | Read-only table sort key state exposed by the component. |
| `WeeklyEmailReport` | `bool` | `not extracted` | `get` | `read-only` | Read-only weekly email report state exposed by the component. |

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

### `MetricsDateSpan` (record)

Inclusive day-index span (0..199 where 199 is 2026-11-11).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `End` | `int` | `` | Numeric value supplied by the consuming application. |

### `MetricsDetailSelection` (record)

Selected row or goal open in the floating detail drawer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Dim` | `string?` | `` | Text data supplied by the consuming application. |
| `Id` | `string` | `` | Stable identifier for the model instance. |

### `MetricsFilter` (record)

Active dimension filter applied to MetricsDashboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dim` | `string` | `` | Text data supplied by the consuming application. |
| `Id` | `string` | `` | Stable identifier for the model instance. |

### `MetricsSavedView` (record)

Saved analytics view preset in the sidebar of MetricsDashboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Site` | `string` | `` | Text data supplied by the consuming application. |
| `Range` | `string` | `` | Text data supplied by the consuming application. |
| `Custom` | `MetricsDateSpan?` | `` | Structured data supplied by the consuming application. |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Full-page Web Analytics Metrics Dashboard screen (1:1 port of official `uiarc.dev/components/screens/metrics-dashboard`): Features Halden multi-site analytics (`halden.io`, `docs.halden.io`, `status.halden.io`), primary nav (`Overview`, `Pages`, `Sources`, `Locations`, `Devices`, `Goals`), saved views (`Launch week`, `Pricing page`, `Organic search`, `DACH visitors`) with save-view creation, realtime `Online now` 30-bar pulse card, date range dropdown &amp; CSV export, interactive filter chips &amp; searchable filter popover, a single retained 60fps DrawingSurface rendering the 5-KPI hero card, monotone cubic spline area chart with previous-period dashed overlay, hover crosshair + tooltip, drag-to-zoom brush selection, breakdown cards, sortable drilldown tables, and an isolated floating right detail drawer — all with 0 root VDOM rebuilds and 0 idle timers.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-page Web Analytics Metrics Dashboard screen (1:1 port of official `uiarc.dev/components/screens/metrics-dashboard`): Features Halden multi-site analytics (`halden.io`, `docs.halden.io`, `status.halden.io`), primary nav (`Overview`, `Pages`, `Sources`, `Locations`, `Devices`, `Goals`), saved views (`Launch week`, `Pricing page`, `Organic search`, `DACH visitors`) with save-view creation, realtime `Online now` 30-bar pulse card, date range dropdown &amp; CSV export, interactive filter chips &amp; searchable filter popover, a single retained 60fps DrawingSurface rendering the 5-KPI hero card, monotone cubic spline area chart with previous-period dashed overlay, hover crosshair + tooltip, drag-to-zoom brush selection, breakdown cards, sortable drilldown tables, and an isolated floating right detail drawer — all with 0 root VDOM rebuilds and 0 idle timers.

## Performance

- Full-page Web Analytics Metrics Dashboard screen (1:1 port of official `uiarc.dev/components/screens/metrics-dashboard`): Features Halden multi-site analytics (`halden.io`, `docs.halden.io`, `status.halden.io`), primary nav (`Overview`, `Pages`, `Sources`, `Locations`, `Devices`, `Goals`), saved views (`Launch week`, `Pricing page`, `Organic search`, `DACH visitors`) with save-view creation, realtime `Online now` 30-bar pulse card, date range dropdown &amp; CSV export, interactive filter chips &amp; searchable filter popover, a single retained 60fps DrawingSurface rendering the 5-KPI hero card, monotone cubic spline area chart with previous-period dashed overlay, hover crosshair + tooltip, drag-to-zoom brush selection, breakdown cards, sortable drilldown tables, and an isolated floating right detail drawer — all with 0 root VDOM rebuilds and 0 idle timers.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Metrics dashboard

A one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new MetricsDashboard();
var byName = BlockRegistry.Create("MetricsDashboard");
````

## Related

- [Market terminal](https://awaui.com/arc/screens/market-terminal.md): A trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MetricsDashboard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
