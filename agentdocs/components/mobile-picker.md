# Mobile picker

> 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.Picker`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-selection
- Canonical markdown: https://awaui.com/arc/components/mobile-picker.md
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
var control = new AwA.Arc.Mobile.Picker
{
    Label = "Continue",
};
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CancelLabel` | `string` | `"Cancel"` | `set` | `configuration` | Text used for the cancel label. |
| `DefaultValue` | `string?` | `null` | `set` | `configuration` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `DoneLabel` | `string` | `"Done"` | `set` | `configuration` | Text used for the done label. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Placeholder` | `string` | `"Select…"` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `SheetTitle` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's sheet title content. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current value controlled by the component. |
| `Options` | `IReadOnlyList<PickerOption>?` | `null` | `set` | `data` | Selectable options rendered by the component. |
| `SelectionChanged` | `Action<PickerChangedEventArgs>?` | `null` | `set` | `callback` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `PickerChangedEventArgs` (class)

Event data raised when a mobile Picker commits a new selection.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldValue` | `string?` | `` | Text data supplied by the consuming application. |
| `NewValue` | `string?` | `` | Text data supplied by the consuming application. |
| `OldIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `NewIndex` | `int` | `` | Numeric value supplied by the consuming application. |

### `PickerOption` (record)

Option descriptor for a mobile Picker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Display label shown in the UI. |

## Implementation notes

Mobile picker row with a 44px touch trigger that opens a bottom Sheet hosting a WheelPicker and Cancel / Done toolbar actions.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- Mobile picker row with a 44px touch trigger that opens a bottom Sheet hosting a WheelPicker and Cancel / Done toolbar actions.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Selection & wheels](https://awaui.com/arc/components/mobile-selection.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile checkbox](https://awaui.com/arc/components/mobile-checkbox.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile switch](https://awaui.com/arc/components/mobile-switch.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio](https://awaui.com/arc/components/mobile-radio.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio cards](https://awaui.com/arc/components/mobile-radio-cards.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Source and validation

- `src/AwA.Arc.Mobile/Selection/Picker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
