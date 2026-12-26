# Pagination

> Smart page selector with ellipsis collapsing and prev/next navigation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Navigation`
- Class: `AwA.Arc.Pagination`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/pagination
- Canonical markdown: https://awaui.com/arc/components/pagination.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/pagination (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need smart page selector with ellipsis collapsing and prev/next navigation.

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
new Pagination
{
    Page = currentPage,
    TotalPages = 12,
    SiblingCount = 1,
    PageChanged = next => currentPage = next,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Pagination Page="@_page.Value"
            TotalPages="12"
            SiblingCount="1"
            PageChanged="next => _page.Value = next" />

@code {
    readonly State<int> _page = new(3);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultPage` | `int` | `1` | `set` | `configuration` | Controls the default page setting. |
| `Page` | `int?` | `null` | `set` | `configuration` | Controls the page setting. |
| `SiblingCount` | `int` | `1` | `set` | `configuration` | Number of page buttons shown on each side of the active page. |
| `TotalPages` | `int` | `1` | `set` | `configuration` | Total number of available pages (clamped to >= 1). |
| `PageChanged` | `Action<int>?` | `null` | `set` | `callback` | Callback raised when a different page is selected. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the nav container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Page navigation control with previous/next buttons, smart ellipsis page numbers, and active accent pill.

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

Smart page selector with automatic ellipsis collapsing, active accent pill, and prev/next navigation.

````csharp
new Pagination
{
    Page = currentPage,
    TotalPages = 12,
    SiblingCount = 1,
    PageChanged = next => currentPage = next,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Pagination Page="@_page.Value"
            TotalPages="12"
            SiblingCount="1"
            PageChanged="next => _page.Value = next" />

@code {
    readonly State<int> _page = new(3);
}
````

### Boundary Pages

Increase SiblingCount to reveal more neighboring page numbers around the active page.

````csharp
new Pagination
{
    DefaultPage = 8,
    TotalPages = 20,
    SiblingCount = 2,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Pagination DefaultPage="8" TotalPages="20" SiblingCount="2" />
````

## Related

- [Tabs](https://awaui.com/arc/components/tabs.md): Pill and Line tab strips coordinating active triggers and tab panels.
- [Fluid tab control](https://awaui.com/arc/components/fluid-tab-control.md): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Breadcrumb](https://awaui.com/arc/components/breadcrumb.md): Hierarchical path trail with chevron separators and current-page emphasis.
- [Mega menu morph](https://awaui.com/arc/components/mega-menu-morph.md): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source and validation

- `src/AwA.Arc.Primitives/Navigation/Pagination.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
