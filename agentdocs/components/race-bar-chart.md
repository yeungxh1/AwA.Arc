# Race bar chart

> Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.RaceBarChart`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/race-bar-chart
- Canonical markdown: https://awaui.com/arc/components/race-bar-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/race-bar-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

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
new RaceBarChart
{
    Label = "Rooftop solar installations by district, cumulative",
    BarCount = 8,
    HighlightId = "larkfield",
    IsAutoPlay = true,
    Groups =
    [
        new RaceBarGroup("north", "North coast"),
        new RaceBarGroup("inland", "Inland"),
        new RaceBarGroup("south", "South coast"),
        new RaceBarGroup("islands", "Islands"),
    ],
    Items = districts.Select(d => new RaceBarItem(d.Id, d.Label, d.Group)).ToList(),
    Frames = monthlyCumulativeFrames,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | `set` | `configuration` | Starts playing automatically under Full motion (legacy alias for IsAutoPlay). |
| `AxisHeight` | `double` | `26` | `set` | `configuration` | Controls the axis height setting. |
| `BarCount` | `int?` | `null` | `set` | `configuration` | How many bars are shown (official Arc property; wins over MaxBars when set). |
| `BarGap` | `double` | `6` | `set` | `configuration` | Controls the bar gap setting. |
| `BarHeight` | `double` | `28` | `set` | `configuration` | Controls the bar height setting. |
| `BarRadius` | `double` | `6` | `set` | `configuration` | Controls the bar radius setting. |
| `DefaultFrameIndex` | `int` | `0` | `set` | `configuration` | Initial period index for uncontrolled usage (default 0). |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data yet"` | `set` | `configuration` | Centered placeholder message shown when Items or Frames are empty. |
| `FrameDuration` | `TimeSpan?` | `null` | `set` | `configuration` | Duration of one period while playing (official Arc property; wins over StepIntervalMs when set). |
| `FrameIndex` | `int?` | `null` | `set` | `configuration` | Controlled period index; changing it glides smoothly through intermediate values. |
| `Frameless` | `bool` | `false` | `set` | `configuration` | When true, omits the default card surface/border/padding frame for seamless embedding. |
| `HighlightId` | `string?` | `null` | `set` | `configuration` | Item id whose name and value are emphasized in bold foreground ink. |
| `IsAutoPlay` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for AutoPlay; wins over AutoPlay when set. |
| `IsLooping` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for Loop; wins over Loop when set. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controlled playback flag; starting on the last period replays from the first. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name describing what is being ranked. |
| `Loop` | `bool` | `false` | `set` | `configuration` | Restarts from the first period after a brief hold on the last (legacy alias for IsLooping). |
| `MaxBars` | `int` | `8` | `set` | `configuration` | How many bars are shown (legacy alias for BarCount, default 8). |
| `NameColumnWidth` | `double` | `132` | `set` | `configuration` | Controls the name column width setting. |
| `NarrowWidth` | `double` | `400` | `set` | `configuration` | Controls the narrow width setting. |
| `ShowSpeedControl` | `bool` | `false` | `set` | `configuration` | When true, displays a compact playback speed pill (0.5× / 1× / 1.5× / 2×) beside the timeline. |
| `SpeedMultiplier` | `double` | `1` | `set` | `configuration` | Playback speed multiplier (default 1.0; clamped to [0.25, 4.0]). |
| `StepIntervalMs` | `int` | `1400` | `set` | `configuration` | Milliseconds per period while playing (legacy alias for FrameDuration, default 1400). |
| `TickSpacing` | `double` | `84` | `set` | `configuration` | Controls the tick spacing setting. |
| `TimelineHeight` | `double` | `36` | `set` | `configuration` | Controls the timeline height setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional visible title rendered above the chart. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit suffix appended when no custom formatter is set. |
| `Frames` | `IReadOnlyList<RaceBarFrame>` | `[]` | `set` | `data` | Ordered periods with PeriodLabel and values per item id. |
| `Groups` | `IReadOnlyList<RaceBarGroup>?` | `null` | `set` | `data` | Optional categories: first 4 take Series1..Series4 hues and show a legend. |
| `Items` | `IReadOnlyList<RaceBarItem>?` | `null` | `set` | `data` | Competitors (one per bar). When null, derived from Frames entries. |
| `FormatTick` | `Func<double, string>?` | `null` | `set` | `callback` | Formats X-axis ticks (legacy alias for TickFormatter). |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Formats bar values and tooltip readouts (legacy alias for ValueFormatter). |
| `FrameChanged` | `Action<RaceBarFrameChangedEventArgs>?` | `null` | `set` | `callback` | Raised whenever the period changes via playback, stepping, scrubbing, or controlled FrameIndex. |
| `OnFrameIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Convenience callback raised with the new period index. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Convenience callback raised with the new playing state. |
| `PlayingChanged` | `Action<RaceBarPlayingChangedEventArgs>?` | `null` | `set` | `callback` | Raised when playback starts or stops. |
| `TickFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats X-axis ticks (official Arc property; falls back to value formatter). |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats bar values and tooltip readouts (official Arc property; default compact numbers). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | `get` | `read-only` | Read-only accessible name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentDomain` | `double` | `not extracted` | `get` | `read-only` | Read-only current domain state exposed by the component. |
| `CurrentFrameIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current frame index state exposed by the component. |
| `CurrentIsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only current is playing state exposed by the component. |
| `CurrentPeriod` | `string` | `not extracted` | `get` | `read-only` | Read-only current period state exposed by the component. |
| `CurrentPosition` | `double` | `not extracted` | `get` | `read-only` | Read-only current position state exposed by the component. |
| `CurrentThumb` | `double` | `not extracted` | `get` | `read-only` | Read-only current thumb state exposed by the component. |
| `CurrentTickStep` | `double` | `not extracted` | `get` | `read-only` | Read-only current tick step state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow state exposed by the component. |
| `IsSettled` | `bool` | `not extracted` | `get` | `read-only` | Read-only is settled state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `LegendCount` | `int` | `not extracted` | `get` | `read-only` | Read-only legend count state exposed by the component. |
| `LiveText` | `string` | `not extracted` | `get` | `read-only` | Read-only live text state exposed by the component. |
| `ReadingItemId` | `string?` | `not extracted` | `get` | `read-only` | Read-only reading item id state exposed by the component. |
| `TickValues` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only tick values state exposed by the component. |
| `TimelineValueText` | `string` | `not extracted` | `get` | `read-only` | Read-only timeline value text state exposed by the component. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip presence state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RaceBarEntry` (record)

