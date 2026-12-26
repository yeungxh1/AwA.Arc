# Invoice studio

> An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Commerce`
- Class: `AwA.Arc.Blocks.InvoiceStudio`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Commerce`
- Gallery: https://awaui.com/arc/blocks/invoice-studio
- Canonical markdown: https://awaui.com/arc/screens/invoice-studio.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need an invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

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
var block = new InvoiceStudio();
var byName = BlockRegistry.Create("InvoiceStudio");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `SenderAddress` | `string` | `"44 Hudson Street, New York, NY 10013"` | `set` | `configuration` | Text value controlling the component's sender address content. |
| `SenderBank` | `string` | `"Chase, routing 021000021, account ending 4821"` | `set` | `configuration` | Text value controlling the component's sender bank content. |
| `SenderEmail` | `string` | `"billing@northstar.studio"` | `set` | `configuration` | Text value controlling the component's sender email content. |
| `SenderName` | `string` | `"Northstar Studio"` | `set` | `configuration` | Text value controlling the component's sender name content. |
| `Title` | `string` | `"Invoice studio"` | `set` | `configuration` | Primary title displayed by the component. |
| `Today` | `DateOnly?` | `null` | `set` | `configuration` | Controls the today setting. |
| `OnReady` | `Action<InvoiceStudio>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `Clients` | `IReadOnlyList<InvoiceStudioClient>` | `not extracted` | `get` | `read-only` | Read-only clients state exposed by the component. |
| `CollectedNovemberCount` | `int` | `not extracted` | `get` | `read-only` | Read-only collected november count state exposed by the component. |
| `CollectedNovemberTotal` | `double` | `not extracted` | `get` | `read-only` | Read-only collected november total state exposed by the component. |
| `CurrentToday` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only current today state exposed by the component. |
| `DraftsTotal` | `double` | `not extracted` | `get` | `read-only` | Read-only drafts total state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | `get` | `read-only` | Read-only has undo toast state exposed by the component. |
| `Invoices` | `IReadOnlyList<InvoiceRecord>` | `not extracted` | `get` | `read-only` | Read-only invoices state exposed by the component. |
| `IsDetailsPanelOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is details panel open state exposed by the component. |
| `IsPaymentLinkCopied` | `bool` | `not extracted` | `get` | `read-only` | Read-only is payment link copied state exposed by the component. |
| `IsPreviewMode` | `bool` | `not extracted` | `get` | `read-only` | Read-only is preview mode state exposed by the component. |
| `IsReminderSentForSelected` | `bool` | `not extracted` | `get` | `read-only` | Read-only is reminder sent for selected state exposed by the component. |
| `IsSendDialogOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is send dialog open state exposed by the component. |
| `LastExportedCsv` | `string` | `not extracted` | `get` | `read-only` | Read-only last exported csv state exposed by the component. |
| `OpenTotal` | `double` | `not extracted` | `get` | `read-only` | Read-only open total state exposed by the component. |
| `OverdueTotal` | `double` | `not extracted` | `get` | `read-only` | Read-only overdue total state exposed by the component. |
| `SaveState` | `string` | `not extracted` | `get` | `read-only` | Read-only save state state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SelectedInvoice` | `InvoiceRecord` | `not extracted` | `get` | `read-only` | Read-only selected invoice state exposed by the component. |
| `SelectedInvoiceId` | `string` | `not extracted` | `get` | `read-only` | Read-only selected invoice id state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast message state exposed by the component. |
| `ToastTone` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast tone state exposed by the component. |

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

### `InvoiceActivityEvent` (record)

Timeline activity event recorded on an invoice.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `When` | `string` | `` | Text data supplied by the consuming application. |
| `AvatarInitials` | `string?` | `` | Text data supplied by the consuming application. |
| `AvatarTone` | `string?` | `` | Text data supplied by the consuming application. |

### `InvoicePaymentMethods` (record)

