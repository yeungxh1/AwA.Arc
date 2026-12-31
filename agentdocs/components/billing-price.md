# Billing price

> Rolling price display with struck-through previous amount and period swap.

## Identity

- Kind: `component`
- Section / category: `Components` / `Toggles`
- Class: `AwA.Arc.BillingPrice`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/billing-price
- Canonical markdown: https://awaui.com/arc/components/billing-price.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/billing-price (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need rolling price display with struck-through previous amount and period swap.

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
new BillingToggle
{
    Period = period,
    PeriodChanged = p => period = p,
    SavingsBadge = "Save 20%",
};

new BillingPrice
{
    Amount = isAnnual ? 19m : 24m,
    WasAmount = isAnnual ? 24m : null,
    Currency = "$",
    Period = isAnnual ? "per seat / mo, billed annually" : "per seat / month",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Amount` | `decimal` | `0` | `set` | `configuration` | Current displayed price. |
| `Currency` | `string` | `"$"` | `set` | `configuration` | Prefix currency sign or code. |
| `Decimals` | `int` | `0` | `set` | `configuration` | Number of fractional digits displayed. |
| `Period` | `string?` | `null` | `set` | `configuration` | Trailing billing cadence label. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Typography scale (Small, Medium, Large). |
| `WasAmount` | `decimal?` | `null` | `set` | `configuration` | Previous price shown struck through when greater than Amount. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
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

## Implementation notes

Companion price display for BillingToggle: rolls digits smoothly via AnimatedCounter, reveals a struck-through WasAmount when discounted, and swaps Period copy in place.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Companion price display for BillingToggle: rolls digits smoothly via AnimatedCounter, reveals a struck-through WasAmount when discounted, and swaps Period copy in place.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Pricing cards with BillingToggle

Toggle between Monthly and Annual billing to watch BillingPrice roll amounts, reveal struck-through previous pricing, and swap cadence copy.

````csharp
new BillingToggle
{
    Period = period,
    PeriodChanged = p => period = p,
    SavingsBadge = "Save 20%",
};

new BillingPrice
{
    Amount = isAnnual ? 19m : 24m,
    WasAmount = isAnnual ? 24m : null,
    Currency = "$",
    Period = isAnnual ? "per seat / mo, billed annually" : "per seat / month",
};
````

### Sizes, currencies & decimals

Supports Small, Medium, and Large typography scales, custom currency prefixes, and fractional cents via Decimals.

````csharp
new BillingPrice { Amount = 9.99m, Decimals = 2, Currency = "€", Size = ControlSize.Small, Period = "/ mo" };
new BillingPrice { Amount = 4800m, WasAmount = 6000m, Currency = "¥", Size = ControlSize.Large, Period = "/ 月" };
````

## Related

- [Switch](https://awaui.com/arc/components/switch.md): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Eclipse toggle](https://awaui.com/arc/components/eclipse-toggle.md): Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.
- [Checkbox](https://awaui.com/arc/components/checkbox.md): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](https://awaui.com/arc/components/radio-group.md): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](https://awaui.com/arc/components/radio-cards.md): Rich selectable option cards with titles, descriptions, badges and active accent rings.

## Source and validation

- `src/AwA.Arc.Primitives/Toggles/BillingPrice.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
