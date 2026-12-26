# Shatter button

> Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.ShatterButton`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/shatter-button
- Canonical markdown: https://awaui.com/arc/components/shatter-button.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.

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
new Shatter
{
    Shattered = deleted.Value,
    OnShatteredChange = value => deleted.Value = value,
    Child = new ShatterButton(),
};
// Set deleted.Value = false to restore the row.
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | `set` | `configuration` | Accessible name of the button (e.g. `"Remove Ada Lovelace"`). |
| `Confirm` | `bool` | `true` | `set` | `configuration` | Require a second press to commit. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables the button. |
| `TimeoutMs` | `int` | `3000` | `set` | `configuration` | Time before the confirmation resets. |
| `Child` | `Node?` | `null` | `set` | `slot` | The content that breaks (single node). Shards are clipped copies of it, so text, images, and controls all break as they look. |
| `ConfirmLabel` | `Node?` | `null` | `set` | `slot` | Label while waiting for the second press (default `"Confirm"`). Both labels share one grid cell, so the width never jumps. |
| `OnConfirm` | `Action?` | `null` | `set` | `callback` | Run after the final press. |
| `Class` | `string?` | `null` | `set` | `shared` | Extra Tailwind classes on the root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `Shatter`

Full type: `AwA.Arc.Special.Shatter`

Wraps a row, card, or any block that can be deleted. On shatter, cracks run out from the point of impact, the content breaks into glass shards cut along those cracks, the shards tumble away under gravity and fade, and the gap closes. Restoring plays the fall in reverse. Shards are clipped copies of the rendered content (an isolated subtree snapshot taken once per break), cut into impact-weighted Voronoi cells by half-plane clipping. Cracks draw outward from the press point for 140 ms while the content shivers; shards near the impact fly first and fastest, each tumbling in 3D (perspective layer) under gravity with a flat sheen that flickers as it turns, and fading. The height closes on a critically damped spring while shards still fall over the rows below. Restore replays the same trajectories backwards on an ease out and is interruptible from either direction. Reduced motion drops the shards: the content fades and the gap closes. Work only runs while breaking or restoring: one timeline value drives every shard; there is no idle loop.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Collapse` | `bool` | `true` | `set` | `configuration` | Close the gap after breaking, and reopen it on restore (default true). |
| `DefaultShattered` | `bool` | `false` | `set` | `configuration` | Initial state when uncontrolled (default false). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the theme's motion level). |
| `Pieces` | `int` | `16` | `set` | `configuration` | Number of shards (default 16, clamped to 3..48). Seeds cluster near the impact, so shards are small there and large at the edges. |
| `Shattered` | `bool?` | `null` | `set` | `configuration` | Controlled state. Set it back to false to reassemble (undo). Null leaves the component uncontrolled. |
| `Child` | `Node?` | `null` | `set` | `slot` | The content that breaks (single node). Shards are clipped copies of it, so text, images, and controls all break as they look. |
| `OnRestoreEnd` | `Action?` | `null` | `set` | `callback` | Called once the content is whole and interactive again. |
| `OnShatterEnd` | `Action?` | `null` | `set` | `callback` | Called once the shards have fallen and the gap has closed. |
| `OnShatteredChange` | `Action<bool>?` | `null` | `set` | `callback` | Called with true when a ShatterButton inside confirms. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | The content that breaks (multiple nodes). |
| `Class` | `string?` | `null` | `set` | `shared` | Extra Tailwind classes on the root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Inline CSS styles on the root. |

#### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

A destructive button that asks once, then breaks the surrounding Shatter from the exact point where it was pressed (touch and pointer presses from the press point, keyboard presses from the middle of the button). Outside a Shatter it is a plain two-step confirm button. Unmatched attributes (for example `aria-label`) are passed to the native button.

## Accessibility and interaction

- A destructive button that asks once, then breaks the surrounding Shatter from the exact point where it was pressed (touch and pointer presses from the press point, keyboard presses from the middle of the button).
- Unmatched attributes (for example `aria-label`) are passed to the native button.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- A destructive button that asks once, then breaks the surrounding Shatter from the exact point where it was pressed (touch and pointer presses from the press point, keyboard presses from the middle of the button).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Delete a draft

Press Delete twice to break the row into shards. Undo brings the same draft back.

````csharp
new Shatter
{
    Shattered = deleted.Value,
    OnShatteredChange = value => deleted.Value = value,
    Child = new ShatterButton(),
};
// Set deleted.Value = false to restore the row.
````

### Confirmation only

Outside a Shatter wrapper the button just asks for confirmation. Press Escape to cancel.

````csharp
new ShatterButton { Child = "Archive", ConfirmLabel = "Archive draft?" };
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](https://awaui.com/arc/components/dot-matrix-loader.md): Animated LED dot-matrix progress pattern loader.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/ShatterButton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
