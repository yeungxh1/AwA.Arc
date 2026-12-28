# Workflow canvas

> Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.

## Identity

- Kind: `component`
- Section / category: `Components` / `Applications`
- Class: `AwA.Arc.Workflow.WorkflowCanvas`
- Install package: `AwAUI.Arc.Workflow`
- Gallery: https://awaui.com/arc/studio/workflow-canvas
- Canonical markdown: https://awaui.com/arc/components/workflow-canvas.md
- Generated from AwA.Arc `0.3.11`

## Agent selection contract

### Use this when
- Use when you need interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Workflow
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Workflow.ArcWorkflowControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
var canvas = new WorkflowCanvas
{
    Graph = graph,
    GridStyle = WorkflowGridStyle.Dots,
    EdgeStyle = WorkflowEdgeStyle.Bezier,
};
canvas.Overlay =
[
    new WorkflowZoomControls { Target = canvas },
    new WorkflowMinimap { Target = canvas },
];
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateRunningEdges` | `bool` | `true` | `set` | `configuration` | When true (default), animates flow indicators along running or IsAnimated edges. |
| `Clipboard` | `WorkflowClipboard?` | `null` | `set` | `configuration` | Clipboard instance used by copy/paste/duplicate shortcuts (defaults to Shared). |
| `EdgeStyle` | `WorkflowEdgeStyle` | `Bezier` | `set` | `configuration` | Edge path routing style: Bezier, Orthogonal or Straight. |
| `Graph` | `WorkflowGraph?` | `null` | `set` | `configuration` | Mutable graph model with typed ports, cycle checks, clipboard and transaction history. |
| `GridSize` | `double` | `20` | `set` | `configuration` | Spacing of the background grid and snap-to-grid increment in world units. |
| `GridStyle` | `WorkflowGridStyle` | `Dots` | `set` | `configuration` | Background grid pattern: Dots, Lines or None. |
| `IsLocked` | `bool` | `false` | `set` | `configuration` | When true, prevents interactive editing (dragging, connecting, deleting, pasting). |
| `IsPanZoomEnabled` | `bool` | `true` | `set` | `configuration` | When true (default), allows panning and zooming with pointer and wheel. |
| `LayoutDirection` | `WorkflowLayoutDirection` | `WorkflowLayoutDirection.LeftToRight` | `set` | `configuration` | Primary flow direction used for implicit ports and AutoArrange. |
| `MarqueeOnDrag` | `bool` | `false` | `set` | `configuration` | When true, left-dragging on empty canvas starts marquee selection instead of panning (Shift always toggles). |
| `MaxZoom` | `double` | `2.5` | `set` | `configuration` | Maximum allowed zoom factor (default 2.5). |
| `MinZoom` | `double` | `0.25` | `set` | `configuration` | Minimum allowed zoom factor (default 0.25). |
| `ShowPortLabels` | `bool` | `false` | `set` | `configuration` | When true, displays floating text badges next to named ports on node cards. |
| `SnapToGrid` | `bool` | `false` | `set` | `configuration` | When true, dragged nodes and auto-arranged nodes snap to multiples of GridSize. |
| `ZoomStep` | `double` | `0.15` | `set` | `configuration` | Multiplicative zoom increment used by ZoomIn and ZoomOut. |
| `Overlay` | `NodeList?` | `null` | `set` | `slot` | Optional extra child overlay nodes (for example WorkflowMinimap or WorkflowZoomControls). |
| `EdgeLabelRenderer` | `Func<WorkflowEdgeRenderContext, Node>?` | `null` | `set` | `callback` | Optional custom edge midpoint overlay/label renderer positioned in screen coordinates. Return a Node to render a custom badge/label for an edge, or `null` to fall back to the default Label pill. |
| `EdgeRenderer` | `Func<WorkflowEdgeRenderContext, bool>?` | `null` | `set` | `callback` | Optional custom edge wire/marker renderer invoked during canvas painting (once on the wire pass behind nodes and once on the marker pass above nodes). Return `true` to replace the default rendering for that pass, or `false` to draw custom decorations (e.g. crow's-foot, cardinality ticks, diamonds) alongside the built-in wire/arrowhead. |
| `NodeContentRenderer` | `Func<WorkflowNode, Node>?` | `null` | `set` | `callback` | Optional custom content renderer injected inside each WorkflowNodeCard. |
| `OnEdgeClick` | `Action<WorkflowEdge>?` | `null` | `set` | `callback` | Invoked when an edge is clicked. |
| `OnEdgeConnected` | `Action<WorkflowEdge>?` | `null` | `set` | `callback` | Invoked when a new edge is created interactively by dragging between ports. |
| `OnNodeClick` | `Action<WorkflowNode>?` | `null` | `set` | `callback` | Invoked when a node card is clicked. |
| `OnNodeDoubleClick` | `Action<WorkflowNode>?` | `null` | `set` | `callback` | Invoked when a node card is double-clicked. |
| `OnSelectionChanged` | `Action<IReadOnlyList<WorkflowNode>, IReadOnlyList<WorkflowEdge>>?` | `null` | `set` | `callback` | Invoked when node or edge selection changes. |
| `OnViewportChanged` | `Action<double, Point>?` | `null` | `set` | `callback` | Invoked whenever zoom or pan changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveLocked` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective locked state exposed by the component. |
| `Offset` | `Point` | `not extracted` | `get` | `read-only` | Read-only offset state exposed by the component. |
| `PanX` | `double` | `not extracted` | `get` | `read-only` | Read-only pan x state exposed by the component. |
| `PanY` | `double` | `not extracted` | `get` | `read-only` | Read-only pan y state exposed by the component. |
| `ViewportSize` | `Size` | `not extracted` | `get` | `read-only` | Current viewport size in logical screen pixels (falls back to 800x500 before first layout). |
| `Zoom` | `double` | `not extracted` | `get` | `read-only` | Read-only zoom state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `WorkflowMinimap`

