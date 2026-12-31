# Gantt chart

> Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.GanttChart`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/gantt-chart
- Canonical markdown: https://awaui.com/arc/components/gantt-chart.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.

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
new GanttChart
{
    Tasks = tasks,
    Dependencies = dependencies,
    Height = 360f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Gantt chart"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Calendar` | `GanttWorkingCalendar?` | `Default` | `set` | `configuration` | Working days and holiday calendar. |
| `Height` | `double` | `—` | `set` | `configuration` | Viewport height in logical pixels. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents editing while preserving normal readability and selection behavior. |
| `RowHeight` | `double` | `34` | `set` | `configuration` | Controls the row height setting. |
| `SelectedTaskId` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's selected task id content. |
| `ShowBaseline` | `bool` | `true` | `set` | `configuration` | Controls whether the baseline is visible. |
| `ShowCriticalPath` | `bool` | `true` | `set` | `configuration` | Controls whether the critical path is visible. |
| `ShowProgressHandles` | `bool` | `true` | `set` | `configuration` | Controls whether the progress handles is visible. |
| `ShowTodayLine` | `bool` | `true` | `set` | `configuration` | Controls whether the today line is visible. |
| `Today` | `DateTimeOffset?` | `null` | `set` | `configuration` | Controls the today setting. |
| `TreeColumnWidth` | `double` | `248` | `set` | `configuration` | Controls the tree column width setting. |
| `Zoom` | `GanttZoomLevel` | `GanttZoomLevel.Week` | `set` | `configuration` | Selects the zoom mode or option. |
| `Dependencies` | `IReadOnlyList<GanttDependency>?` | `[]` | `set` | `data` | Task-to-task links used for critical path calculation. |
| `Tasks` | `IReadOnlyList<GanttTask>?` | `[]` | `set` | `data` | WBS tasks with summary rollups, progress, and baseline dates. |
| `OnDependencyCreate` | `Action<GanttDependencyCreateEvent>?` | `null` | `set` | `callback` | Invoked when the dependency create event occurs; inspect the delegate signature for its event payload. |
| `OnTaskChange` | `Action<GanttTaskChangeEvent>?` | `null` | `set` | `callback` | Invoked after task changes; inspect the delegate signature for the updated value or event payload. |
| `OnTaskSelect` | `Action<GanttTask>?` | `null` | `set` | `callback` | Invoked when the task select event occurs; inspect the delegate signature for its event payload. |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | `set` | `callback` | Invoked when the toggle collapse event occurs; inspect the delegate signature for its event payload. |
| `OnZoomChange` | `Action<GanttZoomLevel>?` | `null` | `set` | `callback` | Invoked after zoom changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveZoom` | `GanttZoomLevel` | `not extracted` | `get` | `read-only` | Read-only active zoom state exposed by the component. |
| `ScrollX` | `double` | `not extracted` | `get` | `read-only` | Read-only scroll x state exposed by the component. |
| `ScrollY` | `double` | `not extracted` | `get` | `read-only` | Read-only scroll y state exposed by the component. |
| `VisibleRows` | `IReadOnlyList<GanttRow>` | `not extracted` | `get` | `read-only` | Read-only visible rows state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GanttDependency` (record)

Directed scheduling dependency linking two tasks in GanttChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `FromTaskId` | `string` | `` | Text data supplied by the consuming application. |
| `ToTaskId` | `string` | `` | Text data supplied by the consuming application. |
| `Type` | `GanttDependencyType` | `` | Structured data supplied by the consuming application. |
| `Lag` | `TimeSpan` | `` | Structured data supplied by the consuming application. |

### `GanttDependencyCreateEvent` (record)

Event payload emitted when the user creates a dependency by dragging between task ports.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FromTaskId` | `string` | `` | Text data supplied by the consuming application. |
| `ToTaskId` | `string` | `` | Text data supplied by the consuming application. |
| `Type` | `GanttDependencyType` | `` | Structured data supplied by the consuming application. |

### `GanttDependencyType` (enum)

Dependency relationship type used by Critical Path calculation in GanttChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FinishToStart` | `` | `0` |  |
| `StartToStart` | `` | `1` |  |
| `FinishToFinish` | `` | `2` |  |
| `StartToFinish` | `` | `3` |  |

