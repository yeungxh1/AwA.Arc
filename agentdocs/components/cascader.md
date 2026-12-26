# Cascader

> Multi-column level-by-level hierarchical picker with path display and clear button.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.Cascader`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/cascader
- Canonical markdown: https://awaui.com/arc/components/cascader.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/cascader (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-column level-by-level hierarchical picker with path display and clear button.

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
new Cascader
{
    DefaultValue = "ap-tokyo",
    Options = regionsTree,
    SelectedPathChanged = path => HandlePath(path),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `ExpandTrigger` | `CascaderExpandTrigger` | `Click` | `set` | `configuration` | Expand child columns on Click or Hover. |
| `IsClearable` | `bool` | `true` | `set` | `configuration` | Shows a clear button while a selection exists (default true). |
| `LeafOnly` | `bool` | `true` | `set` | `configuration` | Requires selecting a leaf node before committing. |
| `PathSeparator` | `string` | `" / "` | `set` | `configuration` | Separator between labels when ShowFullPath is true. |
| `Placeholder` | `string` | `"Select an option"` | `set` | `configuration` | Placeholder displayed when nothing is selected. |
| `ShowFullPath` | `bool` | `true` | `set` | `configuration` | Displays the full path in the trigger (default true), or only the selected node label. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Trigger size preset. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled selected node value. |
| `Options` | `IReadOnlyList<CascaderOption>` | `[]` | `set` | `data` | Hierarchical options tree. |
| `SelectedPathChanged` | `Action<IReadOnlyList<CascaderOption>>?` | `null` | `set` | `callback` | Raised with the full path from root to selected node. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when the selected value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CascaderExpandTrigger` (enum)

How a parent option in Cascader expands its children column.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Click` | `` | `0` |  |
| `Hover` | `` | `1` |  |

### `CascaderOption` (record)

Hierarchical option node for Cascader.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Controlled selected node value. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Children` | `IReadOnlyList<CascaderOption>?` | `` | Collection data supplied by the consuming application. |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

Arc cascader: multi-column level-by-level hierarchical picker (e.g. Region / Country / City). Clicking (or hovering) a parent opens its children in the next column to the right; supports LeafOnly, ShowFullPath, IsClearable, and keyboard navigation.

## Accessibility and interaction

- Clicking (or hovering) a parent opens its children in the next column to the right; supports LeafOnly, ShowFullPath, IsClearable, and keyboard navigation.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Clicking (or hovering) a parent opens its children in the next column to the right; supports LeafOnly, ShowFullPath, IsClearable, and keyboard navigation.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

Multi-column level-by-level hierarchical picker for structured paths such as Region / Country / Availability Zone.

````csharp
new Cascader
{
    DefaultValue = "ap-tokyo",
    Options = regionsTree,
    SelectedPathChanged = path => HandlePath(path),
};
````

### Hover expand & parent-selectable branches

Set ExpandTrigger = Hover to browse levels smoothly, or LeafOnly = false to allow selecting continent/country scopes.

````csharp
new Cascader { ExpandTrigger = CascaderExpandTrigger.Hover, Options = regionsTree };
new Cascader { LeafOnly = false, ShowFullPath = false, Options = regionsTree };
````

### Custom separator & disabled state

Customize PathSeparator to match breadcrumb typography.

````csharp
new Cascader { DefaultValue = "us-west-2", PathSeparator = " › ", Options = regionsTree };
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/Cascader.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
