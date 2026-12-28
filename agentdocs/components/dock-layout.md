# Dock layout

> IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.

## Identity

- Kind: `component`
- Section / category: `Components` / `Applications`
- Class: `AwA.Arc.Dock.DockLayout`
- Install package: `AwAUI.Arc.Dock`
- Gallery: https://awaui.com/arc/studio/dock-layout
- Canonical markdown: https://awaui.com/arc/components/dock-layout.md
- Generated from AwA.Arc `0.3.11`

## Agent selection contract

### Use this when
- Use when you need IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Dock
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Dock.ArcDockControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
var explorer = new DockPane("explorer", "Explorer", () => new Text("src/")) { Icon = ArcIcons.Folder, PreferredEdge = DockEdge.Left };
var mainDoc = new DockPane("doc-main", "Program.cs", () => new Text("Console.WriteLine();")) { Icon = ArcIcons.FileCode, IsDirty = true };
var terminal = new DockPane("terminal", "Terminal", () => new Text("$ dotnet build")) { Icon = ArcIcons.Terminal, PreferredEdge = DockEdge.Bottom };

var ws = new DockWorkspace
{
    Root = new DockSplit(DockOrientation.Horizontal,
        new DockGroup(DockGroupKind.Tool, explorer),
        new DockSplit(DockOrientation.Vertical,
            new DockDocumentArea(new DockGroup(DockGroupKind.Document, mainDoc)),
            new DockGroup(DockGroupKind.Tool, terminal))),
};
new DockLayout { Workspace = ws, Class = "w-full h-[460px]" };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `FloatingMode` | `DockFloatingMode` | `DockFloatingMode.Overlay` | `set` | `configuration` | Presentation mode for floating containers. |
| `FloatingWindowHost` | `IDockFloatingWindowHost?` | `null` | `set` | `configuration` | Optional platform host used to lift Window (and Auto) panes into native OS windows. When `null` and a multi-window AwAUI WindowManager is active, DockLayout automatically creates an AwAUIDockFloatingWindowHost. Falls back to built-in in-viewport overlay cards when native windows are unavailable. |
| `IsLocked` | `bool` | `false` | `set` | `configuration` | Locks all drag, resize, float, auto-hide, and close interactions. |
| `ShowDockIndicators` | `bool` | `true` | `set` | `configuration` | Shows the 5-way compass and edge drop indicators during drag operations (default true). |
| `Workspace` | `DockWorkspace?` | `null` | `set` | `configuration` | Root docking model owning splits, groups, floats, auto-hide strips and MRU stack. |
| `EmptyDocumentContent` | `Node?` | `null` | `set` | `slot` | Fallback node rendered inside an empty DockDocumentArea. |
| `OnActivePaneChanged` | `Action<DockPane>?` | `null` | `set` | `callback` | Callback invoked whenever the active pane changes. |
| `OnLayoutChanged` | `Action<DockLayoutChangedEventArgs>?` | `null` | `set` | `callback` | Callback invoked whenever the workspace layout changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the dock layout root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `DragSession` | `DockDragSession` | `not extracted` | `get` | `read-only` | Read-only drag session state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DockAutoHideEntry` (class)

An auto-hidden pane entry pinned to one edge of a DockWorkspace.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pane` | `DockPane` | `` | The auto-hidden pane. |
| `Edge` | `DockEdge` | `` | Edge strip hosting this entry. |
| `Extent` | `double` | `` | Remembered flyout width (for Left/Right) or height (for Top/Bottom) in logical pixels. |
| `PreviousGroupId` | `string?` | `` | Id of the group this pane belonged to before auto-hiding (used when pinning back). |
| `PreviousTabIndex` | `int` | `` | Tab index within the previous group before auto-hiding. |
| `IsExpanded` | `bool` | `` | True while this entry's flyout drawer is expanded. |

### `DockDocumentArea` (class)

