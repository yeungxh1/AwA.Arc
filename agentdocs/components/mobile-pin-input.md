# Mobile PIN input

> 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.PinInput`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-text-fields
- Canonical markdown: https://awaui.com/arc/components/mobile-pin-input.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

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
var control = new AwA.Arc.Mobile.PinInput();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Invalid` | `bool` | `false` | `set` | `configuration` | Controls the invalid behavior or state. |
| `Length` | `int` | `6` | `set` | `configuration` | Controls the length setting. |
| `Masked` | `bool` | `false` | `set` | `configuration` | Controls the masked behavior or state. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current value controlled by the component. |
| `OnComplete` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the complete event occurs; inspect the delegate signature for its event payload. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Touch-first mobile PIN / OTP input with 44x44+ digit cells, multi-digit paste distribution, automatic focus advance, Backspace/Arrow navigation, optional masking, and completion Haptics.

## Accessibility and interaction

- Touch-first mobile PIN / OTP input with 44x44+ digit cells, multi-digit paste distribution, automatic focus advance, Backspace/Arrow navigation, optional masking, and completion Haptics.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- Touch-first mobile PIN / OTP input with 44x44+ digit cells, multi-digit paste distribution, automatic focus advance, Backspace/Arrow navigation, optional masking, and completion Haptics.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Mobile text fields](https://awaui.com/arc/components/mobile-text-fields.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile text field](https://awaui.com/arc/components/mobile-text-field.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile text area](https://awaui.com/arc/components/mobile-text-area.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile searchbar](https://awaui.com/arc/components/mobile-searchbar.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile text edit menu](https://awaui.com/arc/components/mobile-text-edit-menu.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

## Source and validation

- `src/AwA.Arc.Mobile/TextFields/PinInput.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