Accepted online and offline payment methods configured on an invoice.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Card` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ApplePay` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `GooglePay` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Bank` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `InvoiceRecord` (record)

Full invoice record managed by InvoiceStudio.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Number` | `string` | `` | Text data supplied by the consuming application. |
| `ClientId` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `InvoiceStatus` | `` | Structured data supplied by the consuming application. |
| `Issued` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `TermsDays` | `int` | `` | Numeric value supplied by the consuming application. |
| `TaxRatePercent` | `double` | `` | Numeric value supplied by the consuming application. |
| `Items` | `IReadOnlyList<InvoiceStudioLine>` | `` | Collection data supplied by the consuming application. |
| `Notes` | `string` | `` | Text data supplied by the consuming application. |
| `Methods` | `InvoicePaymentMethods` | `` | Structured data supplied by the consuming application. |
| `Reminders` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Activity` | `IReadOnlyList<InvoiceActivityEvent>` | `` | Collection data supplied by the consuming application. |
| `PaidOn` | `DateOnly?` | `` | Structured data supplied by the consuming application. |
| `PaidWith` | `string?` | `` | Text data supplied by the consuming application. |
| `DiscountPercent` | `double` | `` | Numeric value supplied by the consuming application. |

### `InvoiceStatus` (enum)

Persisted lifecycle status of an invoice.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Draft` | `` | `0` |  |
| `Sent` | `` | `1` |  |
| `Paid` | `` | `2` |  |

### `InvoiceStudioClient` (record)

Client record selectable in InvoiceStudio.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Address` | `string` | `` | Text data supplied by the consuming application. |
| `Contact` | `string` | `` | Text data supplied by the consuming application. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |
| `Mark` | `string` | `` | Text data supplied by the consuming application. |
| `AddressLine2` | `string?` | `` | Text data supplied by the consuming application. |

### `InvoiceStudioLine` (record)

Editable line item inside InvoiceStudio.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Quantity` | `int` | `` | Numeric value supplied by the consuming application. |
| `UnitPrice` | `double` | `` | Numeric value supplied by the consuming application. |
| `TaxRatePercent` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Full-page Invoice Studio screen (1:1 port of official `uiarc.dev/components/screens/invoice-studio`): Features a multi-invoice billing workspace for Northstar Studio with sidebar navigation (All invoices, Drafts, Open, Overdue, Paid), Receivables client ledger, Collected in November summary, a single retained 60fps DrawingSurface Receivables &amp; Cashflow breakdown bar with spring-animated status segments and 3-month collection trend sparkline, grouped searchable invoice list, inline-editable invoice paper (add/edit/reorder/remove lines, notes, edit/preview mode toggle, live totals with tax &amp; discount), docked right invoice details panel (client, payment terms, sales tax, discount, Stripe/Apple Pay/Google Pay/ACH payment method toggles, automatic reminders, activity timeline), validated Send Invoice modal, Record Payment / Send Reminder / Duplicate / Delete / CSV Export actions, and floating Undo toast with zero root Build rebuilds across all interactions.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Full-page Invoice Studio screen (1:1 port of official `uiarc.dev/components/screens/invoice-studio`): Features a multi-invoice billing workspace for Northstar Studio with sidebar navigation (All invoices, Drafts, Open, Overdue, Paid), Receivables client ledger, Collected in November summary, a single retained 60fps DrawingSurface Receivables &amp; Cashflow breakdown bar with spring-animated status segments and 3-month collection trend sparkline, grouped searchable invoice list, inline-editable invoice paper (add/edit/reorder/remove lines, notes, edit/preview mode toggle, live totals with tax &amp; discount), docked right invoice details panel (client, payment terms, sales tax, discount, Stripe/Apple Pay/Google Pay/ACH payment method toggles, automatic reminders, activity timeline), validated Send Invoice modal, Record Payment / Send Reminder / Duplicate / Delete / CSV Export actions, and floating Undo toast with zero root Build rebuilds across all interactions.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Full-page Invoice Studio screen (1:1 port of official `uiarc.dev/components/screens/invoice-studio`): Features a multi-invoice billing workspace for Northstar Studio with sidebar navigation (All invoices, Drafts, Open, Overdue, Paid), Receivables client ledger, Collected in November summary, a single retained 60fps DrawingSurface Receivables &amp; Cashflow breakdown bar with spring-animated status segments and 3-month collection trend sparkline, grouped searchable invoice list, inline-editable invoice paper (add/edit/reorder/remove lines, notes, edit/preview mode toggle, live totals with tax &amp; discount), docked right invoice details panel (client, payment terms, sales tax, discount, Stripe/Apple Pay/Google Pay/ACH payment method toggles, automatic reminders, activity timeline), validated Send Invoice modal, Record Payment / Send Reminder / Duplicate / Delete / CSV Export actions, and floating Undo toast with zero root Build rebuilds across all interactions.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Invoice studio

An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new InvoiceStudio();
var byName = BlockRegistry.Create("InvoiceStudio");
````

## Related

- [Product listing](https://awaui.com/arc/screens/product-listing.md): A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.
- [Product detail](https://awaui.com/arc/screens/product-detail.md): A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/InvoiceStudio.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
