# Black hole

> Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.BlackHole`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/black-hole
- Canonical markdown: https://awaui.com/arc/components/black-hole.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.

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

new BlackHole();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Controls the auto play behavior or state. |
| `Duration` | `TimeSpan?` | `null` | `set` | `configuration` | Length of a swallow (default 1.3 s, as measured in official Arc); release runs ReleaseSpeed times as long. |
| `DurationMs` | `int` | `1300` | `set` | `configuration` | Length of a swallow in milliseconds when Duration is not set (default 1300 ms). |
| `HoleRadius` | `float` | `5.5` | `set` | `configuration` | Resting radius of the black core in DIP (default 5.5; grows +40% to 7.7 while eating). The lens scales with it. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (e.g. for Reduced Motion demos without changing global theme). |
| `ReleaseSpeed` | `double` | `0.92` | `set` | `configuration` | Length of a release as a fraction of Duration (default 0.92: reverse runs slightly faster). |
| `ShockwaveRadius` | `double` | `90` | `set` | `configuration` | How far the shockwave ring travels after the hole collapses, in DIP (default 90). |
| `Title` | `string` | `"Mailbox"` | `set` | `configuration` | Primary title displayed by the component. |
| `UseWorkerThread` | `bool` | `true` | `set` | `configuration` | Whether to render frames on a dedicated background worker thread during live playback (default true; synchronous under manual clock). |
| `Items` | `IReadOnlyList<BlackHoleItem>?` | `null` | `set` | `data` | Items rendered or managed by the component. |
| `Child` | `Node?` | `null` | `set` | `slot` | Single arbitrary AwAUI child node to wrap with the black hole stage. |
| `OnReady` | `Action<BlackHole>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can retain a reference to call SwallowAsync and ReleaseAsync. |
| `OnRestored` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | `set` | `callback` | Invoked when the restored event occurs; inspect the delegate signature for its event payload. |
| `OnSwallowed` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | `set` | `callback` | Invoked when the swallowed event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Multiple arbitrary AwAUI child nodes to wrap with the black hole stage. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is running state exposed by the component. |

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

### `BlackHoleItem` (record)

Selectable list item for the built-in standalone mailbox mode of BlackHole.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string` | `` | Text data supplied by the consuming application. |
| `Meta` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Gravitational delete transition matching official Arc `BlackHole` 1:1. In wrapper mode (when Child or Children is provided), wraps any arbitrary AwAUI list, grid, or card: SwallowAsync captures real live snapshots via CaptureSnapshot, pulls the chosen target elements into a black core along a logarithmic spiral (`θ = θ0 − k·ln(r / r0)`) while the remaining content bends around it under point-mass gravitational lensing (`β = θ − θE²/θ`), then collapses with a soft shockwave; ReleaseAsync plays the exact curves backwards to put items back. Calls queue, and reduced motion fades items over 200 ms instead. When mounted with no Child/Children (e.g. `new BlackHole()`), renders the official Arc interactive Mailbox showcase backed by the same real snapshot + pixel-warp engine.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Gravitational delete transition matching official Arc `BlackHole` 1:1.
- Calls queue, and reduced motion fades items over 200 ms instead.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- `new BlackHole()`), renders the official Arc interactive Mailbox showcase backed by the same real snapshot + pixel-warp engine.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### BlackHole

Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.

````csharp
using AwA.Arc.Special;

new BlackHole();
````

## Related

- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](https://awaui.com/arc/components/dot-matrix-loader.md): Animated LED dot-matrix progress pattern loader.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/BlackHole.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