Dedicated document workspace region inside a DockWorkspace. Holds its own root DockNode (splits and document DockGroups), remains present even when all document tabs are closed, and supports toggleable Tabbed vs Mdi mode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LayoutMode` | `DockDocumentLayoutMode` | `` | Active document layout mode (Tabbed or Mdi). |
| `MdiWindowStates` | `IReadOnlyDictionary<string, DockMdiWindowState>` | `` | Collection data supplied by the consuming application. |
| `Root` | `DockNode?` | `` | Root node (document DockGroup or DockSplit) inside this document area. |
| `ChildNodes` | `IEnumerable<DockNode>` | `` | Collection data supplied by the consuming application. |

### `DockDocumentLayoutMode` (enum)

Document presentation mode inside a DockDocumentArea.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Tabbed` | `` | `0` | Documents are arranged as tabbed groups and splits (default). |
| `Mdi` | `` | `1` | Documents are hosted as overlapping draggable/resizable MDI child windows. |

### `DockDragSession` (class)

Tracks an interactive dock drag operation: dragged pane or group, pointer coordinates, hovered group target and bounds, computed DockDropZone, preview ghost rectangle, commit to DockWorkspace, and cancellation (e.g. Escape).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsActive` | `bool` | `` | True while a drag session is active. |
| `HasPassedThreshold` | `bool` | `` | True once pointer travel exceeds DragThreshold. |
| `DragThreshold` | `float` | `` | Minimum logical pixel movement before showing dock indicators and committing a drag. |
| `DraggedPane` | `DockPane?` | `` | The pane being dragged (or active pane of the dragged group). |
| `DraggedGroup` | `DockGroup?` | `` | The group being dragged when IsGroupDrag is true. |
| `SourceGroup` | `DockGroup?` | `` | Original group the drag started from. |
| `SourceFloat` | `DockFloat?` | `` | Original floating container if the drag started from a floating card. |
| `IsGroupDrag` | `bool` | `` | True when dragging an entire group instead of a single tab. |
| `StartPosition` | `Point` | `` | Pointer position where the drag started (in layout-local coordinates). |
| `CurrentPosition` | `Point` | `` | Current pointer position (in layout-local coordinates). |
| `HoveredGroup` | `DockGroup?` | `` | Currently hovered target DockGroup, if any. |
| `HoveredGroupRect` | `Rect?` | `` | Bounds of HoveredGroup in layout-local coordinates. |
| `WorkspaceRect` | `Rect` | `` | Bounds of the overall dock workspace host in layout-local coordinates. |
| `ComputedDropZone` | `DockDropZone` | `` | Computed drop zone based on pointer position or explicit compass hover. |
| `PreviewRect` | `Rect?` | `` | Computed translucent preview ghost rectangle in layout-local coordinates. |
| `TargetTabIndex` | `int?` | `` | Optional target tab index when dropping into a group's tab strip. |
| `PointerId` | `long` | `` | Pointer ID captured for this drag session. |

### `DockDropZone` (enum)

Drop target zone computed during a dock drag operation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Center` | `` | `0` | Join the hovered group as a tab. |
| `Left` | `` | `1` | Split the hovered group and dock to its left. |
| `Right` | `` | `2` | Split the hovered group and dock to its right. |
| `Top` | `` | `3` | Split the hovered group and dock above it. |
| `Bottom` | `` | `4` | Split the hovered group and dock below it. |
| `RootLeft` | `` | `5` | Dock along the outer left edge of the entire workspace. |
| `RootRight` | `` | `6` | Dock along the outer right edge of the entire workspace. |
| `RootTop` | `` | `7` | Dock along the outer top edge of the entire workspace. |
| `RootBottom` | `` | `8` | Dock along the outer bottom edge of the entire workspace. |
| `Float` | `` | `9` | Detach into a floating window or card. |

### `DockEdge` (enum)

