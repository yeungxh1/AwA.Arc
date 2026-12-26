# Transfer box

> Dual-pane shuttle box with select-all checkboxes, filtering and move/move-all controls.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.TransferBox`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/transfer-box
- Canonical markdown: https://awaui.com/arc/components/transfer-box.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/transfer-box (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need dual-pane shuttle box with select-all checkboxes, filtering and move/move-all controls.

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
new TransferBox
{
    SourceHeader = "Available capabilities",
    TargetHeader = "Enabled on workspace",
    IsSearchable = true,
    IsMoveAllVisible = true,
    Items = workspaceModules,
    DefaultTargetKeys = ["telemetry", "rbac"],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `EmptyText` | `string` | `"No items"` | `set` | `configuration` | Empty text when a pane has no items. |
| `IsMoveAllVisible` | `bool` | `false` | `set` | `configuration` | Shows "Move all" buttons alongside move-selected buttons. |
| `IsSearchable` | `bool` | `false` | `set` | `configuration` | Shows a search input under each pane header. |
| `IsSelectAllVisible` | `bool` | `true` | `set` | `configuration` | Shows a select-all checkbox in each pane header (default true). |
| `SearchPlaceholder` | `string` | `"Search..."` | `set` | `configuration` | Placeholder for pane search inputs. |
| `SourceHeader` | `string` | `"Available"` | `set` | `configuration` | Title of the left pane (default "Available"). |
| `TargetHeader` | `string` | `"Selected"` | `set` | `configuration` | Title of the right pane (default "Selected"). |
| `DefaultTargetKeys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial keys in the target pane when uncontrolled. |
| `Items` | `IReadOnlyList<TransferBoxItem>` | `[]` | `set` | `data` | All transferable items with Key, Label, Description, and IsEnabled. |
| `TargetKeys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled keys currently placed in the right (target) pane. |
| `OnTransfer` | `Action<TransferBoxDirection, IReadOnlyList<string>>?` | `null` | `set` | `callback` | Reports direction and moved keys. |
| `TargetKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Raised whenever items move between panes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TransferBoxDirection` (enum)

Direction of a transfer operation in TransferBox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ToTarget` | `` | `0` |  |
| `ToSource` | `` | `1` |  |

### `TransferBoxItem` (record)

An item that can shuttle between the source and target panes of TransferBox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Arc transfer list (shuttle box): two side-by-side lists ("Available" and "Selected") with select-all checkboxes, optional per-pane search filters, counts, and action buttons that shuttle items between lists.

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

Dual-pane shuttle box with select-all checkboxes, live per-pane search, move/move-all actions, and transfer telemetry.

````csharp
new TransferBox
{
    SourceHeader = "Available capabilities",
    TargetHeader = "Enabled on workspace",
    IsSearchable = true,
    IsMoveAllVisible = true,
    Items = workspaceModules,
    DefaultTargetKeys = ["telemetry", "rbac"],
};
````

### Disabled items & minimal shuttle

Lock mandatory items via IsEnabled = false and omit search when lists are short.

````csharp
new TransferBox
{
    SourceHeader = "Optional add-ons",
    TargetHeader = "Active plan",
    Items =
    [
        new("core", "Core hosting", "Included", IsEnabled: false),
        new("backup", "Hourly snapshots", "30-day recovery"),
    ],
    DefaultTargetKeys = ["core", "backup"],
};
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/TransferBox.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
