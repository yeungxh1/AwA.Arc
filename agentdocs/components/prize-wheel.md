# Prize wheel

> Spinnable segmented reward wheel with pointer deceleration.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Playful`
- Class: `AwA.Arc.Special.PrizeWheel`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/prize-wheel
- Canonical markdown: https://awaui.com/arc/components/prize-wheel.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need spinnable segmented reward wheel with pointer deceleration.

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

new PrizeWheel();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional accent color override for pointer, featured slice, charge ring, and winning highlight. |
| `ClaimedText` | `string` | `"Claimed"` | `set` | `configuration` | Label on the center hub once a single-spin wheel has been claimed. |
| `CodeAnnouncement` | `string` | `"Your code is {0}."` | `set` | `configuration` | Live announcement format appended when the winning slice has a code (`{0}` = spelled code). |
| `CopiedText` | `string` | `"Copied"` | `set` | `configuration` | Copy button copied label. |
| `CopyFailedText` | `string` | `"Copy failed"` | `set` | `configuration` | Copy button failure label. |
| `CopyText` | `string` | `"Copy code"` | `set` | `configuration` | Copy button idle label. |
| `Description` | `string` | `"Every slice is a reward you can use right away."` | `set` | `configuration` | Supporting copy under the heading. |
| `DriftSpeed` | `double` | `1` | `set` | `configuration` | Multiplier for idle drift before the first spin (default 1; 0 holds still). |
| `Duration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Duration of a programmatic spin (Spin / SpinTo). Default 4.8s. |
| `HintText` | `string` | `"Drag the wheel and let go, or press and hold the hub."` | `set` | `configuration` | Gesture hint under the description. |
| `IsDriftPaused` | `bool` | `false` | `set` | `configuration` | Pauses the idle drift while keeping interactive/programmatic spins working. |
| `IsInteractive` | `bool` | `true` | `set` | `configuration` | Whether flicking, holding the hub, pressing Enter/Space, and "Spin again" are enabled. Default true. |
| `IsOddsVisible` | `bool` | `true` | `set` | `configuration` | Whether the odds table is shown inside the reward panel. Default true. |
| `IsPanelVisible` | `bool` | `true` | `set` | `configuration` | Whether the reward panel (idle copy, flying reward card, odds list) is shown beside/below the wheel. Default true. |
| `IsSingleSpin` | `bool` | `false` | `set` | `configuration` | Locks the wheel after one spin: hub reads ClaimedText and hides "Spin again" until ClearResult. |
| `Label` | `string` | `"Prize wheel"` | `set` | `configuration` | Accessible name of the wheel. Default "Prize wheel". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `OddsTitle` | `string` | `"Odds"` | `set` | `configuration` | Heading above the odds list. |
| `PointerLength` | `double` | `29` | `set` | `configuration` | Length of the pointer in the 400-unit drawing box. Default 29. |
| `RimWidth` | `double` | `16` | `set` | `configuration` | Width of the metallic rim in the 400-unit drawing box. Default 16. |
| `SizesByWeight` | `bool` | `true` | `set` | `configuration` | Whether slice angles are proportional to weights (true) or equal (false). Default true. |
| `SpinAgainText` | `string` | `"Spin again"` | `set` | `configuration` | Label on the reward card's replay button. |
| `SpinText` | `string` | `"Spin"` | `set` | `configuration` | Label shown on the center hub. Default "Spin". |
| `SpinningText` | `string` | `"Spinning"` | `set` | `configuration` | Live announcement when a spin begins. |
| `Title` | `string` | `"Try your luck"` | `set` | `configuration` | Heading beside the wheel before the first win. |
| `Turns` | `int` | `5` | `set` | `configuration` | Minimum full rotations for a programmatic spin (Spin / SpinTo). Default 5. |
| `WeakHintText` | `string` | `"Too gentle. Give it a quicker flick."` | `set` | `configuration` | Hint shown after a flick slower than 260 deg/s. |
| `WheelSize` | `double?` | `null` | `set` | `configuration` | Optional explicit wheel diameter in CSS pixels (e.g., 300 for compact wheel-only raffles). Null uses responsive sizing up to 480px. |
| `WonAnnouncement` | `string` | `"You won {0}."` | `set` | `configuration` | Live announcement format when a spin lands (`{0}` = prize label). |
| `Segments` | `IReadOnlyList<PrizeWheelSegment>?` | `null` | `set` | `data` | The slices clockwise from 12 o'clock (six to ten read best). |
| `OnCodeCopied` | `Action<PrizeWheelSegment>?` | `null` | `set` | `callback` | Raised when the reward card's Copy button copies the won code. |
| `OnReady` | `Action<PrizeWheel>?` | `null` | `set` | `callback` | Optional callback receiving the mounted PrizeWheel instance for imperative Spin, SpinTo, or ClearResult calls. |
| `OnSelectionChanged` | `Action<int, PrizeWheelSegment>?` | `null` | `set` | `callback` | Raised when Result changes (to the winner on landing, or (-1, null) when cleared/restarted). |
| `OnSpinCompleted` | `Action<int, PrizeWheelSegment>?` | `null` | `set` | `callback` | Raised when the wheel comes to rest on a winning slice. |
| `OnTicked` | `Action?` | `null` | `set` | `callback` | Raised each time a rim peg crosses the top pointer. |
| `RandomSource` | `Func<double>?` | `null` | `set` | `callback` | Optional deterministic random generator in [0, 1) (defaults to Shared). |
| `WinnerPicker` | `Func<IReadOnlyList<PrizeWheelSegment>, int>?` | `null` | `set` | `callback` | Optional callback choosing the winning index on user gestures (e.g., server-determined draw). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline style declarations applied to the component root. |
| `Charge` | `double` | `not extracted` | `get` | `read-only` | Read-only charge state exposed by the component. |
| `DisplayHint` | `string` | `not extracted` | `get` | `read-only` | Read-only display hint state exposed by the component. |
| `Flap` | `double` | `not extracted` | `get` | `read-only` | Read-only flap state exposed by the component. |
| `Highlight` | `double` | `not extracted` | `get` | `read-only` | Read-only highlight state exposed by the component. |
| `IsCharging` | `bool` | `not extracted` | `get` | `read-only` | Read-only is charging state exposed by the component. |
| `IsClaimed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is claimed state exposed by the component. |
| `IsSpinning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is spinning state exposed by the component. |
| `Result` | `PrizeWheelSegment?` | `not extracted` | `get` | `read-only` | Read-only result state exposed by the component. |
| `ResultIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only result index state exposed by the component. |
| `Rotation` | `double` | `not extracted` | `get` | `read-only` | Read-only rotation state exposed by the component. |
| `Ticks` | `int` | `not extracted` | `get` | `read-only` | Read-only ticks state exposed by the component. |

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

### `PrizeWheelSegment` (record)

One slice of a PrizeWheel: its label, odds weight, reward detail, copyable code, and optional custom colors.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible name of the wheel. Default "Prize wheel". |
| `Code` | `string?` | `` | Text data supplied by the consuming application. |
| `Weight` | `double` | `` | Numeric value supplied by the consuming application. |
| `Description` | `string?` | `` | Supporting copy under the heading. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `IsFeatured` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Foreground` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `` | Alias for Description matching official Arc's `Detail` property. |
| `Fill` | `Color?` | `` | Alias for Color matching official Arc's `Fill` property. |

