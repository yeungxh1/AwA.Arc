# Tree table

> Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.TreeTable`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/tree-table
- Canonical markdown: https://awaui.com/arc/components/tree-table.md
- Generated from AwA.Arc `0.3.11`
- React Arc design counterpart: https://uiarc.dev/components/tree-table (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.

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
new TreeTable
{
    Selectable = true,
    ShowSearch = true,
    ShowGuides = true,
    DefaultExpandedIds = ["src", "src-arc"],
    Columns = repositoryColumns,
    Rows = repositoryRows,
    SelectedIdsChanged = ids => selected = ids,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Caption` | `string?` | `null` | `set` | `configuration` | Optional table caption/aria-label. |
| `CascadeSelection` | `bool` | `true` | `set` | `configuration` | Cascades parent check state to descendants and computes indeterminate ancestors. |
| `Density` | `TreeTableDensity?` | `null` | `set` | `configuration` | Regular (44 px rows) or Compact (32 px rows); defaults to theme density. |
| `Editable` | `bool` | `false` | `set` | `configuration` | Enables inline cell editing across all non-aggregated columns (or leave false and mark individual Editable columns). |
| `EmptyMessage` | `string` | `"No rows to display."` | `set` | `configuration` | Message shown when Rows is empty or no rows match the active filter. |
| `FilterQuery` | `string?` | `null` | `set` | `configuration` | Controlled search query preserving matching descendants and their ancestor paths. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides theme motion level (Full, Reduced, Off). |
| `Overscan` | `int` | `4` | `set` | `configuration` | Extra rows realized above and below the visible viewport band. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Control-level read-only mode (distinct from per-row Disabled). Disables check toggles and cell edits while keeping expand/collapse and keyboard navigation active. |
| `SearchPlaceholder` | `string` | `"Filter rows..."` | `set` | `configuration` | Placeholder text for the built-in search input. |
| `Selectable` | `bool` | `false` | `set` | `configuration` | Displays tri-state selection checkboxes in the header and every row. |
| `ShowGuides` | `bool` | `true` | `set` | `configuration` | Renders 1 px per-level vertical indent guides with active-branch highlighting. |
| `ShowSearch` | `bool` | `false` | `set` | `configuration` | Displays a built-in ancestor-preserving filter bar above the sticky header. |
| `SortDirection` | `TreeTableSortDirection?` | `null` | `set` | `configuration` | Controlled active sort direction. |
| `SortKey` | `string?` | `null` | `set` | `configuration` | Controlled active sort column key. |
| `Striped` | `bool` | `false` | `set` | `configuration` | Alternates OKLCH-mixed subtle row striping. |
| `ViewportHeight` | `double?` | `null` | `set` | `configuration` | Explicit scroll viewport height in px (auto 440 px above VirtualizationThreshold). |
| `VirtualizationThreshold` | `int` | `40` | `set` | `configuration` | Row count above which virtualization automatically activates when ViewportHeight is null. |
| `Virtualized` | `bool` | `true` | `set` | `configuration` | Enables viewport row windowing so large trees materialize only visible rows. |
| `Columns` | `IReadOnlyList<TreeTableColumn>` | `[]` | `set` | `data` | Column definitions with optional sorting, fixed width, and right alignment. |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Initial expanded row IDs in uncontrolled mode. |
| `ExpandedIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Controlled expanded row IDs. When null, expansion state is managed internally. |
| `Rows` | `IReadOnlyList<TreeTableRow>` | `[]` | `set` | `data` | Hierarchical root rows with optional Children, Icon, Badge, and Disabled. |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Controlled selected row IDs. |
| `ExpandedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked when a row is expanded or collapsed. |
| `FilterQueryChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the search query changes. |
| `LoadChildrenAsync` | `Func<TreeTableRow, CancellationToken, Task<IReadOnlyList<TreeTableRow>>>?` | `null` | `set` | `callback` | Async callback invoked when expanding a row whose HasChildren is true and children are not yet loaded. |
| `OnCellCommit` | `Action<TreeTableCellEditEventArgs>?` | `null` | `set` | `callback` | Invoked when a cell edit is committed, undone, or redone. |
| `OnCellValidating` | `Action<TreeTableCellValidatingEventArgs>?` | `null` | `set` | `callback` | Invoked before committing a cell edit; set ErrorMessage to reject. |
| `OnReady` | `Action<TreeTable>?` | `null` | `set` | `callback` | Invoked once when the component is mounted for programmatic control or test inspection. |
| `OnRowActivated` | `Action<TreeTableRow>?` | `null` | `set` | `callback` | Invoked when a row is clicked or activated via Enter. |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked when the selection changes. |
| `SortChanged` | `Action<string, TreeTableSortDirection>?` | `null` | `set` | `callback` | Invoked when a sortable column header is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBranchId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active branch id state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of Build executions for performance verification. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `EditingCell` | `ValueTuple<string, string>?` | `not extracted` | `get` | `read-only` | Read-only editing cell state exposed by the component. |
| `EditingDraft` | `string` | `not extracted` | `get` | `read-only` | Read-only editing draft state exposed by the component. |
| `EditingError` | `string?` | `not extracted` | `get` | `read-only` | Read-only editing error state exposed by the component. |
| `FocusedRowId` | `string?` | `not extracted` | `get` | `read-only` | Read-only focused row id state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active animation timer state exposed by the component. |
| `IsEditing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is editing state exposed by the component. |
| `IsVirtualized` | `bool` | `not extracted` | `get` | `read-only` | Read-only is virtualized state exposed by the component. |
| `ProjectionCount` | `int` | `not extracted` | `get` | `read-only` | Read-only projection count state exposed by the component. |
| `RealizedFirstIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only realized first index state exposed by the component. |
| `RealizedLastIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only realized last index state exposed by the component. |
| `RealizedRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only realized row count state exposed by the component. |
| `TotalVisibleRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only total visible row count state exposed by the component. |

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

