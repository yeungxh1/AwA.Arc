# Kanban board

> A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Projects`
- Class: `AwA.Arc.Blocks.KanbanBoard`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Workspace`
- Gallery: https://awaui.com/arc/blocks/kanban-board
- Canonical markdown: https://awaui.com/arc/screens/kanban-board.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.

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
var block = new KanbanBoard();
var byName = BlockRegistry.Create("KanbanBoard");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentUserId` | `string` | `"emma"` | `set` | `configuration` | Current signed-in user ID (used by "My issues" and activity log). |
| `Cycle` | `KanbanCycle` | `KanbanCycle` | `set` | `configuration` | Active sprint/cycle descriptor shown in the sidebar Cycle Progress card. |
| `DefaultView` | `string` | `"p-checkout"` | `set` | `configuration` | Initial sidebar view ID (`"p-checkout"`, `"all"`, `"my"`, `"high"`, `"cycle"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Larkspur"` | `set` | `configuration` | Workspace title displayed in the sidebar and breadcrumb root. |
| `Columns` | `IReadOnlyList<KanbanColumn>` | `4 items` | `set` | `data` | Columns rendered left-to-right on the Kanban board. |
| `InitialCards` | `IReadOnlyList<KanbanCardItem>?` | `null` | `set` | `data` | Optional initial card list; when null, loads the rich official multi-project dataset. |
| `Labels` | `IReadOnlyList<KanbanLabel>` | `6 items` | `set` | `data` | Label taxonomy available on cards and filter menus. |
| `People` | `IReadOnlyList<KanbanPerson>` | `8 items` | `set` | `data` | Team members available as assignees and comment authors. |
| `Projects` | `IReadOnlyList<KanbanProject>` | `4 items` | `set` | `data` | Projects listed in the left sidebar. |
| `OnCardsChange` | `Action<IReadOnlyList<KanbanCardItem>>?` | `null` | `set` | `callback` | Invoked whenever the card collection changes. |
| `OnReady` | `Action<KanbanBoard>?` | `null` | `set` | `callback` | Invoked once on mount for programmatic control or test inspection. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer screen container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `Cards` | `IReadOnlyList<KanbanCardItem>` | `not extracted` | `get` | `read-only` | Read-only cards state exposed by the component. |
| `ComposerColumnId` | `string?` | `not extracted` | `get` | `read-only` | Read-only composer column id state exposed by the component. |
| `GroupBy` | `KanbanGroupBy` | `not extracted` | `get` | `read-only` | Read-only group by state exposed by the component. |
| `HasActiveFilters` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active filters state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dragging state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is shortcuts open state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SelectedCardId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected card id state exposed by the component. |
| `VisibleCards` | `IReadOnlyList<KanbanCardItem>` | `not extracted` | `get` | `read-only` | Read-only visible cards state exposed by the component. |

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

### `KanbanCardItem` (record)

Issue card rendered in KanbanBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ColumnId` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Workspace title displayed in the sidebar and breadcrumb root. |
| `AssigneeId` | `string` | `` | Text data supplied by the consuming application. |
| `Priority` | `string` | `` | Text data supplied by the consuming application. |
| `Labels` | `IReadOnlyList<string>` | `` | Label taxonomy available on cards and filter menus. |
| `ProjectId` | `string` | `` | Text data supplied by the consuming application. |
| `Points` | `int` | `` | Numeric value supplied by the consuming application. |
| `Due` | `string?` | `` | Text data supplied by the consuming application. |
| `CommentCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Subtasks` | `IReadOnlyList<KanbanSubtask>?` | `` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<KanbanLink>?` | `` | Collection data supplied by the consuming application. |

### `KanbanColumn` (record)

Kanban stage column descriptor for KanbanBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `WipLimit` | `int?` | `` | Structured data supplied by the consuming application. |

### `KanbanCycle` (record)

Active sprint/cycle summary shown in the KanbanBoard sidebar footer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Start` | `string` | `` | Text data supplied by the consuming application. |
| `End` | `string` | `` | Text data supplied by the consuming application. |
| `Today` | `string` | `` | Text data supplied by the consuming application. |

### `KanbanGroupBy` (enum)

Horizontal swimlane grouping mode for KanbanBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Priority` | `` | `1` |  |
| `Assignee` | `` | `2` |  |
| `Project` | `` | `3` |  |

### `KanbanLabel` (record)

Issue label taxonomy entry in KanbanBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |

### `KanbanLink` (record)

External pull-request or design artifact linked to a KanbanCardItem.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Workspace title displayed in the sidebar and breadcrumb root. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `State` | `string?` | `` | Text data supplied by the consuming application. |

### `KanbanPerson` (record)

Team member identity for KanbanBoard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |

### `KanbanProject` (record)

Project workspace scope shown in the KanbanBoard sidebar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |

### `KanbanSubtask` (record)

Checklist sub-issue item inside a KanbanCardItem.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Done` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project &amp; saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.

## Accessibility and interaction

- Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project &amp; saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.

## Motion

- A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project &amp; saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.

## Responsive and platform behavior

- A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project &amp; saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.

## Performance

- Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project &amp; saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Kanban board

A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new KanbanBoard();
var byName = BlockRegistry.Create("KanbanBoard");
````

## Related

- [Project board](https://awaui.com/arc/screens/project-board.md): A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.
- [Gantt timeline](https://awaui.com/arc/screens/gantt-timeline.md): A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/KanbanBoard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
