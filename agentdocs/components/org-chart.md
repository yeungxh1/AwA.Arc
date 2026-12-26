# Org chart

> Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.OrgChart`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/org-chart
- Canonical markdown: https://awaui.com/arc/components/org-chart.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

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
new OrgChart
{
    Nodes = nodes,
    Orientation = OrgChartOrientation.TopToBottom,
    AllowReparent = true,
    Height = 380.0,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowReparent` | `bool` | `true` | `set` | `configuration` | Enables cycle-guarded drag-to-reparent. |
| `AriaLabel` | `string` | `"Organization chart"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Height` | `double` | `500` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `Orientation` | `OrgChartOrientation` | `TopToBottom` | `set` | `configuration` | Layout orientation. |
| `SearchQuery` | `string?` | `null` | `set` | `configuration` | Highlights matching nodes. |
| `SelectedNodeId` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's selected node id content. |
| `Nodes` | `IReadOnlyList<OrgNode>?` | `null` | `set` | `data` | Hierarchical nodes linked by ParentId. |
| `OnExportSvg` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the export svg event occurs; inspect the delegate signature for its event payload. |
| `OnNodeSelect` | `Action<OrgNode>?` | `null` | `set` | `callback` | Invoked when the node select event occurs; inspect the delegate signature for its event payload. |
| `OnReparent` | `Action<OrgReparentEvent>?` | `null` | `set` | `callback` | Invoked when the reparent event occurs; inspect the delegate signature for its event payload. |
| `OnReparentRejected` | `Action<OrgReparentResult>?` | `null` | `set` | `callback` | Invoked when the reparent rejected event occurs; inspect the delegate signature for its event payload. |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | `set` | `callback` | Invoked when the toggle collapse event occurs; inspect the delegate signature for its event payload. |
| `RenderNode` | `Func<OrgNode, OrgNodeContext, Node>?` | `null` | `set` | `callback` | Optional custom node card template. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentNodes` | `IReadOnlyList<OrgNode>` | `not extracted` | `get` | `read-only` | Read-only current nodes state exposed by the component. |
| `PanX` | `double` | `not extracted` | `get` | `read-only` | Read-only pan x state exposed by the component. |
| `PanY` | `double` | `not extracted` | `get` | `read-only` | Read-only pan y state exposed by the component. |
| `Zoom` | `double` | `not extracted` | `get` | `read-only` | Read-only zoom state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `OrgChartOrientation` (enum)

Tree layout direction for OrgChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `TopToBottom` | `` | `0` |  |
| `LeftToRight` | `` | `1` |  |

### `OrgNode` (record)

Generic hierarchical node model for OrgChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string?` | `` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `AvatarInitials` | `string?` | `` | Text data supplied by the consuming application. |
| `AccentColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Collapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Tag` | `object?` | `` | Structured data supplied by the consuming application. |

### `OrgNodeContext` (record)

Context passed to RenderNode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsSelected` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSearchMatch` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsCollapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `HasChildren` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DescendantCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsDropTarget` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsInvalidDropTarget` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `OrgReparentEvent` (record)

Event emitted when a valid reparent completes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `NodeId` | `string` | `` | Text data supplied by the consuming application. |
| `OldParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `NewParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `UpdatedNodes` | `IReadOnlyList<OrgNode>` | `` | Collection data supplied by the consuming application. |

### `OrgReparentResult` (record)

Result of validating or attempting a reparent operation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Succeeded` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `NodeId` | `string` | `` | Text data supplied by the consuming application. |
| `OldParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `NewParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `ErrorReason` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Reusable hierarchical organization chart supporting custom RenderNode templates, expand/collapse, pan/zoom/fit-to-view, drag-to-reparent with cycle guard, search highlighting, and XML-escaped SVG export.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Reusable hierarchical organization chart supporting custom RenderNode templates, expand/collapse, pan/zoom/fit-to-view, drag-to-reparent with cycle guard, search highlighting, and XML-escaped SVG export.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive org hierarchy

Expand/collapse subtrees, pan/zoom/fit-to-view, highlight search matches, drag-to-reparent with cycle detection, and export XML-escaped SVG.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new OrgChart
{
    Nodes = nodes,
    Orientation = OrgChartOrientation.TopToBottom,
    AllowReparent = true,
    Height = 380.0,
};
````

## Related

- [Gantt chart](https://awaui.com/arc/components/gantt-chart.md): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](https://awaui.com/arc/components/scheduler.md): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](https://awaui.com/arc/components/kanban-view.md): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](https://awaui.com/arc/components/pivot-grid.md): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](https://awaui.com/arc/components/dashboard-host.md): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

## Source and validation

- `src/AwA.Arc.Planning/OrgChart/OrgChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
