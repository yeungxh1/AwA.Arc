# Multi select

> Single-line multi-select with removable chips, +N overflow folding and optional live search.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.MultiSelect`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/multi-select
- Canonical markdown: https://awaui.com/arc/components/multi-select.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/multi-select (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need single-line multi-select with removable chips, +N overflow folding and optional live search.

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
new MultiSelect
{
    IsSearchable = true,
    MaxVisibleChips = 2,
    DefaultValues = ["csharp", "ts", "rust"],
    Options = skillOptions,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `EmptyText` | `string` | `"No matches found."` | `set` | `configuration` | Empty-state copy shown when search matches no options. |
| `IsClearable` | `bool` | `true` | `set` | `configuration` | Displays a one-click clear button when non-empty. |
| `IsSearchable` | `bool` | `false` | `set` | `configuration` | Displays a filter input inside the dropdown. |
| `MaxVisibleChips` | `int` | `2` | `set` | `configuration` | Maximum chips shown before folding into +N. |
| `Placeholder` | `string` | `"Select options"` | `set` | `configuration` | Placeholder shown when nothing is selected. |
| `SearchPlaceholder` | `string` | `"Search..."` | `set` | `configuration` | Placeholder text for the search input. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Trigger size preset. |
| `Variant` | `FieldVariant` | `FieldVariant.Outline` | `set` | `configuration` | Trigger visual chrome. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial selected option values when uncontrolled. |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | `set` | `data` | Available options with optional descriptions and icons. |
| `Values` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled list of selected option values. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Raised when options are toggled or cleared. |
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

### `FieldVariant` (enum)

Chrome of a select-like field's trigger.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Outline` | `` | `0` |  |
| `Ghost` | `` | `1` |  |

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

Arc multi-select dropdown: displays selected options as removable chips inside a single-line trigger, folds overflow past MaxVisibleChips into a "+N" badge, provides a quick clear button, and supports optional live search filtering inside the popover menu.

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

### Playground

Single-line multi-select with removable chips, +N overflow folding, clear button, and live option filtering.

````csharp
new MultiSelect
{
    IsSearchable = true,
    MaxVisibleChips = 2,
    DefaultValues = ["csharp", "ts", "rust"],
    Options = skillOptions,
};
````

### Chip overflow folding (+N)

Set MaxVisibleChips = 1 in compact filter toolbars to fold additional selections into a clean +N pill.

````csharp
new MultiSelect
{
    MaxVisibleChips = 1,
    DefaultValues = ["csharp", "ts", "rust", "go"],
    Options = skillOptions,
};
````

### Ghost variant & disabled state

Use FieldVariant.Ghost inside subtle filter strips and Disabled to show read-only assigned tags.

````csharp
new MultiSelect { Variant = FieldVariant.Ghost, DefaultValues = ["csharp", "glsl"], Options = skillOptions };
new MultiSelect { Disabled = true, DefaultValues = ["csharp", "ts"], Options = skillOptions };
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
- [Cascader](https://awaui.com/arc/components/cascader.md): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/MultiSelect.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
