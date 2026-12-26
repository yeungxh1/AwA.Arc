# Spoiler dust

> Particle-masked spoiler reveal clearing on click.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Playful`
- Class: `AwA.Arc.Special.SpoilerDust`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/spoiler-dust
- Canonical markdown: https://awaui.com/arc/components/spoiler-dust.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need particle-masked spoiler reveal clearing on click.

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

new SpoilerDust();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Backwards-compatible idle drift toggle (`true` by default; `false` behaves like IsPaused). |
| `BlurRadius` | `double` | `10` | `set` | `configuration` | Blur radius in pixels applied to concealed Media content and peak unblur radius during Text reveals (default 10.0). |
| `CornerRadius` | `double?` | `null` | `set` | `configuration` | Optional corner radius override in pixels. Defaults to 6px in Text/Inline mode, RadiusControl in Media mode, and RadiusPanel in Card mode. |
| `Density` | `double` | `1` | `set` | `configuration` | Multiplies how many dust grains cover the spoiler (effective range 0.25 to 2.0, default 1.0). |
| `Hint` | `string?` | `null` | `set` | `configuration` | Optional quiet hint caption (for example `"Tap to reveal"`) drawn as a frosted pill over concealed dust. `null` by default for pure dust. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes idle drift and twinkle while concealed (`false` by default). Reveals, hides, and mouse/pen stirring still animate the dust. |
| `IsRevealed` | `bool?` | `null` | `set` | `configuration` | Whether the spoiler is now revealed (`true`) or concealed (`false`). |
| `IsToggleable` | `bool` | `true` | `set` | `configuration` | Whether clicking, tapping or pressing Enter/Space on a revealed spoiler hides it again (`true` by default). When `false`, user activation only reveals the spoiler and leaves revealed content interactive; calling Hide still conceals it programmatically. |
| `Label` | `string` | `"spoiler"` | `set` | `configuration` | Short description of what is hidden (for example `"gate PIN"` or `"finale ending"`), used as `"Reveal &lt;Label&gt;"` for the concealed accessible name and in polite live-region announcements. |
| `MaskTint` | `Color?` | `null` | `set` | `configuration` | Optional background tint (Text) or frosted veil fill (Media) override. |
| `Mode` | `SpoilerDustMode` | `SpoilerDustMode.Text` | `set` | `configuration` | How the spoiler conceals its content: Text (default) for inline or block words, or Media for photos and cards under a frosted veil. |
| `ParticleColor` | `Color?` | `null` | `set` | `configuration` | Optional base color for dust grains. Defaults to foreground (Text) or luminous white (Media). |
| `ParticleCount` | `int` | `0` | `set` | `configuration` | Optional backwards-compatible explicit grain count override. Leave at `0` (default) for automatic area-scaled grain counts (24..1,400 grains via Density). |
| `ParticleDepthColor` | `Color?` | `null` | `set` | `configuration` | Optional depth tone override for dust grains. |
| `ParticleSparkleColor` | `Color?` | `null` | `set` | `configuration` | Optional highlight sparkle tone override for dust grains. |
| `Speed` | `double` | `1` | `set` | `configuration` | Multiplies how fast the dust drifts and twinkles while concealed (0 freezes idle motion; default 1.0). |
| `Text` | `string` | `"The secret vault combination is 42-19-88, hidden behind the north portrait."` | `set` | `configuration` | Fallback spoiler text rendered when no Children, Child, or Content is supplied. |
| `Child` | `Node?` | `null` | `set` | `slot` | Single child node concealed when Children is empty. |
| `Content` | `Node?` | `null` | `set` | `slot` | Alias for Child matching Avalonia `ContentControl.Content`. |
| `ControllerRef` | `Action<SpoilerDust>?` | `null` | `set` | `callback` | Optional callback receiving this live SpoilerDust controller instance on mount/update. |
| `OnRevealedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever the revealed state changes. |
| `OnRevealedStateChanged` | `Action<SpoilerDustRevealedChangedArgs>?` | `null` | `set` | `callback` | Invoked whenever the revealed state changes, including the local wave origin. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Arbitrary child nodes concealed beneath the shimmering dust. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS style appended to the root element. |
| `EffectiveIsRevealed` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective is revealed state exposed by the component. |
| `GrainCount` | `int` | `not extracted` | `get` | `read-only` | Read-only grain count state exposed by the component. |
| `Phase` | `SpoilerDustPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SpoilerDustMode` (enum)

How a SpoilerDust conceals its content.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` | Fallback spoiler text rendered when no Children, Child, or Content is supplied. |
| `Media` | `` | `1` | Conceals an image, card or rich block beneath a static blur, a frosted translucent veil and luminous drifting dust; tapping opens the veil as a soft-edged circle from the touch point and tapping again closes it back. |
| `Inline` | `` | `2` | Backwards-compatible inline text spoiler mode (equivalent to Text). |
| `Card` | `` | `3` | Backwards-compatible padded block card spoiler mode. |

### `SpoilerDustPhase` (enum)

Lifecycle phase of a SpoilerDustField simulation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Concealed` | `` | `0` | Content is concealed under drifting, twinkling dust. |
| `Revealing` | `` | `1` | A radial shockwave is blowing the dust outward and uncovering the content. |
| `Revealed` | `` | `2` | Content is fully uncovered and the simulation is idle. |
| `Hiding` | `` | `3` | Fresh dust is settling back in from the tap point to re-conceal the content. |

### `SpoilerDustRevealedChangedArgs` (class)

Payload raised when SpoilerDust changes between concealed and revealed states.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsRevealed` | `bool` | `` | Whether the spoiler is now revealed (`true`) or concealed (`false`). |
| `Origin` | `Point?` | `` | The point in control-local logical pixels from which the reveal or hide wave expanded, or `null` when triggered from the center (keyboard activation or programmatic call without an origin). |

## Implementation notes

Shimmering, drifting particle dust that conceals text or media until tapped or activated (1:1 port of `TKCode.Arc.SpoilerDust`). While concealed, hundreds of fine motes drift and twinkle inside the rounded bounds and part around a mouse or pen pointer like sand. Tapping launches a radial shockwave from the touch point that blows the dust outward past the unclipped bounds as the content uncovers; tapping again settles fresh dust back. Zero DOM rebuilds occur during idle drift, pointer stirring, or reveal/hide transitions.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Zero DOM rebuilds occur during idle drift, pointer stirring, or reveal/hide transitions.

## Responsive and platform behavior

- While concealed, hundreds of fine motes drift and twinkle inside the rounded bounds and part around a mouse or pen pointer like sand.
- Tapping launches a radial shockwave from the touch point that blows the dust outward past the unclipped bounds as the content uncovers; tapping again settles fresh dust back.
- Zero DOM rebuilds occur during idle drift, pointer stirring, or reveal/hide transitions.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### SpoilerDust

Particle-masked spoiler reveal clearing on click.

````csharp
using AwA.Arc.Special;

new SpoilerDust();
````

## Related

- [Orbit logos](https://awaui.com/arc/components/orbit-logos.md): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](https://awaui.com/arc/components/page-curl.md): Interactive corner-peeling page curl preview card.
- [Prize wheel](https://awaui.com/arc/components/prize-wheel.md): Spinnable segmented reward wheel with pointer deceleration.
- [Sticker peel](https://awaui.com/arc/components/sticker-peel.md): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](https://awaui.com/arc/components/ticket-tear.md): Perforated event ticket that tears cleanly along its seam.

## Source and validation

- `src/AwA.Arc.Special.Motion/Playful/SpoilerDust.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
