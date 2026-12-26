# Padlock toggle

> Animated shackle padlock lock/unlock security toggle.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.PadlockToggle`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/padlock-toggle
- Canonical markdown: https://awaui.com/arc/components/padlock-toggle.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need animated shackle padlock lock/unlock security toggle.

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

new PadlockToggle();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Explicit color of the illuminated keyhole light and lock-impact ring. When null, uses theme accent (or sapphire blue when neutral). |
| `DefaultLocked` | `bool` | `false` | `set` | `configuration` | Initial lock state when uncontrolled (default `false`, matching TKCode.Arc). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction and renders at 0.52 opacity. |
| `IsLocked` | `bool?` | `null` | `set` | `configuration` | Controlled lock state (`true` = Private / locked, `false` = Public / unlocked). When null, operates uncontrolled. |
| `IsReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents user interaction from changing lock state while staying focusable; attempts rattle the padlock. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name of the switch. Defaults to LockedLabel when null or empty. |
| `LockedDescription` | `string` | `"Only you and invited members can open it"` | `set` | `configuration` | The description line shown under LockedLabel while locked. Empty hides it. |
| `LockedLabel` | `string` | `"Private"` | `set` | `configuration` | The state word shown under the padlock while locked (default `"Private"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the active ArcThemeManager motion level). |
| `ShowLabel` | `bool` | `true` | `set` | `configuration` | Whether the rolling state word and description line are displayed below the padlock (default `true`). |
| `Size` | `float` | `132` | `set` | `configuration` | Width of the padlock body in pixels (default 132, clamped to 48..360). Shrinks responsively in narrow containers. |
| `UnlockedDescription` | `string` | `"Anyone with the link can view"` | `set` | `configuration` | The description line shown under UnlockedLabel while unlocked. Empty hides it. |
| `UnlockedLabel` | `string` | `"Public"` | `set` | `configuration` | The state word shown under the padlock while unlocked (default `"Public"`). |
| `OnLockedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever the lock state changes. |
| `OnSnapped` | `Action<bool>?` | `null` | `set` | `callback` | Invoked at the physical snap moment: when the shackle lands in the body floor (`true`) or strikes its collar on the way out (`false`). Under Reduced/Off motion, fires immediately upon state change. |
| `OnValueChanged` | `Action<bool>?` | `null` | `set` | `callback` | Alias for OnLockedChanged matching Arc's standard value-change event. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root surface. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentLocked` | `bool` | `not extracted` | `get` | `read-only` | Read-only current locked state exposed by the component. |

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

## Implementation notes

A skeuomorphic brushed-steel privacy switch drawn as a polished padlock (Arc Padlock toggle, 1:1 fidelity with `TKCode.Arc.Special.Loaders.PadlockToggle`). Click, tap, press Space or Enter, use ArrowDown/ArrowUp, or drag the shackle vertically: locking swings the open shackle back into alignment with its hole until the latch catches and slams it into the body, bouncing and squashing the steel block, igniting the keyhole in the accent (or clear sapphire blue when the theme accent is neutral), sending an accent shockwave ring and metallic glint across the face, and rolling the label from UnlockedLabel (`"Public"`) to LockedLabel (`"Private"`). Unlocking releases the spring so the shackle pops against its collar and swivels open on its long leg.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated shackle padlock lock/unlock security toggle.
- A skeuomorphic brushed-steel privacy switch drawn as a polished padlock (Arc Padlock toggle, 1:1 fidelity with `TKCode.Arc.Special.Loaders.PadlockToggle`).
- Unlocking releases the spring so the shackle pops against its collar and swivels open on its long leg.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### PadlockToggle

Animated shackle padlock lock/unlock security toggle.

````csharp
using AwA.Arc.Special;

new PadlockToggle();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/PadlockToggle.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
