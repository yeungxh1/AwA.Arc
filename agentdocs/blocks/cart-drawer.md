# Cart drawer

> A product grid whose items fly into the cart button, a count that rolls, and a side drawer with quantity steppers, a free-shipping progress bar, a rolling subtotal and checkout.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Pricing`
- Class: `AwA.Arc.Blocks.CartDrawer`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/cart-drawer
- Canonical markdown: https://awaui.com/arc/blocks/cart-drawer.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a product grid whose items fly into the cart button, a count that rolls, and a side drawer with quantity steppers, a free-shipping progress bar, a rolling subtotal and checkout.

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
var block = new CartDrawer();
var byName = BlockRegistry.Create("CartDrawer");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `FreeShippingThreshold` | `double` | `150` | `set` | `configuration` | Controls the free shipping threshold setting. |
| `Catalog` | `IReadOnlyList<CartCatalogItem>?` | `null` | `set` | `data` | Collection or structured catalog data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CartCatalogItem` (record)

A catalog product item for CartDrawer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Price` | `double` | `` | Numeric value supplied by the consuming application. |
| `BadgeText` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Product catalog grid with Add to cart buttons, rolling cart badge counter, openable cart panel with quantity steppers, free-shipping progress bar, subtotal, and checkout state.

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

### Cart drawer

A product grid whose items fly into the cart button, a count that rolls, and a side drawer with quantity steppers, a free-shipping progress bar, a rolling subtotal and checkout.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new CartDrawer();
var byName = BlockRegistry.Create("CartDrawer");
````

## Related

- [Plan comparison](https://awaui.com/arc/blocks/plan-comparison.md): Plan cards with a monthly or yearly switch that rolls every price to the new period, a highlighted plan, and a feature matrix that shows what each tier adds.
- [Pricing calculator](https://awaui.com/arc/blocks/pricing-calculator.md): Plan cards priced by a seat slider and a billing switch: prices roll digit by digit as you drag, and the recommended badge glides to the plan that fits the team.
- [Usage pricing](https://awaui.com/arc/blocks/usage-pricing.md): A pricing calculator that picks the plan for you: drag seats and monthly traffic and the plan name morphs, the estimate counts to the new total and the call to action follows.
- [Checkout summary](https://awaui.com/arc/blocks/checkout-summary.md): An order summary where an accepted promo code turns into a removable chip, discount and tax lines slide in, totals roll to the new amount and the pay button walks through processing to paid.
- [Live checkout](https://awaui.com/arc/blocks/checkout-live.md): A subscription checkout whose summary recalculates with every change to plan, billing period, add-ons and details, then moves to the centre and unfolds into a receipt.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/CartDrawer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
