# Tree view

> Hierarchical collapsible tree with rotating chevrons and accent selection highlight.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.TreeView`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/tree-view
- Canonical markdown: https://awaui.com/arc/components/tree-view.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/tree-view (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need hierarchical collapsible tree with rotating chevrons and accent selection highlight.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new TreeView
{
    DefaultExpandedIds = ["src", "pickers"],
    SelectedId = "color-picker",
    Items =
    [
        new("src", "src/AwA.Arc", ArcIcons.Folder,
        [
            new("pickers", "Pickers", ArcIcons.Folder,
            [
                new("calendar", "Calendar.cs", ArcIcons.FileCode),
                new("color-picker", "ColorPicker.cs", ArcIcons.FileCode),
            ]),
        ]),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<TreeView Items="@_items"
          DefaultExpandedIds="@(new[] { "root", "pickers", "charts" })"
          SelectedId="@_selected.Value"
          SelectedIdChanged="@(id => _selected.Value = id)" />

@code {
    readonly State<string> _selected = new("color-picker");
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Draggable` | `bool` | `false` | `set` | `configuration` | Enables drag-and-drop move/reparent between directories. |
| `EmptyMessage` | `string` | `"No matching items."` | `set` | `configuration` | Message shown when the tree is empty or no items match the search filter. |
| `FilterQuery` | `string?` | `null` | `set` | `configuration` | Controlled search filter query. When null, filtering is managed internally. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override. |
| `SearchPlaceholder` | `string` | `"Search files..."` | `set` | `configuration` | Placeholder text for the built-in search input. |
| `SelectedId` | `string?` | `null` | `set` | `configuration` | Controlled selected item Id. Leave null for uncontrolled mode. |
| `ShowGuides` | `bool` | `true` | `set` | `configuration` | Shows subtle vertical parent branch guide hairlines when true (default: true). |
| `ShowIcons` | `bool` | `true` | `set` | `configuration` | Shows folder and file icons when true (default: true). |
| `ShowSearch` | `bool` | `false` | `set` | `configuration` | Shows a built-in ancestor-preserving search input above the tree. |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Item Ids expanded on initial render. |
| `Items` | `IReadOnlyList<TreeNodeItem>` | `Empty` | `set` | `data` | Root tree items supporting recursive Children and Lucide Icon. |
| `CanDrop` | `Func<TreeNodeItem, TreeNodeItem, bool>?` | `null` | `set` | `callback` | Optional validation callback `(draggedNode, targetParentOrNull) =&gt; allowDrop` for drag-and-drop reparenting. |
| `ContextMenuItems` | `Func<TreeNodeItem, IReadOnlyList<ArcMenuItem>>?` | `null` | `set` | `callback` | Optional per-node context menu item factory invoked on right-click or `Shift+F10`/`ContextMenu` key. |
| `FilterQueryChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the search query changes. |
| `LoadChildrenAsync` | `Func<TreeNodeItem, CancellationToken, Task<IReadOnlyList<TreeNodeItem>>>?` | `null` | `set` | `callback` | Async callback invoked when expanding a node whose HasChildren is true and children are not yet loaded. |
| `OnMoveNode` | `Action<TreeNodeItem, TreeNodeItem>?` | `null` | `set` | `callback` | Invoked when a node is moved to a new parent directory (or `null` for root). |
| `OnReady` | `Action<TreeView>?` | `null` | `set` | `callback` | Optional lifecycle callback invoked once mounted. |
| `SelectedIdChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback fired whenever a tree node is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the tree panel. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ContextMenuNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only context menu node id state exposed by the component. |
| `DirectFilterMatchCount` | `int` | `not extracted` | `get` | `read-only` | Read-only direct filter match count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMenuItem` (record)

Data model for an item or separator inside Arc dropdown, context, and user menus.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Danger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `FileNodeStatus` (enum)

File or directory status badge displayed in TreeView.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Synced` | `` | `1` |  |
| `Syncing` | `` | `2` |  |
| `Modified` | `` | `3` |  |
| `Conflict` | `` | `4` |  |
| `ReadOnly` | `` | `5` |  |
| `Error` | `` | `6` |  |

