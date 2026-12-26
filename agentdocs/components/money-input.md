# Money input

> Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.MoneyInput`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/money-input
- Canonical markdown: https://awaui.com/arc/components/money-input.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/money-input (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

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
new MoneyInput
{
    Label = "Transfer amount",
    DefaultValue = 250.00m,
    DefaultCurrency = "USD",
    Minimum = 5m,
    Maximum = 2500m,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | `set` | `configuration` | Allows entering and stepping into negative values (default true). |
| `Culture` | `CultureInfo?` | `en-US` | `set` | `configuration` | Formatting culture controlling group/decimal separators and symbol placement. |
| `Currency` | `string?` | `null` | `set` | `configuration` | Controlled ISO 4217 currency code (default "USD"). |
| `DefaultCurrency` | `string` | `"USD"` | `set` | `configuration` | Initial currency code when uncontrolled. |
| `DefaultValue` | `decimal?` | `null` | `set` | `configuration` | Initial amount when uncontrolled. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional helper description. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `DisplayDigits` | `int?` | `null` | `set` | `configuration` | Optional display precision override; defaults to the active currency's ISO minor digits. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Explicit error message overriding built-in min/max validation. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional field label. |
| `Maximum` | `decimal?` | `null` | `set` | `configuration` | Maximum allowed amount (exceeding triggers refusal kick &amp; range flash). |
| `MaximumErrorFormat` | `string` | `"The maximum is {0}"` | `set` | `configuration` | Built-in error above maximum (after blur). |
| `MaximumOnlyFormat` | `string` | `"Up to {0}"` | `set` | `configuration` | Range text when only maximum is set. |
| `Minimum` | `decimal?` | `null` | `set` | `configuration` | Minimum allowed amount (validated on blur). |
| `MinimumErrorFormat` | `string` | `"The minimum is {0}"` | `set` | `configuration` | Built-in error below minimum (after blur). |
| `MinimumOnlyFormat` | `string` | `"At least {0}"` | `set` | `configuration` | Range text when only minimum is set. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion override (Full, Reduced, Off). |
| `NegativeStyle` | `MoneyNegativeStyle` | `MoneyNegativeStyle.Minus` | `set` | `configuration` | Visual presentation for negative amounts (minus, parentheses, red accent, or both). |
| `Placeholder` | `string` | `"0.00"` | `set` | `configuration` | Placeholder shown when empty. |
| `RangeFormat` | `string` | `"{0} to {1}"` | `set` | `configuration` | Range text when both limits are set; {0} is minimum, {1} is maximum. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents editing while keeping the field focusable and selectable. |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | `set` | `configuration` | Rounding mode applied when settling, stepping, displaying, and converting minor units. |
| `SearchableCurrencyMenu` | `bool` | `true` | `set` | `configuration` | Enables live search filtering inside the currency picker popover. |
| `ShowChineseUppercase` | `bool` | `false` | `set` | `configuration` | When true, displays the Chinese RMB uppercase spelling beneath the field. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Field size preset. |
| `Step` | `decimal` | `1m` | `set` | `configuration` | ArrowUp/ArrowDown increment (Shift multiplies by 10). |
| `StorageDigits` | `int?` | `null` | `set` | `configuration` | Optional storage precision override; defaults to the active currency's ISO minor digits. |
| `Value` | `decimal?` | `null` | `set` | `configuration` | Controlled amount in major units (e.g. 12.50m for $12.50). |
| `Currencies` | `IReadOnlyList<string>?` | `DefaultCodes` | `set` | `data` | Allowed currency codes; single code renders as static text. |
| `QuickAddAmounts` | `IReadOnlyList<decimal>?` | `[10, 50, 100]` | `set` | `data` | Quick-add chip increments; pass empty list to hide. |
| `CurrencyChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when the currency changes. |
| `OnCurrencyChanged` | `Action<MoneyInputCurrencyChange>?` | `null` | `set` | `callback` | Rich currency change callback with old/new code and source. |
| `OnReady` | `Action<MoneyInput>?` | `null` | `set` | `callback` | Optional callback invoked once the component instance is mounted and ready. |
| `OnValueChanged` | `Action<MoneyInputValueChange>?` | `null` | `set` | `callback` | Rich change callback with minor units, formatted string, and change source. |
| `ValueChanged` | `Action<decimal?>?` | `null` | `set` | `callback` | Callback invoked when the amount changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Draft` | `string` | `not extracted` | `get` | `read-only` | Read-only draft state exposed by the component. |
| `FormattedValue` | `string` | `not extracted` | `get` | `read-only` | Read-only formatted value state exposed by the component. |
| `IsCurrencyMenuOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is currency menu open state exposed by the component. |
| `IsKicking` | `bool` | `not extracted` | `get` | `read-only` | Read-only is kicking state exposed by the component. |
| `IsLimitFlashing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is limit flashing state exposed by the component. |
| `MinorUnits` | `long?` | `not extracted` | `get` | `read-only` | Current amount in integer minor units (e.g. 1250 cents for $12.50), or null when empty. |
| `Palette` | `MoneyInputPalette` | `not extracted` | `get` | `read-only` | Read-only palette state exposed by the component. |
| `RangeText` | `string` | `not extracted` | `get` | `read-only` | Read-only range text state exposed by the component. |
| `ShownError` | `string?` | `not extracted` | `get` | `read-only` | Read-only shown error state exposed by the component. |
| `SubtreeStats` | `MoneyInputSubtreeStats` | `not extracted` | `get` | `read-only` | Read-only subtree stats state exposed by the component. |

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

### `MoneyInputChangeSource` (enum)

Where a MoneyInput amount change came from.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Programmatic` | `` | `0` | Value was set by code or controlled prop. |
| `Type` | `` | `1` | Typing or deleting in the editor (Backspace, Delete, cut, raw input). |
| `Paste` | `` | `2` | A paste into the editor. |
| `Key` | `` | `3` | ArrowUp / ArrowDown / PageUp / PageDown. |
| `Chip` | `` | `4` | A quick-add chip. |
| `Currency` | `` | `5` | The user chose another currency and the amount was carried across (Convert). |
| `Automation` | `` | `6` | An assistive technology or programmatic automation helper set the value. |

