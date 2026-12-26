# Mobile navigation stack

> 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.NavigationStack`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-shell
- Canonical markdown: https://awaui.com/arc/components/mobile-navigation-stack.md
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
var control = new AwA.Arc.Mobile.NavigationStack();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `IsSwipeBackEnabled` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the swipe back enabled state. |
| `Root` | `Node?` | `null` | `set` | `slot` | Content slot for root. |
| `OnNavigated` | `Action<NavigationEventArgs>?` | `null` | `set` | `callback` | Invoked when the navigated event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanGoBack` | `bool` | `not extracted` | `get` | `read-only` | Read-only can go back state exposed by the component. |
| `Depth` | `int` | `not extracted` | `get` | `read-only` | Read-only depth state exposed by the component. |
| `Top` | `Node?` | `not extracted` | `get` | `read-only` | The currently visible top page, or null if the stack is empty. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `NavigationEventArgs` (class)

Event data raised when a NavigationStack pushes or pops a page.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `NavigationKind` | `` | Structured data supplied by the consuming application. |
| `Page` | `Node` | `` | Structured data supplied by the consuming application. |

### `NavigationKind` (enum)

Kind of navigation transition performed by a NavigationStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Push` | `` | `0` |  |
| `Pop` | `` | `1` |  |

## Implementation notes

Mobile page navigation stack supporting Push, Pop, PopToRoot, left-edge swipe-back gesture with parallax preview, and MobileBackNavigation integration.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- Mobile page navigation stack supporting Push, Pop, PopToRoot, left-edge swipe-back gesture with parallax preview, and MobileBackNavigation integration.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Shell & navigation](https://awaui.com/arc/components/mobile-shell.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile page](https://awaui.com/arc/components/mobile-page.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navbar](https://awaui.com/arc/components/mobile-navbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile tabbar](https://awaui.com/arc/components/mobile-tabbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile toolbar](https://awaui.com/arc/components/mobile-toolbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Source and validation

- `src/AwA.Arc.Mobile/Shell/NavigationStack.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
