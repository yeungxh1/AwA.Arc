# Reorderable list

> Drag-and-drop and keyboard reorderable list with grip handles and move controls.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.ReorderableList`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/reorderable-list
- Canonical markdown: https://awaui.com/arc/components/reorderable-list.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/reorderable-list (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need drag-and-drop and keyboard reorderable list with grip handles and move controls.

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
new ReorderableList
{
    Items = tasks,
    ItemsChanged = next => tasks = next,
    OnReorder = (from, to) => Log($"Moved {from} → {to}"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | `set` | `configuration` | Accessible label for the reorderable list. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables all reordering. |
| `ShowMoveButtons` | `bool` | `true` | `set` | `configuration` | Displays accessible up/down reorder buttons. |
| `Items` | `IReadOnlyList<ReorderableListItem>` | `[]` | `set` | `data` | Ordered items rendered in the list. |
| `ItemsChanged` | `Action<IReadOnlyList<ReorderableListItem>>?` | `null` | `set` | `callback` | Called with the reordered list. |
| `OnReorder` | `Action<int, int>?` | `null` | `set` | `callback` | Called with (fromIndex, toIndex) after a move. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root list container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ReorderableListItem` (record)

Item model for ReorderableList.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string?` | `` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Disabled` | `bool` | `` | Disables all drag and keyboard reordering. |

## Implementation notes

Interactive reorderable list supporting pointer drag-and-drop, keyboard Alt+Arrow reordering, and accessible move-up / move-down controls.

## Accessibility and interaction

- Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- Interactive reorderable list supporting pointer drag-and-drop, keyboard Alt+Arrow reordering, and accessible move-up / move-down controls.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Interactive reorderable list supporting pointer drag-and-drop, keyboard Alt+Arrow reordering, and accessible move-up / move-down controls.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive sprint priority queue

Reorder roadmap items via move buttons, drag handles, or Alt+Arrow keys while observing live index transitions.

````csharp
new ReorderableList
{
    Items = tasks,
    ItemsChanged = next => tasks = next,
    OnReorder = (from, to) => Log($"Moved {from} → {to}"),
};
````

### Locked steps & disabled list

Pin mandatory pipeline stages using Disabled = true on individual items or lock the entire list.

````csharp
new ReorderableList
{
    Items = [new("lint", "Static analysis", Disabled: true), new("unit", "Unit tests")],
};
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](https://awaui.com/arc/components/number-filter-box.md): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source and validation

- `src/AwA.Arc.Tables/Tables/ReorderableList.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