### `MoneyInputCurrencyChange` (record)

Rich change payload for OnCurrencyChanged, mirroring official `TKCode.Arc.MoneyInputCurrencyChangedEventArgs`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldCurrency` | `string` | `` | Text data supplied by the consuming application. |
| `NewCurrency` | `string` | `` | Text data supplied by the consuming application. |
| `ChangeSource` | `MoneyInputCurrencyChangeSource` | `` | Structured data supplied by the consuming application. |

### `MoneyInputCurrencyChangeSource` (enum)

Where a MoneyInput currency change came from.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Programmatic` | `` | `0` | Value was set by code or controlled prop. |
| `Menu` | `` | `1` | The user chose a currency in the menu. |

### `MoneyInputPalette` (record)

Resolved Light/Dark OKLCH palette for MoneyInput derived from ArcDesignTokens, mirroring official `TKCode.Arc/SpecialInputs/MoneyInput/MoneyInputToken.cs`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Foreground` | `Color` | `` | Structured data supplied by the consuming application. |
| `TextSecondary` | `Color` | `` | Structured data supplied by the consuming application. |
| `TextMuted` | `Color` | `` | Structured data supplied by the consuming application. |
| `GhostDigitColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `HighlightFill` | `Color` | `` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `` | Structured data supplied by the consuming application. |
| `SurfaceRaised` | `Color` | `` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `` | Structured data supplied by the consuming application. |

### `MoneyInputSubtreeStats` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `MountedOptions` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsMenuOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ActiveAnimationTimers` | `int` | `` | Numeric value supplied by the consuming application. |
| `ImperativeFrames` | `int` | `` | Numeric value supplied by the consuming application. |
| `DomBuilds` | `int` | `` | Numeric value supplied by the consuming application. |

### `MoneyInputValueChange` (record)