### `TreeTableAggregateKind` (enum)

Subtree roll-up aggregate function applied to a TreeTableColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Sum` | `` | `1` |  |
| `Avg` | `` | `2` |  |
| `Min` | `` | `3` |  |
| `Max` | `` | `4` |  |
| `Count` | `` | `5` |  |
| `Custom` | `` | `6` |  |

### `TreeTableCellContext` (record)

Context passed to CellTemplate when rendering a custom read-mode cell.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `TreeTableRow` | `` | Structured data supplied by the consuming application. |
| `Column` | `TreeTableColumn` | `` | Structured data supplied by the consuming application. |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Depth` | `int` | `` | Numeric value supplied by the consuming application. |
| `HasChildren` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsExpanded` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSelected` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsAggregated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEditable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `BeginEdit` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `TreeTableCellEditContext` (record)

Context passed to CellEditorTemplate when a TreeTable cell is actively being edited, providing the same draft / validation / commit / cancel lifecycle as `DataGrid`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `TreeTableRow` | `` | Structured data supplied by the consuming application. |
| `Column` | `TreeTableColumn` | `` | Structured data supplied by the consuming application. |
| `OriginalValue` | `string` | `` | Text data supplied by the consuming application. |
| `DraftValue` | `string` | `` | Text data supplied by the consuming application. |
| `Error` | `string?` | `` | Text data supplied by the consuming application. |
| `SetDraft` | `Action<string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Commit` | `Func<bool>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Cancel` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `TreeTableCellEditEventArgs` (class)

Event data raised when a TreeTable cell edit is committed, undone, or redone.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `TreeTableRow` | `` | Structured data supplied by the consuming application. |
| `Column` | `TreeTableColumn` | `` | Structured data supplied by the consuming application. |
| `OldValue` | `string` | `` | Text data supplied by the consuming application. |
| `NewValue` | `string` | `` | Text data supplied by the consuming application. |