Single contestant's value at a specific frame in RaceBarChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identity, matched against entry/value ids in every frame. |
| `Label` | `string` | `` | The name drawn beside or inside the bar. |
| `Value` | `double` | `` | The value in this period. Negative values draw an empty bar; values that are not finite count as zero. |
| `Color` | `Color?` | `` | Optional explicit override color for this competitor. |
| `Group` | `string?` | `` | Id of the RaceBarGroup whose hue the bar takes, or null. |

### `RaceBarFrame` (record)

One time period keyframe in RaceBarChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PeriodLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Entries` | `IReadOnlyList<RaceBarEntry>` | `` | Collection data supplied by the consuming application. |
| `Period` | `string` | `` | The name of the period now shown. |

### `RaceBarFrameChangedEventArgs` (class)

Arguments of FrameChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PreviousIndex` | `int` | `` | The period shown before this change. |
| `Index` | `int` | `` | The period now shown. |
| `Period` | `string` | `` | The name of the period now shown. |
| `Leader` | `RaceBarItem?` | `` | The item ranked first in that period, or null without items. |

### `RaceBarGroup` (record)

Category group descriptor for RaceBarChart: the first four take series hues and appear in the legend.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identity, matched against entry/value ids in every frame. |
| `Label` | `string` | `` | The name drawn beside or inside the bar. |
| `Color` | `Color?` | `` | Optional explicit override color for this competitor. |

### `RaceBarItem` (class)

