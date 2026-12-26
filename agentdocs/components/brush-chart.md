# Brush chart

> Focus + overview time-series chart with draggable range brush window, event annotations and zoom reset.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.BrushChart`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/brush-chart
- Canonical markdown: https://awaui.com/arc/components/brush-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/brush-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need focus + overview time-series chart with draggable range brush window, event annotations and zoom reset.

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
new BrushChart
{
    Title = "Daily active users",
    Unit = "users",
    Series = [new BrushSeries("Daily active users", dailyPoints)],
    Annotations =
    [
        new ChartAnnotation(launchDate, "v2.0 launch", "Redesigned onboarding lifted daily signups by 34%."),
        new ChartAnnotation(mobileDate, "Mobile app", "iOS & Android launch drove sustained weekend traffic."),
    ],
    Presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.Days(90), BrushTimePreset.All()],
    OnRangeChanged = range => UpdateSelection(range),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | `set` | `configuration` | Plays a left-to-right clip reveal on mount when motion is Full (default false). |
| `CurveMode` | `BrushCurveMode` | `Smooth` | `set` | `configuration` | Monotone cubic Bezier curves (never overshoots) or crisp Linear segments. |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `EmptyLabel` | `string` | `"No data yet"` | `set` | `configuration` | Empty state message shown when fewer than 2 points exist (default "No data yet", matching TKCode.Arc). |
| `EnableDensitySmoothing` | `bool` | `true` | `set` | `configuration` | Crossfades a 7-point average and low-to-high band when zoomed far out on dense single-series data. |
| `EnableWheelZoom` | `bool` | `true` | `set` | `configuration` | Enables cursor-anchored mouse-wheel zoom and Shift+Wheel / horizontal scroll panning. |
| `Height` | `float` | `240` | `set` | `configuration` | Focus plot height in logical pixels (default 240, matching official TKCode.Arc). |
| `InitialEndFraction` | `double` | `1` | `set` | `configuration` | Controls the initial end fraction setting. |
| `InitialStartFraction` | `double` | `0` | `set` | `configuration` | Controls the initial start fraction setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart label announced to assistive technology (defaults to Title or "Brush chart"). |
| `MinSpan` | `TimeSpan?` | `Auto (7d / 4%)` | `set` | `configuration` | Smallest allowed window span during handle resize, wheel zoom, or keyboard narrowing. |
| `OverviewHeight` | `float` | `52` | `set` | `configuration` | Overview minimap strip height in logical pixels. |
| `PlotHeight` | `float` | `240` | `set` | `configuration` | Alias for Height matching official TKCode.Arc's `PlotHeight`. |
| `Range` | `ChartTimeRange?` | `null` | `set` | `configuration` | Optional controlled visible time range; updates glide smoothly on a spring. |
| `ShowArea` | `bool` | `true` | `set` | `configuration` | Draws vertical gradient area washes beneath series curves. |
| `ShowFrame` | `bool?` | `null` | `set` | `configuration` | Controls whether the outer panel frame (border + padding + resting shadow) is rendered. Defaults to true so existing framed layouts match seamlessly; set false for frameless embedding. |
| `ShowGrid` | `bool` | `true` | `set` | `configuration` | Draws horizontal nice-tick Y-axis gridlines behind the plot. |
| `ShowLegend` | `bool?` | `null` | `set` | `configuration` | Displays a compact series color legend above the focus plot (defaults to true when multiple series exist). |
| `ShowOverview` | `bool` | `true` | `set` | `configuration` | Shows the interactive overview minimap brush strip below the date axis. |
| `ShowResetButton` | `bool` | `true` | `set` | `configuration` | Displays the Reset zoom button in the chart header (default true). |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit appended to tooltip values and screen-reader announcements. |
| `Width` | `float` | `0` | `set` | `configuration` | Optional fixed width in logical pixels; leave 0 (default) to fill container width responsively. |
| `Annotations` | `IReadOnlyList<ChartAnnotation>?` | `null` | `set` | `data` | Vertical event markers with collision-free inline labels and hover callout cards. |
| `Presets` | `IReadOnlyList<BrushTimePreset>?` | `null` | `set` | `data` | Optional quick time-range buttons (e.g. 14D, 30D, 90D, All) in the header. |
| `Series` | `IReadOnlyList<BrushSeries>` | `[]` | `set` | `data` | One or more timestamped numeric series rendered in both focus and overview canvases. |
| `DateFormatter` | `Func<DateTimeOffset, string>?` | `null` | `set` | `callback` | Optional formatter for tooltip and announcement dates (defaults to "ddd, MMM d, yyyy"). |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | `set` | `callback` | Invoked after active index changes; inspect the delegate signature for the updated value or event payload. |
| `OnRangeChanged` | `Action<ChartTimeRange>?` | `null` | `set` | `callback` | Invoked when the visible window changes via drag, resize, wheel, preset, reset, or keyboard. |
| `TickFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Optional formatter for Y-axis value ticks (defaults to compact numbers like 1.2K). |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Optional formatter for tooltip numeric values. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only active index state exposed by the component. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `CurrentRange` | `ChartTimeRange` | `not extracted` | `get` | `read-only` | Read-only current range state exposed by the component. |
| `IsEmptySeries` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty series state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is zoomed state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible summary sentence matching TKCode.Arc `BuildSummary()`. |
| `VisibleRange` | `ChartTimeRange` | `not extracted` | `get` | `read-only` | Read-only visible range state exposed by the component. |
| `WindowText` | `string` | `not extracted` | `get` | `read-only` | Read-only window text state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BrushCurveMode` (enum)

Curve interpolation mode for BrushChart series.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Smooth` | `` | `0` | Fritsch–Carlson monotone cubic Bezier curves that never overshoot local extrema. |
| `Linear` | `` | `1` | Crisp straight segments between observations. |

