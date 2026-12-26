# Docs sidebar

> A documentation sidebar with a version switcher, search that narrows the pages, sections and pages that fold open, and the current page marked and scrolled into view.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `App shell`
- Class: `AwA.Arc.Blocks.DocsSidebar`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/docs-sidebar
- Canonical markdown: https://awaui.com/arc/blocks/docs-sidebar.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a documentation sidebar with a version switcher, search that narrows the pages, sections and pages that fold open, and the current page marked and scrolled into view.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new DocsSidebar();
var byName = BlockRegistry.Create("DocsSidebar");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Sections` | `IReadOnlyList<DocsSection>` | `3 items` | `set` | `data` | Collection or structured sections data consumed by the component. |
| `Versions` | `IReadOnlyList<string>` | `4 items` | `set` | `data` | Collection or structured versions data consumed by the component. |
| `ActivePageChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after active page changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BlockNavItem` (record)

Shared navigation item model used by sidebars and command surfaces.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Section` | `string?` | `` | Text data supplied by the consuming application. |
| `Children` | `IReadOnlyList<BlockNavItem>?` | `` | Collection data supplied by the consuming application. |

### `DocsSection` (record)

Top-level navigation section in DocsSite.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Pages` | `IReadOnlyList<BlockNavItem>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Documentation sidebar with version switcher, live page search, active page highlight, and sections and nested pages that open by height.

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
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Docs sidebar

A documentation sidebar with a version switcher, search that narrows the pages, sections and pages that fold open, and the current page marked and scrolled into view.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new DocsSidebar();
var byName = BlockRegistry.Create("DocsSidebar");
````

## Related

- [Sidebar](https://awaui.com/arc/blocks/sidebar.md): Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.
- [Page header](https://awaui.com/arc/blocks/page-header.md): A project page header that folds into a compact bar as you scroll, with tabs whose counts roll.
- [Command palette](https://awaui.com/arc/blocks/command-palette.md): A complete keyboard driven action surface with search, grouped results, and shortcuts.
- [Notification center](https://awaui.com/arc/blocks/notification-center.md): A home for updates with read state, grouped information, and animated disclosure.
- [Selection toolbar](https://awaui.com/arc/blocks/selection-toolbar.md): A floating bar that rises over a list or table while items are selected, with the count, select all, bulk actions and a way to clear the selection.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/DocsSidebar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
