# Cart fly

> Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.CartFly`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/cart-fly
- Canonical markdown: https://awaui.com/arc/components/cart-fly.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/cart-fly (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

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
<CartFly Count={cartCount} CountChanged={c => cartCount = c}>
  <header>
    <CartFlyCart LabelText="Bag" OnClick={ToggleBag} />
  </header>
  <div data-cart-fly-item="true">
    <div data-cart-fly-source="true">...</div>
    <CartFlyButton Name="Linen throw" />
  </div>
</CartFly>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Count` | `int?` | `null` | `set` | `configuration` | Controlled item count in the cart. Pair with CountChanged or derive from external cart state. |
| `DefaultCount` | `int` | `0` | `set` | `configuration` | Initial item count when uncontrolled (default 0). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to MotionLevel). |
| `Announce` | `Func<string, int, string>?` | `null` | `set` | `callback` | Custom polite live-region announcement formatter. Defaults to `"{name} added to cart. {countLabel} in cart."`. |
| `CountChanged` | `Action<int>?` | `null` | `set` | `callback` | Called immediately on press before the flying copy lands. |
| `CountLabel` | `Func<int, string>?` | `null` | `set` | `callback` | Custom spoken count formatter (default: `"empty"`, `"1 item"`, `"{n} items"`). |
| `OnAdd` | `Action<CartFlyAddOptions>?` | `null` | `set` | `callback` | Called once per add with name, image, source element, and quantity. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Layout children containing one CartFlyCart and any number of CartFlyButton parts. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional Tailwind classes merged onto the wrapper element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS styles applied to the wrapper element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `CartFlyButton`

Full type: `AwA.Arc.CartFlyButton`

Trigger button inside a CartFly that launches a flying product copy on press and confirms in place with a self-drawing checkmark without shifting button width. Pressing again during confirmation redraws the tick and resets ConfirmForMs.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AddedLabel` | `string` | `"Added"` | `set` | `configuration` | Confirmation label shown after press (default `"Added"`). |
| `ConfirmForMs` | `int` | `1600` | `set` | `configuration` | Duration in milliseconds that AddedLabel stays visible before returning to Label (default 1600). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables the button (for example when sold out). |
| `Image` | `string?` | `null` | `set` | `configuration` | Optional image URL for the flying copy. Defaults to the source element's `src` or rendered snapshot. |
| `Label` | `string` | `"Add to cart"` | `set` | `configuration` | Optional visible label node beside the bag icon (e.g. `new Text("Bag")`). |
| `Name` | `string?` | `null` | `set` | `configuration` | Product name used in the accessible button label (`"Add to cart, {Name}"`) and live announcement. |
| `Quantity` | `int` | `1` | `set` | `configuration` | Number of items added per press (default 1). |
| `SourceKey` | `string?` | `null` | `set` | `configuration` | Optional key matching a `data-cart-fly-source="{SourceKey}"` element when outside an item wrapper. |
| `SourceRef` | `Ref<Element>?` | `null` | `set` | `configuration` | Explicit source element the flying copy launches from. Defaults to `[data-cart-fly-source]` inside closest `[data-cart-fly-item]`, then the button. |
| `Variant` | `CartFlyButtonVariant` | `CartFlyButtonVariant.Primary` | `set` | `configuration` | Button visual variant: filled Primary or quiet bordered Secondary. |
| `OnAdd` | `Action?` | `null` | `set` | `callback` | Called once per add with product name, image, source element, and quantity as the copy launches. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional Tailwind classes merged onto the wrapper element. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Ref to the rendered button or container element (for returning focus after closing a drawer). |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS styles applied to the wrapper element. |

#### `CartFlyButtonVariant` (enum)

Visual style variant for CartFlyButton.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Primary` | `` | `0` | High-contrast filled primary button. |
| `Secondary` | `` | `1` | Quiet bordered button suited for dense product grids. |

### `CartFlyCart`

Full type: `AwA.Arc.CartFlyCart`

Destination shopping bag/basket inside a CartFly that catches flying copies with additive-impulse spring physics (vertical dip, base-anchored squash/stretch, alternating subtle side rock, and badge pop) and displays the landed count on an odometer-rolling morph-width badge. Renders as a button when OnClick is set, or `role="img"` otherwise.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | `set` | `configuration` | Accessible name override. Defaults to `"Cart, {countLabel}"` reflecting the landed count. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Icon displayed at 20px. Defaults to ShoppingBag. |
| `LabelText` | `string?` | `null` | `set` | `configuration` | Optional visible label string beside the bag icon (convenience alternative to Label). |
| `Label` | `Node?` | `null` | `set` | `slot` | Optional visible label node beside the bag icon (e.g. `new Text("Bag")`). |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Makes the cart an interactive button (for example to open a cart drawer). Omit for `role="img"`. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional Tailwind classes merged onto the wrapper element. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Ref to the rendered button or container element (for returning focus after closing a drawer). |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS styles applied to the wrapper element. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `CartFlyAddOptions` (record)

Payload passed to OnAdd whenever an item is added.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string?` | `` | Display or lookup name for the model instance. |
| `Image` | `string?` | `` | Text data supplied by the consuming application. |
| `Source` | `Element?` | `` | Structured data supplied by the consuming application. |
| `Quantity` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Context root and viewport overlay portal for the Arc UI `CartFly` component family (CartFly, CartFlyCart, CartFlyButton). Holds the cart count and drives all concurrent airborne product copies on a single pointer-transparent viewport DrawingSurface with zero layout thrash. Real count and CountChanged update immediately on press, while the visible CartFlyCart counter increments as each copy lands (at 93% flight progress), or immediately under Reduced/Off motion or when either source or cart is off-screen.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Real count and CountChanged update immediately on press, while the visible CartFlyCart counter increments as each copy lands (at 93% flight progress), or immediately under Reduced/Off motion or when either source or cart is off-screen.

## Responsive and platform behavior

- Context root and viewport overlay portal for the Arc UI `CartFly` component family (CartFly, CartFlyCart, CartFlyButton).
- Holds the cart count and drives all concurrent airborne product copies on a single pointer-transparent viewport DrawingSurface with zero layout thrash.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Shop grid

Click Add to cart on any product. A cropped copy lifts off the card, arcs into the header bag from above, squashes the bag with additive catch impulses, and rolls the badge counter on arrival. Click Bag to inspect or clear items.

````csharp
<CartFly Count={cartCount} CountChanged={c => cartCount = c}>
  <header>
    <CartFlyCart LabelText="Bag" OnClick={ToggleBag} />
  </header>
  <div data-cart-fly-item="true">
    <div data-cart-fly-source="true">...</div>
    <CartFlyButton Name="Linen throw" />
  </div>
</CartFly>
````

### Dense grid & rapid catch

Quiet Secondary buttons in a dense row feeding an icon-only bag (role="img"). Click rapidly to see consecutive catch impulses stack without restarting, and cross 9 → 10 to see the badge grow a tens column on the morph spring.

````csharp
new CartFly
{
    DefaultCount = 8,
    Children =
    [
        new CartFlyCart(),
        new CartFlyButton { Name = "Espresso cup", Variant = CartFlyButtonVariant.Secondary },
    ],
};
````

### Reduced motion

With reduced motion nothing flies: the count updates at once, the badge fades, the bag stays still, and the button confirms with a plain fade.

````csharp
new CartFly
{
    MotionLevelOverride = ArcMotionLevel.Reduced,
    Children = [ ... ],
};
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Button group](https://awaui.com/arc/components/button-group.md): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/CartFly.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
