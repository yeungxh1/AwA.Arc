# Wind rose chart

> Meteorological polar frequency rose with stacked speed-bin petals, calm disc and percent/count rings.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.WindRoseChart`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/wind-rose-chart
- Canonical markdown: https://awaui.com/arc/components/wind-rose-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/wind-rose-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need meteorological polar frequency rose with stacked speed-bin petals, calm disc and percent/count rings.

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
var year = WindRoseBinning.Bin(WindRoseChartDemo.CachedYear, sectorCount: 16);
new WindRoseChart
{
    Label = "Harbour station, hourly wind in 2025",
    Rows = year.Rows,
    Calm = year.Calm,
    Size = 340,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveIndex` | `int` | `-1` | `set` | `configuration` | Controlled index of the active reading sector, or -1. |
| `AnimateOnMount` | `bool` | `true` | `set` | `configuration` | Whether petals bloom smoothly outward from the calm disc on mount when motion is enabled (default true). |
| `Calm` | `double` | `0` | `set` | `configuration` | Calm observation count or percentage displayed inside the central Calm disc and included in the 100% percent denominator. |
| `CompactLabelGap` | `double` | `6` | `set` | `configuration` | Controls the compact label gap setting. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Message centered when no positive observations or calm readings exist. |
| `Frameless` | `bool` | `false` | `set` | `configuration` | Omits the outer card border/background/shadow for embedding inside custom surfaces. |
| `HoleRatio` | `double` | `0.18` | `set` | `configuration` | Controls the hole ratio setting. |
| `IsLegendVisible` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for ShowLegend. |
| `IsSelectionEnabled` | `bool` | `false` | `set` | `configuration` | Enables click/tap/Enter sector selection with a 2px Foreground envelope outline. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name for the chart (falls back to Title or "Wind rose"). |
| `LabelGap` | `double` | `10` | `set` | `configuration` | Controls the label gap setting. |
| `LegendGap` | `double` | `14` | `set` | `configuration` | Controls the legend gap setting. |
| `RadialAxis` | `WindRoseRadialAxis` | `Percent` | `set` | `configuration` | Percent of all observations (calm included) or raw Count. |
| `RadialMaximum` | `double` | `NaN` | `set` | `configuration` | Fixed value at the outer ring; NaN (default) picks a nice multiple of the ring step. |
| `RadialStep` | `double` | `NaN` | `set` | `configuration` | Fixed step between rings; NaN (default) picks 1, 2, 2.5, or 5 × 10ⁿ for at most 5 rings. |
| `SectorCount` | `int` | `16` | `set` | `configuration` | Number of directional sectors (4..72). 4, 8, 16, and 32 automatically receive compass abbreviations; others use degrees. |
| `SectorFill` | `double` | `0.84` | `set` | `configuration` | Controls the sector fill setting. |
| `SegmentCorner` | `double` | `2` | `set` | `configuration` | Controls the segment corner setting. |
| `SegmentGap` | `double` | `2` | `set` | `configuration` | Controls the segment gap setting. |
| `SelectedIndex` | `int` | `-1` | `set` | `configuration` | Controlled index of the selected sector (drawn with a 2px Foreground envelope), or -1. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive speed-bin legend below the rose (default true). Overridden by IsLegendVisible when set. |
| `Size` | `float` | `320` | `set` | `configuration` | Maximum rose diameter in logical pixels; shrinks automatically so direction labels never clip. |
| `StartAngle` | `double` | `0` | `set` | `configuration` | Screen angle in degrees clockwise from 12 o'clock where sector 0 (north) is centred (default 0). |
| `SweepDirection` | `WindRoseSweepDirection` | `WindRoseSweepDirection.Clockwise` | `set` | `configuration` | Which way sectors sweep around the rose (default Clockwise). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional visible title rendered above the chart. |
| `TooltipGap` | `double` | `12` | `set` | `configuration` | Controls the tooltip gap setting. |
| `Unit` | `string` | `"m/s"` | `set` | `configuration` | Speed unit appended to auto-generated bin labels. |
| `Bins` | `IReadOnlyList<WindRoseBin>?` | `Default (0.5..10)` | `set` | `data` | Speed bins inner-to-outer with Minimum, optional Label, and optional explicit Color (otherwise OKLab sequential ramp). |
| `DirectionLabels` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional custom labels per sector from sector 0. |
| `Records` | `IReadOnlyList<WindRoseRecord>?` | `null` | `set` | `data` | Optional long-form directional records (direction, bin index, amount); combined with Rows. |
| `Rows` | `IReadOnlyList<WindRoseRow>` | `[]` | `set` | `data` | Wide-form directional data rows: one row per direction with amounts per speed bin. |
| `OnActiveIndexChanged` | `Action<int, int, WindRoseSector>?` | `null` | `set` | `callback` | Callback raised whenever pointer hover or keyboard navigation changes the active reading sector/bin. |
| `OnItemInvoked` | `Action<WindRoseItemInvokedEventArgs>?` | `null` | `set` | `callback` | Official Arc callback raised whenever the user chooses a sector (click, tap, Enter, or Space), even if already selected. |
| `OnSectorSelected` | `Action<WindRoseSector>?` | `null` | `set` | `callback` | Backwards-compatible callback raised when a sector is selected or cleared. |
| `OnSelectionChanged` | `Action<WindRoseSelectionChangedEventArgs>?` | `null` | `set` | `callback` | Official Arc callback raised whenever CurrentSelectedIndex changes. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats displayed values in rings, calm center, tooltips, and accessible readings. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnimatedMaximum` | `double` | `not extracted` | `get` | `read-only` | Read-only animated maximum state exposed by the component. |
| `BinDimValue` | `double` | `not extracted` | `get` | `read-only` | Read-only bin dim value state exposed by the component. |
| `BinLabels` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Labels of the resolved speed bins in inner-to-outer order. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CalmRadius` | `double` | `not extracted` | `get` | `read-only` | Read-only calm radius state exposed by the component. |
| `CurrentActiveBin` | `int` | `not extracted` | `get` | `read-only` | Read-only current active bin state exposed by the component. |
| `CurrentActiveIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current active index state exposed by the component. |
| `CurrentSelectedIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current selected index state exposed by the component. |
| `DimValue` | `double` | `not extracted` | `get` | `read-only` | Read-only dim value state exposed by the component. |
| `HighlightedBin` | `int` | `not extracted` | `get` | `read-only` | Read-only highlighted bin state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `LabelStep` | `int` | `not extracted` | `get` | `read-only` | Read-only label step state exposed by the component. |
| `Labels` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Label and localization strings consumed by the component. |
| `Model` | `WindRoseModel` | `not extracted` | `get` | `read-only` | Read-only model state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Accessible reading for the currently active sector, or null. |
| `RebuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only rebuild count state exposed by the component. |
| `RevealFadeValue` | `double` | `not extracted` | `get` | `read-only` | Read-only reveal fade value state exposed by the component. |
| `RingValues` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only ring values state exposed by the component. |
| `RoseCenter` | `Point` | `not extracted` | `get` | `read-only` | Read-only rose center state exposed by the component. |
| `RoseRadius` | `double` | `not extracted` | `get` | `read-only` | Read-only rose radius state exposed by the component. |
| `Sectors` | `IReadOnlyList<WindRoseSector>` | `not extracted` | `get` | `read-only` | Read-only sectors state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible summary: the calm share and every sector's total (1:1 with TKCode.Arc). |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip presence state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only tooltip rect state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WindRoseBin` (record)

