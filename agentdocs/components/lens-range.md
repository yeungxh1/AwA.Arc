# Lens range

> Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.

## Identity

- Kind: `component`
- Section / category: `Components` / `Sliders`
- Class: `AwA.Arc.LensRange`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/lens-range
- Canonical markdown: https://awaui.com/arc/components/lens-range.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/lens-range (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need dual-thumb dock-magnified tick range slider with fusing bubbles and presets.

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
new LensRange
{
    Label = "Annual salary",
    Minimum = 30_000,
    Maximum = 180_000,
    Step = 2_500,
    RangeStart = start,
    RangeEnd = end,
    MinStepsBetweenThumbs = 2,
    ValueFormatter = v => $"€{v / 1000.0:0.#}k",
    Presets =
    [
        new LensRangePreset(45_000, "Entry"),
        new LensRangePreset(85_000, "Median"),
        new LensRangePreset(135_000, "Top quarter"),
    ],
    OnValueChanged = (s, e) => UpdateStatus(s, e, committed: false),
    OnValueCommitted = (s, e) => UpdateStatus(s, e, committed: true),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional override for in-range ticks and held preset stops (defaults to ControlOn). |
| `DefaultEnd` | `double` | `75` | `set` | `configuration` | Initial upper bound in uncontrolled mode (defaults to 75% of span snapped to step). |
| `DefaultStart` | `double` | `25` | `set` | `configuration` | Initial lower bound in uncontrolled mode (defaults to 25% of span snapped to step). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables pointer dragging, keyboard stepping, and preset activation. |
| `Label` | `string?` | `"Range"` | `set` | `configuration` | Visible label above the scale; set null or empty to collapse the header row. |
| `LargeStep` | `double?` | `null` | `set` | `configuration` | Shift+Arrow / PageUp / PageDown increment; defaults to 1/10 of span snapped to Step. |
| `MagnetRadius` | `double` | `16` | `set` | `configuration` | Horizontal magnetic pull radius in logical px (<= 0 disables pull while keeping clickable labels). |
| `Max` | `double` | `100` | `set` | `configuration` | Highest value on the scale (default 100). |
| `MaxThumbLabel` | `string?` | `null` | `set` | `configuration` | Accessible name override for the upper thumb; defaults to `"{Label}, maximum"`. |
| `Maximum` | `double` | `100` | `set` | `configuration` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | `set` | `configuration` | Lowest value on the scale (default 0). |
| `MinStepsBetweenThumbs` | `int` | `0` | `set` | `configuration` | Minimum enforced separation between thumbs, expressed in Step increments. |
| `MinThumbLabel` | `string?` | `null` | `set` | `configuration` | Accessible name override for the lower thumb; defaults to `"{Label}, minimum"`. |
| `Minimum` | `double` | `0` | `set` | `configuration` | Alias for Min matching official Arc's `Minimum` property. |
| `RangeEnd` | `double?` | `null` | `set` | `configuration` | Controlled upper bound of the selected range (null = uncontrolled). |
| `RangeStart` | `double?` | `null` | `set` | `configuration` | Controlled lower bound of the selected range (null = uncontrolled). |
| `Step` | `double` | `1` | `set` | `configuration` | Step increment values snap to, counted from Minimum. |
| `TickCount` | `int` | `41` | `set` | `configuration` | Optional explicit tick count. When not explicitly assigned, tick count adapts responsively to track width (~7px spacing, matching official Arc). |
| `Presets` | `IReadOnlyList<LensRangePreset>?` | `null` | `set` | `data` | Magnetic single-value stops (value, label) or quick-select range presets (label, start, end). |
| `OnValueChanged` | `Action<double, double>?` | `null` | `set` | `callback` | Raised whenever either bound changes during drag, keyboard input, preset activation, or SetRange. |
| `OnValueCommitted` | `Action<double, double>?` | `null` | `set` | `callback` | Invoked when a drag releases, a key updates a thumb, or a preset is activated. |
| `RangeChanged` | `Action<double, double>?` | `null` | `set` | `callback` | Raised whenever either bound changes (backwards-compatible alias for OnValueChanged). |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats floating bubble readouts and accessible valuetext. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `LensRangePreset` (record)

A named reference stop on a LensRange scale. Use LensRangePreset(double, string) for official Arc single-value magnetic stops (a dragged thumb is magnetically drawn into the stop within MagnetRadius, and clicking its label moves the nearest thumb there), or LensRangePreset(string, double, double) for a quick-select range preset that updates both bounds at once.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Short label displayed beneath the stop or on the preset chip. |
| `Value` | `double` | `` | Exact numeric value of a single-value magnetic stop (or midpoint for range presets). |
| `Start` | `double` | `` | Lower bound for range presets (equals Value for single-value stops). |
| `End` | `double` | `` | Upper bound for range presets (equals Value for single-value stops). |
| `IsRangePreset` | `bool` | `` | True when created via the legacy `(label, start, end)` range preset constructor. |

## Implementation notes

Dual-thumb range input on a fine tick scale that magnifies like a dock under each thumb, with magnetic preset detents and floating value bubbles that trail on springs and fuse into one pill when they meet. All motion and vector rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use LensRange when users choose a numeric band where fine local precision matters around both endpoints. Pair magnetic presets with well-known domain landmarks (Entry, Median, Top quarter) so users can snap effortlessly without losing continuous control.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Dual-thumb range input on a fine tick scale that magnifies like a dock under each thumb, with magnetic preset detents and floating value bubbles that trail on springs and fuse into one pill when they meet.
- All motion and vector rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- All motion and vector rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Annual salary

Dual-thumb range scale with Gaussian dock magnification under each thumb, magnetic reference stops, and live committed/adjusting status readout.

````csharp
new LensRange
{
    Label = "Annual salary",
    Minimum = 30_000,
    Maximum = 180_000,
    Step = 2_500,
    RangeStart = start,
    RangeEnd = end,
    MinStepsBetweenThumbs = 2,
    ValueFormatter = v => $"€{v / 1000.0:0.#}k",
    Presets =
    [
        new LensRangePreset(45_000, "Entry"),
        new LensRangePreset(85_000, "Median"),
        new LensRangePreset(135_000, "Top quarter"),
    ],
    OnValueChanged = (s, e) => UpdateStatus(s, e, committed: false),
    OnValueCommitted = (s, e) => UpdateStatus(s, e, committed: true),
};
````

### Fused bubbles

When the two thumbs approach within 8 px of each other's bubble edges, the floating pills grow a smooth center bridge and fuse into one combined range pill with hysteresis.

````csharp
new LensRange
{
    Label = "Target salary band",
    Minimum = 40_000,
    Maximum = 160_000,
    Step = 2_000,
    RangeStart = 78_000,
    RangeEnd = 86_000,
    ValueFormatter = v => $"€{v / 1000.0:0.#}k",
};
````

### Custom formatting & disabled state

Format values with any lambda (such as hours of the day) alongside magnetic stops, or lock the range with Disabled.

````csharp
new LensRange
{
    Label = "Quiet hours",
    Minimum = 0,
    Maximum = 24,
    Step = 1,
    DefaultStart = 9,
    DefaultEnd = 18,
    ValueFormatter = h => $"{h:00}:00",
    Presets = [new(6, "Dawn"), new(12, "Noon"), new(18, "Dusk")],
};
````

## Related

- [Slider](https://awaui.com/arc/components/slider.md): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Elastic slider](https://awaui.com/arc/components/elastic-slider.md): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Range histogram slider](https://awaui.com/arc/components/range-histogram-slider.md): Binned distribution histogram integrated directly above a dual-thumb range slider.
- [Ruler slider](https://awaui.com/arc/components/ruler-slider.md): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source and validation

- `src/AwA.Arc.Primitives/Sliders/LensRange.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
