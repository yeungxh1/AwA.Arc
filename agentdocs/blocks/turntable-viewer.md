# Turntable viewer

> A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Commerce`
- Class: `AwA.Arc.Blocks.TurntableViewer`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/turntable-viewer
- Canonical markdown: https://awaui.com/arc/blocks/turntable-viewer.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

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
var block = new TurntableViewer();
var byName = BlockRegistry.Create("TurntableViewer");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultMaterial` | `string?` | `null` | `set` | `configuration` | Initial finish ID when uncontrolled (defaults to the first material). |
| `Intro` | `bool` | `true` | `set` | `configuration` | Plays one smooth 2.4 s intro revolution on first mount unless reduced motion is active or the user interacts. |
| `Material` | `string?` | `null` | `set` | `configuration` | Controlled active finish ID. |
| `Product` | `TurntableProduct` | `TurntableProduct` | `set` | `configuration` | Product title, price, description, and up to three specifications. |
| `Materials` | `IReadOnlyList<TurntableMaterial>` | `3 items` | `set` | `data` | Selectable material finishes and their frame sequences. |
| `OnAddToBag` | `Action<string>?` | `null` | `set` | `callback` | Raised with the active material ID when Add to bag is clicked. |
| `OnMaterialChange` | `Action<string>?` | `null` | `set` | `callback` | Raised when the user selects a finish. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer centering wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TurntableFrameSet` (record)

Light and dark frame URL sequences for a single material finish in TurntableViewer. Optionally carries pre-decoded Bitmap frames for direct canvas blending.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Light` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Dark` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `LightBitmaps` | `IReadOnlyList<Bitmap>?` | `` | Optional pre-decoded light-theme frame bitmaps (blended directly on the stage when provided). |
| `DarkBitmaps` | `IReadOnlyList<Bitmap>?` | `` | Optional pre-decoded dark-theme frame bitmaps (blended directly on the stage when provided). |

### `TurntableMaterial` (record)

A selectable finish/material in TurntableViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Alt` | `string` | `` | Text data supplied by the consuming application. |
| `Frames` | `TurntableFrameSet?` | `` | Structured data supplied by the consuming application. |
| `Swatch` | `TurntableSwatch?` | `` | Structured data supplied by the consuming application. |

### `TurntableProduct` (record)

Product metadata displayed below the turntable stage in TurntableViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Price` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Specs` | `IReadOnlyList<TurntableSpec>?` | `` | Collection data supplied by the consuming application. |

### `TurntableSpec` (record)

A single key/value product specification shown in the 3-column specs row of TurntableViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `string` | `` | Primary value carried by the model. |

### `TurntableSwatch` (record)

Light and dark swatch sample URLs for a material finish in TurntableViewer. Optionally carries pre-decoded Bitmap swatch images.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Light` | `string` | `` | Text data supplied by the consuming application. |
| `Dark` | `string` | `` | Text data supplied by the consuming application. |
| `LightBitmap` | `Bitmap?` | `` | Optional pre-decoded light-theme swatch bitmap. |
| `DarkBitmap` | `Bitmap?` | `` | Optional pre-decoded dark-theme swatch bitmap. |

## Implementation notes

Interactive 48-frame 360° product turntable card matching official Arc UI (`uiarc.dev/components/blocks/turntable-viewer`): features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille, pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting, live side &amp; angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches, optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.

## Accessibility and interaction

- Interactive 48-frame 360° product turntable card matching official Arc UI (`uiarc.dev/components/blocks/turntable-viewer`): features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille, pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting, live side &amp; angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches, optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.

## Motion

- Interactive 48-frame 360° product turntable card matching official Arc UI (`uiarc.dev/components/blocks/turntable-viewer`): features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille, pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting, live side &amp; angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches, optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.

## Responsive and platform behavior

- Interactive 48-frame 360° product turntable card matching official Arc UI (`uiarc.dev/components/blocks/turntable-viewer`): features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille, pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting, live side &amp; angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches, optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Turntable viewer

A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new TurntableViewer();
var byName = BlockRegistry.Create("TurntableViewer");
````

## Related

- [Wallet card](https://awaui.com/arc/blocks/wallet-card.md): A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.
- [Delivery tracker](https://awaui.com/arc/blocks/delivery-tracker.md): Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.
- [Seat map](https://awaui.com/arc/blocks/seat-map.md): Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/TurntableViewer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
