# Combobox

> Searchable dropdown picker with live filtering and keyboard selection.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.Combobox`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/combobox
- Canonical markdown: https://awaui.com/arc/components/combobox.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/combobox (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need searchable dropdown picker with live filtering and keyboard selection.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new Combobox
{
    Value = selected.Value,
    ValueChanged = v => selected.Value = v,
    Placeholder = "Select stack layer...",
    SearchPlaceholder = "Filter stack...",
    EmptyText = "No matching layer.",
    Options = runtimeOptions,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Combobox Options="_frameworks"
          Value="@_selected.Value"
          ValueChanged="v => _selected.Value = v"
          Placeholder="Select stack layer..."
          SearchPlaceholder="Filter stack..."
          EmptyText="No matching layer." />

@code {
    readonly State<string> _selected = new("arc");
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `EmptyText` | `string?` | `"No results found."` | `set` | `configuration` | Message shown when no options match the filter query. |
| `Placeholder` | `string?` | `"Select..."` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `SearchPlaceholder` | `string?` | `"Search..."` | `set` | `configuration` | Placeholder inside the popover filter input. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Selects the component size and spacing scale. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled selected option value. |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | `set` | `data` | Searchable option list (matched by Label, Value, and Description). |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked on option selection. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `SelectOption` (record)

An option item displayed inside Select and Combobox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Selected key. Supply null for no selection, or omit to use local state. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Searchable dropdown selector backed by PopoverPrimitive with live filtering.

## Accessibility and interaction

- Searchable dropdown picker with live filtering and keyboard selection.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Searchable

Search and select from a list without leaving the field, filtering across labels, values, and descriptions.

````csharp
new Combobox
{
    Value = selected.Value,
    ValueChanged = v => selected.Value = v,
    Placeholder = "Select stack layer...",
    SearchPlaceholder = "Filter stack...",
    EmptyText = "No matching layer.",
    Options = runtimeOptions,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Combobox Options="_frameworks"
          Value="@_selected.Value"
          ValueChanged="v => _selected.Value = v"
          Placeholder="Select stack layer..."
          SearchPlaceholder="Filter stack..."
          EmptyText="No matching layer." />

@code {
    readonly State<string> _selected = new("arc");
}
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
- [Cascader](https://awaui.com/arc/components/cascader.md): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/Combobox.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