## Implementation notes

Interactive prize wheel with real angular-momentum physics (1:1 port of official Arc `PrizeWheel`): flick the wheel to throw it at hand velocity, or hold the metallic hub (or Enter/Space) to wind it back while an accent charge ring fills clockwise and release to launch. A flexible tapered-capsule pointer bends against every rim peg via substepped SDF collision and snaps back with a damped spring wobble; the wheel decelerates cubically onto a weighted or server-picked winner; the won slice cross-fades to accent and lifts into a reward card with a dashed copyable code box beside a tabular odds breakdown.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A flexible tapered-capsule pointer bends against every rim peg via substepped SDF collision and snaps back with a damped spring wobble; the wheel decelerates cubically onto a weighted or server-picked winner; the won slice cross-fades to accent and lifts into a reward card with a dashed copyable code box beside a tabular odds breakdown.

## Responsive and platform behavior

- Spinnable segmented reward wheel with pointer deceleration.
- A flexible tapered-capsule pointer bends against every rim peg via substepped SDF collision and snaps back with a damped spring wobble; the wheel decelerates cubically onto a weighted or server-picked winner; the won slice cross-fades to accent and lifts into a reward card with a dashed copyable code box beside a tabular odds breakdown.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### PrizeWheel

Spinnable segmented reward wheel with pointer deceleration.

````csharp
using AwA.Arc.Special;

new PrizeWheel();
````

## Related

- [Orbit logos](https://awaui.com/arc/components/orbit-logos.md): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](https://awaui.com/arc/components/page-curl.md): Interactive corner-peeling page curl preview card.
- [Spoiler dust](https://awaui.com/arc/components/spoiler-dust.md): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](https://awaui.com/arc/components/sticker-peel.md): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](https://awaui.com/arc/components/ticket-tear.md): Perforated event ticket that tears cleanly along its seam.

## Source and validation

- `src/AwA.Arc.Special.Motion/Playful/PrizeWheel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
