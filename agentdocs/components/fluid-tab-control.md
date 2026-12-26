# Fluid tab control

> Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Navigation`
- Class: `AwA.Arc.FluidTabControl`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/fluid-tab-control
- Canonical markdown: https://awaui.com/arc/components/fluid-tab-control.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/fluid-tab-control (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.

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
new FluidTabControl { Variant = FluidTabVariant.Pill, Items = tabItems };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | `set` | `configuration` | Controlled active tab identifier. |
| `DefaultActiveId` | `string?` | `null` | `set` | `configuration` | Initial uncontrolled active tab identifier. |
| `FullWidth` | `bool` | `false` | `set` | `configuration` | Stretches tabs equally across the header width. |
| `Variant` | `FluidTabVariant` | `Pill` | `set` | `configuration` | Pill or Underline indicator styling. |
| `Items` | `IReadOnlyList<FluidTabItem>` | `[]` | `set` | `data` | Tab headers, icons, badges, disabled state, and panel content. |
| `ActiveIdChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked whenever the active tab changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `FluidTabItem` (record)

Single tab item inside FluidTabControl.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Content` | `Node?` | `` | Structured data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `FluidTabVariant` (enum)

Visual style variant for FluidTabControl.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pill` | `` | `0` |  |
| `Underline` | `` | `1` |  |

## Implementation notes

Fluid tab strip and panel host with a true gliding active indicator capsule/underline (zero post-mount VDOM rebuilds on glide updates), blur-swapped tab content, and full keyboard arrow/Home/End navigation.

## Accessibility and interaction

- Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- Fluid tab strip and panel host with a true gliding active indicator capsule/underline (zero post-mount VDOM rebuilds on glide updates), blur-swapped tab content, and full keyboard arrow/Home/End navigation.

## Motion

- Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- Fluid tab strip and panel host with a true gliding active indicator capsule/underline (zero post-mount VDOM rebuilds on glide updates), blur-swapped tab content, and full keyboard arrow/Home/End navigation.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

Fluid pill or underline tab strip with BlurSwap panel transitions, badges, disabled tabs, and keyboard arrow navigation.

````csharp
new FluidTabControl { Variant = FluidTabVariant.Pill, Items = tabItems };
````

### Full-width underline tabs

Use FluidTabVariant.Underline with FullWidth = true inside settings sheets and modal drawers.

````csharp
new FluidTabControl
{
    Variant = FluidTabVariant.Underline,
    FullWidth = true,
    Items = settingsTabs,
};
````

## Related

- [Tabs](https://awaui.com/arc/components/tabs.md): Pill and Line tab strips coordinating active triggers and tab panels.
- [Breadcrumb](https://awaui.com/arc/components/breadcrumb.md): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](https://awaui.com/arc/components/pagination.md): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Mega menu morph](https://awaui.com/arc/components/mega-menu-morph.md): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source and validation

- `src/AwA.Arc.Primitives/Navigation/FluidTabControl.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
