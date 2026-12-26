# Overlays & sheets

> 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-overlays
- Canonical markdown: https://awaui.com/arc/components/mobile-overlays.md
- Generated from AwA.Arc `0.3.10`
- Important: this is a family overview, not a concrete component class.

## Agent selection contract

### Use this when
- Use this family overview to choose among the individual Overlays & sheets controls listed in Children items.

### Do not use this when
- Do not instantiate this family overview as a component; choose one of its child mobile controls.

### Child components

- [Mobile action sheet](https://awaui.com/arc/components/mobile-action-sheet.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile banner notification](https://awaui.com/arc/components/mobile-banner-notification.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile dialog](https://awaui.com/arc/components/mobile-dialog.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile modal page](https://awaui.com/arc/components/mobile-modal-page.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile sheet](https://awaui.com/arc/components/mobile-sheet.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile toast](https://awaui.com/arc/components/mobile-toast.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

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

new Sheet { Open = open, Title = "Filter options", Detents = [0.45, 0.85], Children = [...] };
new ActionSheet { Open = sheetOpen, Title = "Share document", Actions = [...] };
new BannerNotification { Open = true, Title = "Synced", Tone = BannerTone.Success };
````

## API reference

This family overview has no single public component type. Open the child component documents for exact APIs.

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This is a family overview, not a concrete control; follow the child item links before writing code.

## Examples

### Overlays, Sheets & Notifications (6 controls)

Interactive 390px phone preview showcasing BannerNotification, Toast, ActionSheet, Dialog, ModalPage and multi-detent Sheet.

````csharp
using AwA.Arc.Mobile;

new Sheet { Open = open, Title = "Filter options", Detents = [0.45, 0.85], Children = [...] };
new ActionSheet { Open = sheetOpen, Title = "Share document", Actions = [...] };
new BannerNotification { Open = true, Title = "Synced", Tone = BannerTone.Success };
````

## Related

- [Mobile action sheet](https://awaui.com/arc/components/mobile-action-sheet.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile banner notification](https://awaui.com/arc/components/mobile-banner-notification.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile dialog](https://awaui.com/arc/components/mobile-dialog.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile modal page](https://awaui.com/arc/components/mobile-modal-page.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile sheet](https://awaui.com/arc/components/mobile-sheet.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile toast](https://awaui.com/arc/components/mobile-toast.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
