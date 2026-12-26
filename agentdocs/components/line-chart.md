# Line chart

> Multi-series polyline and area chart with interactive legend toggles and hover readout.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.LineChart`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/line-chart
- Canonical markdown: https://awaui.com/arc/components/line-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/line-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for one or more continuous series over ordered x values, especially trends over time.

### Do not use this when
- Use bar-chart for discrete categorical comparison, sparkline for compact inline trends, realtime-stream for live rolling telemetry, and brush-chart when range selection is central.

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
new LineChart
{
    Label = "Signups",
    Unit = "users",
    Curve = ChartCurve.Smooth,
    Labels = dateLabels,
    Series =
    [
        new LineSeries("This period", current) { Key = "current" },
        new LineSeries("Previous", previous) { Key = "previous", IsDashed = true },
    ],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `true` | `set` | `configuration` | Plays the 840 ms pen-stroke left-to-right reveal on mount under Full motion. |
| `CategoryLabel` | `string` | `"Date"` | `set` | `configuration` | Optional category axis name (default "Date"). |
| `Curve` | `ChartCurve` | `Smooth` | `set` | `configuration` | Interpolation mode: Smooth (Fritsch–Carlson monotone cubic), Linear, or Step. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle displayed under Title. |
| `EmptyLabel` | `string` | `"No data for this range"` | `set` | `configuration` | Message shown when the chart has no data (default "No data for this range"). |
| `Height` | `float` | `220` | `set` | `configuration` | Plot height in logical pixels (default 220, matching official Arc). |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Dims and breathes current lines (or renders a breathing skeleton when empty) while data loads. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name (defaults to Title or "Line chart"). |
| `PlotHeight` | `float` | `220` | `set` | `configuration` | Alias for Height matching official Arc's `PlotHeight`. |
| `ShowArea` | `bool` | `true` | `set` | `configuration` | Fills a vertical gradient area wash beneath solid series (dashed comparison series omit area by default). |
| `ShowDots` | `bool` | `false` | `set` | `configuration` | Draws subtle resting dots on data vertices in addition to glowing crosshair hover dots. |
| `ShowFrame` | `bool?` | `null` | `set` | `configuration` | Controls whether the outer panel frame (border + padding + resting shadow) is rendered. Defaults to null: wraps automatically when Title or Description is set, otherwise renders clean and frameless on `bg-surface` like official Arc. |
| `ShowGrid` | `bool` | `true` | `set` | `configuration` | Draws pixel-snapped horizontal gridlines aligned with nice value ticks. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Displays interactive series toggle pills above the plot with hover spotlighting and click hide/show. |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the spring-gliding floating multi-series tooltip card on hover or focus (default true). |
| `ShowXAxis` | `bool` | `true` | `set` | `configuration` | Shows right-anchored non-overlapping category labels beneath the plot (26 px row). |
| `ShowYAxis` | `bool` | `true` | `set` | `configuration` | Shows compact numeric tick labels in the right-hand 48 px gutter. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional heading displayed above the legend and plot. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit appended in tooltip rows and announcements (e.g. "users", "ms"). |
| `Width` | `float` | `0 (auto)` | `set` | `configuration` | Optional fixed width in logical pixels; 0 fills container width responsively. |
| `YMaximum` | `double?` | `null` | `set` | `configuration` | Fixes the top of the Y value axis (default: next nice tick above data). |
| `YMinimum` | `double?` | `null` | `set` | `configuration` | Fixes the bottom of the Y value axis (default: zero, or data minimum when negative). |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional controlled list of hidden series keys; hidden series flatten smoothly to the baseline. |
| `Labels` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Category or date labels aligned with each point index. |
| `Series` | `IReadOnlyList<LineSeries>` | `[]` | `set` | `data` | Named numeric series (Name, Values, optional Color, Key, IsDashed, HasArea). |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Custom formatter for floating tooltip values and screen-reader announcements. |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | `set` | `callback` | Invoked when pointer or keyboard scrubbing changes the active index (null on release). |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked when legend toggles update the set of hidden series keys. |
| `TickFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Custom formatter for value-axis tick labels (defaults to compact 1.2K / 3.4M notation). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only active index state exposed by the component. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `HighlightedSeriesKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only highlighted series key state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ChartCurve` (enum)

