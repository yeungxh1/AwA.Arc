# Quantity morph

> Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.QuantityMorph`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/quantity-morph
- Canonical markdown: https://awaui.com/arc/components/quantity-morph.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/quantity-morph (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.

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
new QuantityMorph { Name = "notebook", Max = 3 };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AddLabel` | `string` | `"Add"` | `set` | `configuration` | Label on the collapsed button (default `"Add"`). |
| `DefaultValue` | `int` | `0` | `set` | `configuration` | Start at zero to show Add. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables every control. |
| `Max` | `int` | `10` | `set` | `configuration` | Largest allowed quantity (default 10). The value slot reserves width for this many digits. |
| `Min` | `int` | `1` | `set` | `configuration` | Smallest active quantity in the cart (default 1). Add jumps directly to Min. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override. |
| `Name` | `string?` | `null` | `set` | `configuration` | Product name used in accessible labels and live-region announcements. |
| `Removable` | `bool` | `true` | `set` | `configuration` | Allow removal when the minimum is reached. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Control height: Small (36px) or Medium (44px). Default Medium. |
| `Step` | `int` | `1` | `set` | `configuration` | Amount each press adds or removes (default 1; PageUp/PageDown moves 5 steps). |
| `Value` | `int?` | `null` | `set` | `configuration` | Controlled quantity (0 shows the collapsed Add button). |
| `LimitMessage` | `Func<QuantityRefuseReason, int, string>?` | `null` | `set` | `callback` | Custom note text shown above the pill when a press is refused. |
| `OnRefuse` | `Action<QuantityRefuseReason>?` | `null` | `set` | `callback` | Receive an attempted step past a limit. |
| `ValueChanged` | `Action<int>?` | `null` | `set` | `callback` | Called whenever the quantity changes, including 0 when removed. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline CSS styles merged onto the root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `QuantityRefuseReason` (enum)

Reason a press on QuantityMorph was refused.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Min` | `` | `0` | Smallest active quantity in the cart (default 1). Add jumps directly to Min. |
| `Max` | `` | `1` | Largest allowed quantity (default 10). The value slot reserves width for this many digits. |

## Implementation notes

An Add button that morphs into a quantity stepper while keeping its trailing `+` icon anchored in place. Digits roll on odometer wheels, minus morphs into a danger-tinted remove icon at the minimum, reaching zero folds back into Add, and presses past limits bounce with a stiff-spring refusal impulse and floating note.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- An Add button that morphs into a quantity stepper while keeping its trailing `+` icon anchored in place.
- Digits roll on odometer wheels, minus morphs into a danger-tinted remove icon at the minimum, reaching zero folds back into Add, and presses past limits bounce with a stiff-spring refusal impulse and floating note.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Add to cart

Add up to three notebooks. Press + again at the limit, or remove the last one to return to Add.

````csharp
new QuantityMorph { Name = "notebook", Max = 3 };
````

### Packs of five

The minimum stays in the cart. Arrow keys change the quantity in steps of five.

````csharp
new QuantityMorph { Name = "cards", DefaultValue = 10, Min = 5, Max = 25, Step = 5, Removable = false };
````

## Related

- [Number field](https://awaui.com/arc/components/number-field.md): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Tag input](https://awaui.com/arc/components/tag-input.md): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](https://awaui.com/arc/components/shortcut-recorder.md): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](https://awaui.com/arc/components/money-input.md): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](https://awaui.com/arc/components/phone-input.md): International phone input with searchable country picker, national formatting and E.164 output.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/QuantityMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
