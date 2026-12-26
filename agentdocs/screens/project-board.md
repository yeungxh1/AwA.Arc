# Project board

> A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Projects`
- Class: `AwA.Arc.Blocks.ProjectBoard`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Workspace`
- Gallery: https://awaui.com/arc/blocks/project-board
- Canonical markdown: https://awaui.com/arc/screens/project-board.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.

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
var block = new ProjectBoard();
var byName = BlockRegistry.Create("ProjectBoard");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultProject` | `string` | `"checkout"` | `set` | `configuration` | Initial active project ID (defaults to `"checkout"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<ProjectBoard>?` | `null` | `set` | `callback` | Invoked once when mounted for programmatic control or test inspection. |
| `OnTaskMove` | `Action<string, string>?` | `null` | `set` | `callback` | Invoked when a task moves to a different workflow stage (`(taskId, newStage)`). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveProjectId` | `string` | `not extracted` | `get` | `read-only` | Read-only active project id state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `Activity` | `IReadOnlyList<ProjectBoardActivity>` | `not extracted` | `get` | `read-only` | Read-only activity state exposed by the component. |
| `ActivityFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only activity filter state exposed by the component. |
| `Milestones` | `IReadOnlyList<ProjectBoardMilestone>` | `not extracted` | `get` | `read-only` | Read-only milestones state exposed by the component. |
| `PersonFilterId` | `string?` | `not extracted` | `get` | `read-only` | Read-only person filter id state exposed by the component. |
| `Projects` | `IReadOnlyList<ProjectBoardProject>` | `not extracted` | `get` | `read-only` | Read-only projects state exposed by the component. |
| `SelectedMilestoneId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected milestone id state exposed by the component. |
| `SelectedTaskId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected task id state exposed by the component. |
| `TaskScope` | `string` | `not extracted` | `get` | `read-only` | Read-only task scope state exposed by the component. |
| `Tasks` | `IReadOnlyList<ProjectBoardTask>` | `not extracted` | `get` | `read-only` | Read-only tasks state exposed by the component. |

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

### `ProjectBoardActivity` (record)

Activity and comment event entry inside ProjectBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ProjectId` | `string` | `` | Text data supplied by the consuming application. |
| `ActorId` | `string` | `` | Text data supplied by the consuming application. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Verb` | `string` | `` | Text data supplied by the consuming application. |
| `TaskId` | `string?` | `` | Text data supplied by the consuming application. |
| `Target` | `string?` | `` | Text data supplied by the consuming application. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Tool` | `string?` | `` | Text data supplied by the consuming application. |
| `Body` | `string?` | `` | Text data supplied by the consuming application. |
| `Day` | `string` | `` | Text data supplied by the consuming application. |
| `Time` | `string` | `` | Text data supplied by the consuming application. |
| `ForMe` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Read` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ProjectBoardLink` (record)

External tool link (Figma, GitHub, Stripe) attached to a project in ProjectBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Tool` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Detail` | `string` | `` | Text data supplied by the consuming application. |
| `Url` | `string` | `` | Text data supplied by the consuming application. |

### `ProjectBoardMilestone` (record)

Project milestone displayed on the interactive milestone track in ProjectBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ProjectId` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Date` | `string` | `` | Text data supplied by the consuming application. |

### `ProjectBoardProject` (record)

Project descriptor inside ProjectBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |
| `LeadId` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `string` | `` | Text data supplied by the consuming application. |
| `StartDate` | `string` | `` | Text data supplied by the consuming application. |
| `EndDate` | `string` | `` | Text data supplied by the consuming application. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |
| `TeamIds` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<ProjectBoardLink>` | `` | Collection data supplied by the consuming application. |

### `ProjectBoardSubtask` (record)

Checklist subtask belonging to a ProjectBoardTask.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Done` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ProjectBoardTask` (record)

Work item displayed across Overview, Tasks, Activity, and the detail drawer in ProjectBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ProjectId` | `string` | `` | Text data supplied by the consuming application. |
| `MilestoneId` | `string?` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Stage` | `string` | `` | Text data supplied by the consuming application. |
| `AssigneeId` | `string` | `` | Text data supplied by the consuming application. |
| `DueDate` | `string` | `` | Text data supplied by the consuming application. |
| `Priority` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Subtasks` | `IReadOnlyList<ProjectBoardSubtask>?` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Full-page Project Overview workspace screen (1:1 port of official `uiarc.dev/components/screens/project-board`): Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), project status switcher, team avatar filter, a single retained 60fps DrawingSurface rendering animated stat cards with circular progress ring, interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory, and an isolated right task detail / team panel leaf.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Full-page Project Overview workspace screen (1:1 port of official `uiarc.dev/components/screens/project-board`): Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), project status switcher, team avatar filter, a single retained 60fps DrawingSurface rendering animated stat cards with circular progress ring, interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory, and an isolated right task detail / team panel leaf.

## Responsive and platform behavior

- Full-page Project Overview workspace screen (1:1 port of official `uiarc.dev/components/screens/project-board`): Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), project status switcher, team avatar filter, a single retained 60fps DrawingSurface rendering animated stat cards with circular progress ring, interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory, and an isolated right task detail / team panel leaf.

## Performance

- Full-page Project Overview workspace screen (1:1 port of official `uiarc.dev/components/screens/project-board`): Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), project status switcher, team avatar filter, a single retained 60fps DrawingSurface rendering animated stat cards with circular progress ring, interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory, and an isolated right task detail / team panel leaf.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Project board

A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new ProjectBoard();
var byName = BlockRegistry.Create("ProjectBoard");
````

## Related

- [Kanban board](https://awaui.com/arc/screens/kanban-board.md): A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- [Gantt timeline](https://awaui.com/arc/screens/gantt-timeline.md): A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/ProjectBoard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
