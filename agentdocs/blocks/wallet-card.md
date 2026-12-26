# Wallet card

> A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Commerce`
- Class: `AwA.Arc.Blocks.WalletCard`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/wallet-card
- Canonical markdown: https://awaui.com/arc/blocks/wallet-card.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new WalletCard();
var byName = BlockRegistry.Create("WalletCard");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Balance` | `double` | `14820.65` | `set` | `configuration` | Controls the balance setting. |
| `CardHolder` | `string` | `"CLAIRE HENDERSON"` | `set` | `configuration` | Text value controlling the component's card holder content. |
| `CardNumber` | `string` | `"4921 8402 3190 7742"` | `set` | `configuration` | Text value controlling the component's card number content. |
| `Cvc` | `string` | `"842"` | `set` | `configuration` | Text value controlling the component's cvc content. |
| `Expiry` | `string` | `"09 / 29"` | `set` | `configuration` | Text value controlling the component's expiry content. |
| `MonthlyLimit` | `double` | `5000` | `set` | `configuration` | Controls the monthly limit setting. |
| `MonthlySpend` | `double` | `3240` | `set` | `configuration` | Controls the monthly spend setting. |
| `Transactions` | `IReadOnlyList<WalletTransaction>?` | `null` | `set` | `data` | Collection or structured transactions data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WalletTransaction` (record)

A transaction row shown in WalletCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Merchant` | `string` | `` | Text data supplied by the consuming application. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `` | Text data supplied by the consuming application. |
| `Amount` | `double` | `` | Numeric value supplied by the consuming application. |
| `Pending` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Payment card surface with invented network mark, balance &amp; monthly spend meter, Freeze card toggle (frosts card state), Reveal/Copy card number toggle, and recent transactions list.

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
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Wallet card

A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new WalletCard();
var byName = BlockRegistry.Create("WalletCard");
````

## Related

- [Delivery tracker](https://awaui.com/arc/blocks/delivery-tracker.md): Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.
- [Seat map](https://awaui.com/arc/blocks/seat-map.md): Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.
- [Turntable viewer](https://awaui.com/arc/blocks/turntable-viewer.md): A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/WalletCard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
