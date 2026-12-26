# Chip group

> Single or multi-select Arc pill filter chips with active accent fill.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.ChipGroup`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/chip-group
- Canonical markdown: https://awaui.com/arc/components/chip-group.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/chip-group (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need single or multi-select Arc pill filter chips with active accent fill.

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
new ChipGroup
{
    Multiple = true,
    Values = selected.Value,
    ValuesChanged = next => selected.Value = next,
    Options =
    [
        new ChipOption("ui", "Components", ArcIcons.Layers),
        new ChipOption("motion", "Motion", ArcIcons.Sparkles),
        new ChipOption("tokens", "Tokens", ArcIcons.Palette),
        new ChipOption("charts", "Charts", ArcIcons.ChartBar),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ChipGroup Multiple="true"
           Options="_categories"
           Values="@_selected.Value"
           ValuesChanged="next => _selected.Value = next" />

@code {
    readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["ui", "motion"]);
    readonly ChipOption[] _categories =
    [
        new("ui", "Components", ArcIcons.Layers),
        new("motion", "Motion", ArcIcons.Sparkles),
        new("tokens", "Tokens", ArcIcons.Palette),
        new("charts", "Charts", ArcIcons.ChartBar),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Multiple` | `bool` | `false` | `set` | `configuration` | Enables multi-selection via Values/ValuesChanged when true. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current value controlled by the component. |
| `Options` | `IReadOnlyList<ChipOption>` | `[]` | `set` | `data` | Pill descriptors (Value, Label, Icon, IsEnabled). |
| `Values` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured values data consumed by the component. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked after values changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the chip container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ChipOption` (record)

An option item displayed inside ChipGroup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Single or multi-select Arc pill filter chip group.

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
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Filter chips

Multi-select Arc filter pills with Lucide icons and crisp active accent fill.

````csharp
new ChipGroup
{
    Multiple = true,
    Values = selected.Value,
    ValuesChanged = next => selected.Value = next,
    Options =
    [
        new ChipOption("ui", "Components", ArcIcons.Layers),
        new ChipOption("motion", "Motion", ArcIcons.Sparkles),
        new ChipOption("tokens", "Tokens", ArcIcons.Palette),
        new ChipOption("charts", "Charts", ArcIcons.ChartBar),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ChipGroup Multiple="true"
           Options="_categories"
           Values="@_selected.Value"
           ValuesChanged="next => _selected.Value = next" />

@code {
    readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["ui", "motion"]);
    readonly ChipOption[] _categories =
    [
        new("ui", "Components", ArcIcons.Layers),
        new("motion", "Motion", ArcIcons.Sparkles),
        new("tokens", "Tokens", ArcIcons.Palette),
        new("charts", "Charts", ArcIcons.ChartBar),
    ];
}
````

### Single choice

Set Multiple = false for exclusive status filtering.

````csharp
new ChipGroup
{
    Multiple = false,
    Value = status.Value,
    ValueChanged = next => status.Value = next,
    Options =
    [
        new ChipOption("all", "All"),
        new ChipOption("active", "Active"),
        new ChipOption("draft", "Draft"),
        new ChipOption("archived", "Archived"),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ChipGroup Multiple="false"
           Options="_statuses"
           Value="@_status.Value"
           ValueChanged="next => _status.Value = next" />

@code {
    readonly State<string> _status = new("active");
    readonly ChipOption[] _statuses =
    [
        new("all", "All"),
        new("active", "Active"),
        new("draft", "Draft"),
        new("archived", "Archived"),
    ];
}
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
- [Cascader](https://awaui.com/arc/components/cascader.md): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/ChipGroup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
