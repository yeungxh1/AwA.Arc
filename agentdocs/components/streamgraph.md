# Streamgraph

> Flowing stacked streamgraph supporting Wiggle, Silhouette and Zero baselines with interactive legend.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.Streamgraph`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/streamgraph
- Canonical markdown: https://awaui.com/arc/components/streamgraph.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/streamgraph (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need flowing stacked streamgraph supporting Wiggle, Silhouette and Zero baselines with interactive legend.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new Streamgraph
{
    Label = "Support tickets by topic",
    Unit = "tickets",
    CategoryLabel = "Week",
    Offset = StreamOffset.Wiggle,
    ShowDirectLabels = true,
    Labels = weekLabels,
    Series =
    [
        new StreamSeries("billing", "Billing", billing),
        new StreamSeries("login", "Login", login),
        new StreamSeries("performance", "Performance", performance),
        new StreamSeries("integrations", "Integrations", integrations),
        new StreamSeries("mobile", "Mobile", mobile),
    ],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | `set` | `configuration` | When true, swells the stream out of a center hairline on mount (0.9 s spring). |
| `CategoryLabel` | `string?` | `null` | `set` | `configuration` | Optional category axis name (e.g. "Week"). |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle displayed under Title. |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Message shown when the chart has no data (default "No data"). |
| `Height` | `float` | `260` | `set` | `configuration` | Height of the stream plot area in logical pixels (default 260, matching official Arc). |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name announced to assistive technology. |
| `Offset` | `StreamOffset` | `Wiggle` | `set` | `configuration` | Stacking baseline solver: Wiggle (Byron & Wattenberg, leveled), Silhouette (centered), or Zero (flat bottom). |
| `PlotHeight` | `float` | `260` | `set` | `configuration` | Alias for Height matching official Arc's `PlotHeight`. |
| `ShowDirectLabels` | `bool` | `true` | `set` | `configuration` | Draws each layer's name with a surface halo at its thickest stretch when >= 19 px thick. |
| `ShowFrame` | `bool?` | `null` | `set` | `configuration` | Controls whether the outer panel frame (border + padding + resting shadow) is rendered. Defaults to null: wraps automatically when Title or Description is set, otherwise renders frameless on `bg-surface` like official Arc. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Displays interactive square-swatch layer toggles above the plot with hover preview and click hide/show. |
| `ShowXAxis` | `bool` | `true` | `set` | `configuration` | Shows non-overlapping category labels beneath the plot (26 px row, newest label always visible). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional heading displayed above the legend and plot. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit appended in the floating tooltip and screen-reader announcements (e.g. "tickets"). |
| `Width` | `float` | `0 (auto)` | `set` | `configuration` | Optional fixed plot width in logical pixels; 0 fills the container width responsively. |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional controlled hidden layer keys; hidden layers thin smoothly to zero while neighbors close over them. |
| `Labels` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Category / time axis labels aligned with each index in Series. |
| `Series` | `IReadOnlyList<StreamSeries>` | `[]` | `set` | `data` | Layered numeric series (Key, Name, Values, optional Color) stacked along the horizontal axis. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom value formatter for tooltip rows and announcements. |
| `OnActiveIndexChanged` | `Action<int?, string>?` | `null` | `set` | `callback` | Invoked when the scrubbed time index or isolated layer key changes. |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked when legend toggles change the set of hidden series keys. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only active index state exposed by the component. |
| `ActiveSeriesKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only active series key state exposed by the component. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `StreamOffset` (enum)

How a Streamgraph stacks its layers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Wiggle` | `` | `0` | Minimizes layer slopes for a flowing stream (Byron &amp; Wattenberg), leveled so it never tilts. |
| `Silhouette` | `` | `1` | Centers the stack symmetrically around the horizontal midpoint. |
| `Zero` | `` | `2` | Stacks upwards from a flat zero baseline in declaration order. |

### `StreamSeries` (record)

One named numeric layer in a Streamgraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Values` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Arc's flowing streamgraph: layers stacked inside-out on a Byron &amp; Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use Streamgraph when showing how parts of a total evolve over time — such as support tickets by topic, traffic by acquisition channel, or MRR by plan tier. Keep 3 to 8 non-negative series, keep series Keys stable across range changes so layers morph seamlessly, and pair with a clear Unit.

## Accessibility and interaction

- Arc's flowing streamgraph: layers stacked inside-out on a Byron &amp; Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Motion

- Arc's flowing streamgraph: layers stacked inside-out on a Byron &amp; Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep 3 to 8 non-negative series, keep series Keys stable across range changes so layers morph seamlessly, and pair with a clear Unit.

## Responsive and platform behavior

- Arc's flowing streamgraph: layers stacked inside-out on a Byron &amp; Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Performance

- Arc's flowing streamgraph: layers stacked inside-out on a Byron &amp; Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Support tickets by topic

Layered streams on a Byron & Wattenberg wiggle baseline that spring-morph smoothly between 12, 26, and 52 weeks on a shared 161-point monotone cubic grid. Hover or use arrow keys to isolate a layer and read every topic week by week.

````csharp
new Streamgraph
{
    Label = "Support tickets by topic",
    Unit = "tickets",
    CategoryLabel = "Week",
    Offset = StreamOffset.Wiggle,
    ShowDirectLabels = true,
    Labels = weekLabels,
    Series =
    [
        new StreamSeries("billing", "Billing", billing),
        new StreamSeries("login", "Login", login),
        new StreamSeries("performance", "Performance", performance),
        new StreamSeries("integrations", "Integrations", integrations),
        new StreamSeries("mobile", "Mobile", mobile),
    ],
};
````

### Baseline stacking modes

Compare Byron & Wattenberg Wiggle (minimum slope variance, leveled), Silhouette (centered symmetry around the midpoint), and Zero (flat bottom stacked area in declaration order).

````csharp
new Streamgraph
{
    Label = "Revenue mix ($K)",
    Unit = "k",
    Offset = StreamOffset.Silhouette,
    Labels = months,
    Series = revenueSeries,
};
````

### Direct labels, custom formatting & reveal swell

Inline labels sit on each layer's thickest stretch with a crisp surface halo whenever room permits. Replay the 0.9 s hairline-center swell animation or format values with a custom lambda.

````csharp
new Streamgraph
{
    Title = "SaaS MRR by plan tier",
    Description = "Hover to spotlight a tier · click legend pills to hide layers",
    Offset = StreamOffset.Wiggle,
    ShowDirectLabels = true,
    FormatValue = v => $"${v:0}k",
    Labels = months,
    Series = revenueSeries,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/Streamgraph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
