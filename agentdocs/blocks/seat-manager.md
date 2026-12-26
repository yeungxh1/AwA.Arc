# Seat manager

> A team seats card with an avatar row and a seat meter for members, invites and open seats, a stepper that rolls today's prorated charge and the new monthly total, a confirm step before any charge, invites you can resend or revoke with undo, and a full-team state that offers another seat.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Pricing`
- Class: `AwA.Arc.Blocks.SeatManager`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/seat-manager
- Canonical markdown: https://awaui.com/arc/blocks/seat-manager.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a team seats card with an avatar row and a seat meter for members, invites and open seats, a stepper that rolls today's prorated charge and the new monthly total, a confirm step before any charge, invites you can resend or revoke with undo, and a full-team state that offers another seat.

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
var block = new SeatManager();
var byName = BlockRegistry.Create("SeatManager");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `PricePerSeatMonthly` | `double` | `29` | `set` | `configuration` | Controls the price per seat monthly setting. |
| `ProrationFraction` | `double` | `0.45` | `set` | `configuration` | Controls the proration fraction setting. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Team seats card with avatar stack, UsageMeter (members/invites/open), seat quantity stepper with prorated today charge &amp; new monthly total, confirm step, and pending invites with resend/revoke and undo.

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

### Seat manager

A team seats card with an avatar row and a seat meter for members, invites and open seats, a stepper that rolls today's prorated charge and the new monthly total, a confirm step before any charge, invites you can resend or revoke with undo, and a full-team state that offers another seat.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new SeatManager();
var byName = BlockRegistry.Create("SeatManager");
````

## Related

- [Plan comparison](https://awaui.com/arc/blocks/plan-comparison.md): Plan cards with a monthly or yearly switch that rolls every price to the new period, a highlighted plan, and a feature matrix that shows what each tier adds.
- [Pricing calculator](https://awaui.com/arc/blocks/pricing-calculator.md): Plan cards priced by a seat slider and a billing switch: prices roll digit by digit as you drag, and the recommended badge glides to the plan that fits the team.
- [Usage pricing](https://awaui.com/arc/blocks/usage-pricing.md): A pricing calculator that picks the plan for you: drag seats and monthly traffic and the plan name morphs, the estimate counts to the new total and the call to action follows.
- [Cart drawer](https://awaui.com/arc/blocks/cart-drawer.md): A product grid whose items fly into the cart button, a count that rolls, and a side drawer with quantity steppers, a free-shipping progress bar, a rolling subtotal and checkout.
- [Checkout summary](https://awaui.com/arc/blocks/checkout-summary.md): An order summary where an accepted promo code turns into a removable chip, discount and tax lines slide in, totals roll to the new amount and the pay button walks through processing to paid.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/SeatManager.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
