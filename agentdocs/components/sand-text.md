# Sand text

> Particle-dispersing kinetic sand typography canvas.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Type`
- Class: `AwA.Arc.Special.SandText`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/sand-text
- Canonical markdown: https://awaui.com/arc/components/sand-text.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need particle-dispersing kinetic sand typography canvas.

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

new SandText();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DigRadius` | `double` | `14` | `set` | `configuration` | How far around the pointer the sand is dug away, in logical px (14 by default). |
| `Distance` | `double` | `110` | `set` | `configuration` | Retained for backwards compatibility; thrown grains fly with pointer velocity. |
| `Drift` | `SandTextDrift` | `SandTextDrift.Right` | `set` | `configuration` | Retained for backwards compatibility; sand now falls under gravity. |
| `Duration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Retained for backwards compatibility; pour and fall follow fixed 60 Hz physics. |
| `FontFamily` | `string?` | `null` | `set` | `configuration` | Optional font family list (comma-separated) for glyph shaping; null uses the active text engine default. |
| `FontSize` | `double` | `52` | `set` | `configuration` | Base letter size in logical px when FontSizeRatio is 0 (52 by default). |
| `FontSizeRatio` | `double` | `0` | `set` | `configuration` | The letters' size as a share of the control's width (for example `0.18`); `0` (default) uses FontSize. |
| `FontStyle` | `FontStyle` | `FontStyle.Normal` | `set` | `configuration` | Font style for glyph shaping (Normal by default). |
| `FontWeight` | `FontWeight` | `FontWeight` | `set` | `configuration` | Font weight for glyph shaping (Medium by default, matching official Arc). |
| `Foreground` | `Color?` | `null` | `set` | `configuration` | Optional single grain color used when Palette is null or empty (defaults to Arc `Accent`). |
| `GrainSize` | `double` | `2` | `set` | `configuration` | The side of one sand grain in logical px (2 by default). |
| `HeadingLevel` | `int` | `2` | `set` | `configuration` | Heading level reported to assistive technology (2 by default, like an `h2`); 0 reports plain text. |
| `IsDigEnabled` | `bool` | `true` | `set` | `configuration` | Whether the pointer (mouse, pen, or dragging finger) digs through the letters (`true` by default). |
| `IsDissolved` | `bool?` | `null` | `set` | `configuration` | Whether the letters are let go (`true`): every grain turns loose, falls, and disappears. Setting it back to `false` pours the letters in again. Leave `null` for uncontrolled mode driven by Dissolve, Gather, and Toggle. |
| `MaxGrains` | `int` | `4000` | `set` | `configuration` | Retained for backwards compatibility; there is one grain per grid cell of GrainSize. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to active ArcThemeManager motion level). |
| `Text` | `string` | `"Mirage"` | `set` | `configuration` | The text the letters form. Keep it to one short line; changing it drops the old letters and pours the new. |
| `Trigger` | `SandTextTrigger?` | `null` | `set` | `configuration` | Retained for backwards compatibility with earlier versions; setting None disables digging. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | `set` | `data` | Grain colors: each grain picks one and lightens or darkens it in five steps (`±18, ±36`). Null or empty uses Foreground (or the active Arc theme `Accent` color by default). At most 51 colors are used. |
| `OnDissolved` | `Action?` | `null` | `set` | `callback` | Callback invoked when the letters have been let go (IsDissolved) and the last grain has gone. |
| `OnDissolvedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when the dissolved state changes via Dissolve, Gather, or Toggle. |
| `OnGathered` | `Action?` | `null` | `set` | `callback` | Callback invoked when the last grain of a pour lands back in its letter. |
| `OnReady` | `Action<SandText>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can retain a handle for Dissolve, Gather, and Toggle. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveIsDissolved` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective is dissolved state exposed by the component. |
| `Progress` | `double` | `not extracted` | `get` | `read-only` | Read-only progress state exposed by the component. |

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

### `SandTextDrift` (enum)

The way the wind blew the grains of a SandText in earlier versions; retained for compatibility.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Right` | `` | `0` | Grains blew to the right. |
| `Left` | `` | `1` | Grains blew to the left. |
| `Up` | `` | `2` | Grains rose. |
| `Radial` | `` | `3` | Grains dispersed radially. |

### `SandTextTrigger` (enum)

How a SandText was set off in earlier versions (see Trigger).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | The pointer does nothing; only code moves the sand. |
| `Click` | `` | `1` | The pointer digs (formerly: a click toggled the text). |
| `Hover` | `` | `2` | The pointer digs (formerly: hovering blew the text away). |

## Implementation notes

Large display text drawn as real granular sand (1:1 port of `TKCode.Arc.SandText`). Real OpenType / TrueType glyph outlines are sampled at 4×4 supersampling into a cellular grid of GrainSize px sand grains. Grains pour in from above and fill each letter from the bottom up; sweeping the pointer digs through the letters and flings grains that fly with pointer velocity and tumble into 45° dunes; once nobody digs for ~0.68 s the letters automatically heal by pouring back in while spilled sand fades away. Changing Text collapses the old letters into tumbling dunes while the new word pours in. Under reduced motion the letters are always formed immediately, word and dissolve changes apply at once, and pointer digging is disabled. All animation frames render into a single reused premultiplied Bitmap blitted via InvalidatePaint with zero DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Grains pour in from above and fill each letter from the bottom up; sweeping the pointer digs through the letters and flings grains that fly with pointer velocity and tumble into 45° dunes; once nobody digs for ~0.68 s the letters automatically heal by pouring back in while spilled sand fades away.
- Under reduced motion the letters are always formed immediately, word and dissolve changes apply at once, and pointer digging is disabled.
- All animation frames render into a single reused premultiplied Bitmap blitted via InvalidatePaint with zero DOM rebuilds.

## Responsive and platform behavior

- Grains pour in from above and fill each letter from the bottom up; sweeping the pointer digs through the letters and flings grains that fly with pointer velocity and tumble into 45° dunes; once nobody digs for ~0.68 s the letters automatically heal by pouring back in while spilled sand fades away.
- Under reduced motion the letters are always formed immediately, word and dissolve changes apply at once, and pointer digging is disabled.

## Performance

- All animation frames render into a single reused premultiplied Bitmap blitted via InvalidatePaint with zero DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### SandText

Particle-dispersing kinetic sand typography canvas.

````csharp
using AwA.Arc.Special;

new SandText();
````

## Related

- [Code magic move](https://awaui.com/arc/components/code-magic-move.md): Keynote-style Magic Move token diff animator for code slides.
- [Keycap keyboard](https://awaui.com/arc/components/keycap-keyboard.md): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Typewriter terminal](https://awaui.com/arc/components/typewriter-terminal.md): Scripted streaming typewriter CLI playback block.

## Source and validation

- `src/AwA.Arc.Special.Motion/Type/SandText.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