One speed bin band in a WindRoseChart, from its minimum up to the next bin's minimum.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Minimum` | `double` | `` | Numeric value supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `WindRoseItemInvokedEventArgs` (record)

Arguments reported when the user invokes a sector (click, tap, Enter, or Space).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Item` | `WindRoseSector` | `` | Structured data supplied by the consuming application. |
| `Bin` | `int` | `` | Numeric value supplied by the consuming application. |

### `WindRoseModel` (class)

Pure radial-stacking, direction resolution, and nice-ring-step model for WindRoseChart, matching TKCode.Arc's `WindRoseModel` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SectorCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `BinCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Raw` | `double[]` | `` | Collection data supplied by the consuming application. |
| `Display` | `double[]` | `` | Collection data supplied by the consuming application. |
| `Top` | `double[]` | `` | Collection data supplied by the consuming application. |
| `SectorTotals` | `double[]` | `` | Collection data supplied by the consuming application. |
| `SectorStacks` | `double[]` | `` | Collection data supplied by the consuming application. |
| `BinTotals` | `double[]` | `` | Collection data supplied by the consuming application. |
| `UnfilteredBinTotals` | `double[]` | `` | Collection data supplied by the consuming application. |
| `Calm` | `double` | `` | Numeric value supplied by the consuming application. |
| `CalmDisplay` | `double` | `` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `` | Numeric value supplied by the consuming application. |
| `MaxStack` | `double` | `` | Numeric value supplied by the consuming application. |
| `Maximum` | `double` | `` | Numeric value supplied by the consuming application. |
| `Step` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsPercent` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `WindRoseRadialAxis` (enum)