One competitor of a RaceBarChart: a row that keeps its identity from period to period.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identity, matched against entry/value ids in every frame. |
| `Label` | `string` | `` | The name drawn beside or inside the bar. |
| `Group` | `string?` | `` | Id of the RaceBarGroup whose hue the bar takes, or null. |
| `Color` | `Color?` | `` | Optional explicit override color for this competitor. |

### `RaceBarPlayingChangedEventArgs` (class)

Arguments of PlayingChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `` | Whether the timeline is now playing. |
| `Index` | `int` | `` | The period now shown. |

## Implementation notes

Official Arc animated leaderboard bar chart race (`TKCode.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain &amp; crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters &amp; category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight &amp; floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.

Use RaceBarChart when the story is who pulled ahead and when across 4 to 20 ordered periods (cumulative regional totals, rising/falling rankings, product leaderboards). Use BarChart for a single snapshot, LineChart to compare full trajectories simultaneously, Streamgraph for parts of a total over time, and DataGrid for exact lookup.

## Accessibility and interaction

- Official Arc animated leaderboard bar chart race (`TKCode.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain &amp; crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters &amp; category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight &amp; floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.

## Motion

- Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.
- Official Arc animated leaderboard bar chart race (`TKCode.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain &amp; crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters &amp; category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight &amp; floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.

## Responsive and platform behavior

- Official Arc animated leaderboard bar chart race (`TKCode.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain &amp; crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters &amp; category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight &amp; floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.

## Performance

- Official Arc animated leaderboard bar chart race (`TKCode.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain &amp; crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters &amp; category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight &amp; floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Rooftop solar installations by district

Official Arc TopRegions preview: cumulative monthly installations across twelve districts grouped into four coastal and inland regions, showing the top 8 with Larkfield emphasized, dynamic nice-tick grid gliding, a large faded rolling period watermark behind the bars, hover row spotlighting & tooltip, and a continuous scrubber timeline.

````csharp
new RaceBarChart
{
    Label = "Rooftop solar installations by district, cumulative",
    BarCount = 8,
    HighlightId = "larkfield",
    IsAutoPlay = true,
    Groups =
    [
        new RaceBarGroup("north", "North coast"),
        new RaceBarGroup("inland", "Inland"),
        new RaceBarGroup("south", "South coast"),
        new RaceBarGroup("islands", "Islands"),
    ],
    Items = districts.Select(d => new RaceBarItem(d.Id, d.Label, d.Group)).ToList(),
    Frames = monthlyCumulativeFrames,
};
````

### Rising and falling values

Official Arc RisingAndFalling demo: non-cumulative weekly radio show listeners across 10 weeks. Shows climb and fall freely through the top 6 cutoff while looping continuously; without Groups, every bar uses Series1.

````csharp
new RaceBarChart
{
    Label = "Weekly listeners by radio show",
    BarCount = 6,
    IsLooping = true,
    IsAutoPlay = true,
    FrameDuration = TimeSpan.FromMilliseconds(1100),
    Items = radioShows,
    Frames = weeklyFrames,
};
````

### Controlled timeline

Official Arc ControlledTimeline demo: drive FrameIndex from external First / Previous / Next / Last quarter buttons while listening to FrameChanged to track the leader, with exact N0 bar values and compact axis ticks.

````csharp
new RaceBarChart
{
    Label = "Library card sign-ups by branch",
    BarCount = 5,
    IsAutoPlay = false,
    FrameIndex = frameIndex,
    ValueFormatter = v => v.ToString("N0"),
    TickFormatter = v => ArcFormatting.Compact(v),
    Items = branches,
    Frames = quarterFrames,
    FrameChanged = e => log = $"{e.Period}: {e.Leader?.Label} leads",
};
````

### Narrow layout & empty state

Below NarrowWidth (400 px), item labels automatically move inside the bars with luminance-checked dark/white contrast (and step past short bars), the period watermark shrinks one type step, and timeline endpoints hide. When items or frames are empty, EmptyLabel centers cleanly in the stage.

````csharp
new RaceBarChart
{
    Label = "Pending rankings",
    EmptyLabel = "No data yet",
    Frames = Array.Empty<RaceBarFrame>(),
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/RaceBarChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
