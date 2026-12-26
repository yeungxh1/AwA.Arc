# Number field

> Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.NumberField`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/number-field
- Canonical markdown: https://awaui.com/arc/components/number-field.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/number-field (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new NumberField
{
    DefaultValue = 8,
    Min = 0,
    Max = 10,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<NumberField DefaultValue="8" Min="0" Max="10" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | `set` | `configuration` | When false, clamps or refuses negative values. |
| `AllowZero` | `bool` | `true` | `set` | `configuration` | When false, forbids zero as a committed value and skips over zero when stepping. |
| `DefaultValue` | `double` | `0` | `set` | `configuration` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Format` | `string?` | `null` | `set` | `configuration` | Standard numeric format string (e.g. '0.00') for display. |
| `Max` | `double?` | `null` | `set` | `configuration` | Maximum value accepted by the control. |
| `Min` | `double?` | `null` | `set` | `configuration` | Minimum value accepted by the control. |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | `set` | `configuration` | Interpretation mode: plain Number, Percentage (25 -> 25%), or Ratio (0.25 -> 25%). |
| `Precision` | `int?` | `null` | `set` | `configuration` | Explicit decimal rounding/display precision (null preserves step-based rounding and general format). |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | `set` | `configuration` | Rounding mode used when Precision is set or stepping. |
| `ShowSteppers` | `bool` | `true` | `set` | `configuration` | When false, hides the +/- stepper buttons for compact numeric inputs (e.g. IP octets or ports) while keeping keyboard stepping and clamping. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Selects the component size and spacing scale. |
| `Step` | `double` | `1` | `set` | `configuration` | Increment applied by buttons and arrow keys. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit suffix displayed inside the input shell (defaults to "%" in Percentage/Ratio modes). |
| `Value` | `double?` | `null` | `set` | `configuration` | Controlled numeric value. |
| `Presets` | `IReadOnlyList<double>?` | `null` | `set` | `data` | Optional quick-value preset chips rendered beneath the field. |
| `ValueChanged` | `Action<double>?` | `null` | `set` | `callback` | Callback fired on step or valid input commit. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `FormItem`

Full type: `AwA.Arc.FormItem`

Arc form field wrapper pairing a label, required indicator, control slot, helper description, and danger error message.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `Error` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's error content. |
| `For` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's for content. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Required` | `bool` | `false` | `set` | `configuration` | Controls the required behavior or state. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `NumberFieldMode` (enum)

Numeric interpretation mode shared by NumberField and ScrubInput.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Number` | `` | `0` | Plain numeric value with optional unit suffix. |
| `Percentage` | `` | `1` | Percentage points (e.g. value `25` displays as `25 %`). |
| `Ratio` | `` | `2` | Decimal ratio (e.g. stored value `0.25` displays as `25 %`; entering `50` stores `0.5`). |

## Implementation notes

Arc numeric input with minus/plus stepper buttons, unit suffix, percentage/ratio mode, quick presets, zero/negative policy, precision, and min/max clamping.

## Accessibility and interaction

- Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Playground

Bounded numeric stepper with P13 limit shake: step past Min or Max with +/- or Up/Down arrows to feel the physical bound bounce.

````csharp
new NumberField
{
    DefaultValue = 8,
    Min = 0,
    Max = 10,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<NumberField DefaultValue="8" Min="0" Max="10" />
````

### Price & Negative range

Combine decimal formatting and live totals, or allow negative values below zero.

````csharp
new NumberField
{
    Value = price.Value,
    ValueChanged = v => price.Value = v,
    Min = 5.0,
    Max = 99.0,
    Step = 0.5,
    Format = "0.00",
};
new NumberField { DefaultValue = 21, Min = -20, Max = 40, Step = 1 };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="grid grid-cols-2 gap-3 max-w-md">
    <FormItem Label="Team seats">
        <NumberField Value="@_seats.Value" ValueChanged="v => _seats.Value = v" Min="1" Max="50" Step="1" />
    </FormItem>
    <FormItem Label="Rate ($/seat)">
        <NumberField Value="@_price.Value" ValueChanged="v => _price.Value = v" Min="5" Max="99" Step="0.5" Format="0.00" />
    </FormItem>
</div>

@code {
    readonly State<double> _seats = new(4);
    readonly State<double> _price = new(19.0);
}
````

### Sizes & Disabled

Small, Medium, and Large stepper sizes plus disabled state.

````csharp
new NumberField { Size = ControlSize.Small, DefaultValue = 4, Min = 0, Max = 10 };
new NumberField { Size = ControlSize.Medium, DefaultValue = 12, Min = 0, Max = 100 };
new NumberField { Size = ControlSize.Large, DefaultValue = 1.5, Step = 0.5, Format = "0.0", Min = 0, Max = 10 };
new NumberField { DefaultValue = 8, Disabled = true };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="grid grid-cols-1 gap-3 max-w-xs">
    <NumberField Size="ControlSize.Small" DefaultValue="4" Min="0" Max="10" />
    <NumberField Size="ControlSize.Medium" DefaultValue="12" Min="0" Max="100" />
    <NumberField Size="ControlSize.Large" DefaultValue="1.5" Step="0.5" Format="0.0" Min="0" Max="10" />
    <NumberField DefaultValue="8" Disabled="true" />
</div>
````

## Related

- [Quantity morph](https://awaui.com/arc/components/quantity-morph.md): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](https://awaui.com/arc/components/tag-input.md): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](https://awaui.com/arc/components/shortcut-recorder.md): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](https://awaui.com/arc/components/money-input.md): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](https://awaui.com/arc/components/phone-input.md): International phone input with searchable country picker, national formatting and E.164 output.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/NumberField.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