What the length of a WindRoseChart petal measures.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Percent` | `` | `0` | Percent of all observations, calm included. |
| `Count` | `` | `1` | The amounts as given, such as observation counts. |

### `WindRoseRecord` (record)

One long-form wind rose observation count: a direction, speed bin index, and amount.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Direction` | `object?` | `` | Structured data supplied by the consuming application. |
| `Bin` | `int` | `` | Numeric value supplied by the consuming application. |
| `Value` | `double` | `` | Primary value carried by the model. |

### `WindRoseRow` (record)

One direction sector row with amounts per speed bin (the wide form of the data). Several rows for the same sector add up.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Direction` | `double` | `` | Numeric value supplied by the consuming application. |
| `Values` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `DirectionText` | `string?` | `` | Optional textual direction (compass abbreviation such as `"NNE"` or `"SW"`, custom label, or degree string such as `"225°"`). When set, takes precedence over numeric Direction. |

### `WindRoseSector` (record)

Resolved sector summary reported by WindRoseChart selection, invocation, and tooltips.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Direction` | `double` | `` | Numeric value supplied by the consuming application. |
| `From` | `double` | `` | Numeric value supplied by the consuming application. |
| `To` | `double` | `` | Numeric value supplied by the consuming application. |
| `Values` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `Total` | `double` | `` | Numeric value supplied by the consuming application. |
| `Share` | `double` | `` | Numeric value supplied by the consuming application. |

### `WindRoseSelectionChangedEventArgs` (record)

Arguments reported when SelectedIndex changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `NewIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `OldItem` | `WindRoseSector?` | `` | Structured data supplied by the consuming application. |
| `NewItem` | `WindRoseSector?` | `` | Structured data supplied by the consuming application. |

### `WindRoseSweepDirection` (enum)

Which way sectors sweep around the wind rose from sector 0 (north).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Clockwise` | `` | `0` | Clockwise, matching a compass rose (default). |
| `CounterClockwise` | `` | `1` | Counter-clockwise. |

## Implementation notes

Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector &amp; speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight &amp; speed-bin filtering, spring bloom entrance &amp; sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

Use WindRoseChart to show directional frequency coupled with a magnitude breakdown (wind speed, wave height, acoustic bearing, or directional traffic). Keep calm readings in the Calm disc rather than assigning them to North, and prefer 8 or 16 sectors unless you have thousands of observations.

## Accessibility and interaction

- Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector &amp; speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight &amp; speed-bin filtering, spring bloom entrance &amp; sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector &amp; speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight &amp; speed-bin filtering, spring bloom entrance &amp; sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector &amp; speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight &amp; speed-bin filtering, spring bloom entrance &amp; sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector &amp; speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight &amp; speed-bin filtering, spring bloom entrance &amp; sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Harbour station, hourly wind in 2025

Official Arc preview (Meteorological): 8,760 hourly readings binned into 16 compass sectors and 6 speed bands (m/s) with a sequential OKLab ramp, central Calm disc, surface-pill frequency rings, hover sector/bin spotlighting, and interactive legend filtering.

