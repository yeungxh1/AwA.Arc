# Product detail

> A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Commerce`
- Class: `AwA.Arc.Blocks.ProductDetail`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Commerce`
- Gallery: https://awaui.com/arc/blocks/product-detail
- Canonical markdown: https://awaui.com/arc/screens/product-detail.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new ProductDetail();
var byName = BlockRegistry.Create("ProductDetail");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Brand` | `string` | `"Fernhill"` | `set` | `configuration` | Text value controlling the component's brand content. |
| `CompareAtPrice` | `double` | `0` | `set` | `configuration` | Controls the compare at price setting. |
| `DefaultFinish` | `string` | `"clay"` | `set` | `configuration` | Text value controlling the component's default finish content. |
| `DefaultSize` | `string` | `"small"` | `set` | `configuration` | Text value controlling the component's default size content. |
| `DefaultView` | `string` | `"overview"` | `set` | `configuration` | Text value controlling the component's default view content. |
| `MaxQuantity` | `int` | `9` | `set` | `configuration` | Controls the max quantity setting. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Price` | `double` | `180` | `set` | `configuration` | Controls the price setting. |
| `ProductName` | `string` | `"Arch ceramic lamp"` | `set` | `configuration` | Text value controlling the component's product name content. |
| `OnReady` | `Action<ProductDetail>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNav` | `string` | `not extracted` | `get` | `read-only` | Read-only active nav state exposed by the component. |
| `ActiveOverviewPhotoId` | `string` | `not extracted` | `get` | `read-only` | Read-only active overview photo id state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `Activity` | `IReadOnlyList<ProductActivityRecord>` | `not extracted` | `get` | `read-only` | Read-only activity state exposed by the component. |
| `AnalyticsMetric` | `string` | `not extracted` | `get` | `read-only` | Read-only analytics metric state exposed by the component. |
| `AnalyticsRangeDays` | `int` | `not extracted` | `get` | `read-only` | Read-only analytics range days state exposed by the component. |
| `BagItemCount` | `int` | `not extracted` | `get` | `read-only` | Read-only bag item count state exposed by the component. |
| `BagItems` | `IReadOnlyList<StorefrontBagItem>` | `not extracted` | `get` | `read-only` | Read-only bag items state exposed by the component. |
| `BagSubtotal` | `int` | `not extracted` | `get` | `read-only` | Read-only bag subtotal state exposed by the component. |
| `DirtyChangeCount` | `int` | `not extracted` | `get` | `read-only` | Read-only dirty change count state exposed by the component. |
| `DraftChannels` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only draft channels state exposed by the component. |
| `DraftImages` | `IReadOnlyList<ProductPhotoSpec>` | `not extracted` | `get` | `read-only` | Read-only draft images state exposed by the component. |
| `DraftName` | `string` | `not extracted` | `get` | `read-only` | Read-only draft name state exposed by the component. |
| `DraftStatus` | `string` | `not extracted` | `get` | `read-only` | Read-only draft status state exposed by the component. |
| `DraftSummary` | `string` | `not extracted` | `get` | `read-only` | Read-only draft summary state exposed by the component. |
| `DraftTags` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only draft tags state exposed by the component. |
| `HoveredAnalyticsBarIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only hovered analytics bar index state exposed by the component. |
| `IsBagOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is bag open state exposed by the component. |
| `IsDirty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dirty state exposed by the component. |
| `IsLightboxOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is lightbox open state exposed by the component. |
| `IsWishlisted` | `bool` | `not extracted` | `get` | `read-only` | Read-only is wishlisted state exposed by the component. |
| `LowOrOutVariantCount` | `int` | `not extracted` | `get` | `read-only` | Read-only low or out variant count state exposed by the component. |
| `ReviewSort` | `string` | `not extracted` | `get` | `read-only` | Read-only review sort state exposed by the component. |
| `ReviewStarFilter` | `int?` | `not extracted` | `get` | `read-only` | Read-only review star filter state exposed by the component. |
| `SelectedVariantKey` | `string` | `not extracted` | `get` | `read-only` | Read-only selected variant key state exposed by the component. |
| `ShowCost` | `bool` | `not extracted` | `get` | `read-only` | Read-only show cost state exposed by the component. |
| `StorefrontDevice` | `string` | `not extracted` | `get` | `read-only` | Read-only storefront device state exposed by the component. |
| `StorefrontFinishId` | `string` | `not extracted` | `get` | `read-only` | Read-only storefront finish id state exposed by the component. |
| `StorefrontQuantity` | `int` | `not extracted` | `get` | `read-only` | Read-only storefront quantity state exposed by the component. |
| `StorefrontSizeId` | `string` | `not extracted` | `get` | `read-only` | Read-only storefront size id state exposed by the component. |
| `StorefrontSlideIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only storefront slide index state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast message state exposed by the component. |
| `TotalAvailable` | `int` | `not extracted` | `get` | `read-only` | Read-only total available state exposed by the component. |
| `TotalCommitted` | `int` | `not extracted` | `get` | `read-only` | Read-only total committed state exposed by the component. |
| `TotalIncoming` | `int` | `not extracted` | `get` | `read-only` | Read-only total incoming state exposed by the component. |
| `TotalOnHand` | `int` | `not extracted` | `get` | `read-only` | Read-only total on hand state exposed by the component. |
| `TransferReceived` | `bool` | `not extracted` | `get` | `read-only` | Read-only transfer received state exposed by the component. |
| `UpdatedLabel` | `string` | `not extracted` | `get` | `read-only` | Read-only updated label state exposed by the component. |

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

### `ProductActivityRecord` (record)

Inventory or product audit trail entry shown in Inventory History.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `PersonId` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `When` | `string` | `` | Text data supplied by the consuming application. |

### `ProductPhotoSpec` (record)

Editorial studio photo entry belonging to a product or finish.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Alt` | `string` | `` | Text data supplied by the consuming application. |

