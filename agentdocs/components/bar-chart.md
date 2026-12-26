# Bar chart

> Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.BarChart`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/bar-chart
- Canonical markdown: https://awaui.com/arc/components/bar-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/bar-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for comparing discrete categories or periods.

### Do not use this when
- Use line-chart for continuous trend shape, split-bar for proportional composition, and data-grid when exact values matter more than visual comparison.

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
new BarChart
{
    Label = "Active minutes",
    Period = "Sep 15–Sep 21, 2026",
    Unit = "min",
    ShowHeadline = true,
    ShowAverage = true,
    ShowGrid = true,
    ShowLabels = true,
    Data = weekData,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `true` | `set` | `configuration` | Plays staggered left-to-right spring bar growth under Full motion. |
| `AverageLabel` | `string` | `"Daily average"` | `set` | `configuration` | Headline label at rest above the average (default "Daily average", matching TKCode.Arc). |
| `CategoryLabel` | `string` | `"Day"` | `set` | `configuration` | Category axis noun used in summaries and data tables (default "Day", matching TKCode.Arc). |
| `ColorByCategory` | `bool` | `false` | `set` | `configuration` | Cycles `Series1–4` across categories in single-series mode instead of using unified Accent (default false). |
| `CornerRadius` | `float` | `4` | `set` | `configuration` | Corner radius on the leading bar end in logical pixels (default 4, matching TKCode.Arc). |
| `DashedGrid` | `bool` | `false` | `set` | `configuration` | Draws gridlines with a crisp 3px dash pattern instead of hairline solid strokes (default false). |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle displayed under Title. |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Message shown when the chart has no data or all series are hidden (default "No data"). |
| `Height` | `float` | `220` | `set` | `configuration` | Plot surface height in logical pixels (default 220). |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name (e.g. "Active minutes"). |
| `MaxBarWidth` | `float` | `28` | `set` | `configuration` | Maximum bar thickness in logical pixels (default 28, matching `BarChartToken.MaxBarWidth`). |
| `Mode` | `BarChartMode` | `Grouped` | `set` | `configuration` | Multi-series bar layout: Grouped (side-by-side) or Stacked (cumulative). |
| `Orientation` | `BarChartOrientation` | `Vertical` | `set` | `configuration` | Chart orientation: Vertical columns or Horizontal bars. |
| `Period` | `string?` | `null` | `set` | `configuration` | Time range label shown under the TKCode.Arc headline (e.g. "Sep 15–21, 2026"). |
| `PlotHeight` | `float` | `220` | `set` | `configuration` | Alias for Height matching official `TKCode.Arc.BarChart.PlotHeight`. |
| `ShowAverage` | `bool?` | `auto` | `set` | `configuration` | Draws dashed average reference line and "Avg ..." gutter label. |
| `ShowFrame` | `bool?` | `null` | `set` | `configuration` | Controls whether the outer panel frame (border, surface, shadow) wraps the chart (default true). |
| `ShowGrid` | `bool` | `true` | `set` | `configuration` | Draws subtle gridlines behind the bars (default true). |
| `ShowHeadline` | `bool?` | `null` | `set` | `configuration` | Shows the TKCode.Arc headline readout (average at rest, scrubbed bar while exploring). Defaults to null: auto-shown when Period is non-empty. |
| `ShowLabels` | `bool` | `true` | `set` | `configuration` | Shows category axis labels (default true). Backward-compatible alias for ShowXAxis. |
| `ShowLegend` | `bool?` | `auto` | `set` | `configuration` | Shows interactive series toggle pills in multi-series mode. |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the spring-gliding floating hover tooltip (default true). |
| `ShowValueLabels` | `bool` | `false` | `set` | `configuration` | Draws formatted numeric labels above vertical bars or beside horizontal bars. |
| `ShowXAxis` | `bool` | `true` | `set` | `configuration` | Shows category axis labels (alias for ShowLabels). |
| `ShowYAxis` | `bool` | `true` | `set` | `configuration` | Shows nice-number 1–2–5 value axis ticks. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional heading displayed above the chart. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Measurement unit appended in the headline, tooltip, and announcements (e.g. "min", "ms"). |
| `ValueLabel` | `string` | `"Total"` | `set` | `configuration` | Headline label while a bar is scrubbed (default "Total", matching TKCode.Arc). |
| `Width` | `float` | `0` | `set` | `configuration` | Optional fixed plot width in logical pixels. Leave 0 (default) to fill container width responsively. |
| `YMaximum` | `double?` | `null` | `set` | `configuration` | Fixes the top of the value axis; when null, picks the next nice `1–2–5` tick above the data. |
| `Data` | `IReadOnlyList<ChartDatum>` | `[]` | `set` | `data` | Single-series labeled numeric data (convenience mode). |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional controlled list of hidden series keys in multi-series mode. |
| `Keys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional stable category keys for range-morphing across period changes. |
| `Labels` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Category labels aligned with Series indices. |
| `Series` | `IReadOnlyList<BarSeries>?` | `null` | `set` | `data` | Multi-series dataset (Key, Name, Values, optional Color). |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom numeric formatter for values, headlines, and tooltips. |
| `OnActiveChanged` | `Action<int?, string>?` | `null` | `set` | `callback` | Invoked when pointer hover or keyboard navigation changes active bar. |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked when legend clicks change the set of hidden series keys. |
| `TickFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom formatter for value-axis ticks (defaults to FormatValue). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only active index state exposed by the component. |
| `ActiveSeriesKey` | `string?` | `not extracted` | `get` | `read-only` | Currently active/previewed series key in multi-series mode, or null. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `Average` | `double` | `not extracted` | `get` | `read-only` | Read-only average state exposed by the component. |
| `DataTableText` | `string` | `not extracted` | `get` | `read-only` | Read-only data table text state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Read-only summary state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BarChartMode` (enum)