How a LineChart connects data points.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Smooth` | `` | `0` | Smooth Fritsch–Carlson monotone cubic curve that never overshoots data extrema (Arc default). |
| `Linear` | `` | `1` | Crisp straight polyline segments connecting consecutive points. |
| `Step` | `` | `2` | Horizontal-then-vertical step curve holding each value until the next index. |

### `LineSeries` (record)

Single named numeric series for LineChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Values` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Key` | `string?` | `` | Stable identity across range and data updates (defaults to Name). |
| `IsDashed` | `bool` | `` | Draws the series with Arc's dashed comparison style (4 5 dash, 1.75 px stroke) and omits the default area wash. |
| `HasArea` | `bool?` | `` | Overrides whether a vertical gradient area wash renders under this series; null follows ShowArea. |

## Implementation notes

Arc's multi-series line &amp; area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis &amp; right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling &amp; hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

Use LineChart to show how 1 to 4 continuous measures evolve over time. Pair the primary metric with a dashed previous-period comparison series, keep series Keys stable across range switches so lines spring-morph seamlessly, and choose Step curves for discrete SLA targets or configuration changes.

## Accessibility and interaction

- Arc's multi-series line &amp; area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis &amp; right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling &amp; hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- Arc's multi-series line &amp; area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis &amp; right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling &amp; hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.
- Pair the primary metric with a dashed previous-period comparison series, keep series Keys stable across range switches so lines spring-morph seamlessly, and choose Step curves for discrete SLA targets or configuration changes.

## Responsive and platform behavior

- Multi-series polyline and area chart with interactive legend toggles and hover readout.
- Arc's multi-series line &amp; area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis &amp; right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling &amp; hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- Arc's multi-series line &amp; area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis &amp; right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling &amp; hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Signups over time

Multi-series monotone-cubic curves with a vertical gradient area wash, springing nice-tick Y axis, and 241-point shared-grid spring morphing across 7, 30, and 90-day windows. Hover or use keyboard arrows to scrub with glowing focus-ring dots and a spring-gliding tooltip card.

````csharp
new LineChart
{
    Label = "Signups",
    Unit = "users",
    Curve = ChartCurve.Smooth,
    Labels = dateLabels,
    Series =
    [
        new LineSeries("This period", current) { Key = "current" },
        new LineSeries("Previous", previous) { Key = "previous", IsDashed = true },
    ],
};
````

### Multi-series comparison & legend spotlight

Hover or focus any legend pill to spotlight its trajectory while dimming peers with zero DOM rebuilds. Click any pill to smoothly flatten that series into the baseline while the value axis rescales.

````csharp
new LineChart
{
    Title = "Monthly active traffic",
    Description = "Hover legend pills to spotlight · click to toggle visibility",
    Unit = "k visits",
    Labels = months,
    Series =
    [
        new LineSeries("Desktop", desktop) { Key = "desktop" },
        new LineSeries("Mobile", mobile) { Key = "mobile" },
        new LineSeries("API", api) { Key = "api", HasArea = false },
    ],
};
````

### Curve modes & fixed domain

Switch between Fritsch–Carlson monotone Smooth curves (zero overshoot), crisp Linear polylines, and horizontal-then-vertical Step trajectories with explicit YMinimum/YMaximum bounds and resting vertex dots.

````csharp
new LineChart
{
    Label = "Service availability",
    Curve = ChartCurve.Step,
    YMinimum = 98.5,
    YMaximum = 100.0,
    ShowDots = true,
    TickFormatter = v => $"{v:0.0}%",
    FormatValue = v => $"{v:0.00}%",
    Labels = releaseLabels,
    Series = slaSeries,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](https://awaui.com/arc/components/gauge.md): 220-degree radial arc gauge with smooth track and centered value readout.

## Source and validation

- `src/AwA.Arc.Charts/Charts/LineChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