### `StorefrontBagItem` (record)

Line item stored inside the interactive Storefront shopping bag.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `VariantKey` | `string` | `` | Text data supplied by the consuming application. |
| `ProductName` | `string` | `` | Text data supplied by the consuming application. |
| `FinishName` | `string` | `` | Text data supplied by the consuming application. |
| `SizeName` | `string` | `` | Text data supplied by the consuming application. |
| `SwatchHex` | `string` | `` | Text data supplied by the consuming application. |
| `ImageId` | `string` | `` | Text data supplied by the consuming application. |
| `UnitPrice` | `int` | `` | Numeric value supplied by the consuming application. |
| `Quantity` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Full-page Product Detail merchant &amp; storefront workspace (1:1 port of official `uiarc.dev/components/screens/product-detail` for Fernhill's `Arch ceramic lamp`): Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account), live Save / Discard / Preview header, 4 product tabs (`Overview`, `Inventory`, `Analytics`, `Storefront`), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, `J`/`K` variant stepping), incoming Transfer `T-0193` receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart, and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive rating histogram &amp; verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps DrawingSurface rendering with cached TextLayouts, zero idle timers, full Reduced support, and zero root Build rebuilds.

## Accessibility and interaction

- Full-page Product Detail merchant &amp; storefront workspace (1:1 port of official `uiarc.dev/components/screens/product-detail` for Fernhill's `Arch ceramic lamp`): Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account), live Save / Discard / Preview header, 4 product tabs (`Overview`, `Inventory`, `Analytics`, `Storefront`), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, `J`/`K` variant stepping), incoming Transfer `T-0193` receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart, and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive rating histogram &amp; verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps DrawingSurface rendering with cached TextLayouts, zero idle timers, full Reduced support, and zero root Build rebuilds.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-page Product Detail merchant &amp; storefront workspace (1:1 port of official `uiarc.dev/components/screens/product-detail` for Fernhill's `Arch ceramic lamp`): Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account), live Save / Discard / Preview header, 4 product tabs (`Overview`, `Inventory`, `Analytics`, `Storefront`), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, `J`/`K` variant stepping), incoming Transfer `T-0193` receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart, and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive rating histogram &amp; verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps DrawingSurface rendering with cached TextLayouts, zero idle timers, full Reduced support, and zero root Build rebuilds.

## Performance

- Full-page Product Detail merchant &amp; storefront workspace (1:1 port of official `uiarc.dev/components/screens/product-detail` for Fernhill's `Arch ceramic lamp`): Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account), live Save / Discard / Preview header, 4 product tabs (`Overview`, `Inventory`, `Analytics`, `Storefront`), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, `J`/`K` variant stepping), incoming Transfer `T-0193` receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart, and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive rating histogram &amp; verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps DrawingSurface rendering with cached TextLayouts, zero idle timers, full Reduced support, and zero root Build rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Product detail

A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new ProductDetail();
var byName = BlockRegistry.Create("ProductDetail");
````

## Related

- [Product listing](https://awaui.com/arc/screens/product-listing.md): A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.
- [Invoice studio](https://awaui.com/arc/screens/invoice-studio.md): An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductDetail.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
