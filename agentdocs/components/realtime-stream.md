# Realtime stream

> Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.RealtimeStream`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/realtime-stream
- Canonical markdown: https://awaui.com/arc/components/realtime-stream.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/realtime-stream (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.AdvancedCharts;

var points = new ObservableCollection<RealtimeStreamPoint>();
new RealtimeStream
{
    Label = "Larkspur checkout API, p95 latency",
    Unit = " ms",
    WindowDuration = TimeSpan.FromSeconds(30),
    Interval = TimeSpan.FromSeconds(1),
    Points = points,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | `set` | `configuration` | Legacy auto-start flag (default true). Setting false starts paused. |
| `Capacity` | `int` | `36` | `set` | `configuration` | Legacy initial sample count for built-in simulation. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle shown below Title. |
| `EmptyLabel` | `string` | `"Waiting for data"` | `set` | `configuration` | Message shown before the first reading. |
| `Frameless` | `bool` | `false` | `set` | `configuration` | Removes the outer card frame/padding for seamless embedding inside custom layouts (default false). |
| `Gutter` | `double` | `44` | `set` | `configuration` | Controls the gutter setting. |
| `Height` | `float?` | `null` | `set` | `configuration` | Legacy plot height in logical pixels; overrides PlotHeight when explicitly set (&gt; 0). |
| `Interval` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | The usual time between readings (default 1 second). The view trails the newest reading by this. |
| `IntervalMs` | `int?` | `null` | `set` | `configuration` | Legacy interval in milliseconds; overrides Interval when explicitly set (&gt; 0). |
| `IsPauseOnHover` | `bool` | `true` | `set` | `configuration` | Holds the view still while the pointer is over the plot (default true). |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Holds the view still; readings that arrive meanwhile are kept (controllable two-way with IsPausedChanged). |
| `Label` | `string?` | `null` | `set` | `configuration` | What is measured, such as "Checkout latency"; shown above the value and names the chart for assistive technology. |
| `LineThickness` | `double` | `2` | `set` | `configuration` | Controls the line thickness setting. |
| `LiveLabel` | `string` | `"Live"` | `set` | `configuration` | Text of the status button while the view follows the feed. |
| `MarkerRadius` | `double` | `6` | `set` | `configuration` | Controls the marker radius setting. |
| `Maximum` | `double?` | `null` | `set` | `configuration` | Fixed upper end of the value axis (null: follow the data in view). |
| `Minimum` | `double?` | `null` | `set` | `configuration` | Fixed lower end of the value axis (null: follow the data in view). |
| `NarrowGutter` | `double` | `32` | `set` | `configuration` | Controls the narrow gutter setting. |
| `PauseOnHover` | `bool` | `true` | `set` | `configuration` | Legacy alias for IsPauseOnHover. |
| `PausedLabel` | `string` | `"Paused"` | `set` | `configuration` | Text of the status button while the view holds still. |
| `PlotHeight` | `double` | `200` | `set` | `configuration` | Height of the plot area in logical pixels excluding the 26px time axis. |
| `ShowStats` | `bool` | `true` | `set` | `configuration` | Shows the compact live Current / Average / Peak tabular readout strip beneath the plot (default true). |
| `SmoothCurve` | `bool` | `true` | `set` | `configuration` | Draws a Fritsch-Carlson monotone cubic spline (zero spike overshoot) or crisp straight polyline with min-max decimation. |
| `StrokeColor` | `Color?` | `null` | `set` | `configuration` | Optional explicit primary line color (defaults to `tokens.Series1`). |
| `Threshold` | `double?` | `null` | `set` | `configuration` | Optional horizontal alert threshold line; breaches tint the leading head dot in danger hue. |
| `ThresholdBandMax` | `double?` | `null` | `set` | `configuration` | Optional upper bound of a translucent target/healthy reference band. |
| `ThresholdBandMin` | `double?` | `null` | `set` | `configuration` | Optional lower bound of a translucent target/healthy reference band. |
| `ThresholdLabel` | `string?` | `null` | `set` | `configuration` | Optional pill label shown next to Threshold (e.g. "SLA 250 ms"). |
| `TimeAxisHeight` | `double` | `26` | `set` | `configuration` | Controls the time axis height setting. |
| `TimeLabelGap` | `double` | `28` | `set` | `configuration` | Controls the time label gap setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Legacy title alias (used when Label is not set). |
| `Unit` | `string` | `""` | `set` | `configuration` | Unit after each value, such as " ms" or "%". |
| `UseBuiltInFeed` | `bool?` | `null` | `set` | `configuration` | Controls the built-in simulated telemetry generator. Null (default) auto-enables simulation only when Points is null and no readings have been pushed via Append(DateTimeOffset, double, string?). Set to `false` to start empty ("Waiting for data") until readings arrive. |
| `WindowDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How much time the plot shows (default 30 seconds). |
| `WindowMs` | `int?` | `null` | `set` | `configuration` | Legacy window duration in milliseconds; overrides WindowDuration when explicitly set (&gt; 0). |
| `ExtraSeries` | `IReadOnlyList<RealtimeStreamSeries>?` | `null` | `set` | `data` | Optional secondary streams plotted behind the primary series and included in hover/keyboard tooltips. |
| `InitialSamples` | `IReadOnlyList<double>?` | `null` | `set` | `data` | Legacy initial sample list for built-in simulation. |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `null` | `set` | `data` | Readings in ascending time. Watches INotifyCollectionChanged (e.g. ObservableCollection) and appends new items without reloading. |
| `Clock` | `Func<long>?` | `null` | `set` | `callback` | Optional deterministic clock override (in ticks) for unit tests. |
| `IsPausedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback invoked when IsPaused changes via the status button or keyboard. |
| `OnPausedChanged` | `Action<RealtimeStreamPausedChangedEventArgs>?` | `null` | `set` | `callback` | Optional delegate alias for PausedChanged for declarative object-initializer usage. |
| `SampleGenerator` | `Func<int, double>?` | `null` | `set` | `callback` | Legacy custom sample generator for built-in simulation. |
| `SpokenSink` | `Action<string>?` | `null` | `set` | `callback` | Sink for assistive technology announcements. |
| `TimeFormatter` | `Func<DateTimeOffset, string>?` | `null` | `set` | `callback` | Formats times (default: HH:mm:ss, in the offset the readings carry). |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats values (default: grouped, one decimal at most, true minus sign, then Unit). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AxisHigh` | `double` | `not extracted` | `get` | `read-only` | Read-only axis high state exposed by the component. |
| `AxisLow` | `double` | `not extracted` | `get` | `read-only` | Read-only axis low state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CursorIndex` | `int` | `not extracted` | `get` | `read-only` | Index of the reading currently under the crosshair/keyboard cursor, or -1. |
| `DroppedCount` | `long` | `not extracted` | `get` | `read-only` | Read-only dropped count state exposed by the component. |
| `GeometryBuilds` | `int` | `not extracted` | `get` | `read-only` | Read-only geometry builds state exposed by the component. |
| `HeadTicks` | `long` | `not extracted` | `get` | `read-only` | Read-only head ticks state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `IsGliding` | `bool` | `not extracted` | `get` | `read-only` | Read-only is gliding state exposed by the component. |
| `IsHeld` | `bool` | `not extracted` | `get` | `read-only` | Read-only is held state exposed by the component. |
| `IsLoopRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop running state exposed by the component. |
| `LastTicks` | `long` | `not extracted` | `get` | `read-only` | Read-only last ticks state exposed by the component. |
| `LeadingValue` | `double` | `not extracted` | `get` | `read-only` | The interpolated value of the line at the right edge of the plot. |
| `MarkerCount` | `int` | `not extracted` | `get` | `read-only` | Read-only marker count state exposed by the component. |
| `OffsetTicks` | `long` | `not extracted` | `get` | `read-only` | Read-only offset ticks state exposed by the component. |
| `PointCount` | `int` | `not extracted` | `get` | `read-only` | Read-only point count state exposed by the component. |
| `Spoken` | `string?` | `not extracted` | `get` | `read-only` | Read-only spoken state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | The whole chart in words for assistive technology. |
| `TargetHigh` | `double` | `not extracted` | `get` | `read-only` | Read-only target high state exposed by the component. |
| `TargetLow` | `double` | `not extracted` | `get` | `read-only` | Read-only target low state exposed by the component. |
| `TimeStepSeconds` | `double` | `not extracted` | `get` | `read-only` | Read-only time step seconds state exposed by the component. |
| `TooltipOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip opacity state exposed by the component. |
| `VisibleRange` | `ValueTuple<int, int>` | `not extracted` | `get` | `read-only` | Read-only visible range state exposed by the component. |
| `WindowTicks` | `long` | `not extracted` | `get` | `read-only` | Read-only window ticks state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RealtimeStreamHoldReason` (enum)