### `TreeNodeItem` (record)

Hierarchical item for TreeView.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreeNodeItem>?` | `` | Collection data supplied by the consuming application. |
| `HasChildren` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Status` | `FileNodeStatus` | `` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Metadata` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Collapsible hierarchical tree navigation list (1:1 port of official Arc UI `uiarc.dev/components/tree-view`): Features smooth accordion expand/collapse row height springs (`0 ↔ 38px` via Smooth), staggered horizontal enter/exit slide (`x: -6px → 0`, `35ms` stagger), branch guide hairline reveal, gliding Morph selection highlight pill, snappy spring-rotated chevrons (`0° ↔ 90°`), folder open/close icon pop (`scale 0.6 → 1`), OKLAB file-type icon tints (`.cs/.ts/.tsx`, `.css/.axaml`, `.md`, `.json`), full WAI-ARIA tree keyboard navigation, and zero per-frame DOM rebuilds or idle timers.

Keep DefaultExpandedIds focused on the active path so deep repositories remain calm on initial render.

## Accessibility and interaction

- Collapsible hierarchical tree navigation list (1:1 port of official Arc UI `uiarc.dev/components/tree-view`): Features smooth accordion expand/collapse row height springs (`0 ↔ 38px` via Smooth), staggered horizontal enter/exit slide (`x: -6px → 0`, `35ms` stagger), branch guide hairline reveal, gliding Morph selection highlight pill, snappy spring-rotated chevrons (`0° ↔ 90°`), folder open/close icon pop (`scale 0.6 → 1`), OKLAB file-type icon tints (`.cs/.ts/.tsx`, `.css/.axaml`, `.md`, `.json`), full WAI-ARIA tree keyboard navigation, and zero per-frame DOM rebuilds or idle timers.
- Keep DefaultExpandedIds focused on the active path so deep repositories remain calm on initial render.

## Motion

- Collapsible hierarchical tree navigation list (1:1 port of official Arc UI `uiarc.dev/components/tree-view`): Features smooth accordion expand/collapse row height springs (`0 ↔ 38px` via Smooth), staggered horizontal enter/exit slide (`x: -6px → 0`, `35ms` stagger), branch guide hairline reveal, gliding Morph selection highlight pill, snappy spring-rotated chevrons (`0° ↔ 90°`), folder open/close icon pop (`scale 0.6 → 1`), OKLAB file-type icon tints (`.cs/.ts/.tsx`, `.css/.axaml`, `.md`, `.json`), full WAI-ARIA tree keyboard navigation, and zero per-frame DOM rebuilds or idle timers.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Keep DefaultExpandedIds focused on the active path so deep repositories remain calm on initial render.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### File tree

Collapsible hierarchical navigation tree with Lucide icons, rotating chevrons, and accent selection highlight.

````csharp
new TreeView
{
    DefaultExpandedIds = ["src", "pickers"],
    SelectedId = "color-picker",
    Items =
    [
        new("src", "src/AwA.Arc", ArcIcons.Folder,
        [
            new("pickers", "Pickers", ArcIcons.Folder,
            [
                new("calendar", "Calendar.cs", ArcIcons.FileCode),
                new("color-picker", "ColorPicker.cs", ArcIcons.FileCode),
            ]),
        ]),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<TreeView Items="@_items"
          DefaultExpandedIds="@(new[] { "root", "pickers", "charts" })"
          SelectedId="@_selected.Value"
          SelectedIdChanged="@(id => _selected.Value = id)" />

@code {
    readonly State<string> _selected = new("color-picker");
}
````

### Docs repository browser

Use TreeView in uncontrolled mode by omitting SelectedId for lightweight documentation sidebars.

````csharp
new TreeView
{
    Items = docsItems,
    DefaultExpandedIds = ["docs", "components"],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<TreeView Items="@_docsTree" DefaultExpandedIds="@(new[] { "docs", "components" })" />
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.

## Source and validation

- `src/AwA.Arc.Tables/Tables/TreeView.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