### `GanttRow` (record)

Flattened visible row produced by WBS tree traversal.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `` | Structured data supplied by the consuming application. |
| `Depth` | `int` | `` | Numeric value supplied by the consuming application. |
| `WbsCode` | `string` | `` | Text data supplied by the consuming application. |
| `HasChildren` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsCollapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `EffectiveStart` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `EffectiveEnd` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `EffectiveProgress` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsCritical` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `TotalFloat` | `TimeSpan` | `` | Structured data supplied by the consuming application. |

### `GanttTask` (record)

Immutable task or milestone descriptor accepted by GanttChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Start` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `Progress` | `double` | `` | Numeric value supplied by the consuming application. |
| `ParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `IsMilestone` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSummary` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `BaselineStart` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |
| `BaselineEnd` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |
| `Assignee` | `string?` | `` | Text data supplied by the consuming application. |
| `WbsCode` | `string?` | `` | Text data supplied by the consuming application. |
| `Collapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Metadata` | `object?` | `` | Structured data supplied by the consuming application. |
| `Duration` | `TimeSpan` | `` | Structured data supplied by the consuming application. |

### `GanttTaskChangeEvent` (record)

Event payload emitted when a task is moved, resized, or has progress edited.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `` | Structured data supplied by the consuming application. |
| `PreviousStart` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `PreviousEnd` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `PreviousProgress` | `double` | `` | Numeric value supplied by the consuming application. |
| `ChangeKind` | `string` | `` | Text data supplied by the consuming application. |

### `GanttWorkingCalendar` (record)

Configurable working calendar defining working weekdays, holiday dates, working hours, and whether non-working days are skipped when measuring or snapping task durations.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `WorkingDays` | `IReadOnlySet<DayOfWeek>` | `` | Collection data supplied by the consuming application. |
| `Holidays` | `IReadOnlySet<DateOnly>` | `` | Collection data supplied by the consuming application. |
| `WorkStartHour` | `int` | `` | Inclusive start of the daily shift, clamped to 0–23. |
| `WorkEndHour` | `int` | `` | Exclusive end of the shift, clamped to at least one hour after opening and at most 24. |
| `SkipNonWorkingDays` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `GanttZoomLevel` (enum)

Zoom granularity for GanttChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Hour` | `` | `0` |  |
| `Day` | `` | `1` |  |
| `Week` | `` | `2` |  |
| `Month` | `` | `3` |  |
| `Quarter` | `` | `4` |  |

## Implementation notes

Reusable, controlled, virtualized Gantt chart control supporting multi-level WBS hierarchies, zoom levels (`Hour`/`Day`/`Week`/`Month`/`Quarter`), drag move/resize/progress, milestones, drag-to-create dependencies with critical path calculation, baseline bars comparison, today line, custom working calendars/holidays, and true row &amp; column viewport virtualization.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- Reusable, controlled, virtualized Gantt chart control supporting multi-level WBS hierarchies, zoom levels (`Hour`/`Day`/`Week`/`Month`/`Quarter`), drag move/resize/progress, milestones, drag-to-create dependencies with critical path calculation, baseline bars comparison, today line, custom working calendars/holidays, and true row &amp; column viewport virtualization.

## Performance

- Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- Reusable, controlled, virtualized Gantt chart control supporting multi-level WBS hierarchies, zoom levels (`Hour`/`Day`/`Week`/`Month`/`Quarter`), drag move/resize/progress, milestones, drag-to-create dependencies with critical path calculation, baseline bars comparison, today line, custom working calendars/holidays, and true row &amp; column viewport virtualization.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Virtualized WBS Gantt chart

Multi-level WBS summary rollups, Hour/Day/Week/Month/Quarter zoom scales, drag move/resize/progress, dependency links, and critical path highlighting.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new GanttChart
{
    Tasks = tasks,
    Dependencies = dependencies,
    Height = 360f,
};
````

## Related

- [Scheduler](https://awaui.com/arc/components/scheduler.md): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](https://awaui.com/arc/components/kanban-view.md): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](https://awaui.com/arc/components/pivot-grid.md): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](https://awaui.com/arc/components/dashboard-host.md): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](https://awaui.com/arc/components/org-chart.md): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source and validation

- `src/AwA.Arc.Planning/Gantt/GanttChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
