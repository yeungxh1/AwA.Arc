# Mobile dialog

> 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.Dialog`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-overlays
- Canonical markdown: https://awaui.com/arc/components/mobile-dialog.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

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
var control = new AwA.Arc.Mobile.Dialog
{
    Title = "Title",
};
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseOnAction` | `bool` | `true` | `set` | `configuration` | Controls the close on action behavior or state. |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state used before user interaction changes it. |
| `DismissOnBackdrop` | `bool` | `false` | `set` | `configuration` | Controls the dismiss on backdrop behavior or state. |
| `Message` | `string?` | `null` | `set` | `configuration` | Message text rendered by the component. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Actions` | `IReadOnlyList<DialogAction>?` | `null` | `set` | `data` | Collection or structured actions data consumed by the component. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ButtonVariant` (enum)

How prominent a mobile Button is.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Filled` | `` | `0` | A solid pill: the screen's main action. |
| `Tinted` | `` | `1` | A soft accent-tinted pill: a secondary action. |
| `Plain` | `` | `2` | Accent text with no background: bar actions and low-emphasis actions. |

### `DialogAction` (record)

An action button descriptor for a mobile Dialog.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Variant` | `ButtonVariant` | `` | Structured data supplied by the consuming application. |
| `Destructive` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |

## Implementation notes

Centered mobile alert/confirmation dialog with title, message, custom body content, adaptive side-by-side or stacked 44px+ actions, optional backdrop dismiss, and MobileBackNavigation integration.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- Centered mobile alert/confirmation dialog with title, message, custom body content, adaptive side-by-side or stacked 44px+ actions, optional backdrop dismiss, and MobileBackNavigation integration.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Overlays & sheets](https://awaui.com/arc/components/mobile-overlays.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile action sheet](https://awaui.com/arc/components/mobile-action-sheet.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile banner notification](https://awaui.com/arc/components/mobile-banner-notification.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile modal page](https://awaui.com/arc/components/mobile-modal-page.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.
- [Mobile sheet](https://awaui.com/arc/components/mobile-sheet.md): 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

## Source and validation

- `src/AwA.Arc.Mobile/Overlays/Dialog.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
