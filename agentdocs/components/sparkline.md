# Sparkline

> Compact inline vector polyline with translucent area wash and accent end dot.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.Sparkline`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/sparkline
- Canonical markdown: https://awaui.com/arc/components/sparkline.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/sparkline (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need compact inline vector polyline with translucent area wash and accent end dot.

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
new Sparkline
{
    Label = "Revenue",
    Value = "$48.2K",
    Change = "+4.1%",
    Tone = ChartTone.Success,
    Curve = ChartCurve.Smooth,
    Values = revenuePoints,
    PointLabels = dateLabels,
    FormatValue = v => $"${v:0.0}K",
    Width = 0f,
    Height = 52f,
    AnimateOnMount = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `false` | `set` | `configuration` | Plays the 840 ms pen-stroke left-to-right draw-on reveal on mount under Full motion. |
| `Change` | `string?` | `null` | `set` | `configuration` | Optional aside at rest (e.g. "+4.1%") in the tone color; rolls to the point label while scrubbing. |
| `Color` | `Color?` | `null` | `set` | `configuration` | Alias for StrokeColor for ergonomic inline styling. |
| `Curve` | `ChartCurve` | `Smooth` | `set` | `configuration` | Interpolation mode: Smooth (Fritsch–Carlson monotone cubic), Linear, or Step. |
| `Height` | `float` | `36` | `set` | `configuration` | Plot height in logical pixels (official Arc card sparkline uses 52). |
| `IsInteractive` | `bool` | `true` | `set` | `configuration` | Enables pointer and keyboard scrubbing; disable in dense tables to remove tab stop and pointer handling. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional caption label (e.g. "Revenue") shown above the plot on the left. |
| `ReferenceColor` | `Color?` | `null` | `set` | `configuration` | Optional color override for the dashed reference line. |
| `ReferenceLabel` | `string?` | `null` | `set` | `configuration` | Optional compact label shown beside ReferenceValue. |
| `ReferenceValue` | `double?` | `null` | `set` | `configuration` | Optional horizontal dashed reference / target value plotted across the sparkline. |
| `ShowArea` | `bool` | `true` | `set` | `configuration` | Draws a translucent vertical gradient area wash beneath the curve. |
| `ShowBaseline` | `bool` | `true` | `set` | `configuration` | Draws the 1 px hairline baseline along the bottom of the plot. |
| `ShowEndDot` | `bool` | `true` | `set` | `configuration` | Draws a crisp glowing end dot at the latest point (expands into the scrub handle while scrubbing). |
| `ShowMinMax` | `bool` | `false` | `set` | `configuration` | Highlights minimum and maximum extrema points along the curve. |
| `ShowTooltip` | `bool` | `false` | `set` | `configuration` | Shows a compact floating value pill above the scrub handle while scrubbing. |
| `StrokeColor` | `Color?` | `null` | `set` | `configuration` | Optional explicit stroke/accent override color; takes precedence over Tone. |
| `StrokeWidth` | `float` | `2.5` | `set` | `configuration` | Line stroke width in logical pixels. |
| `Tone` | `ChartTone` | `Accent` | `set` | `configuration` | Semantic tone (Accent, Success, Warning, Danger) for the stroke, area wash, dot, and resting change. |
| `Value` | `string?` | `null` | `set` | `configuration` | Optional headline at rest (e.g. "$48.2K"); rolls to the scrubbed point value while scrubbing. |
| `Width` | `float` | `140` | `set` | `configuration` | Fixed width in logical pixels; set to 0 for responsive container width. |
| `YMaximum` | `double?` | `null` | `set` | `configuration` | Optional fixed maximum bound for vertical normalization. |
| `YMinimum` | `double?` | `null` | `set` | `configuration` | Optional fixed minimum bound for vertical normalization. |
| `PointLabels` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional per-point labels (e.g. dates) shown in the aside or tooltip while scrubbing. |
| `Values` | `IReadOnlyList<double>` | `[]` | `set` | `data` | Ordered numeric points plotted along the horizontal axis. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Custom numeric formatter for scrubbed values (defaults to #,##0.###). |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | `set` | `callback` | Invoked when the active scrubbed point index changes (null when released). |
| `OnScrubChanged` | `Action<int?, double?>?` | `null` | `set` | `callback` | Invoked with the active point index and numeric value during scrubbing (both null when released). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only active index state exposed by the component. |
| `ActiveValue` | `double?` | `not extracted` | `get` | `read-only` | Read-only active value state exposed by the component. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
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

### `ChartTone` (enum)

Semantic color tone of a single-series chart such as Sparkline, matching TKCode.Arc's `ChartTone` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` | Theme accent color (default). |
| `Success` | `` | `1` | Positive / healthy semantic tone (Success). |
| `Warning` | `` | `2` | Caution / elevated semantic tone (Warning). |
| `Danger` | `` | `3` | Alert / negative semantic tone (Danger). |

