# Mobile radio

> 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.Radio`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-selection
- Canonical markdown: https://awaui.com/arc/components/mobile-radio.md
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
var control = new AwA.Arc.Mobile.Radio
{
    Label = "Continue",
};
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | `set` | `configuration` | Controls the checked setting. |
| `DefaultChecked` | `bool` | `false` | `set` | `configuration` | Controls the default checked behavior or state. |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial value used before the host application or user changes it. |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current value controlled by the component. |
| `Options` | `IReadOnlyList<RadioOption>?` | `null` | `set` | `data` | Selectable options rendered by the component. |
| `CheckedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after checked changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RadioOption` (record)

Option descriptor for a mobile Radio group.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Touch-first mobile radio control with 44px minimum hit targets and Selection feedback. Works either as a radio group when Options is supplied, or as a standalone radio item when Label / Checked is used.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- Touch-first mobile radio control with 44px minimum hit targets and Selection feedback.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Selection & wheels](https://awaui.com/arc/components/mobile-selection.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile checkbox](https://awaui.com/arc/components/mobile-checkbox.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile switch](https://awaui.com/arc/components/mobile-switch.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio cards](https://awaui.com/arc/components/mobile-radio-cards.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile segmented control](https://awaui.com/arc/components/mobile-segmented.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Source and validation

- `src/AwA.Arc.Mobile/Selection/Radio.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