### `TreeTableCellValidatingEventArgs` (class)

Event data raised before committing a TreeTable cell edit; set ErrorMessage to reject.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `TreeTableRow` | `` | Structured data supplied by the consuming application. |
| `Column` | `TreeTableColumn` | `` | Structured data supplied by the consuming application. |
| `OldValue` | `string` | `` | Text data supplied by the consuming application. |
| `NewValue` | `string` | `` | Text data supplied by the consuming application. |
| `ErrorMessage` | `string?` | `` | Non-empty validation error message that blocks commit and displays inline feedback. |

### `TreeTableColumn` (record)

Column definition for TreeTable.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Header` | `string` | `` | Text data supplied by the consuming application. |
| `AlignRight` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Sortable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Width` | `string?` | `` | Text data supplied by the consuming application. |
| `Aggregate` | `TreeTableAggregateKind` | `` | Structured data supplied by the consuming application. |
| `AggregateFormat` | `string?` | `` | Text data supplied by the consuming application. |
| `AggregateReducer` | `Func<IReadOnlyList<TreeTableRow>, string>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Editable` | `bool` | `` | Enables inline cell editing across all non-aggregated columns (or leave false and mark individual Editable columns). |
| `CellTemplate` | `Func<TreeTableCellContext, Node>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CellEditorTemplate` | `Func<TreeTableCellEditContext, Node>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Validator` | `Func<TreeTableRow, string, string>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `TreeTableDensity` (enum)

Row density mode for TreeTable matching TKCode.Arc's Regular and Compact tokens.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Regular` | `` | `0` |  |
| `Compact` | `` | `1` |  |

### `TreeTableRow` (record)

Hierarchical row item for TreeTable.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `` | Collection data supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreeTableRow>?` | `` | Collection data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `HasChildren` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TreeTableSortDirection` (enum)

Sort direction for TreeTable columns.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Ascending` | `` | `1` |  |
| `Descending` | `` | `2` |  |

## Implementation notes

High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers, crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons, Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering, full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.

## Accessibility and interaction

- Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers, crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons, Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering, full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers, crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons, Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering, full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.

## Performance

- High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers, crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons, Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering, full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Hierarchical tree-grid with guides, tri-state selection & search

1:1 Arc TreeTable featuring sticky sortable column headers, crisp per-level vertical indent guides with active-branch highlighting, rotating chevrons, Expand All / Collapse All toggle, cascading tri-state checkboxes, ancestor-preserving search, and full treegrid keyboard navigation.

````csharp
new TreeTable
{
    Selectable = true,
    ShowSearch = true,
    ShowGuides = true,
    DefaultExpandedIds = ["src", "src-arc"],
    Columns = repositoryColumns,
    Rows = repositoryRows,
    SelectedIdsChanged = ids => selected = ids,
};
````

### 2,000-node virtualized viewport (c5af74c8 windowing)

Expands all 2,000 nodes across 3 levels while materializing only the visible viewport band (~16 DOM rows) with cached flat projection and zero tree re-walks during scrolling.

````csharp
new TreeTable
{
    Selectable = true,
    ShowSearch = true,
    Virtualized = true,
    ViewportHeight = 340,
    DefaultExpandedIds = allExpandableIds,
    Columns = columns,
    Rows = twoThousandNodeTree,
};
````

### Striped quarterly budget rollup (Compact density)

OKLCH 2% stripe tint with right-aligned tabular numerals, Compact 32 px row geometry, and numeric-aware comma-formatted sorting.

````csharp
new TreeTable
{
    Striped = true,
    Density = TreeTableDensity.Compact,
    Caption = "FY26 Operating Budget by Division ($K)",
    DefaultExpandedIds = ["eng", "prod"],
    Columns = budgetColumns,
    Rows = budgetRows,
};
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](https://awaui.com/arc/components/number-filter-box.md): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source and validation

- `src/AwA.Arc.Tables/Tables/TreeTable.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
