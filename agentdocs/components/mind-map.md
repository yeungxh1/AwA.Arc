# Mind map

> Interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.MindMap`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/mind-map
- Canonical markdown: https://awaui.com/arc/components/mind-map.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export.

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
new MindMap
{
    Document = new MindMapDocument("root", MindMapLayoutMode.Balanced, nodes),
    Height = 400.0,
    OnDocumentChange = updated => SaveJson(updated),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Mind map"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Document` | `MindMapDocument?` | `null` | `set` | `configuration` | Root ID, layout mode, and node collection. |
| `Height` | `double` | `480` | `set` | `configuration` | Stage height in logical pixels. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Disables editing, reparenting, and node mutation. |
| `OnDocumentChange` | `Action<MindMapDocument>?` | `null` | `set` | `callback` | Invoked after document changes; inspect the delegate signature for the updated value or event payload. |
| `OnExportSvg` | `Action<string>?` | `null` | `set` | `callback` | Receives generated SVG markup on export. |
| `OnNodeSelect` | `Action<MindMapNode>?` | `null` | `set` | `callback` | Invoked when the node select event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `CurrentDocument` | `MindMapDocument` | `not extracted` | `get` | `read-only` | Read-only current document state exposed by the component. |
| `EditingNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only editing node id state exposed by the component. |
| `SelectedNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected node id state exposed by the component. |
| `Zoom` | `double` | `not extracted` | `get` | `read-only` | Read-only zoom state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `MindMapDocument` (record)

Complete mind map graph document supporting AOT-safe JSON save/load.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RootId` | `string` | `` | Text data supplied by the consuming application. |
| `Layout` | `MindMapLayoutMode` | `` | Structured data supplied by the consuming application. |
| `Nodes` | `IReadOnlyList<MindMapNode>` | `` | Collection data supplied by the consuming application. |

### `MindMapLayoutMode` (enum)

Auto-layout algorithm for MindMap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Radial` | `` | `0` |  |
| `Balanced` | `` | `1` |  |
| `TreeRight` | `` | `2` |  |
| `TreeLeft` | `` | `3` |  |

### `MindMapNode` (record)

Immutable node inside a MindMapDocument.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Collapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Order` | `int` | `` | Numeric value supplied by the consuming application. |
| `Note` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Interactive MindMap control featuring radial/balanced/left/right auto-layout, inline node editing, add child/sibling/delete, collapse/expand, drag-to-reparent with cycle guard, pan/zoom/fit-to-view, undo/redo history, AOT-safe JSON save/load, and SVG export.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export.
- Interactive MindMap control featuring radial/balanced/left/right auto-layout, inline node editing, add child/sibling/delete, collapse/expand, drag-to-reparent with cycle guard, pan/zoom/fit-to-view, undo/redo history, AOT-safe JSON save/load, and SVG export.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Balanced & radial mind map

Switch between Radial, Balanced, Right, and Left layouts, double-click to edit nodes inline, undo/redo edits, save JSON, and export curved-Bézier SVG.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new MindMap
{
    Document = new MindMapDocument("root", MindMapLayoutMode.Balanced, nodes),
    Height = 400.0,
    OnDocumentChange = updated => SaveJson(updated),
};
````

## Related

- [Gantt chart](https://awaui.com/arc/components/gantt-chart.md): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](https://awaui.com/arc/components/scheduler.md): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](https://awaui.com/arc/components/kanban-view.md): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](https://awaui.com/arc/components/pivot-grid.md): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](https://awaui.com/arc/components/dashboard-host.md): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

## Source and validation

- `src/AwA.Arc.Planning/MindMap/MindMap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
