# Tree select

> Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.TreeSelect`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/tree-select
- Canonical markdown: https://awaui.com/arc/components/tree-select.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/tree-select (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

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
new TreeSelect
{
    SelectionMode = TreeSelectMode.Multiple,
    CheckStrategy = TreeSelectCheckStrategy.Leaves,
    DefaultValues = ["layout", "renderer", "tokens"],
    Nodes = orgTree,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CheckStrategy` | `TreeSelectCheckStrategy` | `Leaves` | `set` | `configuration` | Leaves, Parents, or All reporting in Multiple mode. |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Default selected value when uncontrolled (Single mode). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `ExpandDepth` | `int` | `1` | `set` | `configuration` | Initial auto-expand depth (0 = collapsed, 1 = roots open, -1 = expand all). |
| `IsClearable` | `bool` | `true` | `set` | `configuration` | Shows a clear button when a selection exists (default true). |
| `IsSearchable` | `bool` | `true` | `set` | `configuration` | Enables ancestor-preserving tree filtering. |
| `LeafOnly` | `bool` | `false` | `set` | `configuration` | Restricts selection in Single mode to leaf nodes. |
| `MaxVisibleChips` | `int` | `2` | `set` | `configuration` | Maximum chips shown in Multiple mode before folding into "+N". |
| `PathSeparator` | `string` | `" / "` | `set` | `configuration` | Separator placed between path segments when ShowFullPath is true. |
| `Placeholder` | `string` | `"Select an option"` | `set` | `configuration` | Placeholder displayed when nothing is selected. |
| `SearchPlaceholder` | `string` | `"Search tree..."` | `set` | `configuration` | Search input placeholder. |
| `SelectionMode` | `TreeSelectMode` | `Single` | `set` | `configuration` | Single or Multiple cascading checkbox mode. |
| `ShowFullPath` | `bool` | `false` | `set` | `configuration` | Displays the joined ancestor path in Single mode. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Control height preset. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled selected node value (Single mode). |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Default selected values when uncontrolled (Multiple mode). |
| `Nodes` | `IReadOnlyList<TreeSelectNode>` | `[]` | `set` | `data` | Root hierarchical tree nodes. |
| `Values` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled selected node values (Multiple mode). |
| `LoadChildrenAsync` | `Func<TreeSelectNode, CancellationToken, Task<IReadOnlyList<TreeSelectNode>>>?` | `null` | `set` | `callback` | Optional async lazy loader invoked when expanding a node with HasChildren. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when the single selected value changes. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Callback invoked when the multi-selected values change. |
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

### `TreeSelectCheckStrategy` (enum)

Which checked nodes TreeSelect reports in Multiple mode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Leaves` | `` | `0` | Reports only checked leaf nodes. |
| `Parents` | `` | `1` | Reports a fully checked parent in place of its subtree. |
| `All` | `` | `2` | Reports every fully checked node (parents and leaves). |

### `TreeSelectMode` (enum)

Selection mode for TreeSelect.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Single` | `` | `0` | Clicking a node selects it and closes the dropdown. |
| `Multiple` | `` | `1` | Every row shows a three-state checkbox; checking a parent checks its enabled descendants. |

### `TreeSelectNode` (record)

Hierarchical node item for TreeSelect.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Controlled selected node value (Single mode). |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreeSelectNode>?` | `` | Collection data supplied by the consuming application. |
| `HasChildren` | `bool` | `` | When true, marks this node as expandable for async lazy loading even when Children is initially empty. |

## Implementation notes

Arc tree select: dropdown over a collapsible hierarchy supporting single selection (with optional LeafOnly and ShowFullPath) or multi-select with cascading three-state checkboxes (`aria-checked` true/mixed/false), async lazy loading with loading/error states, search match highlight &amp; scroll-to-match positioning, and full tree keyboard navigation.

## Accessibility and interaction

- Arc tree select: dropdown over a collapsible hierarchy supporting single selection (with optional LeafOnly and ShowFullPath) or multi-select with cascading three-state checkboxes (`aria-checked` true/mixed/false), async lazy loading with loading/error states, search match highlight &amp; scroll-to-match positioning, and full tree keyboard navigation.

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

### Cascading multi-select organization tree

Hierarchical selector with cascading three-state checkboxes, ancestor-preserving search, and live leaf reporting.

````csharp
new TreeSelect
{
    SelectionMode = TreeSelectMode.Multiple,
    CheckStrategy = TreeSelectCheckStrategy.Leaves,
    DefaultValues = ["layout", "renderer", "tokens"],
    Nodes = orgTree,
};
````

### Single selection, LeafOnly & ShowFullPath

Require selecting a leaf node and format the trigger as the full ancestor breadcrumb path.

````csharp
new TreeSelect
{
    SelectionMode = TreeSelectMode.Single,
    LeafOnly = true,
    ShowFullPath = true,
    DefaultValue = "renderer",
    Nodes = orgTree,
};
````

### Check strategy comparison & disabled

Switch CheckStrategy between Leaves, Parents (collapses fully checked subtrees), and All.

````csharp
new TreeSelect
{
    SelectionMode = TreeSelectMode.Multiple,
    CheckStrategy = TreeSelectCheckStrategy.Parents,
    Nodes = orgTree,
};
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Cascader](https://awaui.com/arc/components/cascader.md): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/TreeSelect.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
