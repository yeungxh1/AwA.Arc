# Status dot

> Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.

## Identity

- Kind: `component`
- Section / category: `Components` / `Avatars`
- Class: `AwA.Arc.StatusDot`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/status-dot
- Canonical markdown: https://awaui.com/arc/components/status-dot.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/status-dot (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
<StatusDot Status="online" Announce="true" />
<StatusDot Status="busy" />
<StatusDot Status="away" />
<StatusDot Status="degraded" />
<StatusDot Status="offline" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Announce` | `bool` | `false` | `set` | `configuration` | Adds role="status" and aria-live="polite" for live updates. |
| `Color` | `string?` | `null` | `set` | `configuration` | Optional custom hex/CSS color override replacing the semantic Tone color. |
| `CutoutColor` | `string?` | `null` | `set` | `configuration` | Optional cutout background color (hex) when the dot sits over a non-surface background. |
| `Label` | `string?` | `Preset / Capitalized` | `set` | `configuration` | Custom visible and spoken label (e.g. Operational or Busy until 3 pm). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for demos and deterministic testing. |
| `Pulse` | `bool?` | `true for online` | `set` | `configuration` | Synchronized 2.8 s live halo pulse. |
| `Shape` | `StatusDotShape?` | `From preset` | `set` | `configuration` | Mark shape: Dot, Ring, Bar, Moon, or Diamond. |
| `ShowLabel` | `bool` | `true` | `set` | `configuration` | Show the label beside the mark; when false, kept in an sr-only span. |
| `Size` | `StatusDotSize` | `Md` | `set` | `configuration` | Dot 8 / 10 / 12 px; label 12 px at Sm and 14 px otherwise. |
| `Status` | `string` | `"online"` | `set` | `configuration` | Preset (online, busy, away, degraded, offline) or custom status key. |
| `Tone` | `StatusDotTone?` | `From preset` | `set` | `configuration` | Semantic color role: Success, Info, Warning, Danger, or Neutral. |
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

### `StatusDotShape` (enum)

Geometric mark shape for StatusDot so status never relies on color alone.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dot` | `` | `0` | Solid filled dot (default for `online`). |
| `Ring` | `` | `1` | Hollow circular ring (default for `offline`). |
| `Bar` | `` | `2` | Filled dot with centered horizontal minus cutout (default for `busy`). |
| `Moon` | `` | `3` | Crescent moon with top-left cutout (default for `away`). |
| `Diamond` | `` | `4` | 45°-rotated rounded square diamond (default for `degraded`). |

### `StatusDotSize` (enum)

Size scale for StatusDot (8 / 10 / 12 px mark; 12 px label at Sm, 14 px otherwise).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sm` | `` | `0` |  |
| `Md` | `` | `1` |  |
| `Lg` | `` | `2` |  |

### `StatusDotTone` (enum)

Semantic color role for StatusDot.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Success` | `` | `0` |  |
| `Info` | `` | `1` |  |
| `Warning` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Neutral` | `` | `4` |  |

## Implementation notes

A compact status mark for `online`, `busy`, `away`, `degraded`, `offline`, or custom states. Every preset pairs a distinct geometric shape with its semantic color and accessible label; changing status continuously morphs the mark in place on a single DrawingSurface (zero per-frame DOM rebuilds), breathes a synchronized 2.8 s halo while live, and crossfades the label inside a width-springing slot so neighboring text never jumps.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- Every preset pairs a distinct geometric shape with its semantic color and accessible label; changing status continuously morphs the mark in place on a single DrawingSurface (zero per-frame DOM rebuilds), breathes a synchronized 2.8 s halo while live, and crossfades the label inside a width-springing slot so neighboring text never jumps.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live status morphing

Switch between all five presets and a custom state. Each state carries its own geometric shape, morphs in place, and springs the label width so neighboring text never jumps.

````csharp
<StatusDot Status="online" Announce="true" />
<StatusDot Status="busy" />
<StatusDot Status="away" />
<StatusDot Status="degraded" />
<StatusDot Status="offline" />
````

### Service health list

Keep pulse on the overall summary and turn it off on individual rows so the list stays calm.

````csharp
new StatusDot { Status = "online", Label = "Operational", Size = StatusDotSize.Sm, Pulse = false };
new StatusDot { Status = "degraded", Size = StatusDotSize.Sm };
new StatusDot { Status = "offline", Label = "Down", Size = StatusDotSize.Sm };
````

### Presence on avatars, sizes & custom status

Use ShowLabel = false on avatars so the label stays in the accessible tree while only the dot is shown.

````csharp
new StatusDot { Status = "away", ShowLabel = false };
new StatusDot { Status = "maintenance", Label = "Scheduled maintenance", Tone = StatusDotTone.Info, Shape = StatusDotShape.Ring };
````

## Related

- [Avatar](https://awaui.com/arc/components/avatar.md): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](https://awaui.com/arc/components/avatar-group.md): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](https://awaui.com/arc/components/badge.md): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Kbd](https://awaui.com/arc/components/kbd.md): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](https://awaui.com/arc/components/presence-stack.md): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source and validation

- `src/AwA.Arc.Primitives/Avatars/StatusDot.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
