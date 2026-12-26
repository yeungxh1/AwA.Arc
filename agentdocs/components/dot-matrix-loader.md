# Dot matrix loader

> Animated LED dot-matrix progress pattern loader.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.DotMatrixLoader`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/dot-matrix-loader
- Canonical markdown: https://awaui.com/arc/components/dot-matrix-loader.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need animated LED dot-matrix progress pattern loader.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new DotMatrixLoader();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Color of the dots while loading and idle. Defaults to the theme's `Accent` design token. |
| `DotShape` | `DotMatrixDotShape` | `DotMatrixDotShape.Circle` | `set` | `configuration` | Dot shape rendered in each matrix cell (defaults to Circle). |
| `ErrorColor` | `Color?` | `null` | `set` | `configuration` | Color of the cross glyph when Status is Error. Defaults to `Danger` token. |
| `ErrorLabel` | `string` | `"Failed"` | `set` | `configuration` | Accessible name and visible text when Status is Error ("Failed" by default). |
| `GlyphDotRadiusRatio` | `double` | `0.36` | `set` | `configuration` | Resting dot radius of a resolved check or cross glyph dot as a fraction of one cell pitch (0.36 by default). |
| `GridSize` | `int` | `7` | `set` | `configuration` | Number of dots per row and column (7 by default for a 7 by 7 = 49 dot grid; clamped to 5..15). |
| `IdleLabel` | `string` | `"Idle"` | `set` | `configuration` | Accessible name and visible text when Status is Idle ("Idle" by default). |
| `InactiveColor` | `Color?` | `null` | `set` | `configuration` | Optional color for inactive track dots behind the active pattern. When `null` (the default), inactive dots use the active ink at subtle track opacity so the matrix stays cohesive. |
| `IsDecorative` | `bool` | `false` | `set` | `configuration` | Hides the loader from assistive technology for decorative loaders inside a button or labeled panel. |
| `Label` | `string` | `"Loading"` | `set` | `configuration` | Accessible name while loading ("Loading" by default), and visible text when ShowLabel is true. |
| `LabelGap` | `float` | `8` | `set` | `configuration` | Gap in logical pixels between the dot grid and the optional visible label (8 px by default). |
| `LabelPlacement` | `DotMatrixLabelPlacement` | `DotMatrixLabelPlacement.Bottom` | `set` | `configuration` | Where the optional visible status label sits when ShowLabel is true. |
| `MaxDotRadiusRatio` | `double` | `0.34` | `set` | `configuration` | Maximum (full active loading) dot radius as a fraction of one cell pitch (0.34 by default). |
| `MinDotRadiusRatio` | `double` | `0.15` | `set` | `configuration` | Minimum (inactive track) dot radius as a fraction of one cell pitch (0.15 by default). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to MotionLevel). |
| `Progress` | `double?` | `null` | `set` | `configuration` | Determinate progress from 0 to 1. Leave `null` (the default) while the total amount of work is unknown; once provided, dots hand off smoothly into the active Variant's fill order. |
| `ShowLabel` | `bool` | `false` | `set` | `configuration` | When true, renders the current status label according to LabelPlacement. False by default so the loader stays a pure fixed-size square. |
| `Size` | `float` | `48` | `set` | `configuration` | Rendered width and height of the square dot grid in logical pixels (48 by default via SizePreset). Setting this explicitly overrides SizePreset. |
| `SizePreset` | `DotMatrixLoaderSize` | `DotMatrixLoaderSize.Medium` | `set` | `configuration` | Named size preset (Medium = 48 px by default). Overridden whenever Size is set explicitly. |
| `Status` | `DotMatrixLoaderStatus` | `DotMatrixLoaderStatus.Loading` | `set` | `configuration` | Current state of the loader: Loading (default) plays the pattern or progress fill, Success draws a dot check, Error draws a dot cross with a damped shake, and Idle rests quietly. |
| `SuccessColor` | `Color?` | `null` | `set` | `configuration` | Color of the check glyph when Status is Success. Defaults to `Success` token. |
| `SuccessLabel` | `string` | `"Done"` | `set` | `configuration` | Accessible name and visible text when Status is Success ("Done" by default). |
| `TrackOpacity` | `double?` | `null` | `set` | `configuration` | Optional override for subtle base opacity of inactive loading dots (defaults to 0.13 light / 0.16 dark). |
| `Variant` | `DotMatrixLoaderVariant` | `DotMatrixLoaderVariant.Wave` | `set` | `configuration` | Pattern played while indeterminate and the fill order used once Progress arrives (Wave by default). Changing it while loading blends smoothly from the current dots. |
| `CustomPattern` | `DotMatrixPatternEvaluator?` | `null` | `set` | `callback` | Optional custom per-dot pattern evaluator overriding the built-in indeterminate pattern math. |
| `OnReady` | `Action<DotMatrixLoader>?` | `null` | `set` | `callback` | Callback invoked when the component mounts. |
| `OnSettled` | `Action<DotMatrixLoaderSettledEventArgs>?` | `null` | `set` | `callback` | Callback invoked once a resolved state finishes drawing its glyph, shaking and taking its tone. |
| `OnStatusChanged` | `Action<DotMatrixLoaderStatus>?` | `null` | `set` | `callback` | Callback invoked whenever Status changes (backwards-compatible shorthand). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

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

### `DotMatrixDotShape` (enum)

Dot geometry rendered in each cell of DotMatrixLoader.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Circle` | `` | `0` | Crisp circular LED dots (official Arc default). |
| `RoundedSquare` | `` | `1` | Subtly rounded square LED pixels. |
| `Square` | `` | `2` | Sharp square LED pixels. |

