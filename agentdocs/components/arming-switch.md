# Arming switch

> Guarded two-step safety arming switch for critical actions.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.ArmingSwitch`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/arming-switch
- Canonical markdown: https://awaui.com/arc/components/arming-switch.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need guarded two-step safety arming switch for critical actions.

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

new ArmingSwitch();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional color for the hold ring; null uses the theme's accent. |
| `ArmLabel` | `string` | `"Arm"` | `set` | `configuration` | Text used for the arm label. |
| `ArmedHint` | `string` | `"Press and hold the lamp to run it."` | `set` | `configuration` | Text value controlling the component's armed hint content. |
| `ArmedStatusText` | `string` | `"Armed"` | `set` | `configuration` | Text value controlling the component's armed status text content. |
| `CoverColor` | `Color?` | `null` | `set` | `configuration` | Optional color for the translucent 3D cover and its shadow; null derives from the theme's accent. |
| `Description` | `string` | `""` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `DoneHint` | `string` | `"Finished. Lift the cover to run it again."` | `set` | `configuration` | Text value controlling the component's done hint content. |
| `DoneStatusText` | `string` | `"Done"` | `set` | `configuration` | Text value controlling the component's done status text content. |
| `FailedHint` | `string` | `"It did not go through. Hold the lamp to try again."` | `set` | `configuration` | Text value controlling the component's failed hint content. |
| `FailedStatusText` | `string` | `"Failed"` | `set` | `configuration` | Text value controlling the component's failed status text content. |
| `HoldDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long the lamp must be held (0.3 to 6 seconds, 1.2 s by default). |
| `HoldDurationMs` | `int` | `1200` | `set` | `configuration` | Backwards-compatible millisecond alias for HoldDuration. |
| `HoldLabel` | `string` | `"Hold to release"` | `set` | `configuration` | Text used for the hold label. |
| `IsAutoSafeEnabled` | `bool` | `true` | `set` | `configuration` | After success, drops the cover after 1.15 s, throwing the switch back to safe. |
| `IsLocked` | `bool` | `false` | `set` | `configuration` | Locks cover, switch, and lamp while keeping them focusable: attempts rattle the cover and refuse. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override; null follows ArcThemeManager. |
| `OpenHint` | `string` | `"Flip the switch up to arm it."` | `set` | `configuration` | Text value controlling the component's open hint content. |
| `OpenStatusText` | `string` | `"Cover up"` | `set` | `configuration` | Text value controlling the component's open status text content. |
| `ReadyLabel` | `string` | `"Ready"` | `set` | `configuration` | Text used for the ready label. |
| `RunningHint` | `string` | `"Running the action."` | `set` | `configuration` | Text value controlling the component's running hint content. |
| `RunningStatusText` | `string` | `"Running"` | `set` | `configuration` | Text value controlling the component's running status text content. |
| `SafeHint` | `string` | `"Lift the cover to start."` | `set` | `configuration` | Text value controlling the component's safe hint content. |
| `SafeLabel` | `string` | `"Safe"` | `set` | `configuration` | Text used for the safe label. |
| `SafeStatusText` | `string` | `"Safe"` | `set` | `configuration` | Text value controlling the component's safe status text content. |
| `Title` | `string` | `"Release to production"` | `set` | `configuration` | Primary title displayed by the component. |
| `ConfirmAction` | `Func<Task<bool>>?` | `null` | `set` | `callback` | Async action run when the hold completes. True = Done; false or exception = Failed; null succeeds at once. |
| `OnArmedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after armed changes; inspect the delegate signature for the updated value or event payload. |
| `OnConfirm` | `Func<bool>?` | `null` | `set` | `callback` | Backwards-compatible synchronous confirmation callback used when ConfirmAction is null. |
| `OnConfirmed` | `Action?` | `null` | `set` | `callback` | Invoked when the confirmed event occurs; inspect the delegate signature for its event payload. |
| `OnCoverOpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after cover open changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ArmingSwitch>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnStatusChanged` | `Action<ArmingSwitchStatus>?` | `null` | `set` | `callback` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `StatusChanged` | `Action<ArmingSwitchStatusChangedEventArgs>?` | `null` | `set` | `callback` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcements` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only announcements state exposed by the component. |
| `CurrentHint` | `string` | `not extracted` | `get` | `read-only` | Read-only current hint state exposed by the component. |
| `IsArmed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is armed state exposed by the component. |
| `IsCoverOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is cover open state exposed by the component. |
| `IsRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is running state exposed by the component. |
| `LastError` | `Exception?` | `not extracted` | `get` | `read-only` | Read-only last error state exposed by the component. |
| `Status` | `ArmingSwitchStatus` | `not extracted` | `get` | `read-only` | Read-only status state exposed by the component. |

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

### `ArmingSwitchStatus` (enum)

Where an ArmingSwitch is in its lift, arm, hold, and run ritual.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Safe` | `` | `0` | The safety cover is down and the switch is safe. |
| `Open` | `` | `1` | The cover is lifted; the switch is still safe. |
| `Armed` | `` | `2` | The switch is thrown up and the lamp is lit: holding the lamp runs the action. |
| `Running` | `` | `3` | The hold completed and ConfirmAction is running. |
| `Done` | `` | `4` | The action succeeded. The lamp stays green until the cover is lifted again. |
| `Failed` | `` | `5` | The action failed. The switch stays armed, so holding the lamp again retries. |

### `ArmingSwitchStatusChangedEventArgs` (class)

Event arguments for StatusChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldStatus` | `ArmingSwitchStatus` | `` | Structured data supplied by the consuming application. |
| `NewStatus` | `ArmingSwitchStatus` | `` | Structured data supplied by the consuming application. |
| `Error` | `Exception?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Aircraft-style guarded confirmation switch (Arc Arming switch, design reference): a brushed aluminium plate projected in 3D perspective carries a chrome bat toggle under a translucent hinged 3D safety cover and an illuminated jewel lamp with a radial hold ring. Lift or drag the cover, snap the bat toggle up until the over-centre spring throws it and the lamp flickers on, then press and hold the lamp to run ConfirmAction (or OnConfirm). Success lights the lamp green, sweeps a glint across the plate, and drops the cover back to safe when IsAutoSafeEnabled is true. Zero DOM rebuilds occur during animation, hover lean, drag, hold, running, or status swaps.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Lift or drag the cover, snap the bat toggle up until the over-centre spring throws it and the lamp flickers on, then press and hold the lamp to run ConfirmAction (or OnConfirm).
- Zero DOM rebuilds occur during animation, hover lean, drag, hold, running, or status swaps.

## Responsive and platform behavior

- Zero DOM rebuilds occur during animation, hover lean, drag, hold, running, or status swaps.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ArmingSwitch

Guarded two-step safety arming switch for critical actions.

````csharp
using AwA.Arc.Special;

new ArmingSwitch();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](https://awaui.com/arc/components/dot-matrix-loader.md): Animated LED dot-matrix progress pattern loader.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/ArmingSwitch.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
