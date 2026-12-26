# Kanban view

> Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.KanbanView`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/kanban-view
- Canonical markdown: https://awaui.com/arc/components/kanban-view.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.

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
new KanbanView
{
    Columns =
    [
        new("todo", "To Do"),
        new("doing", "In Progress", WipLimit: 2, WipMode: KanbanWipMode.Hard),
        new("review", "Review", WipLimit: 1, WipMode: KanbanWipMode.Soft),
    ],
    Cards = cards,
    OnCardMove = e => PersistMove(e),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Kanban board"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents editing while preserving normal readability and selection behavior. |
| `SelectedCardId` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's selected card id content. |
| `Cards` | `IReadOnlyList<KanbanCard>?` | `null` | `set` | `data` | Ordered cards placed by column and swimlane. |
| `Columns` | `IReadOnlyList<KanbanColumnDef>?` | `null` | `set` | `data` | Column definitions with optional soft/hard WIP limits. |
| `Swimlanes` | `IReadOnlyList<KanbanSwimlaneDef>?` | `null` | `set` | `data` | Optional horizontal swimlane partitions. |
| `OnCardMove` | `Action<KanbanCardMoveEvent>?` | `null` | `set` | `callback` | Invoked when the card move event occurs; inspect the delegate signature for its event payload. |
| `OnCardSelect` | `Action<KanbanCard>?` | `null` | `set` | `callback` | Invoked when the card select event occurs; inspect the delegate signature for its event payload. |
| `OnLayoutChange` | `Action<KanbanBoardLayoutSnapshot>?` | `null` | `set` | `callback` | Invoked after layout changes; inspect the delegate signature for the updated value or event payload. |
| `OnWipLimitExceeded` | `Action<KanbanWipViolationEvent>?` | `null` | `set` | `callback` | Invoked when the wip limit exceeded event occurs; inspect the delegate signature for its event payload. |
| `RenderCard` | `Func<KanbanCardContext, Node>?` | `null` | `set` | `callback` | Optional custom card template. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BlockedColumnId` | `string?` | `not extracted` | `get` | `read-only` | Read-only blocked column id state exposed by the component. |
| `CurrentCards` | `IReadOnlyList<KanbanCard>` | `not extracted` | `get` | `read-only` | Read-only current cards state exposed by the component. |
| `FocusedCardId` | `string?` | `not extracted` | `get` | `read-only` | Read-only focused card id state exposed by the component. |
| `GrabbedCardId` | `string?` | `not extracted` | `get` | `read-only` | Read-only grabbed card id state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `KanbanBoardLayoutSnapshot` (record)

AOT-serializable snapshot of a KanbanView column order and collapsed states.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `Columns` | `List<KanbanColumnLayoutSnapshot>` | `` | Collection data supplied by the consuming application. |
| `CollapsedSwimlanes` | `List<string>?` | `` | Collection data supplied by the consuming application. |

### `KanbanCard` (record)

Generic card model accepted by KanbanView carrying an arbitrary typed payload.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ColumnId` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `SwimlaneId` | `string?` | `` | Text data supplied by the consuming application. |
| `Subtitle` | `string?` | `` | Text data supplied by the consuming application. |
| `Tags` | `IReadOnlyList<string>?` | `` | Collection data supplied by the consuming application. |
| `AccentColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Order` | `int` | `` | Numeric value supplied by the consuming application. |
| `Payload` | `object?` | `` | Structured data supplied by the consuming application. |

### `KanbanCardContext` (record)

Context passed to RenderCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Card` | `KanbanCard` | `` | Structured data supplied by the consuming application. |
| `Column` | `KanbanColumnDef` | `` | Structured data supplied by the consuming application. |
| `SwimlaneId` | `string?` | `` | Text data supplied by the consuming application. |
| `IndexInCell` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsSelected` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsGrabbed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsDragging` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanCardMoveEvent` (record)

Event payload emitted on card move/reorder (including blocked Hard WIP attempts).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CardId` | `string` | `` | Text data supplied by the consuming application. |
| `FromColumnId` | `string` | `` | Text data supplied by the consuming application. |
| `ToColumnId` | `string` | `` | Text data supplied by the consuming application. |
| `FromSwimlaneId` | `string?` | `` | Text data supplied by the consuming application. |
| `ToSwimlaneId` | `string?` | `` | Text data supplied by the consuming application. |
| `FromIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `ToIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `BlockedByWipLimit` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanColumnDef` (record)

Column definition for KanbanView.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `WipLimit` | `int?` | `` | Structured data supplied by the consuming application. |
| `WipMode` | `KanbanWipMode` | `` | Structured data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Collapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanColumnLayoutSnapshot` (record)

AOT-serializable order and collapse state for a single Kanban column.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `` | Text data supplied by the consuming application. |
| `Collapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CardOrderBySwimlane` | `Dictionary<string, List<string>>` | `` | Collection data supplied by the consuming application. |

### `KanbanSwimlaneDef` (record)

Horizontal swimlane definition for KanbanView.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Collapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanWipMode` (enum)

Enforcement policy when a Kanban column reaches or exceeds its WipLimit.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Soft` | `` | `1` |  |
| `Hard` | `` | `2` |  |

### `KanbanWipViolationEvent` (record)

Event payload emitted when a move hits or exceeds a Soft or Hard WIP limit.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `` | Text data supplied by the consuming application. |
| `CurrentCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Limit` | `int` | `` | Numeric value supplied by the consuming application. |
| `Mode` | `KanbanWipMode` | `` | Structured data supplied by the consuming application. |
| `CardId` | `string` | `` | Text data supplied by the consuming application. |
| `WasBlocked` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Controlled multi-column Kanban board supporting custom RenderCard templates, swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits, direct keyboard move/reorder (`Space` pick/drop and `Alt+Arrow`), and AOT-safe JSON order/layout persistence.

## Accessibility and interaction

- Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- Controlled multi-column Kanban board supporting custom RenderCard templates, swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits, direct keyboard move/reorder (`Space` pick/drop and `Alt+Arrow`), and AOT-safe JSON order/layout persistence.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- Controlled multi-column Kanban board supporting custom RenderCard templates, swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits, direct keyboard move/reorder (`Space` pick/drop and `Alt+Arrow`), and AOT-safe JSON order/layout persistence.

## Performance

- Controlled multi-column Kanban board supporting custom RenderCard templates, swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits, direct keyboard move/reorder (`Space` pick/drop and `Alt+Arrow`), and AOT-safe JSON order/layout persistence.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Kanban board with WIP limits

Drag or keyboard-reorder cards (Alt+Arrows / Space+Arrows) across columns with soft warning and hard blocking WIP limits.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new KanbanView
{
    Columns =
    [
        new("todo", "To Do"),
        new("doing", "In Progress", WipLimit: 2, WipMode: KanbanWipMode.Hard),
        new("review", "Review", WipLimit: 1, WipMode: KanbanWipMode.Soft),
    ],
    Cards = cards,
    OnCardMove = e => PersistMove(e),
};
````

## Related

- [Gantt chart](https://awaui.com/arc/components/gantt-chart.md): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](https://awaui.com/arc/components/scheduler.md): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Pivot grid](https://awaui.com/arc/components/pivot-grid.md): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](https://awaui.com/arc/components/dashboard-host.md): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](https://awaui.com/arc/components/org-chart.md): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source and validation

- `src/AwA.Arc.Planning/Kanban/KanbanView.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