Rich change payload for OnValueChanged, mirroring official `TKCode.Arc.MoneyInputValueChangedEventArgs`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldValue` | `decimal?` | `` | Structured data supplied by the consuming application. |
| `NewValue` | `decimal?` | `` | Structured data supplied by the consuming application. |
| `Currency` | `string` | `` | The user chose another currency and the amount was carried across (Convert). |
| `MinorUnits` | `long?` | `` | Structured data supplied by the consuming application. |
| `Formatted` | `string` | `` | Text data supplied by the consuming application. |
| `ChangeSource` | `MoneyInputChangeSource` | `` | Structured data supplied by the consuming application. |

### `MoneyNegativeStyle` (enum)

Formatting style for negative monetary values in MoneyInput and MoneyCurrencies.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Minus` | `` | `0` | Prefixes a leading minus sign (e.g. "-$1,234.50"). |
| `Parentheses` | `` | `1` | Wraps the formatted amount in accounting parentheses (e.g. "($1,234.50)"). |
| `RedAccent` | `` | `2` | Prefixes a leading minus sign and highlights the value in the danger/red accent color. |
| `ParenthesesRed` | `` | `3` | Wraps the amount in accounting parentheses and highlights it in the danger/red accent color. |

## Implementation notes

Arc money input (1:1 port of official `TKCode.Arc/SpecialInputs/MoneyInput`): formatted ISO 4217 currency amount field with caret-preserving live grouping, ghost decimal preview, searchable keyboard-navigable currency picker popover with gliding highlight, animated currency symbol swap, quick-add chips, min/max validation with range hint and imperative spring refusal kick, and arrow-key stepping (Shift ×10). All animations (refusal kick, range flash, currency symbol swap, menu highlight glide) run imperatively via SetStyleOverride with zero per-frame DOM rebuilds and zero idle timers when settled or unmounted.

## Accessibility and interaction

- Arc money input (1:1 port of official `TKCode.Arc/SpecialInputs/MoneyInput`): formatted ISO 4217 currency amount field with caret-preserving live grouping, ghost decimal preview, searchable keyboard-navigable currency picker popover with gliding highlight, animated currency symbol swap, quick-add chips, min/max validation with range hint and imperative spring refusal kick, and arrow-key stepping (Shift ×10).

## Motion

- Arc money input (1:1 port of official `TKCode.Arc/SpecialInputs/MoneyInput`): formatted ISO 4217 currency amount field with caret-preserving live grouping, ghost decimal preview, searchable keyboard-navigable currency picker popover with gliding highlight, animated currency symbol swap, quick-add chips, min/max validation with range hint and imperative spring refusal kick, and arrow-key stepping (Shift ×10).
- All animations (refusal kick, range flash, currency symbol swap, menu highlight glide) run imperatively via SetStyleOverride with zero per-frame DOM rebuilds and zero idle timers when settled or unmounted.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

ISO 4217 currency input with caret-preserving live grouping, searchable currency menu, animated symbol swap, quick-add chips, range limits with imperative refusal kick, and arrow-key stepping (Shift ×10).

````csharp
new MoneyInput
{
    Label = "Transfer amount",
    DefaultValue = 250.00m,
    DefaultCurrency = "USD",
    Minimum = 5m,
    Maximum = 2500m,
};
````

### Multi-precision ISO 4217 (0, 2 & 3 decimals)

Automatically adapts minor-unit precision: 0-decimal JPY/KRW, 2-decimal EUR (single-currency locked), and 3-decimal KWD/BHD.

````csharp
new MoneyInput { Label = "Tokyo stipend", DefaultCurrency = "JPY", DefaultValue = 15000m };
new MoneyInput { Label = "Invoice", DefaultCurrency = "EUR", Currencies = ["EUR"], DefaultValue = 420.50m };
new MoneyInput { Label = "Kuwaiti Dinar", DefaultCurrency = "KWD", DefaultValue = 12.345m };
````

### Locale suffix, error & disabled states

Supports culture-aware suffix symbols (e.g. de-DE), explicit ErrorMessage overrides, descriptions, and disabled escrow fields.

````csharp
new MoneyInput { Label = "Payout request", DefaultValue = 5000m, ErrorMessage = "Exceeds available balance ($3,420.00)." };
new MoneyInput { Label = "Reserved escrow", DefaultCurrency = "EUR", Culture = global::AwA.Arc.ArcCulture.Get("de-DE"), Disabled = true };
````

## Related

- [Number field](https://awaui.com/arc/components/number-field.md): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](https://awaui.com/arc/components/quantity-morph.md): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](https://awaui.com/arc/components/tag-input.md): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](https://awaui.com/arc/components/shortcut-recorder.md): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Phone input](https://awaui.com/arc/components/phone-input.md): International phone input with searchable country picker, national formatting and E.164 output.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/MoneyInput.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
