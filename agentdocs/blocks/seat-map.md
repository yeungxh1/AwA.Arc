# Seat map

> Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Commerce`
- Class: `AwA.Arc.Blocks.SeatMap`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/seat-map
- Canonical markdown: https://awaui.com/arc/blocks/seat-map.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.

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
var block = new SeatMap();
var byName = BlockRegistry.Create("SeatMap");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `EventSubtitle` | `string` | `"Fri, Nov 14 · 7:30 PM · Up to 6 seats per order"` | `set` | `configuration` | Text value controlling the component's event subtitle content. |
| `MaxSelection` | `int` | `6` | `set` | `configuration` | Controls the max selection setting. |
| `ServiceFeePerSeat` | `double` | `12.5` | `set` | `configuration` | Controls the service fee per seat setting. |
| `VenueTitle` | `string` | `"Arc Design Keynote · Main Hall"` | `set` | `configuration` | Text value controlling the component's venue title content. |
| `Seats` | `IReadOnlyList<SeatItem>?` | `null` | `set` | `data` | Collection or structured seats data consumed by the component. |
| `Tiers` | `IReadOnlyList<SeatTier>?` | `null` | `set` | `data` | Collection or structured tiers data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SeatItem` (record)

A single seat in SeatMap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Row` | `string` | `` | Text data supplied by the consuming application. |
| `Number` | `int` | `` | Numeric value supplied by the consuming application. |
| `TierId` | `string` | `` | Text data supplied by the consuming application. |
| `Taken` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SeatTier` (record)

Price tier definition for SeatMap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Price` | `double` | `` | Numeric value supplied by the consuming application. |
| `SwatchClass` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Interactive venue/cabin seat map with price-tier legend, clickable available/taken/selected seats, max selection limit, removable seat chips, and fees + total summary.

## Accessibility and interaction

- Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Seat map

Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new SeatMap();
var byName = BlockRegistry.Create("SeatMap");
````

## Related

- [Wallet card](https://awaui.com/arc/blocks/wallet-card.md): A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.
- [Delivery tracker](https://awaui.com/arc/blocks/delivery-tracker.md): Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.
- [Turntable viewer](https://awaui.com/arc/blocks/turntable-viewer.md): A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/SeatMap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
