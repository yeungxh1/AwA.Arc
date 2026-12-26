# Ruler slider

> Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Identity

- Kind: `component`
- Section / category: `Components` / `Sliders`
- Class: `AwA.Arc.RulerSlider`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/ruler-slider
- Canonical markdown: https://awaui.com/arc/components/ruler-slider.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/ruler-slider (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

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
new RulerSlider
{
    Label = "Height",
    Unit = "cm",
    Minimum = 120,
    Maximum = 220,
    DefaultValue = 172,
    Class = "max-w-[460px]",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | `set` | `configuration` | Initial uncontrolled numeric value (also used as the double-click reset target). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Renders at 50% opacity, disables interaction, and removes the control from tab order. |
| `Label` | `string?` | `null` | `set` | `configuration` | Centered header label above the readout; also serves as the slider's accessible name. |
| `LargeChange` | `double?` | `null` | `set` | `configuration` | Step used by Shift+Arrow and PageUp/PageDown (defaults to `Step * MajorEvery`, one labelled interval). |
| `LargeStep` | `double?` | `null` | `set` | `configuration` | Alias for LargeChange. |
| `MajorEvery` | `int` | `10` | `set` | `configuration` | Small ticks between labelled major ticks; even values add a taller midpoint tick. |
| `Max` | `double` | `100` | `set` | `configuration` | Maximum bound (default 100). |
| `Maximum` | `double` | `100` | `set` | `configuration` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | `set` | `configuration` | Minimum bound (default 0). |
| `Minimum` | `double` | `0` | `set` | `configuration` | Alias for Min matching official Arc's `Minimum` property. |
| `ShowStepButtons` | `bool` | `false` | `set` | `configuration` | Optionally reveals subtle −/+ stepper buttons flanking the readout. |
| `SmallChange` | `double` | `1` | `set` | `configuration` | Alias for Step matching official Arc's `SmallChange` property. |
| `Step` | `double` | `1` | `set` | `configuration` | Value increment of one small tick (default 1). |
| `TickSpacing` | `float` | `10` | `set` | `configuration` | Logical pixels between adjacent small ticks; wider spacing offers finer control. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Unit shown after the rolling readout (e.g. "cm", "kg") and spoken with the value. |
| `Value` | `double?` | `null` | `set` | `configuration` | Controlled numeric value (omit for uncontrolled mode). |
| `ValueChanged` | `Action<double>?` | `null` | `set` | `callback` | Fires for every tick that passes under the center needle during drag, coast, tap, wheel, or keys. |
| `ValueCommitted` | `Action<double>?` | `null` | `set` | `callback` | Fires once the tape settles after a drag or flick, and immediately for a tap, wheel settle, or key. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats the readout, major tick labels, and accessible value text while preserving digit roll. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

Use RulerSlider when users adjust a single measurement across a wide scale where fine local precision and real-world units matter (height, weight, budget, focal length). Use Slider or ElasticSlider when seeing the entire range at once is important, or NumberField when users want to type an exact number.

## Accessibility and interaction

- Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Motion

- Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Performance

- Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Height

A tape of ticks sliding under a fixed accent needle: drag 1:1, flick to coast onto a tick, pull past either end to rubber-band back, tap any tick to glide there, or double-click to reset.

````csharp
new RulerSlider
{
    Label = "Height",
    Unit = "cm",
    Minimum = 120,
    Maximum = 220,
    DefaultValue = 172,
    Class = "max-w-[460px]",
};
````

### Steps, ticks and spacing

SmallChange sets the value of one small tick, MajorEvery controls labelled intervals (even values add a half-height midpoint tick), and wider TickSpacing gives finer drag precision.

````csharp
new RulerSlider
{
    Label = "Body weight",
    Unit = "kg",
    Minimum = 30,
    Maximum = 150,
    SmallChange = 0.5,
    MajorEvery = 10,
    TickSpacing = 14,
    DefaultValue = 72.5,
    Class = "max-w-[460px]",
};
````

### Formatting

ValueFormatter formats the rolling readout, major tick labels, and accessible value text. Digits inside the formatted string still roll smoothly while surrounding symbols like '$' stay put.

````csharp
new RulerSlider
{
    Label = "Monthly budget",
    Minimum = 0,
    Maximum = 5000,
    SmallChange = 50,
    LargeChange = 1000,
    MajorEvery = 5,
    DefaultValue = 1500,
    ValueFormatter = v => $"${v:N0}",
    Class = "max-w-[460px]",
};
````

### Disabled

Disabled renders the ruler at half opacity, blocks drag/wheel/keyboard input, and removes it from the tab order.

````csharp
new RulerSlider
{
    Label = "Saved height",
    Unit = "cm",
    Minimum = 120,
    Maximum = 220,
    DefaultValue = 165,
    Disabled = true,
    Class = "max-w-[460px]",
};
````

## Related

- [Slider](https://awaui.com/arc/components/slider.md): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Elastic slider](https://awaui.com/arc/components/elastic-slider.md): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Lens range](https://awaui.com/arc/components/lens-range.md): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](https://awaui.com/arc/components/range-histogram-slider.md): Binned distribution histogram integrated directly above a dual-thumb range slider.

## Source and validation

- `src/AwA.Arc.Primitives/Sliders/RulerSlider.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
