# Dashboard host

> Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.DashboardHost`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/dashboard-host
- Canonical markdown: https://awaui.com/arc/components/dashboard-host.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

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
var bus = new DashboardFilterBus();
new DashboardHost
{
    Widgets = widgets,
    FilterBus = bus,
    Columns = 12,
    RowHeight = 96.0,
    OnLayoutChange = snapshot => PersistJson(snapshot),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Dashboard"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Columns` | `int` | `12` | `set` | `configuration` | Controls the columns setting. |
| `FilterBus` | `DashboardFilterBus?` | `Internal` | `set` | `configuration` | Shared cross-widget filter bus. |
| `Gap` | `double` | `12` | `set` | `configuration` | Controls the gap setting. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Locks widget positions and sizes. |
| `RowHeight` | `double` | `96` | `set` | `configuration` | Controls the row height setting. |
| `Widgets` | `IReadOnlyList<DashboardWidget>?` | `null` | `set` | `data` | Catalog of draggable/resizable dashboard widgets. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | `set` | `callback` | Invoked when the clock event occurs; inspect the delegate signature for its event payload. |
| `OnGlobalFilterChange` | `Action<string, object>?` | `null` | `set` | `callback` | Invoked after global filter changes; inspect the delegate signature for the updated value or event payload. |
| `OnLayoutChange` | `Action<DashboardLayoutSnapshot>?` | `null` | `set` | `callback` | Invoked after layout changes; inspect the delegate signature for the updated value or event payload. |
| `OnWidgetError` | `Action<DashboardWidgetErrorEvent>?` | `null` | `set` | `callback` | Invoked when the widget error event occurs; inspect the delegate signature for its event payload. |
| `OnWidgetRefresh` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the widget refresh event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveFilterBus` | `DashboardFilterBus` | `not extracted` | `get` | `read-only` | Read-only active filter bus state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DashboardFilterBus` (class)

Observable global filter state bus shared across all widgets hosted inside DashboardHost.

### `DashboardLayoutSnapshot` (record)

AOT-serializable snapshot of DashboardHost widget placements.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `Columns` | `int` | `` | Numeric value supplied by the consuming application. |
| `Widgets` | `List<DashboardWidgetPlacementSnapshot>` | `` | Collection data supplied by the consuming application. |

### `DashboardWidget` (record)

Arbitrary reusable widget descriptor hosted by DashboardHost.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Render` | `Func<DashboardWidgetContext, Node>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Col` | `int` | `` | Numeric value supplied by the consuming application. |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColSpan` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowSpan` | `int` | `` | Numeric value supplied by the consuming application. |
| `MinColSpan` | `int` | `` | Numeric value supplied by the consuming application. |
| `MinRowSpan` | `int` | `` | Numeric value supplied by the consuming application. |
| `RefreshInterval` | `TimeSpan?` | `` | Structured data supplied by the consuming application. |
| `StaleAfter` | `TimeSpan?` | `` | Structured data supplied by the consuming application. |
| `RefreshAsync` | `Func<DashboardWidgetContext, CancellationToken, Task>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Draggable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Resizable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Closable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Category` | `string?` | `` | Text data supplied by the consuming application. |

### `DashboardWidgetContext` (class)

Context passed to a widget's Render and RefreshAsync delegates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `` | Text data supplied by the consuming application. |
| `GlobalFilters` | `IReadOnlyDictionary<string, object>` | `` | Collection data supplied by the consuming application. |
| `LastRefreshedAt` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |
| `IsStale` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `RefreshCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `AttemptNumber` | `int` | `` | Numeric value supplied by the consuming application. |

### `DashboardWidgetErrorEvent` (record)

Notification payload when a widget hits an isolated render or refresh error.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `` | Text data supplied by the consuming application. |
| `Exception` | `Exception` | `` | Structured data supplied by the consuming application. |
| `Phase` | `string` | `` | Text data supplied by the consuming application. |

### `DashboardWidgetPlacementSnapshot` (record)

AOT-serializable placement for a single dashboard widget.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Col` | `int` | `` | Numeric value supplied by the consuming application. |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColSpan` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowSpan` | `int` | `` | Numeric value supplied by the consuming application. |
| `Hidden` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Reusable draggable/resizable dashboard host providing an arbitrary widget catalog, global filter state bus (DashboardFilterBus), per-widget refresh/polling/stale indicators, per-widget error boundary isolation with Retry, and AOT-safe JSON layout save/restore.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- Reusable draggable/resizable dashboard host providing an arbitrary widget catalog, global filter state bus (DashboardFilterBus), per-widget refresh/polling/stale indicators, per-widget error boundary isolation with Retry, and AOT-safe JSON layout save/restore.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Filter-linked dashboard canvas

Draggable/resizable widget grid with a shared DashboardFilterBus, stale tracking, per-widget error boundary isolation, and AOT-safe JSON layout persistence.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
var bus = new DashboardFilterBus();
new DashboardHost
{
    Widgets = widgets,
    FilterBus = bus,
    Columns = 12,
    RowHeight = 96.0,
    OnLayoutChange = snapshot => PersistJson(snapshot),
};
````

## Related

- [Gantt chart](https://awaui.com/arc/components/gantt-chart.md): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](https://awaui.com/arc/components/scheduler.md): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](https://awaui.com/arc/components/kanban-view.md): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](https://awaui.com/arc/components/pivot-grid.md): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Org chart](https://awaui.com/arc/components/org-chart.md): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source and validation

- `src/AwA.Arc.Planning/Dashboard/DashboardHost.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
