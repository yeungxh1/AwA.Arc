# Morph loader

> Geometric shape-shifting spring loading indicator.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.MorphLoader`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/morph-loader
- Canonical markdown: https://awaui.com/arc/components/morph-loader.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need geometric shape-shifting spring loading indicator.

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

new MorphLoader();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Color` | `Color?` | `null` | `set` | `configuration` | Backwards-compatible alias for Foreground. |
| `DangerColor` | `Color?` | `null` | `set` | `configuration` | Optional override for the error cross color (defaults to theme `Danger`). |
| `Foreground` | `Color?` | `null` | `set` | `configuration` | Stroke color while loading (defaults to Color if set, else theme `Foreground`). |
| `IsDecorative` | `bool` | `false` | `set` | `configuration` | Drops the status announcement and hides the loader from assistive technology, for loaders inside a control that announces its own state (such as a button). |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional single-string accessible (and optional visible) label override. |
| `Labels` | `MorphLoaderLabels?` | `null` | `set` | `configuration` | Optional accessible label override; when null, defaults resolve from the active localization catalogs. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `ShowLabel` | `bool` | `false` | `set` | `configuration` | When true, displays the status label text below the loader square (defaults to false for a pure square footprint). |
| `Size` | `float` | `24` | `set` | `configuration` | The rendered square side in logical px (24 by default). The drawing uses a 24-unit grid scaled to this size. |
| `Status` | `MorphLoaderStatus` | `MorphLoaderStatus.Loading` | `set` | `configuration` | Loading loops the variant; Success folds the strokes into a check; Error folds them into a cross. |
| `StrokeWidth` | `float` | `2.5` | `set` | `configuration` | The stroke thickness of the ring, square, check, and cross in 24-unit grid units (2.5 by default). |
| `SuccessColor` | `Color?` | `null` | `set` | `configuration` | Optional override for the success check color (defaults to theme `Success`). |
| `Tone` | `bool` | `true` | `set` | `configuration` | Colors the check with the success tone and the cross with the danger tone. Off keeps the foreground. |
| `Variant` | `MorphLoaderVariant` | `MorphLoaderVariant.Dots` | `set` | `configuration` | The loading shape. Changing it while loading morphs the strokes smoothly into the new shape. |
| `OnReady` | `Action<MorphLoader>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnSettled` | `Action<MorphLoaderSettledEventArgs>?` | `null` | `set` | `callback` | Callback invoked alongside Settled once a result has settled. |
| `OnStatusChanged` | `Action<MorphLoaderStatus>?` | `null` | `set` | `callback` | Invoked when Status transitions to a new value. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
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

### `MorphLoaderLabels` (class)

The words a MorphLoader gives assistive technology, one per status, in English by default. Replace the instance (or set its properties) to translate or reword them, for example "Saving", "Saved", and "Couldn't save".

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Loading` | `string` | `` | The accessible name while loading. |
| `Success` | `string` | `` | The accessible name once the work succeeded. |
| `Error` | `string` | `` | The accessible name once the work failed. |

### `MorphLoaderSettledEventArgs` (class)

Arguments of Settled and OnSettled.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Status` | `MorphLoaderStatus` | `` | The result the loader now shows at rest (Success or Error). |

### `MorphLoaderStatus` (enum)

What a MorphLoader shows: the loading loop, a check, or a cross.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Loading` | `` | `0` | The accessible name while loading. |
| `Success` | `` | `1` | The accessible name once the work succeeded. |
| `Error` | `` | `2` | The accessible name once the work failed. |

### `MorphLoaderVariant` (enum)

The shape a MorphLoader loops through while it is loading.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dots` | `` | `0` | Three dots that hop in a wave. |
| `Bars` | `` | `1` | Four bars that grow and shrink one after another. |
| `Ring` | `` | `2` | Four arcs of a ring that turns while the arcs breathe. |
| `Square` | `` | `3` | A square that tumbles a quarter turn at a time while its corners open. |

## Implementation notes

A tiny loader drawn from four continuous strokes that morph between hopping Dots, breathing Bars, a turning Ring, and a tumbling Square while loading, then fold into a check (Success) or cross (Error) with a 1.14× pop and 35 ms per-stroke stagger — matching official `TKCode.Arc` 1:1. Every frame executes directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds. Under Reduced, the loading shape holds still and breathes in opacity (`1 → 0.45 → 1` over 1.8 s) while results switch immediately; under Off, every state is completely still at full opacity.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Geometric shape-shifting spring loading indicator.
- A tiny loader drawn from four continuous strokes that morph between hopping Dots, breathing Bars, a turning Ring, and a tumbling Square while loading, then fold into a check (Success) or cross (Error) with a 1.14× pop and 35 ms per-stroke stagger — matching official `TKCode.Arc` 1:1.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### MorphLoader

Geometric shape-shifting spring loading indicator.

````csharp
using AwA.Arc.Special;

new MorphLoader();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/MorphLoader.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
