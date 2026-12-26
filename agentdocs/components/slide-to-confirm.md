# Slide to confirm

> Swipe-across rail trigger preventing accidental confirmation.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.SlideToConfirm`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/slide-to-confirm
- Canonical markdown: https://awaui.com/arc/components/slide-to-confirm.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need swipe-across rail trigger preventing accidental confirmation.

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

new SlideToConfirm();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | The color of the liquid fill and of the success circle; null uses the theme's `ControlFill`. |
| `ConfirmedLabel` | `string` | `"Confirmed"` | `set` | `configuration` | Shown beside the check once the action succeeds. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction and renders at 52% opacity. |
| `ErrorLabel` | `string` | `"Didn't go through, slide to retry"` | `set` | `configuration` | Replaces the label, in the danger color, after the action fails, until the next slide starts. |
| `IsEnabled` | `bool` | `true` | `set` | `configuration` | Enables or disables interaction (Arc `IsEnabled` equivalent; combined with Disabled). |
| `IsHintEnabled` | `bool` | `true` | `set` | `configuration` | Nudges the thumb every few seconds while idle and untouched, so people see that it moves. Only with full motion. |
| `Label` | `string` | `"Slide to confirm"` | `set` | `configuration` | The instruction drawn in the track and used as the slider's accessible name. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `PendingLabel` | `string` | `"Processing"` | `set` | `configuration` | Shown beside the spinner while ConfirmAction runs. |
| `ResetAfter` | `TimeSpan?` | `null` | `set` | `configuration` | How long after success the control expands back to idle; null stays confirmed until Reset. |
| `ResetAfterMs` | `int?` | `null` | `set` | `configuration` | Milliseconds version of ResetAfter for backwards compatibility (null or &lt;= 0 disables auto-reset unless ResetAfter is set). |
| `Threshold` | `double` | `0.9` | `set` | `configuration` | The fraction of the track the thumb must pass before letting go confirms (0.5 to 1). Below it the thumb springs back. |
| `Width` | `double?` | `null` | `set` | `configuration` | Optional fixed track width in logical pixels (minimum 200 px; &gt;= 360 px uses the 64 px tall track). |
| `ConfirmAction` | `Func<Task>?` | `null` | `set` | `callback` | Async work to run once a slide completes. While its task runs the control shows the spinner and PendingLabel; completion shows the check, an exception shows ErrorLabel. |
| `OnConfirm` | `Func<bool>?` | `null` | `set` | `callback` | Synchronous validation callback (returns true for confirmed, false for error). Ignored if ConfirmAction is set. |
| `OnConfirmed` | `Action?` | `null` | `set` | `callback` | Raised once when a slide completes (or when OnConfirm succeeds). |
| `OnReady` | `Action<SlideToConfirm>?` | `null` | `set` | `callback` | Invoked on mount with this instance so parent code can call Confirm or Reset. |
| `OnStateChanged` | `Action<SlideToConfirmState>?` | `null` | `set` | `callback` | Raised whenever State changes. |
| `OnStateTransition` | `Action<SlideToConfirmState, SlideToConfirmState, Exception>?` | `null` | `set` | `callback` | Raised whenever State changes, with old state, new state, and any failure exception. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `LastError` | `Exception?` | `not extracted` | `get` | `read-only` | Read-only last error state exposed by the component. |
| `Progress` | `double` | `not extracted` | `get` | `read-only` | Read-only progress state exposed by the component. |
| `State` | `SlideToConfirmState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |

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

### `SlideToConfirmState` (enum)

Where a SlideToConfirm is in its slide and confirm cycle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | At rest, waiting for a slide (also while the thumb springs back after an early release). |
| `Dragging` | `` | `1` | The thumb is held by the pointer or glides while Space or Enter is held. |
| `Pending` | `` | `2` | The slide completed and the task returned by ConfirmAction is running. |
| `Confirmed` | `` | `3` | The action succeeded: the check and ConfirmedLabel show. |
| `Error` | `` | `4` | The action failed: ErrorLabel replaces the label until the next slide. |

## Implementation notes

A slider you drag to the end to confirm an action, for payments, transfers and other deliberate steps. A liquid fill follows the thumb with a lag and necks down when the thumb pulls ahead, while the track swells around the pressed thumb. Letting go before Threshold springs the thumb back. Letting go past it confirms: the track draws into the thumb, a spinner shows while ConfirmAction runs, and the arrow morphs into a check with ConfirmedLabel beside it. Arrow, Page, Home and End keys move the thumb; holding Space or Enter glides it to the end.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Letting go before Threshold springs the thumb back.
- Letting go past it confirms: the track draws into the thumb, a spinner shows while ConfirmAction runs, and the arrow morphs into a check with ConfirmedLabel beside it.
- Arrow, Page, Home and End keys move the thumb; holding Space or Enter glides it to the end.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### SlideToConfirm

Swipe-across rail trigger preventing accidental confirmation.

````csharp
using AwA.Arc.Special;

new SlideToConfirm();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/SlideToConfirm.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
