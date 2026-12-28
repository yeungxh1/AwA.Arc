# Table

> Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.Table`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/table
- Canonical markdown: https://awaui.com/arc/components/table.md
- Generated from AwA.Arc `0.3.11`
- React Arc design counterpart: https://uiarc.dev/components/sortable-data-table (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.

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
new Table
{
    Caption = "Project health",
    Columns = columns,
    Rows = rows,
    DefaultSortKey = "score",
    DefaultSortDirection = TableSortDirection.Descending,
    Selectable = true,
    ResizableColumns = true,
    ItemNameOne = "project",
    ItemNameOther = "projects",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Bordered` | `bool` | `false` | `set` | `configuration` | Adds vertical cell dividers between columns. |
| `Caption` | `string` | `"Data table"` | `set` | `configuration` | Accessible table caption / aria-label. |
| `ClearSelectionLabel` | `string` | `"Clear selection"` | `set` | `configuration` | Label of the Clear selection button in the footer. |
| `DefaultSortDirection` | `TableSortDirection` | `TableSortDirection.Ascending` | `set` | `configuration` | Initial uncontrolled sort direction used with DefaultSortKey (defaults to Ascending). |
| `DefaultSortKey` | `string?` | `null` | `set` | `configuration` | Initial uncontrolled sort column key applied once on first build (matching official Arc `defaultSort`). |
| `Density` | `TableDensity` | `TableDensity.Default` | `set` | `configuration` | Row and header density preset (Default / Compact / Comfortable). |
| `EmptyText` | `string` | `"No rows to display."` | `set` | `configuration` | Message shown when there are no visible rows. |
| `EstimatedRowHeight` | `double?` | `null` | `set` | `configuration` | Optional fixed row height override used by the virtualizer. |
| `ExternalSort` | `bool` | `false` | `set` | `configuration` | When true, displays sort indicators and invokes SortChanged without reordering Rows (for server-side / SQL sorting). |
| `FillHeight` | `bool` | `false` | `set` | `configuration` | When true, stretches the scroller and body via flex (`flex-1 min-h-0`) to fill the parent height without fixed pixel height overflow. |
| `FilterQuery` | `string?` | `null` | `set` | `configuration` | Optional substring filter applied across row IDs and cell values (cached in view index). |
| `Hoverable` | `bool` | `true` | `set` | `configuration` | Highlights rows on pointer hover (default `true`). |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Displays a loading skeleton (when empty) or a loading veil over existing rows. |
| `IsSortClearable` | `bool` | `true` | `set` | `configuration` | When true (default), a third click on a sorted column clears the sort; when false, toggles Asc/Desc. |
| `ItemNameOne` | `string` | `"row"` | `set` | `configuration` | Singular item noun in the footer count line (default `"row"`). |
| `ItemNameOther` | `string` | `"rows"` | `set` | `configuration` | Plural item noun in the footer count line (default `"rows"`). |
| `LoadingMessage` | `string` | `"Loading rows"` | `set` | `configuration` | Label shown alongside the loading indicator. |
| `MaxHeight` | `double?` | `null` | `set` | `configuration` | Optional fixed viewport height (in logical pixels) for internal vertical scrolling. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance with zero idle timers. |
| `OverscanRows` | `int` | `6` | `set` | `configuration` | Number of overscan rows materialized above and below the visible viewport. |
| `ResizableColumns` | `bool` | `false` | `set` | `configuration` | Enables pointer-drag column resizing on headers. |
| `SelectAllLabel` | `string` | `"Select all rows"` | `set` | `configuration` | Accessible name of the Select-All checkbox in the header. |
| `Selectable` | `bool` | `false` | `set` | `configuration` | Enables the checkbox column, multi-select, Shift-click range selection, and footer count/Clear bar. |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Controlled single-selected source row index. |
| `SelectedNoun` | `string` | `"selected"` | `set` | `configuration` | Noun used when rows are selected in the footer count line (default `"selected"`). |
| `SelectionMode` | `TableSelectionMode?` | `null` | `set` | `configuration` | Explicit selection mode override. Defaults to Multiple when Selectable is true, else Single when SelectedIndex or SelectedIndexChanged is set. |
| `SelectsOnRowClick` | `bool` | `true` | `set` | `configuration` | When true (default), clicking anywhere on a row toggles selection; when false, only the checkbox does. |
| `ShowFooter` | `bool?` | `null` | `set` | `configuration` | Controls footer visibility. Null shows the footer automatically when Selectable is true or Footer is provided. |
| `SkeletonRows` | `int` | `5` | `set` | `configuration` | Number of skeleton placeholder rows rendered when loading with no data. |
| `SortDirection` | `TableSortDirection?` | `null` | `set` | `configuration` | Controlled active sort direction. |
| `SortKey` | `string?` | `null` | `set` | `configuration` | Controlled active sort column key. |
| `StickyHeader` | `bool` | `true` | `set` | `configuration` | Keeps the header pinned above the scrollable table body (default `true`). |
| `Striped` | `bool` | `false` | `set` | `configuration` | Alternates subtle OKLCH zebra shading across visible rows. |
| `Virtualize` | `bool?` | `null` | `set` | `configuration` | Controls viewport row virtualization. Null enables virtualization automatically above VirtualizationThreshold rows. |
| `Columns` | `IReadOnlyList<TableColumn>` | `[]` | `set` | `data` | Column definitions supporting Alignment, Width, MinWidth, Sortable, Resizable, IsNumeric, and custom Comparer. |
| `Rows` | `IReadOnlyList<TableRow>` | `[]` | `set` | `data` | Row records with stable Id, string Cells, optional custom Node CellNodes, and Disabled flag. |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Controlled set of selected row IDs for multi-select mode. |
| `Footer` | `Node?` | `null` | `set` | `slot` | Optional custom footer summary or pagination node rendered inside the footer bar. |
| `FilterPredicate` | `Func<TableRow, bool>?` | `null` | `set` | `callback` | Optional predicate filter applied before sorting (cached in view index). |
| `OnReady` | `Action<Table>?` | `null` | `set` | `callback` | Optional callback invoked once after the first build with this Table instance. |
| `OnRowActivated` | `Action<TableRow, int>?` | `null` | `set` | `callback` | Invoked when a row is activated via Enter or double-click (passes row and original source index). |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked whenever the multi-selection changes, passing selected row IDs in display order. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked when a row is selected in single-select mode (passes the original source index). |
| `SortChanged` | `Action<string, TableSortDirection>?` | `null` | `set` | `callback` | Invoked when the user changes sort column or direction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer table container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSortDirection` | `TableSortDirection` | `not extracted` | `get` | `read-only` | Read-only active sort direction state exposed by the component. |
| `ActiveSortKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only active sort key state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `FocusedDisplayIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only focused display index state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active animation timer state exposed by the component. |
| `IsVirtualized` | `bool` | `not extracted` | `get` | `read-only` | Read-only is virtualized state exposed by the component. |
| `SelectedCount` | `int` | `not extracted` | `get` | `read-only` | Number of currently selected rows. |
| `TotalRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only total row count state exposed by the component. |
| `VisibleEndIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only visible end index state exposed by the component. |
| `VisibleRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only visible row count state exposed by the component. |
| `VisibleStartIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only visible start index state exposed by the component. |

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

### `TableColumn` (record)

Column specification for Table.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Header` | `string` | `` | Text data supplied by the consuming application. |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `AlignRight` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Sortable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Alignment` | `TableColumnAlignment?` | `` | Structured data supplied by the consuming application. |
| `Width` | `string?` | `` | Text data supplied by the consuming application. |
| `MinWidth` | `double?` | `` | Structured data supplied by the consuming application. |
| `Resizable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsNumeric` | `bool?` | `` | Structured data supplied by the consuming application. |
| `Comparer` | `Func<string, string, int>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `EffectiveAlignment` | `TableColumnAlignment` | `` | Structured data supplied by the consuming application. |

