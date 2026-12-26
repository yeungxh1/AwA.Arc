# Scheduler

> Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.Scheduler`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/scheduler
- Canonical markdown: https://awaui.com/arc/components/scheduler.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.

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
new Scheduler
{
    Events = events,
    Resources = resources,
    Date = new DateOnly(2026, 11, 2),
    View = SchedulerView.Week,
    Height = 420f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Scheduler"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Date` | `DateOnly?` | `Today` | `set` | `configuration` | Anchor date for the active schedule view. |
| `EndHour` | `int` | `20` | `set` | `configuration` | Controls the end hour setting. |
| `Height` | `double` | `560` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents editing while preserving normal readability and selection behavior. |
| `StartHour` | `int` | `8` | `set` | `configuration` | Controls the start hour setting. |
| `View` | `SchedulerView` | `Week` | `set` | `configuration` | Day, WorkWeek, Week, Month, Agenda, or ResourceTimeline. |
| `WeekStart` | `DayOfWeek` | `DayOfWeek.Monday` | `set` | `configuration` | Selects the week start mode or option. |
| `Events` | `IReadOnlyList<SchedulerEvent>?` | `[]` | `set` | `data` | Calendar events with optional RFC 5545 RRULE recurrence. |
| `Resources` | `IReadOnlyList<SchedulerResource>?` | `[]` | `set` | `data` | Rooms or people with capacity for conflict detection. |
| `OnConflictsChange` | `Action<IReadOnlyList<SchedulerConflict>>?` | `null` | `set` | `callback` | Invoked after conflicts changes; inspect the delegate signature for the updated value or event payload. |
| `OnDateChange` | `Action<DateOnly>?` | `null` | `set` | `callback` | Invoked after date changes; inspect the delegate signature for the updated value or event payload. |
| `OnEventChange` | `Action<SchedulerEventChangeEvent>?` | `null` | `set` | `callback` | Raised on drag move, resize, or series/single recurring edits. |
| `OnEventSelect` | `Action<SchedulerEventOccurrence>?` | `null` | `set` | `callback` | Invoked when the event select event occurs; inspect the delegate signature for its event payload. |
| `OnViewChange` | `Action<SchedulerView>?` | `null` | `set` | `callback` | Invoked after view changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDate` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only active date state exposed by the component. |
| `ActiveView` | `SchedulerView` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SchedulerConflict` (record)

Detected overlap conflict between two concurrent occurrences.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OccurrenceAId` | `string` | `` | Text data supplied by the consuming application. |
| `OccurrenceBId` | `string` | `` | Text data supplied by the consuming application. |
| `ResourceId` | `string?` | `` | Text data supplied by the consuming application. |
| `OverlapStart` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `OverlapEnd` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |

### `SchedulerEditScope` (enum)

Scope chosen when editing or deleting a recurring event occurrence.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Single` | `` | `0` |  |
| `Series` | `` | `1` |  |

### `SchedulerEvent` (record)

Unified event model consumed across all Scheduler views.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Start` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `IsAllDay` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ResourceId` | `string?` | `` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Location` | `string?` | `` | Text data supplied by the consuming application. |
| `Recurrence` | `SchedulerRecurrenceRule?` | `` | Structured data supplied by the consuming application. |
| `SeriesId` | `string?` | `` | Text data supplied by the consuming application. |
| `OriginalStart` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |
| `ReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Metadata` | `object?` | `` | Structured data supplied by the consuming application. |

### `SchedulerEventChangeEvent` (record)

Payload emitted when an event is moved or resized (including cross-resource drag and single vs series edit).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `` | Structured data supplied by the consuming application. |
| `Occurrence` | `SchedulerEventOccurrence` | `` | Structured data supplied by the consuming application. |
| `NewStart` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `NewEnd` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `NewResourceId` | `string?` | `` | Text data supplied by the consuming application. |
| `Scope` | `SchedulerEditScope` | `` | Structured data supplied by the consuming application. |
| `ChangeKind` | `string` | `` | Text data supplied by the consuming application. |

### `SchedulerEventOccurrence` (record)

Concrete expanded occurrence rendered inside a date range.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `` | Structured data supplied by the consuming application. |
| `OccurrenceId` | `string` | `` | Text data supplied by the consuming application. |
| `Start` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `IsRecurring` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OriginalOccurrenceStart` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `HasConflict` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ConflictCount` | `int` | `` | Numeric value supplied by the consuming application. |

### `SchedulerRecurrenceFrequency` (enum)

Recurrence frequency matching RFC 5545 RRULE semantics.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Daily` | `` | `0` |  |
| `Weekly` | `` | `1` |  |
| `Monthly` | `` | `2` |  |
| `Yearly` | `` | `3` |  |

### `SchedulerRecurrenceRule` (record)

RFC 5545 RRULE-style recurrence descriptor supporting frequency, interval, count/until, weekday masks (ByDay), day-of-month (ByMonthDay), and excluded dates (Exceptions).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Frequency` | `SchedulerRecurrenceFrequency` | `` | Structured data supplied by the consuming application. |
| `Interval` | `int` | `` | Numeric value supplied by the consuming application. |
| `Count` | `int?` | `` | Structured data supplied by the consuming application. |
| `Until` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |
| `ByDay` | `IReadOnlyList<DayOfWeek>?` | `` | Collection data supplied by the consuming application. |
| `ByMonthDay` | `int?` | `` | Structured data supplied by the consuming application. |
| `Exceptions` | `IReadOnlyList<DateOnly>?` | `` | Collection data supplied by the consuming application. |

### `SchedulerResource` (record)

Room, person, or asset lane displayed in ResourceTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Group` | `string?` | `` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Capacity` | `int` | `` | Numeric value supplied by the consuming application. |

### `SchedulerView` (enum)

Display mode supported by Scheduler.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Day` | `` | `0` |  |
| `WorkWeek` | `` | `1` |  |
| `Week` | `` | `2` |  |
| `Month` | `` | `3` |  |
| `Agenda` | `` | `4` |  |
| `ResourceTimeline` | `` | `5` |  |

## Implementation notes

Unified, controlled scheduling control supporting `Day`, `WorkWeek`, `Week`, `Month`, `Agenda`, and `ResourceTimeline` views (with cross-resource drag), drag move and edge-resize (including on Month view), RFC 5545 RRULE recurrence expansion, single-vs-series edit callbacks, overlap clustering layout, and real-time conflict detection badges.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Unified, controlled scheduling control supporting `Day`, `WorkWeek`, `Week`, `Month`, `Agenda`, and `ResourceTimeline` views (with cross-resource drag), drag move and edge-resize (including on Month view), RFC 5545 RRULE recurrence expansion, single-vs-series edit callbacks, overlap clustering layout, and real-time conflict detection badges.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Six-view resource scheduler

Switch across Day, WorkWeek, Week, Month, Agenda, and ResourceTimeline with RRULE recurrence expansion, overlap clustering, and conflict badges.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new Scheduler
{
    Events = events,
    Resources = resources,
    Date = new DateOnly(2026, 11, 2),
    View = SchedulerView.Week,
    Height = 420f,
};
````

## Related

- [Gantt chart](https://awaui.com/arc/components/gantt-chart.md): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Kanban view](https://awaui.com/arc/components/kanban-view.md): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](https://awaui.com/arc/components/pivot-grid.md): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](https://awaui.com/arc/components/dashboard-host.md): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](https://awaui.com/arc/components/org-chart.md): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source and validation

- `src/AwA.Arc.Planning/Scheduler/Scheduler.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
