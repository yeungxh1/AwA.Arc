# Waffle chart

> Proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.WaffleChart`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/waffle-chart
- Canonical markdown: https://awaui.com/arc/components/waffle-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/waffle-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation.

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
new WaffleChart
{
    Label = "Electricity generation, 2023",
    Title = "Electricity generation",
    Unit = "TWh",
    Categories =
    [
        new("coal", "Coal", 35),
        new("gas", "Gas", 22),
        new("wind", "Wind", 13),
        new("other", "Other", 30),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<WaffleChart Label="Electricity generation, 2023"
             Title="Electricity generation"
             Unit="TWh"
             Categories="@_mix" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentKey` | `string?` | `null` | `set` | `configuration` | Category painted in Series1 (null = first category; WaffleChart.NoAccent keeps all neutral). |
| `ActiveKey` | `string?` | `null` | `set` | `configuration` | Controlled/initial pinned category key; others dim to 0.26 opacity. |
| `AnimateOnMount` | `bool` | `true` | `set` | `configuration` | When true (default), plays the staggered spring reveal wave on mount under Full motion. |
| `CellGap` | `float` | `3` | `set` | `configuration` | Gap between adjacent cells in logical pixels (default 3, matching TKCode.Arc). |
| `CellSize` | `float` | `20` | `set` | `configuration` | Individual unit square size in logical pixels (default 20). |
| `Columns` | `int` | `10` | `set` | `configuration` | Grid columns (default 10). |
| `Decimals` | `int` | `0` | `set` | `configuration` | Decimal places for share percentages (default 0). |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle shown beneath Title. |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Message shown when there is no positive data to draw (default "No data"). |
| `FillOrientation` | `WaffleFillOrientation` | `ColumnBottomUp` | `set` | `configuration` | Cell fill order: ColumnBottomUp (default), RowBottomUp, RowTopDown, or ColumnTopDown. |
| `Frameless` | `bool` | `false` | `set` | `configuration` | When true, omits the default outer panel card border/background/shadow. |
| `IsLegendVisible` | `bool` | `true` | `set` | `configuration` | Alias for ShowLegend matching official `TKCode.Arc.WaffleChart.IsLegendVisible`. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name of the chart (falls back to Title or "Waffle chart"). |
| `Rows` | `int` | `10` | `set` | `configuration` | Grid rows (default 10; rows × columns cells make the whole). |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive legend with rolling shares beside or below the grid (default true). |
| `ShowShapeChannel` | `bool` | `true` | `set` | `configuration` | Enables Square / Round / Framed color-free second visual channel. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional card header title. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit word appended after raw values in tooltips and readings (e.g. "TWh"). |
| `Categories` | `IReadOnlyList<WaffleCategory>` | `[]` | `set` | `data` | Named category values allocated via Hamilton largest-remainder rounding. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Custom numeric value formatter (backward-compatible overload). |
| `OnActiveChanged` | `Action<string, WaffleCategory>?` | `null` | `set` | `callback` | Raised when isolating or releasing a category. |
| `ValueFormatter` | `Func<double, WaffleCategory, string>?` | `null` | `set` | `callback` | Custom value formatter receiving the raw value and category (matches official TKCode.Arc). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays strictly constant across reveal, morph, hover, and pin). |
| `CellCount` | `int` | `not extracted` | `get` | `read-only` | Read-only cell count state exposed by the component. |
| `CellCounts` | `IReadOnlyList<int>` | `not extracted` | `get` | `read-only` | Read-only cell counts state exposed by the component. |
| `CurrentActiveKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only current active key state exposed by the component. |
| `CurrentFocusKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only current focus key state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `LegendPaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the legend DrawingSurface painted. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the grid DrawingSurface painted. |
| `PointerKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only pointer key state exposed by the component. |
| `PointerSlot` | `int?` | `not extracted` | `get` | `read-only` | Read-only pointer slot state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Read-only reading state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Read-only summary state exposed by the component. |
| `TooltipPosition` | `Point` | `not extracted` | `get` | `read-only` | Read-only tooltip position state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip presence state exposed by the component. |
| `Total` | `double` | `not extracted` | `get` | `read-only` | Read-only total state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WaffleCategory` (record)

One category of a WaffleChart drawn as countable proportion cells.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Accessible name of the chart (falls back to Title or "Waffle chart"). |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `WaffleFillOrientation` (enum)

Fill direction for discrete unit cells in a WaffleChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ColumnBottomUp` | `` | `0` | Column by column from the bottom-left corner, like a glass filling up (TKCode.Arc default). |
| `RowBottomUp` | `` | `1` | Row by row from the bottom-left corner upward. |
| `RowTopDown` | `` | `2` | Row by row from the top-left corner downward. |
| `ColumnTopDown` | `` | `3` | Column by column from the top-left corner rightward. |

## Implementation notes

Proportional unit-grid waffle chart ported 1:1 from official `TKCode.Arc/Charts/WaffleChart`. Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

Use WaffleChart to communicate parts-of-a-whole as countable discrete units (10×10 = 1% per cell). Keep category counts to 2–6 and use AccentKey to spotlight the primary story while the Square/Round/Framed shape channel preserves legibility without relying on hue alone.

## Accessibility and interaction

- Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Motion

- Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Performance

- Proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation.
- Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Electricity generation mix

10×10 unit grid filled column-by-column from bottom-left using Hamilton largest-remainder allocation. Switch datasets to watch persistent cells stay in place while changed cells fly staggered with a subtle mid-flight dip and rolling legend shares; hover any cell or legend row to spotlight and click to pin.

````csharp
new WaffleChart
{
    Label = "Electricity generation, 2023",
    Title = "Electricity generation",
    Unit = "TWh",
    Categories =
    [
        new("coal", "Coal", 35),
        new("gas", "Gas", 22),
        new("wind", "Wind", 13),
        new("other", "Other", 30),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<WaffleChart Label="Electricity generation, 2023"
             Title="Electricity generation"
             Unit="TWh"
             Categories="@_mix" />
````

### Accent spotlight vs. neutral shape channel

Pin AccentKey to spotlight a single category in Series1 (Square) while non-accent categories cycle through Square, Round, and Framed shapes as a color-free second channel. Pass WaffleChart.NoAccent to keep every category on the secondary/neutral ramp.

````csharp
new WaffleChart
{
    Title = "Accent on Wind",
    AccentKey = "wind",
    Categories = WaffleChartDemo.Electricity2030,
};
````

### Compact 5×10 strip grid

Adjust Columns, Rows, and FillOrientation for compact 50-unit cards (2% per cell) in executive dashboards.

````csharp
new WaffleChart
{
    Title = "Test suite distribution",
    Columns = 10,
    Rows = 5,
    CellSize = 18f,
    FillOrientation = WaffleFillOrientation.RowBottomUp,
    Categories = testMix,
};
````

### Empty state

When no positive values are present, WaffleChart displays EmptyLabel centered inside the grid and disables keyboard focus.

````csharp
new WaffleChart
{
    Label = "Survey responses",
    EmptyLabel = "No data",
    Categories = Array.Empty<WaffleCategory>(),
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/WaffleChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
