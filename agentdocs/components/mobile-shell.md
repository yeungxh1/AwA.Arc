# Shell & navigation

> 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-shell
- Canonical markdown: https://awaui.com/arc/components/mobile-shell.md
- Generated from AwA.Arc `0.3.10`
- Important: this is a family overview, not a concrete component class.

## Agent selection contract

### Use this when
- Use the family when building touch-native mobile navigation, page structure, tab bars, toolbars, or drawers.

### Do not use this when
- Do not treat the family page as one component; choose the individual mobile-* component document for the control being composed.

### Child components

- [Mobile page](https://awaui.com/arc/components/mobile-page.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navbar](https://awaui.com/arc/components/mobile-navbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile tabbar](https://awaui.com/arc/components/mobile-tabbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile toolbar](https://awaui.com/arc/components/mobile-toolbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navigation stack](https://awaui.com/arc/components/mobile-navigation-stack.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile side drawer](https://awaui.com/arc/components/mobile-side-drawer.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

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

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Mobile;

var stack = new NavigationStack
{
    Root = new Page
    {
        Title = "Home",
        Header = new Navbar { Title = "Home", LargeTitle = true },
        Footer = new Tabbar { DefaultActiveId = "home", Items = items },
        Children = [new Toolbar { Center = new Text("Workspace") }],
    },
};
````

## API reference

This family overview has no single public component type. Open the child component documents for exact APIs.

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This is a family overview, not a concrete control; follow the child item links before writing code.
- The mobile family expands to mobile-page, mobile-navbar, mobile-tabbar, mobile-toolbar, mobile-navigation-stack, and mobile-side-drawer.

## Examples

### Phone Shell & Navigation (6 controls)

Interactive NavigationStack, Page, Navbar, Toolbar, Tabbar and SideDrawer framed inside an authentic 390px mobile device bezel.

````csharp
using AwA.Arc.Mobile;

var stack = new NavigationStack
{
    Root = new Page
    {
        Title = "Home",
        Header = new Navbar { Title = "Home", LargeTitle = true },
        Footer = new Tabbar { DefaultActiveId = "home", Items = items },
        Children = [new Toolbar { Center = new Text("Workspace") }],
    },
};
````

## Related

- [Mobile page](https://awaui.com/arc/components/mobile-page.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navbar](https://awaui.com/arc/components/mobile-navbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile tabbar](https://awaui.com/arc/components/mobile-tabbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile toolbar](https://awaui.com/arc/components/mobile-toolbar.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile navigation stack](https://awaui.com/arc/components/mobile-navigation-stack.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.
- [Mobile side drawer](https://awaui.com/arc/components/mobile-side-drawer.md): 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