### `DotMatrixLabelPlacement` (enum)

Where the optional visible status label is placed relative to the dot grid when ShowLabel is true.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bottom` | `` | `0` | Centers the label below the dot grid. |
| `Right` | `` | `1` | Places the label vertically centered to the right of the dot grid. |

### `DotMatrixLoaderSettledEventArgs` (class)

Event data for Settled.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Status` | `DotMatrixLoaderStatus` | `` | The resolved status the loader now shows at rest. |

### `DotMatrixLoaderSize` (enum)

Named pixel size presets for a DotMatrixLoader (32 to 96 px read best for a 7 by 7 grid).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` | Compact 32 px square dot grid. |
| `Medium` | `` | `1` | Default 48 px square dot grid. |
| `Large` | `` | `2` | Large 64 px square dot grid. |
| `ExtraLarge` | `` | `3` | Extra-large 96 px square dot grid. |

### `DotMatrixLoaderStatus` (enum)

What a DotMatrixLoader currently displays: loading, resolved check, resolved cross or idle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Loading` | `` | `0` | Work is running: plays the Variant pattern or fills along its order as progress arrives. |
| `Success` | `` | `1` | Work succeeded: fades non-glyph dots out from the center and draws a check in dots along its stroke. |
| `Error` | `` | `2` | Work failed: draws a cross in dots and gives the grid a short damped horizontal shake. |
| `Idle` | `` | `3` | Resting idle state: shows a calm, uniform dot matrix without running the animation loop. |

### `DotMatrixLoaderVariant` (enum)

The animated pattern a DotMatrixLoader plays while indeterminate, and the order its dots fill in once determinate Progress arrives.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Wave` | `` | `0` | Sends a diagonal swell across the grid and fills left to right. |
| `Spiral` | `` | `1` | Turns two arms around the center and fills like a clock hand sweeping from twelve. |
| `Rain` | `` | `2` | Drops a column of light down each column at its own pace and fills from the bottom like a tank. |
| `Ripple` | `` | `3` | Sends concentric rings out from the center and fills as a growing disc. |
| `Snake` | `` | `4` | Runs nested snakes around the concentric rings in alternating directions and fills ring by ring from the outside in. |
| `Scan` | `` | `5` | Sweeps a horizontal line up and down with a phosphor afterglow and fills like a printer, row by row. |

## Implementation notes

A dot-grid loader (7 by 7 by default) that plays one of six animated patterns while work is indeterminate, fills strictly along the active pattern's order as determinate Progress arrives, and resolves into a check (Success) or cross (Error) drawn in dots (1:1 port of official Arc `DotMatrixLoader`, rendered natively on DrawingSurface with zero per-frame DOM rebuilds).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated LED dot-matrix progress pattern loader.
- A dot-grid loader (7 by 7 by default) that plays one of six animated patterns while work is indeterminate, fills strictly along the active pattern's order as determinate Progress arrives, and resolves into a check (Success) or cross (Error) drawn in dots (1:1 port of official Arc `DotMatrixLoader`, rendered natively on DrawingSurface with zero per-frame DOM rebuilds).

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- A dot-grid loader (7 by 7 by default) that plays one of six animated patterns while work is indeterminate, fills strictly along the active pattern's order as determinate Progress arrives, and resolves into a check (Success) or cross (Error) drawn in dots (1:1 port of official Arc `DotMatrixLoader`, rendered natively on DrawingSurface with zero per-frame DOM rebuilds).

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### DotMatrixLoader

Animated LED dot-matrix progress pattern loader.

````csharp
using AwA.Arc.Special;

new DotMatrixLoader();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/DotMatrixLoader.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
