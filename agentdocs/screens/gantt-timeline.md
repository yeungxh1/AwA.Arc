# Gantt timeline

> A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Projects`
- Class: `AwA.Arc.Blocks.GanttTimeline`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Workspace`
- Gallery: https://awaui.com/arc/blocks/gantt-timeline
- Canonical markdown: https://awaui.com/arc/screens/gantt-timeline.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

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
var block = new GanttTimeline();
var byName = BlockRegistry.Create("GanttTimeline");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultGrouping` | `string` | `"phase"` | `set` | `configuration` | Initial row grouping (`"phase"`, `"team"`, or `"owner"`). |
| `DefaultZoom` | `string` | `"week"` | `set` | `configuration` | Initial zoom level (`"day"`, `"week"`, or `"month"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Atlas 4.0"` | `set` | `configuration` | Project title shown in header and summary panel. |
| `Today` | `DateTime` | `DateTime` | `set` | `configuration` | Reference "today" date in UTC (defaults to 2026-11-12 matching official dataset). |
| `Workspace` | `string` | `"Waypoint"` | `set` | `configuration` | Workspace label shown in the top breadcrumb. |
| `DefaultCollapsed` | `IReadOnlyList<string>` | `1 items` | `set` | `data` | Initial collapsed lane IDs (defaults to `["discovery"]`). |
| `Phases` | `IReadOnlyList<GanttPhase>` | `4 items` | `set` | `data` | Phases used when grouping rows by phase. |
| `Tasks` | `IReadOnlyList<GanttTaskItem>` | `18 items` | `set` | `data` | Initial task and milestone items. |
| `Teams` | `IReadOnlyList<GanttTeam>` | `4 items` | `set` | `data` | Teams with OKLCH color tones. |
| `Updates` | `IReadOnlyList<GanttActivityUpdate>` | `8 items` | `set` | `data` | Initial activity updates. |
| `OnReady` | `Action<GanttTimeline>?` | `null` | `set` | `callback` | Invoked once when mounted for programmatic control or test inspection. |
| `OnTasksChange` | `Action<IReadOnlyList<GanttTaskItem>>?` | `null` | `set` | `callback` | Invoked whenever the schedule is mutated. |
| `OnZoomChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked whenever the zoom level changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGrouping` | `string` | `not extracted` | `get` | `read-only` | Read-only active grouping state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `ActiveZoom` | `string` | `not extracted` | `get` | `read-only` | Read-only active zoom state exposed by the component. |
| `CollapsedLanes` | `IReadOnlySet<string>` | `not extracted` | `get` | `read-only` | Read-only collapsed lanes state exposed by the component. |
| `ConflictCount` | `int` | `not extracted` | `get` | `read-only` | Read-only conflict count state exposed by the component. |
| `CurrentTasks` | `IReadOnlyList<GanttTaskItem>` | `not extracted` | `get` | `read-only` | Read-only current tasks state exposed by the component. |
| `IsDetailsPanelOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is details panel open state exposed by the component. |
| `OverallCompletion` | `double` | `not extracted` | `get` | `read-only` | Read-only overall completion state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SelectedTaskId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected task id state exposed by the component. |
| `UndoCount` | `int` | `not extracted` | `get` | `read-only` | Read-only undo count state exposed by the component. |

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

### `BlockStatusTone` (enum)

Semantic tone for block badges, indicators, and status dots.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` |  |
| `Accent` | `` | `1` |  |
| `Success` | `` | `2` |  |
| `Warning` | `` | `3` |  |
| `Danger` | `` | `4` |  |

### `GanttActivityUpdate` (record)

Activity feed entry recorded for GanttTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Person` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `TaskId` | `string?` | `` | Text data supplied by the consuming application. |
| `At` | `string` | `` | Text data supplied by the consuming application. |

### `GanttPhase` (record)

Project phase descriptor used when grouping rows by phase in GanttTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |

### `GanttTaskItem` (record)

Scheduled task bar or milestone displayed inside GanttTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `PhaseId` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Project title shown in header and summary panel. |
| `Owner` | `string` | `` | Text data supplied by the consuming application. |
| `StartDay` | `int` | `` | Numeric value supplied by the consuming application. |
| `DurationDays` | `int` | `` | Numeric value supplied by the consuming application. |
| `Tone` | `BlockStatusTone` | `` | Structured data supplied by the consuming application. |
| `DependsOnId` | `string?` | `` | Text data supplied by the consuming application. |
| `Progress` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsMilestone` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `TeamId` | `string?` | `` | Text data supplied by the consuming application. |
| `DependsOn` | `IReadOnlyList<string>?` | `` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<GanttTaskLink>?` | `` | Collection data supplied by the consuming application. |

### `GanttTaskLink` (record)

External reference link attached to a task in GanttTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Url` | `string?` | `` | Text data supplied by the consuming application. |

### `GanttTeam` (record)

Team descriptor with semantic OKLCH tone (`orchid`, `sky`, `teal`, `amber`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Full-page interactive Gantt timeline screen (1:1 port of official `uiarc.dev/components/screens/gantt-timeline`): Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping, Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset, a single retained 60fps DrawingSurface with pinned task-name tree, two-tier time header, weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows, diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip, plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds and zero idle timers.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Full-page interactive Gantt timeline screen (1:1 port of official `uiarc.dev/components/screens/gantt-timeline`): Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping, Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset, a single retained 60fps DrawingSurface with pinned task-name tree, two-tier time header, weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows, diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip, plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds and zero idle timers.

## Responsive and platform behavior

- A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.
- Full-page interactive Gantt timeline screen (1:1 port of official `uiarc.dev/components/screens/gantt-timeline`): Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping, Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset, a single retained 60fps DrawingSurface with pinned task-name tree, two-tier time header, weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows, diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip, plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds and zero idle timers.

## Performance

- Full-page interactive Gantt timeline screen (1:1 port of official `uiarc.dev/components/screens/gantt-timeline`): Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping, Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset, a single retained 60fps DrawingSurface with pinned task-name tree, two-tier time header, weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows, diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip, plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds and zero idle timers.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Gantt timeline

A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new GanttTimeline();
var byName = BlockRegistry.Create("GanttTimeline");
````

## Related

- [Kanban board](https://awaui.com/arc/screens/kanban-board.md): A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- [Project board](https://awaui.com/arc/screens/project-board.md): A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/GanttTimeline.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
