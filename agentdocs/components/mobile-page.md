# Mobile page

> 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.Page`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-shell
- Canonical markdown: https://awaui.com/arc/components/mobile-page.md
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
var control = new AwA.Arc.Mobile.Page
{
    Title = "Title",
};
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `KeyboardInset` | `double` | `0` | `set` | `configuration` | Controls the keyboard inset setting. |
| `KeyboardSource` | `KeyboardInsetSource?` | `null` | `set` | `configuration` | Controls the keyboard source setting. |
| `SafeAreaBottom` | `double` | `0` | `set` | `configuration` | Controls the safe area bottom setting. |
| `SafeAreaTop` | `double` | `0` | `set` | `configuration` | Controls the safe area top setting. |
| `Scrollable` | `bool` | `true` | `set` | `configuration` | Controls the scrollable behavior or state. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Footer` | `Node?` | `null` | `set` | `slot` | Content slot for footer. |
| `Header` | `Node?` | `null` | `set` | `slot` | Content slot for header. |
| `Overlay` | `Node?` | `null` | `set` | `slot` | Content slot for overlay. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `KeyboardInsetSource` (class)

Observable soft-keyboard inset source that notifies hosted Page controls when the on-screen keyboard height changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `InsetHeight` | `double` | `` | Current keyboard occlusion height at the bottom edge in pixels (0 when hidden). |

## Implementation notes

Mobile screen shell providing safe-area top/bottom padding, soft-keyboard bottom avoidance, optional Header, scrollable body, Footer, and Overlay slot.

## Accessibility and interaction

- Mobile screen shell providing safe-area top/bottom padding, soft-keyboard bottom avoidance, optional Header, scrollable body, Footer, and Overlay slot.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- Mobile screen shell providing safe-area top/bottom padding, soft-keyboard bottom avoidance, optional Header, scrollable body, Footer, and Overlay slot.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Shell & navigation](https://awaui.com/arc/components/mobile-shell.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navbar](https://awaui.com/arc/components/mobile-navbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile tabbar](https://awaui.com/arc/components/mobile-tabbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile toolbar](https://awaui.com/arc/components/mobile-toolbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navigation stack](https://awaui.com/arc/components/mobile-navigation-stack.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Source and validation

- `src/AwA.Arc.Mobile/Shell/Page.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
