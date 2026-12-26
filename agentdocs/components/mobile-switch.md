# Mobile switch

> 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.Switch`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-selection
- Canonical markdown: https://awaui.com/arc/components/mobile-switch.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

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
var control = new AwA.Arc.Mobile.Switch
{
    Label = "Continue",
};
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | `set` | `configuration` | Controls the checked setting. |
| `DefaultChecked` | `bool` | `false` | `set` | `configuration` | Controls the default checked behavior or state. |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Id` | `string?` | `null` | `set` | `configuration` | Stable identifier used by the component or host application. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `CheckedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after checked changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Touch-first mobile toggle switch with a 44px minimum touch target, iOS-proportioned pill track and gliding thumb, optional label, and Selection feedback on toggle.

## Accessibility and interaction

- Touch-first mobile toggle switch with a 44px minimum touch target, iOS-proportioned pill track and gliding thumb, optional label, and Selection feedback on toggle.

## Motion

- Touch-first mobile toggle switch with a 44px minimum touch target, iOS-proportioned pill track and gliding thumb, optional label, and Selection feedback on toggle.

## Responsive and platform behavior

- 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- Touch-first mobile toggle switch with a 44px minimum touch target, iOS-proportioned pill track and gliding thumb, optional label, and Selection feedback on toggle.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Selection & wheels](https://awaui.com/arc/components/mobile-selection.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile checkbox](https://awaui.com/arc/components/mobile-checkbox.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio](https://awaui.com/arc/components/mobile-radio.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio cards](https://awaui.com/arc/components/mobile-radio-cards.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile segmented control](https://awaui.com/arc/components/mobile-segmented.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Source and validation

- `src/AwA.Arc.Mobile/Selection/Switch.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
