# Activity heatmap

> GitHub-style 7-row calendar contribution matrix with 5 intensity levels, legend filtering and day selection.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.ActivityHeatmap`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/activity-heatmap
- Canonical markdown: https://awaui.com/arc/components/activity-heatmap.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/activity-heatmap (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need gitHub-style 7-row calendar contribution matrix with 5 intensity levels, legend filtering and day selection.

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
new ActivityHeatmap
{
    Label = "Contributions in 2025",
    Period = "2025",
    FirstDayOfWeek = DayOfWeek.Sunday,
    Days = days2025,
    Actions = yearSwitchButtons,
    OnDateSelected = e => Console.WriteLine($"Selected {e.Date:MMM d, yyyy}: {e.Count} (level {e.Level})"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional accent color override for the 5-level OKLab intensity ramp (default: theme Accent). |
| `CellGap` | `float` | `3` | `set` | `configuration` | Gap between adjacent day squares in logical pixels (default 3). |
| `CellMax` | `double` | `15` | `set` | `configuration` | Maximum responsive cell size (default 15). |
| `CellMin` | `double` | `9` | `set` | `configuration` | Minimum responsive cell size before the grid scrolls horizontally (default 9). |
| `CellSize` | `float` | `12.66` | `set` | `configuration` | Optional explicit square size in logical pixels. When unset, dynamically computes Arc's responsive size `clamp(CellMin, (width − weekdayColumn − 53 × gap) / 53, CellMax)` (9px–15px). |
| `Culture` | `CultureInfo?` | `en-US` | `set` | `configuration` | Formatting culture for abbreviated month/weekday labels, grouped counts, and tooltip dates. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle displayed beneath Title. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | `set` | `configuration` | First weekday row at the top of every column (Sunday for GitHub/official Arc contributions). |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name of the calendar grid (e.g. "Contributions in 2025"). Falls back to Title or Summary. |
| `Period` | `string?` | `null` | `set` | `configuration` | Finishes the summary readout: "1,284 contributions in {Period}". Omitting hides "in". |
| `SelectedDate` | `DateOnly?` | `null` | `set` | `configuration` | Controlled selected day; a 1.5px ring glides smoothly to it on a CSS spring. |
| `ShowCard` | `bool` | `false` | `set` | `configuration` | Wraps the heatmap in an Arc surface panel even when Title and Description are empty. |
| `ShowHeader` | `bool` | `true` | `set` | `configuration` | Shows the summary/title header row above the grid (default true). |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive 5-level intensity legend with hover preview &amp; click pin filtering (default true). |
| `ShowMonths` | `bool` | `true` | `set` | `configuration` | Shows collision-free abbreviated month labels above the grid (default true). |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the inverted spring-gliding hover/focus tooltip bubble (default true). |
| `ShowWeekdays` | `bool` | `true` | `set` | `configuration` | Shows Mon/Wed/Fri labels in the pinned left column (default true). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional card header title. When set along with or without Description, renders in a card panel. |
| `UnitOne` | `string` | `"contribution"` | `set` | `configuration` | Singular noun for the count (default "contribution"). |
| `UnitOther` | `string` | `"contributions"` | `set` | `configuration` | Plural noun for the count (default "contributions"). |
| `WeekdayColumn` | `double` | `30` | `set` | `configuration` | Width of the pinned weekday label column on the left (default 30). |
| `Days` | `IReadOnlyList<ActivityDay>` | `[]` | `set` | `data` | Calendar days plotted as 7 rows × N week columns. Missing days count as zero; duplicate dates sum. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | `set` | `data` | Optional custom 5-color palette for levels 0..4 (wins over AccentColor when length &gt;= 5). |
| `Thresholds` | `IReadOnlyList<double>?` | `Auto (quarters)` | `set` | `data` | Three upper bounds separating levels 1–3; above the third is level 4. Default: 25%/50%/75% of busiest day. |
| `Actions` | `Node?` | `null` | `set` | `slot` | Optional controls placed right-aligned beside the summary readout (e.g. year switch buttons). |
| `FormatTooltip` | `Func<DateOnly, double, string>?` | `null` | `set` | `callback` | Optional custom tooltip headline formatter receiving (date, count). |
| `OnDateSelected` | `Action<ActivityHeatmapSelection>?` | `null` | `set` | `callback` | Raised when a user selects a day via click, Enter, or Space. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedDate` | `DateOnly?` | `not extracted` | `get` | `read-only` | Read-only current selected date state exposed by the component. |
| `EffectiveThresholds` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only effective thresholds state exposed by the component. |
| `HighlightedLevel` | `int?` | `not extracted` | `get` | `read-only` | Read-only highlighted level state exposed by the component. |
| `LegendDescription` | `string` | `not extracted` | `get` | `read-only` | Read-only legend description state exposed by the component. |
| `Model` | `ActivityHeatmapModel` | `not extracted` | `get` | `read-only` | Read-only model state exposed by the component. |
| `PinnedLevel` | `int?` | `not extracted` | `get` | `read-only` | Read-only pinned level state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Read-only reading state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Read-only summary state exposed by the component. |
| `Total` | `double` | `not extracted` | `get` | `read-only` | Read-only total state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ActivityDay` (record)

One calendar day datum for ActivityHeatmap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `Count` | `double` | `` | Numeric value supplied by the consuming application. |

### `ActivityHeatmapModel` (class)

Resolved calendar grid and quantile thresholds for ActivityHeatmap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `Length` | `int` | `` | Numeric value supplied by the consuming application. |
| `Lead` | `int` | `` | Numeric value supplied by the consuming application. |
| `Weeks` | `int` | `` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `` | Numeric value supplied by the consuming application. |
| `Counts` | `double[]` | `` | Collection data supplied by the consuming application. |
| `Levels` | `int[]` | `` | Collection data supplied by the consuming application. |
| `Thresholds` | `double[]` | `` | Optional upper bounds for levels 1..3; counts above the third bound are level 4. Default: quarters of the busiest day. |
| `Months` | `IReadOnlyList<ValueTuple<int, int, string>>` | `` | Collection data supplied by the consuming application. |
| `PerLevel` | `int[]` | `` | Collection data supplied by the consuming application. |

### `ActivityHeatmapSelection` (record)

Selection payload emitted by OnDateSelected.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `Count` | `double` | `` | Numeric value supplied by the consuming application. |
| `Level` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

A contribution-style calendar heatmap faithfully ported 1:1 from TKCode.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal &amp; range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable &amp; hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

Use ActivityHeatmap to reveal weekly rhythm, streaks, and quiet spells across a season or year. Fix Thresholds when comparing two years or teams so the same color always represents the same daily volume.

## Accessibility and interaction

- A contribution-style calendar heatmap faithfully ported 1:1 from TKCode.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal &amp; range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable &amp; hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Motion

- A contribution-style calendar heatmap faithfully ported 1:1 from TKCode.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal &amp; range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable &amp; hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- A contribution-style calendar heatmap faithfully ported 1:1 from TKCode.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal &amp; range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable &amp; hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Performance

- A contribution-style calendar heatmap faithfully ported 1:1 from TKCode.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal &amp; range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable &amp; hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Contributions

A full year of daily contributions with weekday rhythm, streaks, and quiet weeks. Switch between 2024 and 2025 to watch the grid recolor in a diagonal sweep and month headers glide into alignment; hover or pin any swatch in the legend to isolate a single intensity level, or navigate cells with arrow keys.

````csharp
new ActivityHeatmap
{
    Label = "Contributions in 2025",
    Period = "2025",
    FirstDayOfWeek = DayOfWeek.Sunday,
    Days = days2025,
    Actions = yearSwitchButtons,
    OnDateSelected = e => Console.WriteLine($"Selected {e.Date:MMM d, yyyy}: {e.Count} (level {e.Level})"),
};
````

### Custom unit & fixed thresholds

Set UnitOne and UnitOther for singular/plural readouts, start weeks on Monday for a work/training calendar, and supply explicit Thresholds so intensity levels stay consistent across datasets.

````csharp
new ActivityHeatmap
{
    Label = "Workouts, last six months",
    Period = "the last six months",
    UnitOne = "workout",
    UnitOther = "workouts",
    FirstDayOfWeek = DayOfWeek.Monday,
    Thresholds = [1, 2, 3],
    Days = workouts,
};
````

### Custom palettes & deployment cadence

Override AccentColor or supply a 5-color Palette for emerald, violet, or amber intensity ramps calibrated in OKLab for both light and dark modes, paired with custom tooltip formatting.

````csharp
new ActivityHeatmap
{
    Label = "Production deploys",
    Period = "the last six months",
    UnitOne = "deploy",
    UnitOther = "deploys",
    FirstDayOfWeek = DayOfWeek.Monday,
    Thresholds = [2, 5, 10],
    AccentColor = Color.Parse("#0DB879"),
    Days = deploys,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/ActivityHeatmap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