Edge of a DockLayout where auto-hide strips and edge-docked panes attach.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` | Split the hovered group and dock to its left. |
| `Right` | `` | `1` | Split the hovered group and dock to its right. |
| `Top` | `` | `2` | Split the hovered group and dock above it. |
| `Bottom` | `` | `3` | Split the hovered group and dock below it. |

### `DockFloat` (class)

A floating dock container with position, dimensions, z-order, floating mode, and its own root DockNode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier of this floating window/card. |
| `Title` | `string` | `` | Explicit title, or falls back to the active pane's title when empty. |
| `Root` | `DockNode?` | `` | Root dock node inside this floating window (cannot be a DockDocumentArea). |
| `X` | `double` | `` | Horizontal position in logical pixels. |
| `Y` | `double` | `` | Vertical position in logical pixels. |
| `Width` | `double` | `` | Width in logical pixels. |
| `Height` | `double` | `` | Height in logical pixels. |
| `Bounds` | `Rect` | `` | Bounding rectangle synchronized with X, Y, Width, and Height. |
| `ZOrder` | `int` | `` | Stacking z-order relative to sibling floating cards. |
| `IsMaximized` | `bool` | `` | Whether this floating container is maximized within the workspace. |
| `Mode` | `DockFloatingMode` | `` | Presentation mode for this floating container. |
| `Workspace` | `DockWorkspace?` | `` | Owning DockWorkspace, or null when detached. |

### `DockFloatingMode` (enum)

How floating panes are hosted inside DockLayout.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Automatically selects overlay cards or native windows depending on host capabilities. |
| `Window` | `` | `1` | Prefers dedicated floating window presentation. |
| `Overlay` | `` | `2` | Renders floating panes as raised overlay cards inside the layout bounds. |
| `Disabled` | `` | `3` | Disables floating panes. |

### `DockGroup` (class)

A tabbed group of DockPane items with one active pane displayed at a time.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Panes` | `IReadOnlyList<DockPane>` | `` | Collection data supplied by the consuming application. |
| `Kind` | `DockGroupKind` | `` | Role of this group (Tool or Document). |
| `IsDocumentGroup` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ActivePaneId` | `string?` | `` | Id of the active pane in this group, or null when empty. |
| `ActivePane` | `DockPane?` | `` | The active DockPane in this group, or null when empty. |
| `ChildNodes` | `IEnumerable<DockNode>` | `` | Collection data supplied by the consuming application. |

### `DockGroupKind` (enum)

Semantic role of a DockGroup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Tool` | `` | `0` | Tool window group (Explorer, Terminal, Inspector, etc.). |
| `Document` | `` | `1` | Document editor group inside a DockDocumentArea. |

### `DockLayoutChangeKind` (enum)

