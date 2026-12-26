# Celebrate button

> Confetti-bursting milestone confirmation button.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.CelebrateButton`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/celebrate-button
- Canonical markdown: https://awaui.com/arc/components/celebrate-button.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need confetti-bursting milestone confirmation button.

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

new CelebrateButton();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Cooldown` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Shortest time between two confetti bursts (default 1.2 s). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction and dims the capsule to 0.52 opacity. |
| `ErrorLabel` | `string` | `"Try again"` | `set` | `configuration` | Shown after a failure, and announced politely. A press then retries Action. |
| `Label` | `string` | `"Ship release"` | `set` | `configuration` | Resting button label text when Content is not supplied. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `ParticleCount` | `int` | `44` | `set` | `configuration` | Pieces per burst (default 44; clamped to 0..180). |
| `PendingLabel` | `string?` | `null` | `set` | `configuration` | Shown beside the spinner while Action runs. Null (default) repeats Label. |
| `ResetAfter` | `TimeSpan?` | `null` | `set` | `configuration` | Optional reset delay override. Zero or less stays in Success/Error until Reset is called. |
| `ResetAfterMs` | `int` | `2400` | `set` | `configuration` | How long the success or error state stays before returning to rest in milliseconds (default 2400). Zero or less stays. |
| `Seed` | `int?` | `null` | `set` | `configuration` | Optional PRNG seed for deterministic confetti emission. |
| `Status` | `CelebrateButtonStatus?` | `null` | `set` | `configuration` | Optional externally controlled status. Moving it to Success plays a burst. |
| `SuccessLabel` | `string` | `"Done"` | `set` | `configuration` | Shown beside the check after a success, and announced politely. |
| `ConfettiColors` | `IReadOnlyList<Color>?` | `null` | `set` | `data` | Optional custom confetti colors (picked evenly). Null uses the theme's weighted five-tone palette. |
| `Content` | `Node?` | `null` | `set` | `slot` | Optional custom resting content node; falls back to Label. |
| `Action` | `Func<Task>?` | `null` | `set` | `callback` | The asynchronous work a press runs. While running, Pending shows; on completion, Success bursts confetti; on exception, Error shows without confetti. When null, a press transitions straight to success. |
| `OnReady` | `Action<CelebrateButton>?` | `null` | `set` | `callback` | Optional callback invoked once mounted with this instance so callers can call Celebrate or Reset. |
| `OnStatusChange` | `Action<CelebrateButtonStatusChangedEventArgs>?` | `null` | `set` | `callback` | Invoked on every status change with old status, new status, and any failure exception. |
| `OnStatusChanged` | `Action<CelebrateButtonStatus>?` | `null` | `set` | `callback` | Invoked on every status change with the new status. |
| `OnTrigger` | `Action?` | `null` | `set` | `callback` | Invoked first on every accepted press (before Action runs). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentStatus` | `CelebrateButtonStatus` | `not extracted` | `get` | `read-only` | Read-only current status state exposed by the component. |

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

### `CelebrateButtonStatus` (enum)

Lifecycle state of CelebrateButton.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | At rest, showing the button's content. A press runs the action. |
| `Pending` | `` | `1` | The task returned by Action is running: a spinner and PendingLabel show and presses are ignored. |
| `Success` | `` | `2` | The action succeeded: confetti bursts from the button's edges and the check with SuccessLabel shows. Presses are ignored. |
| `Error` | `` | `3` | The exception thrown by Action when transitioning to Error; null otherwise. |

### `CelebrateButtonStatusChangedEventArgs` (class)

Arguments describing a CelebrateButton status transition.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldStatus` | `CelebrateButtonStatus` | `` | The status before the change. |
| `NewStatus` | `CelebrateButtonStatus` | `` | The status after the change. |
| `Error` | `Exception?` | `` | The exception thrown by Action when transitioning to Error; null otherwise. |

## Implementation notes

Celebratory milestone action button achieving 1:1 fidelity with official Arc `CelebrateButton`: a 40 px accent capsule with 20 px side padding and a 13 px medium label; pressing scales to 0.96 over 100 ms ease-out and runs Action while showing a 14 px spinning ring and PendingLabel; on success, 44 multi-shape confetti pieces (ribbons, squares, circles, triangles) launch from the capsule outline with ballistic gravity, air drag, sideways flutter, and 3D cosine tumble on an overflowing DrawingSurface (`ClipToBounds = false`), the capsule kicks to 1.07× and settles back, the label morphs with a 2 px blur and 4 px vertical drift into a 16 px check + SuccessLabel while the capsule width springs to fit, and after ResetAfter (2.4 s) the button returns to rest.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Celebratory milestone action button achieving 1:1 fidelity with official Arc `CelebrateButton`: a 40 px accent capsule with 20 px side padding and a 13 px medium label; pressing scales to 0.96 over 100 ms ease-out and runs Action while showing a 14 px spinning ring and PendingLabel; on success, 44 multi-shape confetti pieces (ribbons, squares, circles, triangles) launch from the capsule outline with ballistic gravity, air drag, sideways flutter, and 3D cosine tumble on an overflowing DrawingSurface (`ClipToBounds = false`), the capsule kicks to 1.07× and settles back, the label morphs with a 2 px blur and 4 px vertical drift into a 16 px check + SuccessLabel while the capsule width springs to fit, and after ResetAfter (2.4 s) the button returns to rest.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### CelebrateButton

Confetti-bursting milestone confirmation button.

````csharp
using AwA.Arc.Special;

new CelebrateButton();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](https://awaui.com/arc/components/dot-matrix-loader.md): Animated LED dot-matrix progress pattern loader.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/CelebrateButton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
