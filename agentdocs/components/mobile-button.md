# Mobile button

> 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.Button`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-actions
- Canonical markdown: https://awaui.com/arc/components/mobile-button.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use for touch-native mobile actions requiring 44px minimum targets and mobile haptic/press behavior.

### Do not use this when
- Use the desktop/core button for desktop-first layouts unless a mobile shell explicitly requires the mobile variant.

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
var control = new AwA.Arc.Mobile.Button
{
    Label = "Continue",
};
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Destructive` | `bool` | `false` | `set` | `configuration` | Applies destructive-action styling and interaction semantics. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `FullWidth` | `bool` | `false` | `set` | `configuration` | Expands the control to fill the available horizontal space. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon rendered by the control. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Shows the component's loading state and suppresses normal activation while loading. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Filled` | `set` | `configuration` | Selects the visual or behavioral variant exposed by the component. |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Invoked when the user activates the control. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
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

## Implementation notes

Touch-first mobile button with a 44px minimum touch target, tactile press feedback, loading spinner, optional icon, and automatic Haptics cue on tap.

## Accessibility and interaction

- Touch-first mobile button with a 44px minimum touch target, tactile press feedback, loading spinner, optional icon, and automatic Haptics cue on tap.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.
- Touch-first mobile button with a 44px minimum touch target, tactile press feedback, loading spinner, optional icon, and automatic Haptics cue on tap.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Touch actions](https://awaui.com/arc/components/mobile-actions.md): 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.
- [Mobile icon button](https://awaui.com/arc/components/mobile-icon-button.md): 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

## Source and validation

- `src/AwA.Arc.Mobile/Actions/Button.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
