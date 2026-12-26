# Delivery tracker

> Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Commerce`
- Class: `AwA.Arc.Blocks.DeliveryTracker`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/delivery-tracker
- Canonical markdown: https://awaui.com/arc/blocks/delivery-tracker.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.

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
var block = new DeliveryTracker();
var byName = BlockRegistry.Create("DeliveryTracker");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Carrier` | `string` | `"Arc Express · Priority Air"` | `set` | `configuration` | Text value controlling the component's carrier content. |
| `Destination` | `string` | `"742 Valencia St, San Francisco, CA"` | `set` | `configuration` | Text value controlling the component's destination content. |
| `InitialStage` | `int` | `3` | `set` | `configuration` | Controls the initial stage setting. |
| `OrderId` | `string` | `"ARC-48291"` | `set` | `configuration` | Text value controlling the component's order id content. |
| `TrackingCode` | `string` | `"1Z999AA10123456784"` | `set` | `configuration` | Text value controlling the component's tracking code content. |
| `Scans` | `IReadOnlyList<DeliveryScanEvent>?` | `null` | `set` | `data` | Collection or structured scans data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DeliveryScanEvent` (record)

A scan event in DeliveryTracker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Location` | `string` | `` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `` | Text data supplied by the consuming application. |
| `StageIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsMilestone` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Order tracking card with ETA header, 5 interactive status steps (Ordered → Delivered), a drawn route graphic with live delivery van marker, and newest-first scan history.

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

### Delivery tracker

Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new DeliveryTracker();
var byName = BlockRegistry.Create("DeliveryTracker");
````

## Related

- [Wallet card](https://awaui.com/arc/blocks/wallet-card.md): A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.
- [Seat map](https://awaui.com/arc/blocks/seat-map.md): Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.
- [Turntable viewer](https://awaui.com/arc/blocks/turntable-viewer.md): A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/DeliveryTracker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
