# Product listing

> A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Commerce`
- Class: `AwA.Arc.Blocks.ProductListing`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Commerce`
- Gallery: https://awaui.com/arc/blocks/product-listing
- Canonical markdown: https://awaui.com/arc/screens/product-listing.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.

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
var block = new ProductListing();
var byName = BlockRegistry.Create("ProductListing");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultSort` | `string` | `"featured"` | `set` | `configuration` | Text value controlling the component's default sort content. |
| `DefaultView` | `string` | `"grid"` | `set` | `configuration` | Text value controlling the component's default view content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `StoreName` | `string` | `"Oakmere"` | `set` | `configuration` | Text value controlling the component's store name content. |
| `Title` | `string` | `"Products"` | `set` | `configuration` | Primary title displayed by the component. |
| `InitialProducts` | `IReadOnlyList<CatalogProduct>?` | `null` | `set` | `data` | Collection or structured initial products data consumed by the component. |
| `OnProductChange` | `Action<CatalogProduct>?` | `null` | `set` | `callback` | Invoked after product changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ProductListing>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNav` | `string` | `not extracted` | `get` | `read-only` | Read-only active nav state exposed by the component. |
| `ActiveStatusTab` | `string` | `not extracted` | `get` | `read-only` | Read-only active status tab state exposed by the component. |
| `ActiveViewMode` | `string` | `not extracted` | `get` | `read-only` | Read-only active view mode state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `FrameTickCount` | `int` | `not extracted` | `get` | `read-only` | Read-only frame tick count state exposed by the component. |
| `HasActiveFilters` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active filters state exposed by the component. |
| `InspectedProductId` | `string?` | `not extracted` | `get` | `read-only` | Read-only inspected product id state exposed by the component. |
| `IsAnimationLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animation loop active state exposed by the component. |
| `IsDraggingRow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dragging row state exposed by the component. |
| `IsInspectorOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is inspector open state exposed by the component. |
| `LastExportCsv` | `string` | `not extracted` | `get` | `read-only` | Read-only last export csv state exposed by the component. |
| `NoticeText` | `string?` | `not extracted` | `get` | `read-only` | Read-only notice text state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `Products` | `IReadOnlyList<CatalogProduct>` | `not extracted` | `get` | `read-only` | Read-only products state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SelectedProductIds` | `IReadOnlyCollection<string>` | `not extracted` | `get` | `read-only` | Read-only selected product ids state exposed by the component. |
| `ShowSales` | `bool` | `not extracted` | `get` | `read-only` | Read-only show sales state exposed by the component. |
| `SortBy` | `string` | `not extracted` | `get` | `read-only` | Read-only sort by state exposed by the component. |
| `VisibleProducts` | `IReadOnlyList<CatalogProduct>` | `not extracted` | `get` | `read-only` | Read-only visible products state exposed by the component. |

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

### `CatalogProduct` (record)

Full catalog product record rendered and edited in ProductListing.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Detail` | `string` | `` | Text data supplied by the consuming application. |
| `Price` | `int` | `` | Numeric value supplied by the consuming application. |
| `CompareAt` | `int?` | `` | Structured data supplied by the consuming application. |
| `ArtKind` | `string` | `` | Text data supplied by the consuming application. |
| `Colors` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Sizes` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Sku` | `string` | `` | Text data supplied by the consuming application. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `string` | `` | Text data supplied by the consuming application. |
| `Stock` | `IReadOnlyDictionary<string, int>` | `` | Collection data supplied by the consuming application. |
| `Sold30` | `int` | `` | Numeric value supplied by the consuming application. |
| `Sales14` | `IReadOnlyList<int>` | `` | Collection data supplied by the consuming application. |
| `Channels` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Updated` | `string` | `` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Added` | `int` | `` | Numeric value supplied by the consuming application. |
| `Rank` | `int` | `` | Numeric value supplied by the consuming application. |
| `Activity` | `IReadOnlyList<ProductActivityItem>` | `` | Collection data supplied by the consuming application. |

### `ProductActivityItem` (record)

Timeline activity entry displayed in the ProductListing product inspector.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `PersonId` | `string` | `` | Text data supplied by the consuming application. |
| `PersonName` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `When` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Full-page commerce product listing screen (1:1 port of official `uiarc.dev/components/screens/product-listing`): Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge, Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo, status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range, Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps DrawingSurface rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and a slide-over Product Inspector drawer with studio/room gallery toggle, inline name &amp; price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Full-page commerce product listing screen (1:1 port of official `uiarc.dev/components/screens/product-listing`): Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge, Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo, status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range, Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps DrawingSurface rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and a slide-over Product Inspector drawer with studio/room gallery toggle, inline name &amp; price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.

## Responsive and platform behavior

- A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.
- Full-page commerce product listing screen (1:1 port of official `uiarc.dev/components/screens/product-listing`): Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge, Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo, status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range, Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps DrawingSurface rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and a slide-over Product Inspector drawer with studio/room gallery toggle, inline name &amp; price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.

## Performance

- Full-page commerce product listing screen (1:1 port of official `uiarc.dev/components/screens/product-listing`): Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge, Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo, status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range, Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps DrawingSurface rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and a slide-over Product Inspector drawer with studio/room gallery toggle, inline name &amp; price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Product listing

A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new ProductListing();
var byName = BlockRegistry.Create("ProductListing");
````

## Related

- [Product detail](https://awaui.com/arc/screens/product-detail.md): A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.
- [Invoice studio](https://awaui.com/arc/screens/invoice-studio.md): An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductListing.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