Multi-series layout mode for BarChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Grouped` | `` | `0` | Places series bars side-by-side within each category slot. |
| `Stacked` | `` | `1` | Stacks series bars cumulatively along the value axis. |

### `BarChartOrientation` (enum)

Bar orientation for BarChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Vertical` | `` | `0` | Categories run horizontally; bars grow vertically from the bottom baseline. |
| `Horizontal` | `` | `1` | Categories run vertically; bars grow horizontally from the left baseline. |

### `BarSeries` (record)

One named numeric series in a multi-series BarChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Values` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `ChartDatum` (record)

Single labeled numeric datum for BarChart and DonutChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Accessible chart name (e.g. "Active minutes"). |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

High-craft interactive bar chart (1:1 fidelity port of official `TKCode.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance &amp; data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight &amp; floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

Use BarChart to compare discrete quantities across categories or time periods. Use single-series mode with ShowHeadline and ShowAverage for daily/weekly metric tracking, multi-series Grouped or Stacked for tier breakdowns, and Horizontal orientation when category labels are long.

## Accessibility and interaction

- High-craft interactive bar chart (1:1 fidelity port of official `TKCode.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance &amp; data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight &amp; floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- High-craft interactive bar chart (1:1 fidelity port of official `TKCode.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance &amp; data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight &amp; floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- High-craft interactive bar chart (1:1 fidelity port of official `TKCode.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance &amp; data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight &amp; floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- High-craft interactive bar chart (1:1 fidelity port of official `TKCode.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance &amp; data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight &amp; floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Active minutes & range zoom

Official Arc single-series bar chart: staggered spring entrance, live headline reading the daily average at rest and the scrubbed bar while exploring, dashed average reference line with automatic tick avoidance, and 1–2–5 nice value ticks. Switch between 7, 14, and 30 days or use arrow keys to scrub.

````csharp
new BarChart
{
    Label = "Active minutes",
    Period = "Sep 15–Sep 21, 2026",
    Unit = "min",
    ShowHeadline = true,
    ShowAverage = true,
    ShowGrid = true,
    ShowLabels = true,
    Data = weekData,
};
````

### Multi-series grouped & stacked

Compare multiple series side-by-side or stacked cumulatively. Hover legend pills to spotlight a series, or click pills to collapse and rescale the axis smoothly on springs.

````csharp
new BarChart
{
    Title = "Monthly revenue by tier ($K)",
    Unit = "k",
    Mode = BarChartMode.Grouped,
    Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"],
    Series =
    [
        new BarSeries("enterprise", "Enterprise", [68, 74, 82, 91, 98, 112]),
        new BarSeries("growth", "Growth", [44, 52, 56, 61, 67, 74]),
        new BarSeries("self-serve", "Self-serve", [28, 31, 34, 38, 41, 46]),
    ],
};
````

### Horizontal bar chart

Flip to horizontal orientation for ranked category comparisons where longer labels read naturally along the left gutter, paired with right-end value labels and a vertical average reference line.

````csharp
new BarChart
{
    Title = "P95 API latency by endpoint",
    Unit = "ms",
    Orientation = BarChartOrientation.Horizontal,
    ShowValueLabels = true,
    ShowAverage = true,
    DashedGrid = true,
    Data = latencyData,
};
````

### Compact single-series card

Drop-in backward-compatible ChartDatum API with optional per-category Series1–4 palette cycling and gridless compact styling.

````csharp
new BarChart
{
    Data = [new("Q1", 120), new("Q2", 185), new("Q3", 162), new("Q4", 240)],
    Width = 360f,
    Height = 160f,
    ShowGrid = false,
    ColorByCategory = true,
    ShowValueLabels = true,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](https://awaui.com/arc/components/gauge.md): 220-degree radial arc gauge with smooth track and centered value readout.

## Source and validation

- `src/AwA.Arc.Charts/Charts/BarChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
