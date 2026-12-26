# Wave text

> Interactive sine-wave kinetic typography with hover boost.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text effects`
- Class: `AwA.Arc.WaveText`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/wave-text
- Canonical markdown: https://awaui.com/arc/components/wave-text.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/wave-text (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive sine-wave kinetic typography with hover boost.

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
new WaveText
{
    Text = "Motion with weight",
    Variant = WaveTextVariant.Wave,
    Trigger = WaveTextTrigger.Both,
    Amplitude = 0.4,
    Stagger = TimeSpan.FromMilliseconds(32),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<WaveText Text="Motion with weight"
          Variant="WaveTextVariant.Wave"
          Trigger="WaveTextTrigger.Both"
          Amplitude="0.4" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Amplitude` | `double` | `0.4` | `set` | `configuration` | Peak lift in em (values <= 2.0) or legacy logical pixels (values > 2.0). |
| `Animated` | `bool` | `true` | `set` | `configuration` | Enables entrance/wave animation when true (default `true`). Set false to keep text calm until hovered. |
| `Continuous` | `bool` | `false` | `set` | `configuration` | Layers a gentle continuous ambient sine ripple alongside interactive hover waves. |
| `Delay` | `TimeSpan` | `0 ms` | `set` | `configuration` | Initial wait before the in-view entrance sweep fires. |
| `Frequency` | `double` | `0.55` | `set` | `configuration` | Phase step per character in radians when Continuous ambient wave is enabled (default `0.55`). |
| `InView` | `bool` | `true` | `set` | `configuration` | Whether the headline is currently in the viewport for InView / Both sweeps (default `true`). |
| `Interactive` | `bool` | `true` | `set` | `configuration` | Enables pointer hover ripple and localized pointer-following swell when true (default `true`). |
| `Level` | `WaveTextLevel` | `H2` | `set` | `configuration` | Typography scale and heading level (H1, H2, H3, Paragraph). |
| `MaxWidthInChars` | `double` | `0` | `set` | `configuration` | Line wrap limit measured in "0" glyph widths (0 disables). |
| `Stagger` | `TimeSpan` | `32 ms` | `set` | `configuration` | Delay between neighbouring letters as the travelling wave propagates. |
| `Text` | `string` | `""` | `set` | `configuration` | Text to display and animate; words wrap as whole words and \n forces a line break. |
| `Tracking` | `double` | `0` | `set` | `configuration` | Letter spacing in `em` (0 uses computed CSS tracking). |
| `Trigger` | `WaveTextTrigger` | `Both` | `set` | `configuration` | What starts waves: Both (in-view + hover), Hover, InView, or Manual (Play() only). |
| `Variant` | `WaveTextVariant` | `Wave` | `set` | `configuration` | Physics model: Wave (spring + tilt), Bounce (gravity + squash), or Scatter (2D burst). |
| `WaveColor` | `Color?` | `null` | `set` | `configuration` | OKLab peak lift tint color (null defaults to Arc Accent token). |
| `Leading` | `double` | `1.1` | `set` | `slot` | Line height as a multiple of font size (default `1.1` for headings, `1.4` for Paragraph). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | `get` | `read-only` | Read-only accessible name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays constant across all animation frames). |
| `HoveredLetterIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered letter index state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `LetterCount` | `int` | `not extracted` | `get` | `read-only` | Read-only letter count state exposed by the component. |
| `LineCount` | `int` | `not extracted` | `get` | `read-only` | Read-only line count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WaveTextLevel` (enum)

Heading / typography level of WaveText; H1–H3 set `aria-level` 1–3.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `H1` | `` | `0` |  |
| `H2` | `` | `1` |  |
| `H3` | `` | `2` |  |
| `Paragraph` | `` | `3` | Body paragraph typography with relaxed leading (1.4). |

### `WaveTextTrigger` (enum)

