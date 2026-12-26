# Mobile tabbar

> 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.Tabbar`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-shell
- Canonical markdown: https://awaui.com/arc/components/mobile-tabbar.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

```csharp
var control = new AwA.Arc.Mobile.Tabbar();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's active id content. |
| `DefaultActiveId` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's default active id content. |
| `Items` | `IReadOnlyList<TabbarItem>?` | `null` | `set` | `data` | Items rendered or managed by the component. |
| `ActiveIdChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after active id changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TabbarItem` (record)

A destination tab item inside a mobile Tabbar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `BadgeCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Mobile bottom tab bar with 44px+ touch tab buttons, SelectionGlider active pill highlight, numeric badges, and Selection feedback on tab switches.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Mobile bottom tab bar with 44px+ touch tab buttons, SelectionGlider active pill highlight, numeric badges, and Selection feedback on tab switches.

## Responsive and platform behavior

- 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- Mobile bottom tab bar with 44px+ touch tab buttons, SelectionGlider active pill highlight, numeric badges, and Selection feedback on tab switches.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Shell & navigation](https://awaui.com/arc/components/mobile-shell.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile page](https://awaui.com/arc/components/mobile-page.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navbar](https://awaui.com/arc/components/mobile-navbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile toolbar](https://awaui.com/arc/components/mobile-toolbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navigation stack](https://awaui.com/arc/components/mobile-navigation-stack.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Source and validation

- `src/AwA.Arc.Mobile/Shell/Tabbar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