What made a RealtimeStream hold still or carry on.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Request` | `` | `0` | IsPaused changed: the status button, Space or Enter, or your own code. |
| `Pointer` | `` | `1` | The pointer entered or left the plot, or a touch started or ended. |
| `Keyboard` | `` | `2` | The keyboard moved into or out of the plot, or Escape was pressed. |

### `RealtimeStreamPausedChangedEventArgs` (class)

Arguments of PausedChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsPaused` | `bool` | `` | True when the view now holds still, for whatever reason; false when it follows the feed again. |
| `Reason` | `RealtimeStreamHoldReason` | `` | What caused this change. |

### `RealtimeStreamPoint` (class)

One reading of a RealtimeStream (official Arc API).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Time` | `DateTimeOffset` | `` | When the reading was taken. Readings arrive in ascending time. |
| `Value` | `double` | `` | The measured value. |
| `Anomaly` | `string?` | `` | Set when your system flagged this reading: the text of its marker. The chart does not detect anomalies itself. |

### `RealtimeStreamSeries` (class)

Optional additional telemetry series overlaid on a RealtimeStream.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers &amp; non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.

Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.

## Accessibility and interaction

- Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers &amp; non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.
- Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.

## Motion

- Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers &amp; non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.
- Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.

## Responsive and platform behavior

- Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers &amp; non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.
- Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.

## Performance

- Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers &amp; non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Service latency

Official Arc preview (ServiceLatency): Larkspur checkout API p95 latency scrolling smoothly over a 30-second window, trailing one interval behind the newest reading, easing its Y-axis, popping diamond markers & non-overlapping pill chips for flagged anomalies, and holding still on hover.

````csharp
using AwA.Arc.AdvancedCharts;

var points = new ObservableCollection<RealtimeStreamPoint>();
new RealtimeStream
{
    Label = "Larkspur checkout API, p95 latency",
    Unit = " ms",
    WindowDuration = TimeSpan.FromSeconds(30),
    Interval = TimeSpan.FromSeconds(1),
    Points = points,
};
````

### Queue depth with fixed scale

Official Arc QueueDepth demo: backed by an ObservableCollection<RealtimeStreamPoint> updating every 500 ms over a 60-second window with fixed Minimum = 0, Maximum = 500, backlog threshold at 420 jobs, and self-trimming collection history.

````csharp
using AwA.Arc.AdvancedCharts;

new RealtimeStream
{
    Label = "Thumbnail render queue",
    Unit = " jobs",
    Minimum = 0,
    Maximum = 500,
    Threshold = 420,
    ThresholdLabel = "Backlog 420",
    WindowDuration = TimeSpan.FromSeconds(60),
    Interval = TimeSpan.FromMilliseconds(500),
    PlotHeight = 160,
    Points = queuePoints,
};
````

### Controlled pause & hover behavior

Official Arc ControlledPause demo: disables hover-pause (IsPauseOnHover = false) and binds IsPaused two-way to a Switch for incident review, logging every PausedChanged reason (Request, Keyboard) below the chart.

````csharp
using AwA.Arc.AdvancedCharts;

new Switch
{
    Label = "Hold the chart for the incident review",
    Checked = isPaused,
    CheckedChanged = v => isPaused = v,
};

new RealtimeStream
{
    Label = "Greenhouse 3 soil moisture",
    Unit = "%",
    IsPauseOnHover = false,
    IsPaused = isPaused,
    IsPausedChanged = v => isPaused = v,
    OnPausedChanged = e => statusLog = e.IsPaused ? $"Held ({e.Reason})." : "Following the feed.",
    WindowDuration = TimeSpan.FromSeconds(20),
    Interval = TimeSpan.FromSeconds(1),
    PlotHeight = 150,
    Points = moisturePoints,
};
````

### Multi-series SLA band & empty state

Compares p95 and p50 latency streams on a shared time axis with a target SLA band and alert threshold, alongside the resting empty state shown before the first reading arrives.

````csharp
new RealtimeStream
{
    Label = "Checkout gateway latency (p95 vs p50)",
    Unit = " ms",
    Threshold = 230,
    ThresholdLabel = "SLA 230 ms",
    ThresholdBandMin = 60,
    ThresholdBandMax = 150,
    Points = p95Points,
    ExtraSeries = [new RealtimeStreamSeries("p50", "p50 median", p50Points)],
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Race bar chart](https://awaui.com/arc/components/race-bar-chart.md): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/RealtimeStream.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