Category of mutation applied to a DockWorkspace.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Move` | `` | `0` |  |
| `Close` | `` | `1` |  |
| `Open` | `` | `2` |  |
| `Float` | `` | `3` | Detach into a floating window or card. |
| `Dock` | `` | `4` |  |
| `AutoHide` | `` | `5` |  |
| `Pin` | `` | `6` |  |
| `Resize` | `` | `7` |  |
| `Activate` | `` | `8` |  |
| `Maximize` | `` | `9` |  |
| `Restore` | `` | `10` |  |
| `Reorder` | `` | `11` |  |
| `Load` | `` | `12` |  |
| `Structure` | `` | `13` |  |

### `DockLayoutChangedEventArgs` (class)

Event arguments raised when a DockWorkspace mutates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `DockLayoutChangeKind` | `` | Structured data supplied by the consuming application. |
| `Pane` | `DockPane?` | `` | Structured data supplied by the consuming application. |

### `DockMdiWindowState` (class)

Persisted geometry and window chrome state for a document pane when a DockDocumentArea is in Mdi mode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PaneId` | `string` | `` | Text data supplied by the consuming application. |
| `X` | `double` | `` | Numeric value supplied by the consuming application. |
| `Y` | `double` | `` | Numeric value supplied by the consuming application. |
| `Width` | `double` | `` | Numeric value supplied by the consuming application. |
| `Height` | `double` | `` | Numeric value supplied by the consuming application. |
| `ZOrder` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsMinimized` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsMaximized` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DockNode` (class)

Abstract base class for nodes in a dock layout tree: DockSplit, DockGroup, or DockDocumentArea.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for this node. |
| `Weight` | `double` | `` | Proportional weight/share of this node relative to siblings inside a DockSplit. |
| `Size` | `double` | `` | Alias for Weight representing this node's proportional share. |
| `MinSize` | `double` | `` | Minimum extent in logical pixels along the parent split direction. |
| `Parent` | `DockNode?` | `` | Parent DockSplit or DockDocumentArea, or null if this node is a root. |
| `Workspace` | `DockWorkspace?` | `` | Structured data supplied by the consuming application. |
| `Float` | `DockFloat?` | `` | Structured data supplied by the consuming application. |
| `IsInDocumentArea` | `bool` | `` | True when this node is a DockDocumentArea or nested inside one. |
| `ChildNodes` | `IEnumerable<DockNode>` | `` | Direct child nodes of this node. |

### `DockPane` (class)

A dockable pane (tool panel or document tab) managed by a DockWorkspace.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique pane identifier used for activation, lookup, and layout serialization. |
| `Title` | `string` | `` | Display title shown in tabs, auto-hide strips, floating titlebars, and the pane switcher. |
| `Icon` | `SvgDocument?` | `` | Optional SVG glyph displayed alongside Title. |
| `ContentFactory` | `Func<Node>?` | `` | Lazy content factory invoked when rendering the active pane body. |
| `Content` | `Node?` | `` | Static content node used when ContentFactory is null. |
| `CanClose` | `bool` | `` | Whether the user can close this pane. |
| `CanFloat` | `bool` | `` | Whether the user can detach this pane into a floating window/card. |
| `CanAutoHide` | `bool` | `` | Whether the user can collapse this pane to an auto-hide strip. |
| `CanMaximize` | `bool` | `` | Whether this pane or its hosting group can be maximized. |
| `CanMove` | `bool` | `` | Whether this pane can be dragged or repositioned. |
| `CanDockAsDocument` | `bool` | `` | Whether a tool pane is allowed to dock inside a DockDocumentArea. |
| `IsPinned` | `bool` | `` | True when pinned (docked), false when unpinned/auto-hidden. |
| `IsDirty` | `bool` | `` | Indicates unsaved changes (renders a dirty indicator dot in the tab). |
| `IsModified` | `bool` | `` | Alias for IsDirty. |
| `PreferredEdge` | `DockEdge?` | `` | Preferred edge when auto-hiding or placing a tool pane without an explicit target. |
| `PreferredSize` | `double` | `` | Preferred width or height in logical pixels when auto-hidden or edge-docked. |
| `State` | `DockPaneState` | `` | Current docking state (Docked, AutoHidden, or Floating). |
| `Group` | `DockGroup?` | `` | The DockGroup currently hosting this pane, or null when auto-hidden/detached. |
| `AutoHideEdge` | `DockEdge?` | `` | The edge strip hosting this pane when State is AutoHidden. |
| `Metadata` | `IDictionary<string, string>` | `` | Collection data supplied by the consuming application. |

### `DockWorkspace` (class)

Root model and layout mutation engine for an IDE-style docking workspace: manages the main split/group/document tree, floating containers, four auto-hide edge strips, active flyout drawer, maximized pane/group state, MRU activation history, normalization, and change notifications.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Root` | `DockNode?` | `` | Main dock tree root (DockSplit, DockGroup, or DockDocumentArea). |
| `DocumentArea` | `DockDocumentArea?` | `` | Structured data supplied by the consuming application. |
| `Floats` | `IReadOnlyList<DockFloat>` | `` | Collection data supplied by the consuming application. |
| `LeftAutoHide` | `IReadOnlyList<DockAutoHideEntry>` | `` | Collection data supplied by the consuming application. |
| `RightAutoHide` | `IReadOnlyList<DockAutoHideEntry>` | `` | Collection data supplied by the consuming application. |
| `TopAutoHide` | `IReadOnlyList<DockAutoHideEntry>` | `` | Collection data supplied by the consuming application. |
| `BottomAutoHide` | `IReadOnlyList<DockAutoHideEntry>` | `` | Collection data supplied by the consuming application. |
| `ExpandedFlyout` | `DockAutoHideEntry?` | `` | Structured data supplied by the consuming application. |
| `ActivePaneId` | `string?` | `` | Text data supplied by the consuming application. |
| `ActivePane` | `DockPane?` | `` | Structured data supplied by the consuming application. |
| `MaximizedPaneId` | `string?` | `` | Text data supplied by the consuming application. |
| `MaximizedGroupId` | `string?` | `` | Text data supplied by the consuming application. |
| `IsMaximized` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ActivationHistory` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Top-level IDE-style docking layout component: orchestrates the four auto-hide edge strips, recursive split/group/document workspace tree, maximized pane/group view, floating windows/cards, expanded auto-hide flyout drawer, drag-and-drop indicator overlay, MRU DockPaneSwitcher, and workspace keyboard shortcuts (`Ctrl+Tab`, `Ctrl+Shift+Tab`, `Escape`).

## Accessibility and interaction

- Top-level IDE-style docking layout component: orchestrates the four auto-hide edge strips, recursive split/group/document workspace tree, maximized pane/group view, floating windows/cards, expanded auto-hide flyout drawer, drag-and-drop indicator overlay, MRU DockPaneSwitcher, and workspace keyboard shortcuts (`Ctrl+Tab`, `Ctrl+Shift+Tab`, `Escape`).

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- Top-level IDE-style docking layout component: orchestrates the four auto-hide edge strips, recursive split/group/document workspace tree, maximized pane/group view, floating windows/cards, expanded auto-hide flyout drawer, drag-and-drop indicator overlay, MRU DockPaneSwitcher, and workspace keyboard shortcuts (`Ctrl+Tab`, `Ctrl+Shift+Tab`, `Escape`).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive IDE Workspace

Full IDE docking workspace with Explorer, Search, multi-tab Document Area, Terminal, Output, auto-hide Outline, floating panels, Ctrl+Tab MRU switcher and AOT JSON layout persistence.

````csharp
var explorer = new DockPane("explorer", "Explorer", () => new Text("src/")) { Icon = ArcIcons.Folder, PreferredEdge = DockEdge.Left };
var mainDoc = new DockPane("doc-main", "Program.cs", () => new Text("Console.WriteLine();")) { Icon = ArcIcons.FileCode, IsDirty = true };
var terminal = new DockPane("terminal", "Terminal", () => new Text("$ dotnet build")) { Icon = ArcIcons.Terminal, PreferredEdge = DockEdge.Bottom };

var ws = new DockWorkspace
{
    Root = new DockSplit(DockOrientation.Horizontal,
        new DockGroup(DockGroupKind.Tool, explorer),
        new DockSplit(DockOrientation.Vertical,
            new DockDocumentArea(new DockGroup(DockGroupKind.Document, mainDoc)),
            new DockGroup(DockGroupKind.Tool, terminal))),
};
new DockLayout { Workspace = ws, Class = "w-full h-[460px]" };
````

## Related

- [Ribbon](https://awaui.com/arc/components/ribbon.md): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](https://awaui.com/arc/components/workflow-canvas.md): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](https://awaui.com/arc/components/rich-text-editor.md): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](https://awaui.com/arc/components/spreadsheet-grid.md): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](https://awaui.com/arc/components/a2ui-surface.md): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source and validation

- `src/AwA.Arc.Dock/Components/DockLayout.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
