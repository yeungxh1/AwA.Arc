# Sidebar

> Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `App shell`
- Class: `AwA.Arc.Blocks.Sidebar`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/sidebar
- Canonical markdown: https://awaui.com/arc/blocks/sidebar.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.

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
var block = new Sidebar();
var byName = BlockRegistry.Create("Sidebar");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | `set` | `configuration` | Optional controlled active navigation item id. |
| `IsShortcutEnabled` | `bool` | `true` | `set` | `configuration` | Whether the `[` key folds and unfolds the sidebar. Turn it off when the app uses that key itself. |
| `ShowCollapseToggle` | `bool` | `true` | `set` | `configuration` | Whether to show the built-in collapse/expand toggle button in the top bar (default `true`). |
| `Sections` | `IReadOnlyList<SidebarSection>` | `2 items` | `set` | `data` | Collection or structured sections data consumed by the component. |
| `Workspaces` | `IReadOnlyList<SelectOption>` | `3 items` | `set` | `data` | Collection or structured workspaces data consumed by the component. |
| `Footer` | `Node?` | `null` | `set` | `slot` | Optional custom footer node replacing the default user profile bar. |
| `Header` | `Node?` | `null` | `set` | `slot` | Optional custom header node replacing the default workspace switcher. |
| `ItemSelected` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the item selected event occurs; inspect the delegate signature for its event payload. |
| `RenderFooter` | `Func<bool, Node>?` | `null` | `set` | `callback` | Optional collapsed-aware footer renderer (`bool collapsed =&gt; Node?`) replacing the default user profile bar. |
| `RenderHeader` | `Func<bool, Node>?` | `null` | `set` | `callback` | Optional collapsed-aware header renderer (`bool collapsed =&gt; Node?`) replacing the default workspace switcher. |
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

### `SelectOption` (record)

An option item displayed inside Select and Combobox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Selected key. Supply null for no selection, or omit to use local state. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SidebarSection` (record)

Public record used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Items` | `IReadOnlyList<BlockNavItem>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Workspace navigation sidebar with customizable header/footer slots, sections, nested pages and unread counts. Springs to a 64px icon rail from the toggle or the `[` key, where counts become dots, rows get tooltips, and clicking a parent item with nested pages opens a floating submenu popover beside the rail.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.
- Springs to a 64px icon rail from the toggle or the `[` key, where counts become dots, rows get tooltips, and clicking a parent item with nested pages opens a floating submenu popover beside the rail.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Sidebar

Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new Sidebar();
var byName = BlockRegistry.Create("Sidebar");
````

## Related

- [Page header](https://awaui.com/arc/blocks/page-header.md): A project page header that folds into a compact bar as you scroll, with tabs whose counts roll.
- [Command palette](https://awaui.com/arc/blocks/command-palette.md): A complete keyboard driven action surface with search, grouped results, and shortcuts.
- [Notification center](https://awaui.com/arc/blocks/notification-center.md): A home for updates with read state, grouped information, and animated disclosure.
- [Selection toolbar](https://awaui.com/arc/blocks/selection-toolbar.md): A floating bar that rises over a list or table while items are selected, with the count, select all, bulk actions and a way to clear the selection.
- [Empty states](https://awaui.com/arc/blocks/empty-states.md): Four empty states in one illustration whose shapes morph between scenes as you switch tabs.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/Sidebar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