## Implementation notes

Arc's sparkline: a compact inline trend chart for KPI cards, metric blocks, and table rows, reproducing TKCode.Arc's `Sparkline` 1:1 on a retained DrawingSurface with zero per-frame DOM rebuilds and cached VectorPath curves/areas. Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical gradient area wash, crisp baseline and optional dashed reference line, optional min/max highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing on data updates, interactive pointer &amp; keyboard scrubbing with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH tokens, and full ArcMotionLevel compliance.

Place a Sparkline beside its current KPI reading so direction and magnitude read at a glance. Use Label/Value/Change for interactive KPI cards, add ReferenceValue and ShowMinMax for SLA telemetry, and disable IsInteractive in high-density data tables.

## Accessibility and interaction

- Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical gradient area wash, crisp baseline and optional dashed reference line, optional min/max highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing on data updates, interactive pointer &amp; keyboard scrubbing with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH tokens, and full ArcMotionLevel compliance.

## Motion

- Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical gradient area wash, crisp baseline and optional dashed reference line, optional min/max highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing on data updates, interactive pointer &amp; keyboard scrubbing with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH tokens, and full ArcMotionLevel compliance.

## Responsive and platform behavior

- Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical gradient area wash, crisp baseline and optional dashed reference line, optional min/max highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing on data updates, interactive pointer &amp; keyboard scrubbing with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH tokens, and full ArcMotionLevel compliance.

## Performance

- Arc's sparkline: a compact inline trend chart for KPI cards, metric blocks, and table rows, reproducing TKCode.Arc's `Sparkline` 1:1 on a retained DrawingSurface with zero per-frame DOM rebuilds and cached VectorPath curves/areas.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive KPI sparklines

Scrub across any sparkline with pointer or keyboard arrows: the crosshair springs between samples, future points dim, and the headline and aside roll live with zero DOM rebuilds. Switch time windows or simulate live ticks to watch the 161-point shared-grid spring morph.

````csharp
new Sparkline
{
    Label = "Revenue",
    Value = "$48.2K",
    Change = "+4.1%",
    Tone = ChartTone.Success,
    Curve = ChartCurve.Smooth,
    Values = revenuePoints,
    PointLabels = dateLabels,
    FormatValue = v => $"${v:0.0}K",
    Width = 0f,
    Height = 52f,
    AnimateOnMount = true,
};
````

### Reference target, extrema & tooltip pill

Combine a dashed reference threshold with Min/Max highlights and an inline floating scrub tooltip for SLA or latency sparklines without a caption header.

````csharp
new Sparkline
{
    Values = latencyMs,
    PointLabels = hours,
    Tone = ChartTone.Warning,
    ReferenceValue = 180.0,
    ReferenceLabel = "SLA 180 ms",
    ShowMinMax = true,
    ShowTooltip = true,
    FormatValue = v => $"{v:0} ms",
    Width = 0f,
    Height = 56f,
};
````

### Dense table sparklines

Turn off IsInteractive in dense tables and watchlists to drop tab stops and pointer overhead while keeping cached VectorPath curves and zero idle timers.

````csharp
new Sparkline
{
    Values = row.Trend,
    Tone = row.Positive ? ChartTone.Success : ChartTone.Danger,
    Width = 96f,
    Height = 26f,
    ShowArea = false,
    ShowEndDot = false,
    ShowBaseline = false,
    IsInteractive = false,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](https://awaui.com/arc/components/gauge.md): 220-degree radial arc gauge with smooth track and centered value readout.

## Source and validation

- `src/AwA.Arc.Charts/Charts/Sparkline.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
