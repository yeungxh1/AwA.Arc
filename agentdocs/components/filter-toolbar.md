# Filter toolbar

> Active filter chips paired with a two-step FilterMenu, search input and Clear all.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.FilterToolbar`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/filter-toolbar
- Canonical markdown: https://awaui.com/arc/components/filter-toolbar.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/filter-toolbar (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need active filter chips paired with a two-step FilterMenu, search input and Clear all.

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
new FilterToolbar
{
    Fields = issueFields,
    ActiveFilters = activeFilters,
    FiltersChanged = next => activeFilters = next,
    SearchQuery = query,
    SearchQueryChanged = q => query = q,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AddFilterLabel` | `string` | `"Add filter"` | `set` | `configuration` | Label for the Add filter trigger. |
| `ClearAllLabel` | `string` | `"Clear all"` | `set` | `configuration` | Label for the Clear all button. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables the trigger button. |
| `SearchPlaceholder` | `string` | `"Search..."` | `set` | `configuration` | Placeholder for the search input. |
| `SearchQuery` | `string?` | `null` | `set` | `configuration` | Controlled search text. |
| `ShowSearch` | `bool` | `true` | `set` | `configuration` | Shows the inline search input when true (default true). |
| `ActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | `set` | `data` | Currently applied filter chips (highlighted with check indicators). |
| `DefaultActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | `set` | `data` | Initial active filter chips in uncontrolled mode. |
| `Fields` | `IReadOnlyList<FilterField>` | `[]` | `set` | `data` | Filterable fields available inside the two-step Add filter menu. |
| `Actions` | `NodeList?` | `null` | `set` | `slot` | Trailing toolbar action buttons. |
| `FiltersChanged` | `Action<IReadOnlyList<FilterChip>>?` | `null` | `set` | `callback` | Raised when chips are added, removed, or cleared. |
| `SearchQueryChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the search query changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `FilterChip` (record)

An applied filter chip shown in FilterToolbar (e.g. "Status: Open").

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `string?` | `` | Primary value carried by the model. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |

### `FilterField` (record)

A filterable field exposed in FilterMenu and FilterToolbar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Options` | `IReadOnlyList<FilterOption>` | `` | Collection data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |

### `FilterOption` (record)

One selectable option under a FilterField.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Hint` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Arc filter toolbar combining removable active filter chips, an Add filter FilterMenu, optional search input, and a Clear all action.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live issue table powered by FilterToolbar

Add or remove structured filter chips and type in the search bar to filter the live issue list immediately.

````csharp
new FilterToolbar
{
    Fields = issueFields,
    ActiveFilters = activeFilters,
    FiltersChanged = next => activeFilters = next,
    SearchQuery = query,
    SearchQueryChanged = q => query = q,
};
````

### Custom actions & standalone FilterMenu

Append export/view actions to the toolbar strip, or hide the search input for chip-only filtering.

````csharp
new FilterToolbar
{
    ShowSearch = false,
    Fields = envFields,
    Actions = [new Button { Size = ControlSize.Small, Children = [new Text("Export CSV")] }],
};
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](https://awaui.com/arc/components/number-filter-box.md): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source and validation

- `src/AwA.Arc.Tables/Tables/FilterToolbar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
