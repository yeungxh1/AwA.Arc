# Range histogram slider

> Binned distribution histogram integrated directly above a dual-thumb range slider.

## Identity

- Kind: `component`
- Section / category: `Components` / `Sliders`
- Class: `AwA.Arc.RangeHistogramSlider`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/range-histogram-slider
- Canonical markdown: https://awaui.com/arc/components/range-histogram-slider.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/range-histogram-slider (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need binned distribution histogram integrated directly above a dual-thumb range slider.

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
new RangeHistogramSlider
{
    Label = "Price per night",
    Data = prices,
    Minimum = 0,
    Maximum = 600,
    Step = 5,
    LowerValue = 120,
    UpperValue = 340,
    ValueFormatter = v => $"${v:N0}",
    Class = "max-w-[460px]",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowBandDrag` | `bool` | `false` | `set` | `configuration` | Allows dragging the active lit band to pan both thumbs together (Shift+drag always works). |
| `BarGap` | `double` | `2` | `set` | `configuration` | Horizontal gap between adjacent histogram bars in logical pixels (default 2). |
| `Bins` | `int` | `32` | `set` | `configuration` | Number of equal-width histogram bars drawn across the scale. |
| `DefaultLowerValue` | `double?` | `null` | `set` | `configuration` | Initial uncontrolled lower bound. |
| `DefaultUpperValue` | `double?` | `null` | `set` | `configuration` | Initial uncontrolled upper bound. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Renders at 50% opacity, disables input, and removes both thumbs from tab order. |
| `HistogramHeight` | `float` | `76` | `set` | `configuration` | Height of the histogram chart area in logical pixels. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible heading label above the histogram; also names the thumbs unless overridden. |
| `LowerThumbName` | `string?` | `null` | `set` | `configuration` | Accessible name of the lower thumb (defaults to `"{Label}, minimum"`). |
| `LowerValue` | `double?` | `null` | `set` | `configuration` | Lower bound of the selected range (null defaults to the lower end of the scale). |
| `Max` | `double?` | `null` | `set` | `configuration` | Explicit upper domain bound. Derived from Data (ceiled) when null. |
| `Maximum` | `double?` | `null` | `set` | `configuration` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double?` | `null` | `set` | `configuration` | Explicit lower domain bound. Derived from Data (floored, never above 0) when null. |
| `MinStepsBetweenThumbs` | `int` | `1` | `set` | `configuration` | Minimum allowed separation between thumbs, counted in Step increments. |
| `Minimum` | `double?` | `null` | `set` | `configuration` | Alias for Min matching official Arc's `Minimum` property. |
| `ShowMatchCount` | `bool` | `false` | `set` | `configuration` | Shows the live matching observation count next to the header readout. |
| `SnapToBins` | `bool` | `true` | `set` | `configuration` | Settles a released thumb within 9 px of a bar edge onto that bar edge. |
| `Step` | `double` | `1` | `set` | `configuration` | Step grid values rest on and arrow keys advance by. |
| `ThumbDiameter` | `double` | `22` | `set` | `configuration` | Diameter of the circular thumbs in logical pixels (default 22). |
| `TrackThickness` | `double` | `4` | `set` | `configuration` | Thickness of the slider track in logical pixels (default 4). |
| `UpperThumbName` | `string?` | `null` | `set` | `configuration` | Accessible name of the upper thumb (defaults to `"{Label}, maximum"`). |
| `UpperValue` | `double?` | `null` | `set` | `configuration` | Upper bound of the selected range (null defaults to the upper end of the scale). |
| `Data` | `IReadOnlyList<double>` | `[]` | `set` | `data` | Raw numeric observations counted into histogram bars; assign a new list to redraw. |
| `RangeChanged` | `Action<double, double>?` | `null` | `set` | `callback` | Raised on every change during drag, keyboard input, or programmatic update. |
| `ValueCommitted` | `Action<double, double>?` | `null` | `set` | `callback` | Raised once when a drag releases or a key commits a range change. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats header readouts and spoken accessible value text. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Dual-thumb range slider integrated directly beneath a binned distribution histogram: bars inside the active range light up with exact sub-pixel clipping at each thumb on the same frame, thumbs track the pointer 1:1, never cross, rubber-band up to 10 px past limits, lift to 1.18x while held with a rising 1 px hairline guide through the chart, project release velocity up to one bar, and settle onto nearby bar edges when SnapToBins is enabled — all rendered via DrawingSurface and InvalidatePaint with zero per-frame DOM rebuilds.

Use RangeHistogramSlider when picking a lower and upper filter over real data so users see where observations cluster before narrowing the range (listing prices, response latencies, team sizes). For a range without backing data, use Slider; for a single precision measurement, use RulerSlider.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Dual-thumb range slider integrated directly beneath a binned distribution histogram: bars inside the active range light up with exact sub-pixel clipping at each thumb on the same frame, thumbs track the pointer 1:1, never cross, rubber-band up to 10 px past limits, lift to 1.18x while held with a rising 1 px hairline guide through the chart, project release velocity up to one bar, and settle onto nearby bar edges when SnapToBins is enabled — all rendered via DrawingSurface and InvalidatePaint with zero per-frame DOM rebuilds.

## Performance

- Dual-thumb range slider integrated directly beneath a binned distribution histogram: bars inside the active range light up with exact sub-pixel clipping at each thumb on the same frame, thumbs track the pointer 1:1, never cross, rubber-band up to 10 px past limits, lift to 1.18x while held with a rising 1 px hairline guide through the chart, project release velocity up to one bar, and settle onto nearby bar edges when SnapToBins is enabled — all rendered via DrawingSurface and InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Price per night

Two thumbs over a live histogram of 320 listings clustered around $140 and $380. Bars inside the range light up and cut cleanly at each thumb; releasing within 9 px of a bar edge settles onto that edge.

````csharp
new RangeHistogramSlider
{
    Label = "Price per night",
    Data = prices,
    Minimum = 0,
    Maximum = 600,
    Step = 5,
    LowerValue = 120,
    UpperValue = 340,
    ValueFormatter = v => $"${v:N0}",
    Class = "max-w-[460px]",
};
````

### Bar edges and thumb separation

Turn SnapToBins off when any value on the Step grid is equally valid, and raise MinStepsBetweenThumbs to enforce a minimum window across long-tail distributions.

````csharp
new RangeHistogramSlider
{
    Label = "Response time",
    Data = responseTimes,
    Bins = 48,
    SnapToBins = false,
    MinStepsBetweenThumbs = 20,
    LowerThumbName = "Fastest response",
    UpperThumbName = "Slowest response",
    ValueFormatter = v => $"{v:N0} ms",
    Class = "max-w-[460px]",
};
````

### Band dragging & live match count

Enable AllowBandDrag to pan the entire selected window across the histogram (or hold Shift while dragging the lit band at any time) alongside an inline observation count.

````csharp
new RangeHistogramSlider
{
    Label = "Price window",
    Data = prices,
    Minimum = 0,
    Maximum = 600,
    Step = 5,
    DefaultLowerValue = 100,
    DefaultUpperValue = 260,
    AllowBandDrag = true,
    ShowMatchCount = true,
    ValueFormatter = v => $"${v:N0}",
    Class = "max-w-[460px]",
};
````

### Disabled

Disabled keeps the bars and active range legible at half opacity while blocking drag/keyboard interaction and removing both thumbs from the tab order.

````csharp
new RangeHistogramSlider
{
    Label = "Team size",
    Data = teamSizes,
    Bins = 12,
    LowerValue = 10,
    UpperValue = 40,
    Disabled = true,
    Class = "max-w-[460px]",
};
````

## Related

- [Slider](https://awaui.com/arc/components/slider.md): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Elastic slider](https://awaui.com/arc/components/elastic-slider.md): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Lens range](https://awaui.com/arc/components/lens-range.md): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Ruler slider](https://awaui.com/arc/components/ruler-slider.md): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source and validation

- `src/AwA.Arc.Primitives/Sliders/RangeHistogramSlider.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
