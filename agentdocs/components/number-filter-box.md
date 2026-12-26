# Number filter box

> Numeric comparison filter supporting single values and Between (a..b) ranges.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.NumberFilterBox`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/number-filter-box
- Canonical markdown: https://awaui.com/arc/components/number-filter-box.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/number-filter-box (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need numeric comparison filter supporting single values and Between (a..b) ranges.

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
new NumberFilterBox
{
    Label = "P95 latency",
    Operator = op,
    OperatorChanged = o => op = o,
    Value = lower,
    UpperValue = upper,
    Unit = "ms",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultOperator` | `NumberFilterOperator` | `NumberFilterOperator.GreaterThanOrEqual` | `set` | `configuration` | Initial uncontrolled operator (default GreaterThanOrEqual). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables editing and operator cycling. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional label rendered above the filter box. |
| `Operator` | `NumberFilterOperator?` | `null` | `set` | `configuration` | Controlled comparison operator. |
| `Placeholder` | `string` | `"Value"` | `set` | `configuration` | Placeholder for the primary input. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Trailing unit suffix displayed inside the numeric input. |
| `UpperPlaceholder` | `string` | `"Max"` | `set` | `configuration` | Placeholder for the upper bound input in Between mode. |
| `UpperValue` | `double?` | `null` | `set` | `configuration` | Upper bound numeric value used when Operator is Between. |
| `Value` | `double?` | `null` | `set` | `configuration` | Primary numeric value (or minimum bound when Between). |
| `OperatorChanged` | `Action<NumberFilterOperator>?` | `null` | `set` | `callback` | Invoked when the comparison operator changes. |
| `UpperValueChanged` | `Action<double?>?` | `null` | `set` | `callback` | Invoked when the upper bound changes in Between mode. |
| `ValueChanged` | `Action<double?>?` | `null` | `set` | `callback` | Invoked when the primary value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `NumberFilterOperator` (enum)

Numeric comparison operator for NumberFilterBox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Equals` | `` | `0` |  |
| `NotEquals` | `` | `1` |  |
| `GreaterThan` | `` | `2` |  |
| `GreaterThanOrEqual` | `` | `3` |  |
| `LessThan` | `` | `4` |  |
| `LessThanOrEqual` | `` | `5` |  |
| `Between` | `` | `6` |  |

## Implementation notes

Compact numeric filter box with cycling comparison operator (=, !=, >, >=, &lt;, &lt;=, Between), single or dual min/max range inputs, optional unit adornment, and one-click reset.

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

### Live latency filter with Between range

Switch operators (=, !=, >, >=, <, <=, Between) to filter live endpoint latencies in milliseconds.

````csharp
new NumberFilterBox
{
    Label = "P95 latency",
    Operator = op,
    OperatorChanged = o => op = o,
    Value = lower,
    UpperValue = upper,
    Unit = "ms",
};
````

### Single-bound operators & units

Pair with units such as ms, USD, or % for financial and SLA threshold queries.

````csharp
new NumberFilterBox { Label = "Order amount", DefaultOperator = NumberFilterOperator.GreaterThanOrEqual, Value = 150, Unit = "USD" };
new NumberFilterBox { Label = "Bandwidth window", DefaultOperator = NumberFilterOperator.Between, Value = 100, UpperValue = 800, Unit = "Mbps" };
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.

## Source and validation

- `src/AwA.Arc.Tables/Tables/NumberFilterBox.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