Full type: `AwA.Arc.Workflow.WorkflowMinimap`

Scaled-down interactive overview map of a WorkflowCanvas rendered with a native DrawingSurface. Displays edges, state-colored node blocks, and a live viewport rectangle that pans the target canvas when clicked or dragged.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Height` | `float` | `132` | `set` | `configuration` | Height of the minimap in logical pixels (default 132). |
| `ShowEdges` | `bool` | `true` | `set` | `configuration` | Whether to render scaled-down edge wires beneath node blocks (default true). |
| `Target` | `WorkflowCanvas?` | `null` | `set` | `configuration` | The WorkflowCanvas observed and panned by this minimap. |
| `Width` | `float` | `200` | `set` | `configuration` | Width of the minimap in logical pixels (default 200). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

#### `WorkflowCanvas` (class)

Interactive multi-layer workflow graph canvas supporting pan &amp; zoom, coordinate transforms, native DrawingSurface vector grid and edge layers with directional arrowheads, animated running edge highlights, live port-to-port connection drafting, node dragging with snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Graph` | `WorkflowGraph?` | `` | The workflow graph displayed and edited by this canvas. |
| `EdgeStyle` | `WorkflowEdgeStyle` | `` | Default edge routing geometry when an edge does not specify its own Style. |
| `LayoutDirection` | `WorkflowLayoutDirection` | `` | Primary flow direction used for implicit ports and AutoArrange. |
| `GridStyle` | `WorkflowGridStyle` | `` | Background grid rendering style. |
| `GridSize` | `double` | `` | Spacing of the background grid and snap-to-grid increment in world units. |
| `SnapToGrid` | `bool` | `` | When true, dragged nodes and auto-arranged nodes snap to multiples of GridSize. |
| `MinZoom` | `double` | `` | Minimum allowed zoom factor (default 0.25). |
| `MaxZoom` | `double` | `` | Maximum allowed zoom factor (default 2.5). |
| `ZoomStep` | `double` | `` | Multiplicative zoom increment used by ZoomIn and ZoomOut. |
| `IsLocked` | `bool` | `` | When true, prevents interactive editing (dragging, connecting, deleting, pasting). |
| `IsPanZoomEnabled` | `bool` | `` | When true (default), allows panning and zooming with pointer and wheel. |
| `ShowPortLabels` | `bool` | `` | When true, displays floating text badges next to named ports on node cards. |
| `AnimateRunningEdges` | `bool` | `` | When true (default), animates flow indicators along running or IsAnimated edges. |
| `MarqueeOnDrag` | `bool` | `` | When true, left-dragging on empty canvas starts marquee selection instead of panning (Shift always toggles). |
| `NodeContentRenderer` | `Func<WorkflowNode, Node>?` | `` | Optional custom content renderer injected inside each WorkflowNodeCard. |
| `EdgeRenderer` | `Func<WorkflowEdgeRenderContext, bool>?` | `` | Optional custom edge wire/marker renderer invoked during canvas painting (once on the wire pass behind nodes and once on the marker pass above nodes). Return `true` to replace the default rendering for that pass, or `false` to draw custom decorations (e.g. crow's-foot, cardinality ticks, diamonds) alongside the built-in wire/arrowhead. |
| `EdgeLabelRenderer` | `Func<WorkflowEdgeRenderContext, Node>?` | `` | Optional custom edge midpoint overlay/label renderer positioned in screen coordinates. Return a Node to render a custom badge/label for an edge, or `null` to fall back to the default Label pill. |
| `Clipboard` | `WorkflowClipboard?` | `` | Clipboard instance used by copy/paste/duplicate shortcuts (defaults to Shared). |
| `OnNodeClick` | `Action<WorkflowNode>?` | `` | Invoked when a node card is clicked. |
| `OnNodeDoubleClick` | `Action<WorkflowNode>?` | `` | Invoked when a node card is double-clicked. |
| `OnEdgeClick` | `Action<WorkflowEdge>?` | `` | Invoked when an edge is clicked. |
| `OnEdgeConnected` | `Action<WorkflowEdge>?` | `` | Invoked when a new edge is created interactively by dragging between ports. |
| `OnSelectionChanged` | `Action<IReadOnlyList<WorkflowNode>, IReadOnlyList<WorkflowEdge>>?` | `` | Invoked when node or edge selection changes. |
| `OnViewportChanged` | `Action<double, Point>?` | `` | Invoked whenever zoom or pan changes. |
| `Overlay` | `NodeList?` | `` | Optional extra child overlay nodes (for example WorkflowMinimap or WorkflowZoomControls). |
| `Class` | `string?` | `` | Text data supplied by the consuming application. |
| `Rest` | `AttributeDictionary?` | `` | Collection data supplied by the consuming application. |
| `Zoom` | `double` | `` | Numeric value supplied by the consuming application. |
| `PanX` | `double` | `` | Numeric value supplied by the consuming application. |
| `PanY` | `double` | `` | Numeric value supplied by the consuming application. |
| `Offset` | `Point` | `` | Structured data supplied by the consuming application. |
| `EffectiveLocked` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ViewportSize` | `Size` | `` | Current viewport size in logical screen pixels (falls back to 800x500 before first layout). |

#### `WorkflowClipboard` (class)

In-process clipboard and AOT-safe JSON serializer for copying, pasting, and duplicating workflow subgraphs.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Current` | `WorkflowClipboardData?` | `` | Structured data supplied by the consuming application. |
| `HasData` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `WorkflowClipboardData` (class)

Serializable clipboard payload holding a detached subset of workflow nodes and internal edges.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Format` | `string` | `` | Text data supplied by the consuming application. |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `Nodes` | `List<WorkflowNodeDto>` | `` | Collection data supplied by the consuming application. |
| `Edges` | `List<WorkflowEdgeDto>` | `` | Collection data supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `WorkflowEdge` (class)

A directed connection between two nodes (and optional ports) in a WorkflowGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier within the WorkflowGraph. |
| `SourceNodeId` | `string` | `` | Identifier of the upstream source WorkflowNode. |
| `SourcePortId` | `string?` | `` | Optional output port identifier on the source node. |
| `TargetNodeId` | `string` | `` | Identifier of the downstream target WorkflowNode. |
| `TargetPortId` | `string?` | `` | Optional input port identifier on the target node. |
| `Label` | `string?` | `` | Optional text label displayed near the midpoint of the edge. |
| `Style` | `WorkflowEdgeStyle?` | `` | Optional per-edge routing style override (when null, inherits EdgeStyle). |
| `IsAnimated` | `bool` | `` | When true, displays animated flow pulses along the edge. |
| `IsSelected` | `bool` | `` | Whether this edge is currently selected. |
| `State` | `WorkflowNodeState` | `` | Execution or validation state of this edge. |

#### `WorkflowEdgeRenderContext` (class)

Context passed to EdgeRenderer and EdgeLabelRenderer with resolved port coordinates, precomputed path geometry, visual style, and pass flags.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Edge` | `WorkflowEdge` | `` | The workflow edge being rendered. |
| `SourceNode` | `WorkflowNode` | `` | Source node of Edge. |
| `TargetNode` | `WorkflowNode` | `` | Target node of Edge. |
| `Start` | `Point` | `` | Source port anchor in canvas coordinates. |
| `End` | `Point` | `` | Target port anchor in canvas coordinates. |
| `Midpoint` | `Point` | `` | Path midpoint in canvas coordinates (ideal for labels, cardinality badges, or action pills). |
| `StartSide` | `WorkflowPortSide` | `` | Side of the source node the edge leaves from. |
| `EndSide` | `WorkflowPortSide` | `` | Side of the target node the edge enters. |
| `EndTangent` | `ValueTuple<float, float>` | `` | Structured data supplied by the consuming application. |
| `EdgeStyle` | `WorkflowEdgeStyle` | `` | Effective routing style for this edge. |
| `EffectiveState` | `WorkflowNodeState` | `` | Effective runtime execution state for this edge. |
| `Color` | `Color` | `` | Resolved theme-aware stroke color for this edge. |
| `StrokeWidth` | `float` | `` | Resolved stroke width scaled to the current canvas zoom. |
| `Scale` | `float` | `` | Current clamped zoom scale factor. |
| `IsSelected` | `bool` | `` | True when Edge is currently selected. |
| `IsRunning` | `bool` | `` | True when Edge is currently running or animated. |
| `IsSkipped` | `bool` | `` | True when Edge is skipped. |
| `Path` | `VectorPath` | `` | Precomputed path for this edge in canvas coordinates. |
| `DrawingContext` | `DrawingContext?` | `` | Drawing context for custom vector rendering (non-null during EdgeRenderer). |
| `PathBuilder` | `PathBuilder?` | `` | Reusable path builder for constructing custom paths or endpoint markers (non-null during EdgeRenderer). |
| `IsWirePass` | `bool` | `` | True during the background wire pass (rendered behind node cards). |
| `IsMarkerPass` | `bool` | `` | True during the foreground marker/arrowhead pass (rendered above node cards). |

#### `WorkflowEdgeStyle` (enum)

Routing geometry used to draw a WorkflowEdge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bezier` | `` | `0` | Smooth cubic Bezier curve leaving and entering along port normals. |
| `Orthogonal` | `` | `1` | Right-angle orthogonal step routing with subtle rounded corners. |
| `Straight` | `` | `2` | Direct straight segment between endpoints. |

#### `WorkflowGraph` (class)

Directed workflow graph holding nodes, edges, fast ID lookups, connection validation, selection state, undo/redo history, clipboard copy/paste/duplicate, and AOT-safe JSON export/import.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<WorkflowNode>` | `` | Collection data supplied by the consuming application. |
| `Edges` | `IReadOnlyList<WorkflowEdge>` | `` | Collection data supplied by the consuming application. |
| `History` | `WorkflowHistory` | `` | Undo/redo history bound to this graph. |
| `AllowCycles` | `bool` | `` | When false (default), CanConnect rejects edges that would introduce a cycle. |
| `EnforcePortDataTypes` | `bool` | `` | When true (default), CanConnect validates port DataType compatibility. |
| `IconRegistry` | `Func<string, SvgDocument>?` | `` | Optional lookup hook mapping serialized IconKey strings back to live SvgDocument instances during JSON import and paste. |
| `Version` | `int` | `` | Monotonically incremented on every structural, geometric, or selection change. |
| `SelectedNodes` | `IReadOnlyList<WorkflowNode>` | `` | Returns all currently selected nodes. |
| `SelectedEdges` | `IReadOnlyList<WorkflowEdge>` | `` | Returns all currently selected edges. |

#### `WorkflowGridStyle` (enum)

Background grid style drawn behind the WorkflowCanvas.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dots` | `` | `0` | Regular dot matrix scaled with the viewport. |
| `Lines` | `` | `1` | Regular orthogonal grid lines. |
| `None` | `` | `2` | Plain canvas background with no grid markings. |

#### `WorkflowHistory` (class)

Undo/redo history stack for a WorkflowGraph supporting single edits and batched transactions (node moves, add/remove nodes and edges, reconnections, paste/duplicate, and auto-layout).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `` | Whether edits are recorded (default true). |
| `MaxEntries` | `int` | `` | Maximum number of undo entries retained (default 100). |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `UndoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsInTransaction` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `NextUndoLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `NextRedoLabel` | `string?` | `` | Text data supplied by the consuming application. |

#### `WorkflowLayoutDirection` (enum)

Primary flow axis for WorkflowAutoLayout and default port anchoring.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LeftToRight` | `` | `0` | Nodes progress horizontally from left to right. |
| `TopToBottom` | `` | `1` | Nodes progress vertically from top to bottom. |

#### `WorkflowNode` (class)

A positioned node in a WorkflowGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier within the WorkflowGraph. |
| `Title` | `string` | `` | Primary heading displayed on the node card. |
| `Subtitle` | `string?` | `` | Secondary description or status detail shown below Title. |
| `Kind` | `string?` | `` | Semantic node kind (for example `"trigger"`, `"action"`, `"condition"`). |
| `Category` | `string?` | `` | Optional display category / group tag. |
| `Icon` | `SvgDocument?` | `` | Optional vector glyph rendered in the node header. |
| `IconKey` | `string?` | `` | Optional serializable icon identifier preserved across JSON export/import. |
| `X` | `double` | `` | Left coordinate in world space. |
| `Y` | `double` | `` | Top coordinate in world space. |
| `Width` | `double` | `` | Width of the node card in world units. |
| `Height` | `double` | `` | Height of the node card in world units. |
| `State` | `WorkflowNodeState` | `` | Current execution or validation state. |
| `Ports` | `List<WorkflowPort>` | `` | Input and output ports attached to this node. |
| `Data` | `object?` | `` | Arbitrary in-process payload associated with the node (not serialized to JSON). |
| `Metadata` | `Dictionary<string, string>` | `` | Serializable string key/value metadata preserved across copy/paste and JSON export/import. |
| `IsLocked` | `bool` | `` | When true, interactive dragging and deletion of this node are prevented. |
| `IsSelected` | `bool` | `` | Whether this node is currently selected. |
| `Bounds` | `Rect` | `` | Structured data supplied by the consuming application. |
| `Center` | `Point` | `` | Structured data supplied by the consuming application. |

#### `WorkflowNodeState` (enum)

Execution or validation state of a workflow node or edge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Running` | `` | `1` |  |
| `Succeeded` | `` | `2` |  |
| `Failed` | `` | `3` |  |
| `Skipped` | `` | `4` |  |
| `Warning` | `` | `5` |  |

#### `WorkflowPortSide` (enum)

Edge of a WorkflowNode where a WorkflowPort is anchored.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Right` | `` | `1` |  |
| `Top` | `` | `2` |  |
| `Bottom` | `` | `3` |  |

### `WorkflowZoomControls`

Full type: `AwA.Arc.Workflow.WorkflowZoomControls`

Compact floating control bar for a WorkflowCanvas providing Zoom Out, Zoom % pill (click to reset 100%), Zoom In, Fit to View, Auto-Arrange, Undo, Redo, and Lock toggle actions.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ShowAutoArrange` | `bool` | `true` | `set` | `configuration` | Whether to show the Auto-Arrange button (default true). |
| `ShowLockToggle` | `bool` | `true` | `set` | `configuration` | Whether to show the Lock/Unlock toggle button (default true). |
| `ShowUndoRedo` | `bool` | `true` | `set` | `configuration` | Whether to show Undo and Redo buttons (default true). |
| `Target` | `WorkflowCanvas?` | `null` | `set` | `configuration` | The WorkflowCanvas controlled by this toolbar. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

#### `WorkflowCanvas` (class)

Interactive multi-layer workflow graph canvas supporting pan &amp; zoom, coordinate transforms, native DrawingSurface vector grid and edge layers with directional arrowheads, animated running edge highlights, live port-to-port connection drafting, node dragging with snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Graph` | `WorkflowGraph?` | `` | The workflow graph displayed and edited by this canvas. |
| `EdgeStyle` | `WorkflowEdgeStyle` | `` | Default edge routing geometry when an edge does not specify its own Style. |
| `LayoutDirection` | `WorkflowLayoutDirection` | `` | Primary flow direction used for implicit ports and AutoArrange. |
| `GridStyle` | `WorkflowGridStyle` | `` | Background grid rendering style. |
| `GridSize` | `double` | `` | Spacing of the background grid and snap-to-grid increment in world units. |
| `SnapToGrid` | `bool` | `` | When true, dragged nodes and auto-arranged nodes snap to multiples of GridSize. |
| `MinZoom` | `double` | `` | Minimum allowed zoom factor (default 0.25). |
| `MaxZoom` | `double` | `` | Maximum allowed zoom factor (default 2.5). |
| `ZoomStep` | `double` | `` | Multiplicative zoom increment used by ZoomIn and ZoomOut. |
| `IsLocked` | `bool` | `` | When true, prevents interactive editing (dragging, connecting, deleting, pasting). |
| `IsPanZoomEnabled` | `bool` | `` | When true (default), allows panning and zooming with pointer and wheel. |
| `ShowPortLabels` | `bool` | `` | When true, displays floating text badges next to named ports on node cards. |
| `AnimateRunningEdges` | `bool` | `` | When true (default), animates flow indicators along running or IsAnimated edges. |
| `MarqueeOnDrag` | `bool` | `` | When true, left-dragging on empty canvas starts marquee selection instead of panning (Shift always toggles). |
| `NodeContentRenderer` | `Func<WorkflowNode, Node>?` | `` | Optional custom content renderer injected inside each WorkflowNodeCard. |
| `EdgeRenderer` | `Func<WorkflowEdgeRenderContext, bool>?` | `` | Optional custom edge wire/marker renderer invoked during canvas painting (once on the wire pass behind nodes and once on the marker pass above nodes). Return `true` to replace the default rendering for that pass, or `false` to draw custom decorations (e.g. crow's-foot, cardinality ticks, diamonds) alongside the built-in wire/arrowhead. |
| `EdgeLabelRenderer` | `Func<WorkflowEdgeRenderContext, Node>?` | `` | Optional custom edge midpoint overlay/label renderer positioned in screen coordinates. Return a Node to render a custom badge/label for an edge, or `null` to fall back to the default Label pill. |
| `Clipboard` | `WorkflowClipboard?` | `` | Clipboard instance used by copy/paste/duplicate shortcuts (defaults to Shared). |
| `OnNodeClick` | `Action<WorkflowNode>?` | `` | Invoked when a node card is clicked. |
| `OnNodeDoubleClick` | `Action<WorkflowNode>?` | `` | Invoked when a node card is double-clicked. |
| `OnEdgeClick` | `Action<WorkflowEdge>?` | `` | Invoked when an edge is clicked. |
| `OnEdgeConnected` | `Action<WorkflowEdge>?` | `` | Invoked when a new edge is created interactively by dragging between ports. |
| `OnSelectionChanged` | `Action<IReadOnlyList<WorkflowNode>, IReadOnlyList<WorkflowEdge>>?` | `` | Invoked when node or edge selection changes. |
| `OnViewportChanged` | `Action<double, Point>?` | `` | Invoked whenever zoom or pan changes. |
| `Overlay` | `NodeList?` | `` | Optional extra child overlay nodes (for example WorkflowMinimap or WorkflowZoomControls). |
| `Class` | `string?` | `` | Text data supplied by the consuming application. |
| `Rest` | `AttributeDictionary?` | `` | Collection data supplied by the consuming application. |
| `Zoom` | `double` | `` | Numeric value supplied by the consuming application. |
| `PanX` | `double` | `` | Numeric value supplied by the consuming application. |
| `PanY` | `double` | `` | Numeric value supplied by the consuming application. |
| `Offset` | `Point` | `` | Structured data supplied by the consuming application. |
| `EffectiveLocked` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ViewportSize` | `Size` | `` | Current viewport size in logical screen pixels (falls back to 800x500 before first layout). |

#### `WorkflowClipboard` (class)

In-process clipboard and AOT-safe JSON serializer for copying, pasting, and duplicating workflow subgraphs.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Current` | `WorkflowClipboardData?` | `` | Structured data supplied by the consuming application. |
| `HasData` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `WorkflowClipboardData` (class)

Serializable clipboard payload holding a detached subset of workflow nodes and internal edges.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Format` | `string` | `` | Text data supplied by the consuming application. |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `Nodes` | `List<WorkflowNodeDto>` | `` | Collection data supplied by the consuming application. |
| `Edges` | `List<WorkflowEdgeDto>` | `` | Collection data supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `WorkflowEdge` (class)

A directed connection between two nodes (and optional ports) in a WorkflowGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier within the WorkflowGraph. |
| `SourceNodeId` | `string` | `` | Identifier of the upstream source WorkflowNode. |
| `SourcePortId` | `string?` | `` | Optional output port identifier on the source node. |
| `TargetNodeId` | `string` | `` | Identifier of the downstream target WorkflowNode. |
| `TargetPortId` | `string?` | `` | Optional input port identifier on the target node. |
| `Label` | `string?` | `` | Optional text label displayed near the midpoint of the edge. |
| `Style` | `WorkflowEdgeStyle?` | `` | Optional per-edge routing style override (when null, inherits EdgeStyle). |
| `IsAnimated` | `bool` | `` | When true, displays animated flow pulses along the edge. |
| `IsSelected` | `bool` | `` | Whether this edge is currently selected. |
| `State` | `WorkflowNodeState` | `` | Execution or validation state of this edge. |

#### `WorkflowEdgeRenderContext` (class)

Context passed to EdgeRenderer and EdgeLabelRenderer with resolved port coordinates, precomputed path geometry, visual style, and pass flags.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Edge` | `WorkflowEdge` | `` | The workflow edge being rendered. |
| `SourceNode` | `WorkflowNode` | `` | Source node of Edge. |
| `TargetNode` | `WorkflowNode` | `` | Target node of Edge. |
| `Start` | `Point` | `` | Source port anchor in canvas coordinates. |
| `End` | `Point` | `` | Target port anchor in canvas coordinates. |
| `Midpoint` | `Point` | `` | Path midpoint in canvas coordinates (ideal for labels, cardinality badges, or action pills). |
| `StartSide` | `WorkflowPortSide` | `` | Side of the source node the edge leaves from. |
| `EndSide` | `WorkflowPortSide` | `` | Side of the target node the edge enters. |
| `EndTangent` | `ValueTuple<float, float>` | `` | Structured data supplied by the consuming application. |
| `EdgeStyle` | `WorkflowEdgeStyle` | `` | Effective routing style for this edge. |
| `EffectiveState` | `WorkflowNodeState` | `` | Effective runtime execution state for this edge. |
| `Color` | `Color` | `` | Resolved theme-aware stroke color for this edge. |
| `StrokeWidth` | `float` | `` | Resolved stroke width scaled to the current canvas zoom. |
| `Scale` | `float` | `` | Current clamped zoom scale factor. |
| `IsSelected` | `bool` | `` | True when Edge is currently selected. |
| `IsRunning` | `bool` | `` | True when Edge is currently running or animated. |
| `IsSkipped` | `bool` | `` | True when Edge is skipped. |
| `Path` | `VectorPath` | `` | Precomputed path for this edge in canvas coordinates. |
| `DrawingContext` | `DrawingContext?` | `` | Drawing context for custom vector rendering (non-null during EdgeRenderer). |
| `PathBuilder` | `PathBuilder?` | `` | Reusable path builder for constructing custom paths or endpoint markers (non-null during EdgeRenderer). |
| `IsWirePass` | `bool` | `` | True during the background wire pass (rendered behind node cards). |
| `IsMarkerPass` | `bool` | `` | True during the foreground marker/arrowhead pass (rendered above node cards). |

#### `WorkflowEdgeStyle` (enum)

Routing geometry used to draw a WorkflowEdge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bezier` | `` | `0` | Smooth cubic Bezier curve leaving and entering along port normals. |
| `Orthogonal` | `` | `1` | Right-angle orthogonal step routing with subtle rounded corners. |
| `Straight` | `` | `2` | Direct straight segment between endpoints. |

#### `WorkflowGraph` (class)

Directed workflow graph holding nodes, edges, fast ID lookups, connection validation, selection state, undo/redo history, clipboard copy/paste/duplicate, and AOT-safe JSON export/import.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<WorkflowNode>` | `` | Collection data supplied by the consuming application. |
| `Edges` | `IReadOnlyList<WorkflowEdge>` | `` | Collection data supplied by the consuming application. |
| `History` | `WorkflowHistory` | `` | Undo/redo history bound to this graph. |
| `AllowCycles` | `bool` | `` | When false (default), CanConnect rejects edges that would introduce a cycle. |
| `EnforcePortDataTypes` | `bool` | `` | When true (default), CanConnect validates port DataType compatibility. |
| `IconRegistry` | `Func<string, SvgDocument>?` | `` | Optional lookup hook mapping serialized IconKey strings back to live SvgDocument instances during JSON import and paste. |
| `Version` | `int` | `` | Monotonically incremented on every structural, geometric, or selection change. |
| `SelectedNodes` | `IReadOnlyList<WorkflowNode>` | `` | Returns all currently selected nodes. |
| `SelectedEdges` | `IReadOnlyList<WorkflowEdge>` | `` | Returns all currently selected edges. |

#### `WorkflowGridStyle` (enum)

Background grid style drawn behind the WorkflowCanvas.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dots` | `` | `0` | Regular dot matrix scaled with the viewport. |
| `Lines` | `` | `1` | Regular orthogonal grid lines. |
| `None` | `` | `2` | Plain canvas background with no grid markings. |

#### `WorkflowHistory` (class)

Undo/redo history stack for a WorkflowGraph supporting single edits and batched transactions (node moves, add/remove nodes and edges, reconnections, paste/duplicate, and auto-layout).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `` | Whether edits are recorded (default true). |
| `MaxEntries` | `int` | `` | Maximum number of undo entries retained (default 100). |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `UndoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsInTransaction` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `NextUndoLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `NextRedoLabel` | `string?` | `` | Text data supplied by the consuming application. |

#### `WorkflowLayoutDirection` (enum)

Primary flow axis for WorkflowAutoLayout and default port anchoring.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LeftToRight` | `` | `0` | Nodes progress horizontally from left to right. |
| `TopToBottom` | `` | `1` | Nodes progress vertically from top to bottom. |

#### `WorkflowNode` (class)

A positioned node in a WorkflowGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier within the WorkflowGraph. |
| `Title` | `string` | `` | Primary heading displayed on the node card. |
| `Subtitle` | `string?` | `` | Secondary description or status detail shown below Title. |
| `Kind` | `string?` | `` | Semantic node kind (for example `"trigger"`, `"action"`, `"condition"`). |
| `Category` | `string?` | `` | Optional display category / group tag. |
| `Icon` | `SvgDocument?` | `` | Optional vector glyph rendered in the node header. |
| `IconKey` | `string?` | `` | Optional serializable icon identifier preserved across JSON export/import. |
| `X` | `double` | `` | Left coordinate in world space. |
| `Y` | `double` | `` | Top coordinate in world space. |
| `Width` | `double` | `` | Width of the node card in world units. |
| `Height` | `double` | `` | Height of the node card in world units. |
| `State` | `WorkflowNodeState` | `` | Current execution or validation state. |
| `Ports` | `List<WorkflowPort>` | `` | Input and output ports attached to this node. |
| `Data` | `object?` | `` | Arbitrary in-process payload associated with the node (not serialized to JSON). |
| `Metadata` | `Dictionary<string, string>` | `` | Serializable string key/value metadata preserved across copy/paste and JSON export/import. |
| `IsLocked` | `bool` | `` | When true, interactive dragging and deletion of this node are prevented. |
| `IsSelected` | `bool` | `` | Whether this node is currently selected. |
| `Bounds` | `Rect` | `` | Structured data supplied by the consuming application. |
| `Center` | `Point` | `` | Structured data supplied by the consuming application. |

#### `WorkflowNodeState` (enum)

Execution or validation state of a workflow node or edge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Running` | `` | `1` |  |
| `Succeeded` | `` | `2` |  |
| `Failed` | `` | `3` |  |
| `Skipped` | `` | `4` |  |
| `Warning` | `` | `5` |  |

#### `WorkflowPortSide` (enum)

Edge of a WorkflowNode where a WorkflowPort is anchored.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Right` | `` | `1` |  |
| `Top` | `` | `2` |  |
| `Bottom` | `` | `3` |  |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WorkflowClipboard` (class)

In-process clipboard and AOT-safe JSON serializer for copying, pasting, and duplicating workflow subgraphs.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Current` | `WorkflowClipboardData?` | `` | Structured data supplied by the consuming application. |
| `HasData` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `WorkflowClipboardData` (class)

Serializable clipboard payload holding a detached subset of workflow nodes and internal edges.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Format` | `string` | `` | Text data supplied by the consuming application. |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `Nodes` | `List<WorkflowNodeDto>` | `` | Collection data supplied by the consuming application. |
| `Edges` | `List<WorkflowEdgeDto>` | `` | Collection data supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `WorkflowEdge` (class)

A directed connection between two nodes (and optional ports) in a WorkflowGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier within the WorkflowGraph. |
| `SourceNodeId` | `string` | `` | Identifier of the upstream source WorkflowNode. |
| `SourcePortId` | `string?` | `` | Optional output port identifier on the source node. |
| `TargetNodeId` | `string` | `` | Identifier of the downstream target WorkflowNode. |
| `TargetPortId` | `string?` | `` | Optional input port identifier on the target node. |
| `Label` | `string?` | `` | Optional text label displayed near the midpoint of the edge. |
| `Style` | `WorkflowEdgeStyle?` | `` | Optional per-edge routing style override (when null, inherits EdgeStyle). |
| `IsAnimated` | `bool` | `` | When true, displays animated flow pulses along the edge. |
| `IsSelected` | `bool` | `` | Whether this edge is currently selected. |
| `State` | `WorkflowNodeState` | `` | Execution or validation state of this edge. |

### `WorkflowEdgeDto` (class)

Serializable DTO representing a WorkflowEdge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `SourceNodeId` | `string` | `` | Text data supplied by the consuming application. |
| `SourcePortId` | `string?` | `` | Text data supplied by the consuming application. |
| `TargetNodeId` | `string` | `` | Text data supplied by the consuming application. |
| `TargetPortId` | `string?` | `` | Text data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Style` | `WorkflowEdgeStyle?` | `` | Structured data supplied by the consuming application. |
| `IsAnimated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `State` | `WorkflowNodeState` | `` | Structured data supplied by the consuming application. |

### `WorkflowEdgeRenderContext` (class)

Context passed to EdgeRenderer and EdgeLabelRenderer with resolved port coordinates, precomputed path geometry, visual style, and pass flags.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Edge` | `WorkflowEdge` | `` | The workflow edge being rendered. |
| `SourceNode` | `WorkflowNode` | `` | Source node of Edge. |
| `TargetNode` | `WorkflowNode` | `` | Target node of Edge. |
| `Start` | `Point` | `` | Source port anchor in canvas coordinates. |
| `End` | `Point` | `` | Target port anchor in canvas coordinates. |
| `Midpoint` | `Point` | `` | Path midpoint in canvas coordinates (ideal for labels, cardinality badges, or action pills). |
| `StartSide` | `WorkflowPortSide` | `` | Side of the source node the edge leaves from. |
| `EndSide` | `WorkflowPortSide` | `` | Side of the target node the edge enters. |
| `EndTangent` | `ValueTuple<float, float>` | `` | Structured data supplied by the consuming application. |
| `EdgeStyle` | `WorkflowEdgeStyle` | `` | Effective routing style for this edge. |
| `EffectiveState` | `WorkflowNodeState` | `` | Effective runtime execution state for this edge. |
| `Color` | `Color` | `` | Resolved theme-aware stroke color for this edge. |
| `StrokeWidth` | `float` | `` | Resolved stroke width scaled to the current canvas zoom. |
| `Scale` | `float` | `` | Current clamped zoom scale factor. |
| `IsSelected` | `bool` | `` | True when Edge is currently selected. |
| `IsRunning` | `bool` | `` | True when Edge is currently running or animated. |
| `IsSkipped` | `bool` | `` | True when Edge is skipped. |
| `Path` | `VectorPath` | `` | Precomputed path for this edge in canvas coordinates. |
| `DrawingContext` | `DrawingContext?` | `` | Drawing context for custom vector rendering (non-null during EdgeRenderer). |
| `PathBuilder` | `PathBuilder?` | `` | Reusable path builder for constructing custom paths or endpoint markers (non-null during EdgeRenderer). |
| `IsWirePass` | `bool` | `` | True during the background wire pass (rendered behind node cards). |
| `IsMarkerPass` | `bool` | `` | True during the foreground marker/arrowhead pass (rendered above node cards). |

### `WorkflowEdgeStyle` (enum)

Routing geometry used to draw a WorkflowEdge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bezier` | `` | `0` | Smooth cubic Bezier curve leaving and entering along port normals. |
| `Orthogonal` | `` | `1` | Right-angle orthogonal step routing with subtle rounded corners. |
| `Straight` | `` | `2` | Direct straight segment between endpoints. |

### `WorkflowGraph` (class)

Directed workflow graph holding nodes, edges, fast ID lookups, connection validation, selection state, undo/redo history, clipboard copy/paste/duplicate, and AOT-safe JSON export/import.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<WorkflowNode>` | `` | Collection data supplied by the consuming application. |
| `Edges` | `IReadOnlyList<WorkflowEdge>` | `` | Collection data supplied by the consuming application. |
| `History` | `WorkflowHistory` | `` | Undo/redo history bound to this graph. |
| `AllowCycles` | `bool` | `` | When false (default), CanConnect rejects edges that would introduce a cycle. |
| `EnforcePortDataTypes` | `bool` | `` | When true (default), CanConnect validates port DataType compatibility. |
| `IconRegistry` | `Func<string, SvgDocument>?` | `` | Optional lookup hook mapping serialized IconKey strings back to live SvgDocument instances during JSON import and paste. |
| `Version` | `int` | `` | Monotonically incremented on every structural, geometric, or selection change. |
| `SelectedNodes` | `IReadOnlyList<WorkflowNode>` | `` | Returns all currently selected nodes. |
| `SelectedEdges` | `IReadOnlyList<WorkflowEdge>` | `` | Returns all currently selected edges. |

### `WorkflowGridStyle` (enum)

Background grid style drawn behind the WorkflowCanvas.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dots` | `` | `0` | Regular dot matrix scaled with the viewport. |
| `Lines` | `` | `1` | Regular orthogonal grid lines. |
| `None` | `` | `2` | Plain canvas background with no grid markings. |

### `WorkflowHistory` (class)

Undo/redo history stack for a WorkflowGraph supporting single edits and batched transactions (node moves, add/remove nodes and edges, reconnections, paste/duplicate, and auto-layout).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `` | Whether edits are recorded (default true). |
| `MaxEntries` | `int` | `` | Maximum number of undo entries retained (default 100). |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `UndoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsInTransaction` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `NextUndoLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `NextRedoLabel` | `string?` | `` | Text data supplied by the consuming application. |

### `WorkflowLayoutDirection` (enum)

Primary flow axis for WorkflowAutoLayout and default port anchoring.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LeftToRight` | `` | `0` | Nodes progress horizontally from left to right. |
| `TopToBottom` | `` | `1` | Nodes progress vertically from top to bottom. |

### `WorkflowNode` (class)

A positioned node in a WorkflowGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier within the WorkflowGraph. |
| `Title` | `string` | `` | Primary heading displayed on the node card. |
| `Subtitle` | `string?` | `` | Secondary description or status detail shown below Title. |
| `Kind` | `string?` | `` | Semantic node kind (for example `"trigger"`, `"action"`, `"condition"`). |
| `Category` | `string?` | `` | Optional display category / group tag. |
| `Icon` | `SvgDocument?` | `` | Optional vector glyph rendered in the node header. |
| `IconKey` | `string?` | `` | Optional serializable icon identifier preserved across JSON export/import. |
| `X` | `double` | `` | Left coordinate in world space. |
| `Y` | `double` | `` | Top coordinate in world space. |
| `Width` | `double` | `` | Width of the node card in world units. |
| `Height` | `double` | `` | Height of the node card in world units. |
| `State` | `WorkflowNodeState` | `` | Current execution or validation state. |
| `Ports` | `List<WorkflowPort>` | `` | Input and output ports attached to this node. |
| `Data` | `object?` | `` | Arbitrary in-process payload associated with the node (not serialized to JSON). |
| `Metadata` | `Dictionary<string, string>` | `` | Serializable string key/value metadata preserved across copy/paste and JSON export/import. |
| `IsLocked` | `bool` | `` | When true, interactive dragging and deletion of this node are prevented. |
| `IsSelected` | `bool` | `` | Whether this node is currently selected. |
| `Bounds` | `Rect` | `` | Structured data supplied by the consuming application. |
| `Center` | `Point` | `` | Structured data supplied by the consuming application. |

### `WorkflowNodeDto` (class)

Serializable DTO representing a WorkflowNode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string?` | `` | Text data supplied by the consuming application. |
| `Kind` | `string?` | `` | Text data supplied by the consuming application. |
| `Category` | `string?` | `` | Text data supplied by the consuming application. |
| `IconKey` | `string?` | `` | Text data supplied by the consuming application. |
| `X` | `double` | `` | Numeric value supplied by the consuming application. |
| `Y` | `double` | `` | Numeric value supplied by the consuming application. |
| `Width` | `double` | `` | Numeric value supplied by the consuming application. |
| `Height` | `double` | `` | Numeric value supplied by the consuming application. |
| `State` | `WorkflowNodeState` | `` | Structured data supplied by the consuming application. |
| `IsLocked` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Ports` | `List<WorkflowPortDto>?` | `` | Collection data supplied by the consuming application. |
| `Metadata` | `Dictionary<string, string>?` | `` | Collection data supplied by the consuming application. |

### `WorkflowNodeState` (enum)

Execution or validation state of a workflow node or edge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Running` | `` | `1` |  |
| `Succeeded` | `` | `2` |  |
| `Failed` | `` | `3` |  |
| `Skipped` | `` | `4` |  |
| `Warning` | `` | `5` |  |

### `WorkflowPortSide` (enum)

Edge of a WorkflowNode where a WorkflowPort is anchored.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Right` | `` | `1` |  |
| `Top` | `` | `2` |  |
| `Bottom` | `` | `3` |  |

## Implementation notes

Interactive multi-layer workflow graph canvas supporting pan &amp; zoom, coordinate transforms, native DrawingSurface vector grid and edge layers with directional arrowheads, animated running edge highlights, live port-to-port connection drafting, node dragging with snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.

## Accessibility and interaction

- Interactive multi-layer workflow graph canvas supporting pan &amp; zoom, coordinate transforms, native DrawingSurface vector grid and edge layers with directional arrowheads, animated running edge highlights, live port-to-port connection drafting, node dragging with snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.

## Motion

- Interactive multi-layer workflow graph canvas supporting pan &amp; zoom, coordinate transforms, native DrawingSurface vector grid and edge layers with directional arrowheads, animated running edge highlights, live port-to-port connection drafting, node dragging with snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.

## Responsive and platform behavior

- Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### AI Agent Orchestration Pipeline

Interactive node-graph workflow editor with typed ports, Bézier/orthogonal routing, layered auto-layout, zoom controls, minimap and live execution pulse simulation.

````csharp
var canvas = new WorkflowCanvas
{
    Graph = graph,
    GridStyle = WorkflowGridStyle.Dots,
    EdgeStyle = WorkflowEdgeStyle.Bezier,
};
canvas.Overlay =
[
    new WorkflowZoomControls { Target = canvas },
    new WorkflowMinimap { Target = canvas },
];
````

## Related

- [Dock layout](https://awaui.com/arc/components/dock-layout.md): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](https://awaui.com/arc/components/ribbon.md): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Rich text editor](https://awaui.com/arc/components/rich-text-editor.md): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](https://awaui.com/arc/components/spreadsheet-grid.md): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](https://awaui.com/arc/components/a2ui-surface.md): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source and validation

- `src/AwA.Arc.Workflow/WorkflowCanvas.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
