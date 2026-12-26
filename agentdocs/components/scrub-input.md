# Scrub input

> Figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.ScrubInput`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/scrub-input
- Canonical markdown: https://awaui.com/arc/components/scrub-input.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/scrub-input (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling.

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
new ScrubInput { Label = "W", Value = width, ValueChanged = v => width = v, Minimum = 40, Maximum = 360, Unit = "px", ResetValue = 180 };
new ScrubInput { Label = "R", Value = rot, ValueChanged = v => rot = v, Minimum = 0, Maximum = 360, IsWrapping = true, Unit = "°", ResetValue = 0 };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | `set` | `configuration` | When false, clamps or refuses negative values. |
| `AllowZero` | `bool` | `true` | `set` | `configuration` | When false, forbids zero values and skips over zero while scrubbing or stepping. |
| `DefaultUnit` | `string` | `""` | `set` | `configuration` | Initial unit when uncontrolled. |
| `DefaultValue` | `double` | `0` | `set` | `configuration` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `IsWrapping` | `bool` | `false` | `set` | `configuration` | Wraps modulo [Minimum, Maximum] (ideal for 0..360° angles). |
| `Label` | `string` | `"X"` | `set` | `configuration` | Draggable handle label (double-click resets to ResetValue). |
| `Maximum` | `double` | `Infinity` | `set` | `configuration` | Upper bound (default unbounded). |
| `Minimum` | `double` | `-Infinity` | `set` | `configuration` | Lower bound (default unbounded). |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | `set` | `configuration` | Interpretation mode: plain Number, Percentage (25 -> 25%), or Ratio (0.25 -> 25%). |
| `PixelsPerStep` | `double` | `4` | `set` | `configuration` | Pixels of horizontal drag per step (default 4). |
| `Precision` | `int?` | `null` | `set` | `configuration` | Optional explicit decimal precision for rounding and display. |
| `ResetValue` | `double` | `0` | `set` | `configuration` | Value restored when double-clicking the label handle. |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | `set` | `configuration` | Rounding strategy applied when rounding values. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Size preset (Small or Medium). |
| `Step` | `double` | `1` | `set` | `configuration` | Base step per arrow key or scrub unit (default 1). |
| `Unit` | `string?` | `null` | `set` | `configuration` | Current unit suffix (e.g. "px", "%", "°"). |
| `Value` | `double?` | `null` | `set` | `configuration` | Controlled numeric value. |
| `Presets` | `IReadOnlyList<double>?` | `null` | `set` | `data` | Optional quick-value preset chips rendered beneath the scrub field. |
| `Units` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional list of cycleable units (e.g. ["px", "%", "rem"]). |
| `OnCommit` | `Action<double, ScrubInputChangeSource>?` | `null` | `set` | `callback` | Fires when a scrub drag or edit settles. |
| `UnitChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when unit changes. |
| `ValueChanged` | `Action<double>?` | `null` | `set` | `callback` | Callback invoked when value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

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

### `ScrubInputChangeSource` (enum)

What produced a ScrubInput value change.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Programmatic` | `` | `0` |  |
| `Scrub` | `` | `1` |  |
| `Type` | `` | `2` |  |
| `Key` | `` | `3` |  |
| `Reset` | `` | `4` |  |

## Implementation notes

Arc scrub input: Figma-style compact inspector number field. Drag the label handle horizontally to scrub (Shift ×10 coarser, Alt ×0.1 finer), double-click the label to reset to ResetValue, type arithmetic expressions like `12*2` or `(100-24)/2`, step with arrow keys, and cycle Units.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Transform Inspector

Drag any label horizontally to scrub values, double-click a label to reset, or type arithmetic expressions like 320/2 or 45+15.

````csharp
new ScrubInput { Label = "W", Value = width, ValueChanged = v => width = v, Minimum = 40, Maximum = 360, Unit = "px", ResetValue = 180 };
new ScrubInput { Label = "R", Value = rot, ValueChanged = v => rot = v, Minimum = 0, Maximum = 360, IsWrapping = true, Unit = "°", ResetValue = 0 };
````

### Cycling units & commit telemetry

Provide Units to click-cycle suffixes (px → % → rem) and observe live ValueChanged vs settled OnCommit callbacks.

````csharp
new ScrubInput
{
    Label = "Pad",
    DefaultValue = 24,
    Minimum = 0,
    Units = ["px", "%", "rem"],
    DefaultUnit = "px",
    OnCommit = (val, src) => Log(val, src),
};
````

### Sizes & disabled state

Compare Small and Medium inspector densities alongside a locked field.

````csharp
new ScrubInput { Label = "Sm", Size = ControlSize.Small, DefaultValue = 12, Unit = "px" };
new ScrubInput { Label = "Lock", DefaultValue = 64, Unit = "px", Disabled = true };
````

## Related

- [Number field](https://awaui.com/arc/components/number-field.md): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](https://awaui.com/arc/components/quantity-morph.md): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](https://awaui.com/arc/components/tag-input.md): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](https://awaui.com/arc/components/shortcut-recorder.md): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](https://awaui.com/arc/components/money-input.md): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/ScrubInput.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