### `BrushPoint` (record)

Single timestamped numeric observation for BrushChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `Value` | `double` | `` | Primary value carried by the model. |

### `BrushSeries` (record)

Named time series for BrushChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Points` | `IReadOnlyList<BrushPoint>` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `BrushTimePreset` (record)

Quick time-range preset displayed in the BrushChart header.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Span` | `TimeSpan?` | `` | Structured data supplied by the consuming application. |
| `StartFraction` | `double?` | `` | Structured data supplied by the consuming application. |
| `EndFraction` | `double?` | `` | Structured data supplied by the consuming application. |

### `ChartAnnotation` (record)

An event marked on a time chart (BrushChart).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `Label` | `string` | `` | Accessible chart label announced to assistive technology (defaults to Title or "Brush chart"). |
| `Description` | `string?` | `` | Human-readable descriptive text. |

### `ChartTimeRange` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `Span` | `TimeSpan` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Interactive time-series focus + overview brush chart (1:1 fidelity with TKCode.Arc `BrushChart`): drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts, and navigate by keyboard — all rendered on retained DrawingSurface canvases with pixel-bucket min/max decimation and zero per-frame DOM rebuilds.

Use BrushChart for dense time series spanning weeks, months, or thousands of telemetry points where users need both global context and local detail. Pair with quick Presets for common lookbacks and Annotations to explain step changes or incidents.

## Accessibility and interaction

- Focus + overview time-series chart with draggable range brush window, event annotations and zoom reset.
- Interactive time-series focus + overview brush chart (1:1 fidelity with TKCode.Arc `BrushChart`): drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts, and navigate by keyboard — all rendered on retained DrawingSurface canvases with pixel-bucket min/max decimation and zero per-frame DOM rebuilds.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Interactive time-series focus + overview brush chart (1:1 fidelity with TKCode.Arc `BrushChart`): drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts, and navigate by keyboard — all rendered on retained DrawingSurface canvases with pixel-bucket min/max decimation and zero per-frame DOM rebuilds.

## Performance

- Interactive time-series focus + overview brush chart (1:1 fidelity with TKCode.Arc `BrushChart`): drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts, and navigate by keyboard — all rendered on retained DrawingSurface canvases with pixel-bucket min/max decimation and zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Daily active users with density crossfade

Drag the overview window to pan, drag the raised grip handles to resize, click empty track to recenter, scroll to zoom anchored at the cursor, or pick a quick time-range preset. Zoomed out, a 7-day moving average and its low-to-high band crossfade smoothly over the raw line; zoom in to inspect every daily spike and event marker.

````csharp
new BrushChart
{
    Title = "Daily active users",
    Unit = "users",
    Series = [new BrushSeries("Daily active users", dailyPoints)],
    Annotations =
    [
        new ChartAnnotation(launchDate, "v2.0 launch", "Redesigned onboarding lifted daily signups by 34%."),
        new ChartAnnotation(mobileDate, "Mobile app", "iOS & Android launch drove sustained weekend traffic."),
    ],
    Presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.Days(90), BrushTimePreset.All()],
    OnRangeChanged = range => UpdateSelection(range),
};
````

### Multi-series latency percentiles & curve modes

Compare multiple correlated series with monotone cubic Hermite curves or crisp linear segments, dynamic spring-rescaling Y-axis nice ticks, and multi-row focus tooltips.

````csharp
new BrushChart
{
    Title = "API latency percentiles (ms)",
    Unit = "ms",
    CurveMode = BrushCurveMode.Smooth,
    ShowArea = true,
    InitialStartFraction = 0.25,
    InitialEndFraction = 0.85,
    Series = [new BrushSeries("P99", p99), new BrushSeries("P95", p95), new BrushSeries("P50", p50)],
    Annotations = [new ChartAnnotation(failoverDate, "Failover drill")],
};
````

### 10,000-point telemetry with pixel-bucket decimation

Pixel-bucket min/max decimation caps rendered vertices to at most 2× plot width while preserving every burst and trough — dragging, handle resizing, and wheel zooming stay locked at 60 fps with zero per-frame DOM rebuilds.

````csharp
new BrushChart
{
    Title = "Cluster CPU telemetry (10,000 samples)",
    Unit = "%",
    EnableDensitySmoothing = false,
    Series = [new BrushSeries("CPU %", tenThousandPoints)],
    Annotations = annotations,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/BrushChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