````csharp
var year = WindRoseBinning.Bin(WindRoseChartDemo.CachedYear, sectorCount: 16);
new WindRoseChart
{
    Label = "Harbour station, hourly wind in 2025",
    Rows = year.Rows,
    Calm = year.Calm,
    Size = 340,
};
````

### Sector resolution (8 / 16 / 32 points)

Official Arc SectorCounts demo: re-bin the same 8,760 readings into 8, 16, or 32 compass directions. Each new petal springs from the old sector covering its direction, and direction labels thin automatically while preserving N/E/S/W.

````csharp
var data = WindRoseBinning.Bin(readings, sectorCount);
new WindRoseChart
{
    Label = "Harbour station, hourly wind in 2025",
    SectorCount = sectorCount,
    Rows = data.Rows,
    Calm = data.Calm,
};
````

### Percent vs Count radial axis

Official Arc CountAxis demo: switch between Percent of hours (calm included) and raw Hours on January's 744 observations — nice integer ring steps and petals spring smoothly to the new radial scale.

````csharp
var january = WindRoseBinning.Bin(WindRoseChartDemo.CachedJanuary, sectorCount: 16);
new WindRoseChart
{
    Label = "Harbour station, January 2025",
    SectorCount = 16,
    RadialAxis = WindRoseRadialAxis.Count,
    Rows = january.Rows,
    Calm = january.Calm,
    Size = 300,
};
````

### Custom speed bins, knots & fixed rings

Official Arc CustomBins demo: define custom Beaufort-style knot bands with explicit palette colors, textual compass row directions (N..NW), and fixed RadialMaximum = 30 / RadialStep = 10.

````csharp
new WindRoseChart
{
    Label = "Sailing club, summer weekend afternoons",
    SectorCount = 8,
    Unit = "kn",
    Calm = 6,
    RadialMaximum = 30,
    RadialStep = 10,
    Size = 300,
    Bins =
    [
        new WindRoseBin(1, "Light (1–6 kn)", Color.FromRgb(0x7F, 0xC8, 0xB8)),
        new WindRoseBin(7, "Moderate (7–16 kn)", Color.FromRgb(0x2A, 0x9D, 0x8F)),
        new WindRoseBin(17, "Strong (17–27 kn)", Color.FromRgb(0x1D, 0x5C, 0x7A)),
        new WindRoseBin(28, "Gale (28+ kn)", Color.FromRgb(0xE9, 0xA2, 0x3B)),
    ],
    Rows =
    [
        new WindRoseRow("N", 4, 3, 1, 0),
        new WindRoseRow("SW", 9, 14, 7, 1),
    ],
};
````

### Sector selection & directional readout

Official Arc Selection demo: set IsSelectionEnabled = true so clicking or pressing Enter outlines the chosen petal in 2px Foreground ink and reports its angular bounds, share, hours, and modal speed band.

````csharp
var year = WindRoseBinning.Bin(readings, sectorCount: 8);
new WindRoseChart
{
    Label = "Harbour station, hourly wind in 2025",
    SectorCount = 8,
    IsSelectionEnabled = true,
    Size = 280,
    Rows = year.Rows,
    Calm = year.Calm,
    OnSelectionChanged = e => Inspect(e.NewItem),
};
````

### Live month-by-month playback

Official Arc LiveUpdate demo: cycles through January–December so winter northerly gusts and summer south-westerly sea winds morph across all 16×6 petals on a single damped spring.

````csharp
// Updating Rows + Calm springs every speed band from its current length to the new month.
var monthData = WindRoseBinning.Bin(WindRoseChartDemo.Month(monthIndex), sectorCount: 16);
new WindRoseChart
{
    Label = "Harbour station, month by month",
    SectorCount = 16,
    Rows = monthData.Rows,
    Calm = monthData.Calm,
};
````

### Compact & empty states

Below 360px wide, WindRoseChart automatically tightens its label gap to 6px and thins labels cleanly; with no observations or calm amount, it centers EmptyLabel and hides the legend.

````csharp
new WindRoseChart
{
    Title = "Station offline",
    EmptyLabel = "No data",
    Rows = [],
    Calm = 0,
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/WindRoseChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
