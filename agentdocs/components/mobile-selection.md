# Selection & wheels

> 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-selection
- Canonical markdown: https://awaui.com/arc/components/mobile-selection.md
- Generated from AwA.Arc `0.3.10`
- Important: this is a family overview, not a concrete component class.

## Agent selection contract

### Use this when
- Use this family overview to choose among the individual Selection & wheels controls listed in Children items.

### Do not use this when
- Do not instantiate this family overview as a component; choose one of its child mobile controls.

### Child components

- [Mobile checkbox](https://awaui.com/arc/components/mobile-checkbox.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile switch](https://awaui.com/arc/components/mobile-switch.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio](https://awaui.com/arc/components/mobile-radio.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio cards](https://awaui.com/arc/components/mobile-radio-cards.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile segmented control](https://awaui.com/arc/components/mobile-segmented.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile touch slider](https://awaui.com/arc/components/mobile-touch-slider.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile number stepper](https://awaui.com/arc/components/mobile-number-stepper.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile wheel picker](https://awaui.com/arc/components/mobile-wheel-picker.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile date wheel picker](https://awaui.com/arc/components/mobile-date-wheel-picker.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile picker](https://awaui.com/arc/components/mobile-picker.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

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

new AwA.Arc.Mobile.Switch { Label = "Push notifications", DefaultChecked = true };
new TouchSlider { Label = "Volume", DefaultValue = 60, Min = 0, Max = 100 };
new WheelPicker { Items = ["Small", "Medium", "Large"], DefaultSelectedIndex = 1 };
new DateWheelPicker { DefaultValue = new DateOnly(2026, 6, 15) };
````

## API reference

This family overview has no single public component type. Open the child component documents for exact APIs.

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This is a family overview, not a concrete control; follow the child item links before writing code.

## Examples

### Selection & Wheel Pickers (10 controls)

All 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

````csharp
using AwA.Arc.Mobile;

new AwA.Arc.Mobile.Switch { Label = "Push notifications", DefaultChecked = true };
new TouchSlider { Label = "Volume", DefaultValue = 60, Min = 0, Max = 100 };
new WheelPicker { Items = ["Small", "Medium", "Large"], DefaultSelectedIndex = 1 };
new DateWheelPicker { DefaultValue = new DateOnly(2026, 6, 15) };
````

## Related

- [Mobile checkbox](https://awaui.com/arc/components/mobile-checkbox.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile switch](https://awaui.com/arc/components/mobile-switch.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio](https://awaui.com/arc/components/mobile-radio.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile radio cards](https://awaui.com/arc/components/mobile-radio-cards.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile segmented control](https://awaui.com/arc/components/mobile-segmented.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.
- [Mobile touch slider](https://awaui.com/arc/components/mobile-touch-slider.md): 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
