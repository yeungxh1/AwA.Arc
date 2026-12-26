# Breadcrumb

> Hierarchical path trail with chevron separators and current-page emphasis.

## Identity

- Kind: `component`
- Section / category: `Components` / `Navigation`
- Class: `AwA.Arc.Breadcrumb`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/breadcrumb
- Canonical markdown: https://awaui.com/arc/components/breadcrumb.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/breadcrumb (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need hierarchical path trail with chevron separators and current-page emphasis.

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
new Breadcrumb
{
    Items =
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Breadcrumb Items="@trail" />

@code {
    IReadOnlyList<BreadcrumbItem> trail =>
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Items` | `IReadOnlyList<BreadcrumbItem>?` | `null` | `set` | `data` | Ordered trail segments with Label, Href, OnClick, and IsCurrent. |
| `Separator` | `Node?` | `ChevronRight` | `set` | `slot` | Optional custom divider node rendered between segments. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the nav root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BreadcrumbItem` (record)

A single segment in a Breadcrumb trail.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |
| `IsCurrent` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Hierarchical navigation trail with chevron separators and a bold current item.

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

### Default

Hierarchical path trail with interactive ancestor links, chevron separators, and bold current-page emphasis.

````csharp
new Breadcrumb
{
    Items =
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Breadcrumb Items="@trail" />

@code {
    IReadOnlyList<BreadcrumbItem> trail =>
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ];
}
````

### Custom Separator

Supply any Node to Separator to replace the default chevron glyph.

````csharp
new Breadcrumb
{
    Separator = new Text("/") { Class = "text-muted" },
    Items =
    [
        new BreadcrumbItem("src", OnClick: OpenSrc),
        new BreadcrumbItem("AwA.Arc", OnClick: OpenArc),
        new BreadcrumbItem("Breadcrumb.cs", IsCurrent: true),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Breadcrumb Separator="@slash" Items="@pathItems" />

@code {
    Node slash => new Text("/") { Class = "px-0.5 text-muted" };
    IReadOnlyList<BreadcrumbItem> pathItems =>
    [
        new BreadcrumbItem("src", OnClick: OpenSrc),
        new BreadcrumbItem("AwA.Arc", OnClick: OpenArc),
        new BreadcrumbItem("Breadcrumb.cs", IsCurrent: true),
    ];
}
````

## Related

- [Tabs](https://awaui.com/arc/components/tabs.md): Pill and Line tab strips coordinating active triggers and tab panels.
- [Fluid tab control](https://awaui.com/arc/components/fluid-tab-control.md): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Pagination](https://awaui.com/arc/components/pagination.md): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Mega menu morph](https://awaui.com/arc/components/mega-menu-morph.md): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source and validation

- `src/AwA.Arc.Primitives/Navigation/Breadcrumb.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
