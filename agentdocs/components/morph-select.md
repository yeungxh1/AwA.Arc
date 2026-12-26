# Morph select

> Grouped option selector with icons, trailing metadata and automatic search.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.MorphSelect`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/morph-select
- Canonical markdown: https://awaui.com/arc/components/morph-select.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/morph-select (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need grouped option selector with icons, trailing metadata and automatic search.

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
new MorphSelect
{
    Label = "Model",
    DefaultValue = "gemini-pro",
    Options = modelOptions,
    ValueChanged = id => HandleModel(id),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional label shown above the trigger. |
| `PanelAlignment` | `MorphSelectAlignment` | `Start` | `set` | `configuration` | Horizontal anchor alignment (Start or End). |
| `PanelWidth` | `double` | `272` | `set` | `configuration` | Minimum expanded surface width in logical pixels. |
| `Placeholder` | `string` | `"Select"` | `set` | `configuration` | Placeholder shown when nothing is selected. |
| `SearchMode` | `MorphSelectSearchMode` | `Auto` | `set` | `configuration` | Auto (>8 options), On, or Off. |
| `SearchPlaceholder` | `string` | `"Search..."` | `set` | `configuration` | Placeholder for the search input. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Trigger size preset. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled selected option value. |
| `Options` | `IReadOnlyList<MorphSelectOption>` | `[]` | `set` | `data` | Options with optional Group, Meta, Icon, and IsEnabled. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when the selected value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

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

### `MorphSelectAlignment` (enum)

Which edge of the MorphSelect trigger stays anchored as the surface expands.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` |  |
| `End` | `` | `1` |  |

### `MorphSelectOption` (record)

Option descriptor for MorphSelect.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Controlled selected option value. |
| `Label` | `string` | `` | Optional label shown above the trigger. |
| `Group` | `string?` | `` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `MorphSelectSearchMode` (enum)

When MorphSelect displays an inline search input.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Automatically shows search when there are more than 8 options. |
| `On` | `` | `1` |  |
| `Off` | `` | `2` |  |

## Implementation notes

Arc morph select: a compact trigger that morphs smoothly into a floating option surface with grouped sections, icons, trailing metadata, automatic search for long lists, and keyboard navigation.

## Accessibility and interaction

- Arc morph select: a compact trigger that morphs smoothly into a floating option surface with grouped sections, icons, trailing metadata, automatic search for long lists, and keyboard navigation.

## Motion

- Arc morph select: a compact trigger that morphs smoothly into a floating option surface with grouped sections, icons, trailing metadata, automatic search for long lists, and keyboard navigation.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Grouped AI model selector

Compact trigger opening a grouped option surface with icons, trailing context-window metadata, and automatic search.

````csharp
new MorphSelect
{
    Label = "Model",
    DefaultValue = "gemini-pro",
    Options = modelOptions,
    ValueChanged = id => HandleModel(id),
};
````

### Compact toolbar alignment

Use Size = Small and PanelAlignment = End when placing MorphSelect at the right edge of a dense editor bar.

````csharp
new MorphSelect
{
    Size = ControlSize.Small,
    PanelAlignment = MorphSelectAlignment.End,
    DefaultValue = "prod-eu",
    Options = environmentOptions,
};
````

### Forced search & disabled

Enable SearchMode = On for fast keyboard filtering even on shorter lists, or lock with Disabled.

````csharp
new MorphSelect
{
    Label = "Timezone",
    SearchMode = MorphSelectSearchMode.On,
    Options = timezoneOptions,
};
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/MorphSelect.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
