# Text filter box

> Compact text filter input with cycling string comparison operator pill.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.TextFilterBox`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/text-filter-box
- Canonical markdown: https://awaui.com/arc/components/text-filter-box.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/text-filter-box (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need compact text filter input with cycling string comparison operator pill.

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
new TextFilterBox
{
    Label = "Service name",
    Value = query,
    ValueChanged = v => query = v,
    Operator = op,
    OperatorChanged = next => op = next,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultOperator` | `TextFilterOperator` | `TextFilterOperator.Contains` | `set` | `configuration` | Initial uncontrolled operator (default Contains). |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial uncontrolled filter text. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional field label rendered above the filter box. |
| `Operator` | `TextFilterOperator?` | `null` | `set` | `configuration` | Controlled comparison operator. |
| `Placeholder` | `string` | `"Filter text..."` | `set` | `configuration` | Input placeholder text. |
| `ShowOperator` | `bool` | `true` | `set` | `configuration` | Shows the clickable operator selector pill. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled filter text. |
| `OperatorChanged` | `Action<TextFilterOperator>?` | `null` | `set` | `callback` | Invoked when the operator changes. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the filter text changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TextFilterOperator` (enum)

String comparison operator for TextFilterBox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Contains` | `` | `0` |  |
| `Equals` | `` | `1` |  |
| `StartsWith` | `` | `2` |  |
| `EndsWith` | `` | `3` |  |
| `NotContains` | `` | `4` |  |

## Implementation notes

Compact text filter input with cycling match operator pill (Contains, Equals, Starts with, Ends with, Does not contain) and one-click clear control.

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

### Live service filter with operator cycling

Click the operator pill to cycle Contains, Equals, StartsWith, EndsWith, and NotContains and watch the service list filter live.

````csharp
new TextFilterBox
{
    Label = "Service name",
    Value = query,
    ValueChanged = v => query = v,
    Operator = op,
    OperatorChanged = next => op = next,
};
````

### Operators, operator-hidden & disabled

Configure default string comparison operators or hide the operator pill for simple substring inputs.

````csharp
new TextFilterBox { Label = "Namespace prefix", DefaultOperator = TextFilterOperator.StartsWith, DefaultValue = "AwA.Arc" };
new TextFilterBox { Label = "Plain match", ShowOperator = false };
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Number filter box](https://awaui.com/arc/components/number-filter-box.md): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source and validation

- `src/AwA.Arc.Tables/Tables/TextFilterBox.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