### `TableColumnAlignment` (enum)

Horizontal text and content alignment for a TableColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Center` | `` | `1` |  |
| `Right` | `` | `2` |  |

### `TableDensity` (enum)

Vertical row and cell density preset for Table.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` | Standard Arc density (44px header, 52px rows, 16px inline padding). |
| `Compact` | `` | `1` | Compact Arc density (34px header, 36px rows, 12px inline padding). |
| `Comfortable` | `` | `2` | Comfortable density (48px header, 56px rows, 18px inline padding). |

### `TableRow` (record)

Row specification for Table with string cell values and optional custom Node overrides.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `` | Collection data supplied by the consuming application. |
| `CellNodes` | `IReadOnlyDictionary<string, Node>?` | `` | Collection data supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TableSelectionMode` (enum)

Row selection mode for Table.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Rows preserve their original source order. |
| `Single` | `` | `1` |  |
| `Multiple` | `` | `2` |  |

### `TableSortDirection` (enum)

Sort direction of a Table column.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Rows preserve their original source order. |
| `Ascending` | `` | `1` |  |
| `Descending` | `` | `2` |  |

## Implementation notes

1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single &amp; multi-row selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing, density/bordered/striped modes, empty &amp; loading skeleton states, footer summary / pagination slot, full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for 5,000+ rows.

## Accessibility and interaction

- 1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single &amp; multi-row selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing, density/bordered/striped modes, empty &amp; loading skeleton states, footer summary / pagination slot, full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for 5,000+ rows.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- 1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single &amp; multi-row selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing, density/bordered/striped modes, empty &amp; loading skeleton states, footer summary / pagination slot, full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for 5,000+ rows.

## Performance

- 1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single &amp; multi-row selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing, density/bordered/striped modes, empty &amp; loading skeleton states, footer summary / pagination slot, full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for 5,000+ rows.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Click any sortable header to smoothly glide rows with Arc Smooth FLIP spring physics, use Select-All or Shift-click for range selection, drag column edges to resize, or navigate with Arrow/Home/End/PageUp/PageDown/Space/Escape.

````csharp
new Table
{
    Caption = "Project health",
    Columns = columns,
    Rows = rows,
    DefaultSortKey = "score",
    DefaultSortDirection = TableSortDirection.Descending,
    Selectable = true,
    ResizableColumns = true,
    ItemNameOne = "project",
    ItemNameOther = "projects",
};
````

### 5,000-Row Virtualized Dataset

Automatically activates O(1) viewport windowing above 60 rows so 5,000+ records mount and scroll smoothly without materializing 5,000 DOM rows. Includes memoized natural/numeric sorting and live search.

````csharp
new Table
{
    Columns = columns,
    Rows = fiveThousandRows,
    MaxHeight = 320,
    Density = TableDensity.Compact,
    Selectable = true,
    Striped = true,
};
````

## Related

- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](https://awaui.com/arc/components/number-filter-box.md): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source and validation

- `src/AwA.Arc.Tables/Tables/Table.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