What starts the wave motion of a WaveText (1:1 with TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Both` | `` | `0` | Sweeps once when entering the viewport and ripples on pointer hover or drag (default). |
| `Hover` | `` | `1` | Ripples on pointer hover and drag only. |
| `InView` | `` | `2` | Sweeps once when entering the viewport. |
| `Manual` | `` | `3` | Runs only when Play() or Play(int) is called programmatically. |

### `WaveTextVariant` (enum)

Physics style of the travelling letter wave in WaveText (1:1 with TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Wave` | `` | `0` | Smooth springy vertical wave with a subtle tilt in the direction of travel (default). |
| `Bounce` | `` | `1` | Gravity-driven hop that stretches in flight and lands with a damped squash on the baseline. |
| `Scatter` | `` | `2` | Playful deterministic upward scatter with rotation that springs each letter back home. |

## Implementation notes

Kinetic typography whose letters ride a springy travelling wave on hover, viewport entry, or programmatic playback (1:1 port of official `TKCode.Arc/TextEffects/WaveText`). Supports three physics variants: Wave (smooth travelling spring with directional tilt), Bounce (gravity hop with flight stretch and landing squash), and Scatter (deterministic upward scatter and spring return). Rendered on a retained DrawingSurface with cached per-grapheme TextLayout instances, OKLab color lift toward WaveColor / Accent, and zero per-frame DOM rebuilds or heap allocations. Stops UIClock immediately when all springs settle or on OnUnmount.

Use WaveText for expressive hero headings and tactile interactive titles. Letters cache individual TextLayouts and settle smoothly to rest, stopping the UIClock automatically with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Supports three physics variants: Wave (smooth travelling spring with directional tilt), Bounce (gravity hop with flight stretch and landing squash), and Scatter (deterministic upward scatter and spring return).

## Motion

- Kinetic typography whose letters ride a springy travelling wave on hover, viewport entry, or programmatic playback (1:1 port of official `TKCode.Arc/TextEffects/WaveText`).
- Supports three physics variants: Wave (smooth travelling spring with directional tilt), Bounce (gravity hop with flight stretch and landing squash), and Scatter (deterministic upward scatter and spring return).
- Stops UIClock immediately when all springs settle or on OnUnmount.

## Responsive and platform behavior

- Interactive sine-wave kinetic typography with hover boost.
- Kinetic typography whose letters ride a springy travelling wave on hover, viewport entry, or programmatic playback (1:1 port of official `TKCode.Arc/TextEffects/WaveText`).
- Rendered on a retained DrawingSurface with cached per-grapheme TextLayout instances, OKLab color lift toward WaveColor / Accent, and zero per-frame DOM rebuilds or heap allocations.
- Letters cache individual TextLayouts and settle smoothly to rest, stopping the UIClock automatically with zero per-frame DOM rebuilds.

## Performance

- Rendered on a retained DrawingSurface with cached per-grapheme TextLayout instances, OKLab color lift toward WaveColor / Accent, and zero per-frame DOM rebuilds or heap allocations.
- Letters cache individual TextLayouts and settle smoothly to rest, stopping the UIClock automatically with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Spring physics kinetic wave typography

Hover across the headline or trigger a programmatic sweep. Entering sends a full-line spring ripple from the hovered letter; dragging along it sends a localized swell while tinting lifted glyphs in OKLab toward the accent color — all painted on a retained DrawingSurface with zero per-frame DOM rebuilds.

````csharp
new WaveText
{
    Text = "Motion with weight",
    Variant = WaveTextVariant.Wave,
    Trigger = WaveTextTrigger.Both,
    Amplitude = 0.4,
    Stagger = TimeSpan.FromMilliseconds(32),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<WaveText Text="Motion with weight"
          Variant="WaveTextVariant.Wave"
          Trigger="WaveTextTrigger.Both"
          Amplitude="0.4" />
````

### Wave, Bounce & Scatter physics variants

Compare directional spring tilt (Wave), gravity hop with baseline squash-and-stretch (Bounce), and deterministic 2D burst return (Scatter).

````csharp
new WaveText { Text = "Travelling spring wave", Variant = WaveTextVariant.Wave };
new WaveText { Text = "Gravity bounce & squash", Variant = WaveTextVariant.Bounce };
new WaveText { Text = "Playful scatter burst", Variant = WaveTextVariant.Scatter };
````

### Multi-line wrapping & continuous ambient mode

Words wrap intact respecting MaxWidthInChars and explicit newlines, while Continuous = true layers a gentle ambient sine ripple.

````csharp
new WaveText { Text = "Ride the springy travelling wave", MaxWidthInChars = 18, Trigger = WaveTextTrigger.Hover };
new WaveText { Text = "Gentle ambient wave", Level = WaveTextLevel.Paragraph, Continuous = true };
````

## Related

- [Text shimmer](https://awaui.com/arc/components/text-shimmer.md): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](https://awaui.com/arc/components/text-reveal.md): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](https://awaui.com/arc/components/text-morph.md): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](https://awaui.com/arc/components/in-view-title.md): Staggered word-by-word kinetic display title reveal.
- [Slot text](https://awaui.com/arc/components/slot-text.md): Odometer / slot-machine rolling glyph text readout.

## Source and validation

- `src/AwA.Arc.Primitives/TextEffects/WaveText.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
