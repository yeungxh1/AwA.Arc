# Beeswarm

> Deterministic collision-free dot distribution plot with linear/log scales, row grouping and drag brushing.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.Beeswarm`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/beeswarm
- Canonical markdown: https://awaui.com/arc/components/beeswarm.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/beeswarm (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need deterministic collision-free dot distribution plot with linear/log scales, row grouping and drag brushing.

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
new Beeswarm
{
    Label = "Customer accounts distribution",
    PlotHeight = 300,
    Categories = categories,
    Metrics = metrics,
    MetricKey = activeMetric,
    GroupBy = activeGroup == "none" ? null : activeGroup,
    GroupOrder = groupOrder,
    Items = accounts,
    OnBrushChanged = (range, items) => UpdateBrushStatus(range, items),
    OnItemInvokedDetail = e => UpdateSelectedStatus(e),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AxisHeight` | `float` | `28` | `set` | `configuration` | Height in pixels reserved below the plot for the x axis and tick labels (default 28). |
| `Brush` | `BeeswarmRange?` | `null` | `set` | `configuration` | Controlled horizontal brushed range in active metric units, or null when uncontrolled/cleared. |
| `BrushEnd` | `double?` | `null` | `set` | `configuration` | Controlled upper bound of the brushed range in active metric units. |
| `BrushHandleWidth` | `float` | `6` | `set` | `configuration` | Visual width in pixels of the left and right range brush resize grips (default 6). |
| `BrushStart` | `double?` | `null` | `set` | `configuration` | Controlled lower bound of the brushed range in active metric units. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional card subtitle rendered below Title. |
| `DotGap` | `float` | `1.5` | `set` | `configuration` | Minimum clearance in pixels between neighbouring packed dots (default 1.5). |
| `DotRadius` | `float` | `5` | `set` | `configuration` | Maximum dot radius in pixels; shrinks responsively until the densest row fits its band (default 5). |
| `EmptyLabel` | `string` | `"Nothing to show"` | `set` | `configuration` | Message shown when there are no visible items or every category is hidden (default "Nothing to show"). |
| `GroupBy` | `string?` | `null` | `set` | `configuration` | Attribute key in BeeswarmItem.Groups used to split the swarm into horizontal row bands. |
| `HeaderGap` | `float` | `10` | `set` | `configuration` | Space in pixels between the summary line and the plot, and between the axis and the legend (default 10). |
| `Height` | `float` | `240` | `set` | `configuration` | Plot height in pixels (legacy alias when PlotHeight is not explicitly set; default 240). |
| `HitRadius` | `float` | `24` | `set` | `configuration` | Maximum distance in pixels from the pointer to pick the nearest dot (default 24). |
| `IsLegendVisible` | `bool` | `true` | `set` | `configuration` | Official Arc alias for ShowLegend. |
| `IsSummaryVisible` | `bool` | `true` | `set` | `configuration` | Shows the live summary readout above the plot (default true). |
| `Label` | `string?` | `null` | `set` | `configuration` | Names the chart for assistive technology, such as "Customer accounts distribution". |
| `Metric` | `BeeswarmMetric?` | `null` | `set` | `configuration` | Active measure or metric key on the x axis. Accepts a BeeswarmMetric or a metric key string. |
| `MetricKey` | `string?` | `null` | `set` | `configuration` | Optional metric key string selecting from Metrics (takes precedence over Metric when set). |
| `MinDotRadius` | `float` | `1.4` | `set` | `configuration` | Smallest dot radius in pixels when packing dense populations (default 1.4). |
| `PlotHeight` | `double?` | `240` | `set` | `configuration` | Plot height in logical pixels shared across all rows (official Arc Preview uses 300). |
| `ReferenceLabel` | `string?` | `null` | `set` | `configuration` | Optional caption for the vertical reference line (defaults to "Median" when displaying the computed median, or "Ref" for explicit values). |
| `ReferenceValue` | `double?` | `null` | `set` | `configuration` | Explicit value for the vertical reference line in active metric units; null uses the median of visible items. |
| `RowGap` | `float` | `12` | `set` | `configuration` | Vertical space in pixels between grouped rows (default 12). |
| `Scale` | `BeeswarmScale` | `Linear` | `set` | `configuration` | Fallback horizontal scale (Linear or Log) when no active BeeswarmMetric overrides it. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive category legend toggles below the x axis (default true). |
| `ShowMedian` | `bool` | `true` | `set` | `configuration` | Shows overall median reference and per-row median ticks in grouped mode. |
| `ShowReferenceLine` | `bool` | `true` | `set` | `configuration` | Draws a vertical dashed reference line across the plot (default true: visible median unless ReferenceValue is set). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional card title rendered above the chart (legacy AwA.Arc convenience property). |
| `TooltipGap` | `float` | `12` | `set` | `configuration` | Space in pixels between the active dot and its floating tooltip (default 12). |
| `Unit` | `string` | `""` | `set` | `configuration` | Unit suffix appended when formatting values without a metric-specific formatter. |
| `Width` | `float` | `520` | `set` | `configuration` | Explicit chart width in pixels; when not explicitly set, the chart stretches responsively to its container width. |
| `Categories` | `IReadOnlyList<BeeswarmCategory>?` | `null` | `set` | `data` | Category definitions controlling legend order and Series1..4 dot colors. |
| `GroupOrder` | `IDictionary<string, IReadOnlyList<string>>?` | `null` | `set` | `data` | Preferred row ordering per GroupBy attribute; unlisted values follow in order of appearance. |
| `HiddenCategories` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled list of hidden category keys. |
| `Items` | `IReadOnlyList<BeeswarmItem>` | `[]` | `set` | `data` | Items plotted as collision-free dots; stable Id values let dots flow along springs across metric and grouping changes. |
| `Metrics` | `IReadOnlyList<BeeswarmMetric>?` | `null` | `set` | `data` | Named measures the x axis can display, each with its own Linear/Log scale and value/tick formatters. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Legacy alias for ValueFormatter. |
| `OnActiveItemChanged` | `Action<BeeswarmItemEventArgs>?` | `null` | `set` | `callback` | Raised when the hovered or keyboard-focused dot changes. |
| `OnBrushChanged` | `Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>?` | `null` | `set` | `callback` | Raised live while creating, resizing, moving, or clearing the horizontal range brush. |
| `OnHiddenCategoriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Raised when legend toggles hide or restore categories. |
| `OnItemInvoked` | `Action<BeeswarmItem>?` | `null` | `set` | `callback` | Raised when a dot is invoked via click, Enter, or Space (legacy single-item signature). |
| `OnItemInvokedDetail` | `Action<BeeswarmItemEventArgs>?` | `null` | `set` | `callback` | Raised when a dot is invoked via click, Enter, or Space with rich metadata (Item, Value, Category, Row). |
| `Summarize` | `Func<IReadOnlyList<BeeswarmItem>, bool, string>?` | `null` | `set` | `callback` | Custom formatter for the live summary line above the plot. Receives the brushed items (or all visible items) and whether a brush is active. |
| `TickFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Fallback formatter for x-axis tick labels when the active metric defines none. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Fallback formatter for tooltip, summary, and accessible values when the active metric defines none. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBrush` | `BeeswarmRange?` | `not extracted` | `get` | `read-only` | Read-only active brush state exposed by the component. |
| `ActiveIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active index state exposed by the component. |
| `BrushedItems` | `IReadOnlyList<BeeswarmItem>` | `not extracted` | `get` | `read-only` | Currently brushed items in ascending value order, or an empty list when no brush is active. |
| `CurrentPlacement` | `BeeswarmPlacement?` | `not extracted` | `get` | `read-only` | Read-only current placement state exposed by the component. |
| `IsSpringAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is spring animating state exposed by the component. |
| `IsolatedCategory` | `string?` | `not extracted` | `get` | `read-only` | Read-only isolated category state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Live summary text shown above the plot and exposed to assistive technology. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BeeswarmCategory` (record)

One category of a Beeswarm chart defining legend toggle and dot color.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display name shown in the tooltip and announced to assistive technology. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `BeeswarmDotPlacement` (class)

One collision-free placed dot produced by BeeswarmLayout.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `StableKey` | `string` | `` | Text data supplied by the consuming application. |
| `Item` | `BeeswarmItem` | `` | Structured data supplied by the consuming application. |
| `Value` | `double` | `` | Direct measure value used when Metric is not specified or absent from Values. |
| `X` | `float` | `` | Numeric value supplied by the consuming application. |
| `Y` | `float` | `` | Numeric value supplied by the consuming application. |
| `OffsetY` | `float` | `` | Numeric value supplied by the consuming application. |
| `Radius` | `float` | `` | Numeric value supplied by the consuming application. |
| `CategoryIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `OrderIndex` | `int` | `` | Numeric value supplied by the consuming application. |

### `BeeswarmItem` (class)

One datum plotted as a single non-overlapping dot in a Beeswarm chart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identity so dots flow along springs when the metric, grouping, or data change. |
| `Label` | `string` | `` | Display name shown in the tooltip and announced to assistive technology. |
| `Category` | `string` | `` | Category key matching Key. |
| `Value` | `double` | `` | Direct measure value used when Metric is not specified or absent from Values. |
| `Size` | `double?` | `` | Optional positive value encoding dot area; when present on any visible item, dot radii scale without overlap. |
| `Group` | `string?` | `` | Direct row group name used when GroupBy is null. |
| `Values` | `IDictionary<string, double>` | `` | Measure values keyed by Key. |
| `Groups` | `IDictionary<string, string>` | `` | Row-grouping attributes keyed by GroupBy. |

### `BeeswarmItemEventArgs` (class)

Payload for active or invoked dot events.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Item` | `BeeswarmItem?` | `` | Structured data supplied by the consuming application. |
| `Value` | `double` | `` | Direct measure value used when Metric is not specified or absent from Values. |
| `Category` | `string?` | `` | Category key matching Key. |
| `Row` | `string?` | `` | Text data supplied by the consuming application. |

### `BeeswarmMetric` (record)

One measure that a Beeswarm chart can display along its x axis.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display name shown in the tooltip and announced to assistive technology. |
| `Scale` | `BeeswarmScale` | `` | Structured data supplied by the consuming application. |
| `Unit` | `string?` | `` | Text data supplied by the consuming application. |
| `ValueFormatter` | `Func<double, string>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TickFormatter` | `Func<double, string>?` | `` | Optional custom formatter for x-axis tick labels; falls back to ValueFormatter or compact/grouped numbers. |

### `BeeswarmPlacement` (class)

Complete deterministic placement produced by Arrange.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dots` | `BeeswarmDotPlacement[]` | `` | Collection data supplied by the consuming application. |
| `Rows` | `BeeswarmRowPlacement[]` | `` | Collection data supplied by the consuming application. |
| `Categories` | `BeeswarmCategory[]` | `` | Collection data supplied by the consuming application. |
| `ResolvedCategories` | `BeeswarmResolvedCategory[]` | `` | Collection data supplied by the consuming application. |
| `Ticks` | `BeeswarmTick[]` | `` | Collection data supplied by the consuming application. |
| `Scale` | `BeeswarmScale` | `` | Structured data supplied by the consuming application. |
| `DomainMin` | `double` | `` | Numeric value supplied by the consuming application. |
| `DomainMax` | `double` | `` | Numeric value supplied by the consuming application. |
| `LogMin` | `double` | `` | Numeric value supplied by the consuming application. |
| `LogMax` | `double` | `` | Numeric value supplied by the consuming application. |
| `PlotLeft` | `float` | `` | Numeric value supplied by the consuming application. |
| `PlotRight` | `float` | `` | Numeric value supplied by the consuming application. |
| `PlotTop` | `float` | `` | Numeric value supplied by the consuming application. |
| `PlotBottom` | `float` | `` | Numeric value supplied by the consuming application. |
| `RowLabelWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `CompactRowHeaders` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `BaseRadius` | `float` | `` | Numeric value supplied by the consuming application. |
| `EffectiveGap` | `float` | `` | Numeric value supplied by the consuming application. |
| `HasSizeEncoding` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Stats` | `BeeswarmStats` | `` | Structured data supplied by the consuming application. |
| `IsGrouped` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `BeeswarmRange` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `double` | `` | Numeric value supplied by the consuming application. |
| `End` | `double` | `` | Numeric value supplied by the consuming application. |
| `Span` | `double` | `` | Numeric value supplied by the consuming application. |

### `BeeswarmResolvedCategory` (class)

Resolved category metadata kept in declaration order so colors never depend on rank or visibility.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display name shown in the tooltip and announced to assistive technology. |
| `FixedColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `PaletteIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `TotalCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `VisibleCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsHidden` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `BeeswarmRowPlacement` (record)

One horizontal band of dots in a BeeswarmPlacement.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display name shown in the tooltip and announced to assistive technology. |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Top` | `float` | `` | Numeric value supplied by the consuming application. |
| `Bottom` | `float` | `` | Numeric value supplied by the consuming application. |
| `CenterY` | `float` | `` | Numeric value supplied by the consuming application. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |
| `Median` | `double` | `` | Numeric value supplied by the consuming application. |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Mean` | `double` | `` | Numeric value supplied by the consuming application. |
| `DotIndices` | `int[]` | `` | Collection data supplied by the consuming application. |

### `BeeswarmScale` (enum)

Numeric scale used along the horizontal axis of a Beeswarm chart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Linear` | `` | `0` | Linear spacing proportional to raw metric values. |
| `Log` | `` | `1` | Base-10 logarithmic spacing for positive values spanning orders of magnitude. |

### `BeeswarmStats` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |
| `Sum` | `double` | `` | Numeric value supplied by the consuming application. |
| `Mean` | `double` | `` | Numeric value supplied by the consuming application. |
| `Median` | `double` | `` | Numeric value supplied by the consuming application. |
| `Min` | `double` | `` | Numeric value supplied by the consuming application. |
| `Max` | `double` | `` | Numeric value supplied by the consuming application. |

### `BeeswarmTick` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `` | Primary value carried by the model. |
| `X` | `float` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

A beeswarm distribution chart: every item plotted as a dot at its exact value along the x axis, packed without overlap around each row's centerline. Switching the metric, grouping rows, or filtering categories sends every dot along its own interruptible spring in a left-to-right wave. Drag horizontally on the plot to brush a value range. All vector, typography, brush, tooltip, and spring rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use Beeswarm to reveal the true shape of a distribution—clusters, multimodal gaps, and individual outliers—without hiding records inside histogram bins. Pair multi-metric lenses with stable item Ids so switching measures or grouping cohorts animates every dot smoothly on springs.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Switching the metric, grouping rows, or filtering categories sends every dot along its own interruptible spring in a left-to-right wave.
- All vector, typography, brush, tooltip, and spring rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Pair multi-metric lenses with stable item Ids so switching measures or grouping cohorts animates every dot smoothly on springs.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- All vector, typography, brush, tooltip, and spring rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Customer accounts distribution

Sixty customer accounts packed collision-free along MRR (log), active seats, or health score. Switch lenses or row grouping to watch every dot flow on an interruptible spring, drag horizontally to brush a cohort, or hover/click legend items to isolate and filter plans.

````csharp
new Beeswarm
{
    Label = "Customer accounts distribution",
    PlotHeight = 300,
    Categories = categories,
    Metrics = metrics,
    MetricKey = activeMetric,
    GroupBy = activeGroup == "none" ? null : activeGroup,
    GroupOrder = groupOrder,
    Items = accounts,
    OnBrushChanged = (range, items) => UpdateBrushStatus(range, items),
    OnItemInvokedDetail = e => UpdateSelectedStatus(e),
};
````

### Grouped cohorts & target reference line

Split the swarm into ordered horizontal bands with GroupBy and GroupOrder while anchoring a dashed vertical target reference line across every cohort alongside per-row median markers.

````csharp
new Beeswarm
{
    Label = "Regional MRR cohorts vs $5,000 target",
    PlotHeight = 300,
    Categories = AccountCategories,
    Metrics = AccountMetrics,
    MetricKey = "mrr",
    GroupBy = "region",
    GroupOrder = AccountGroupOrder,
    ReferenceValue = 5_000,
    ReferenceLabel = "Target",
    Items = Accounts,
};
````

### Area size encoding & logarithmic latency outliers

Combine BeeswarmScale.Log with BeeswarmItem.Size so dot area scales proportionally with payload volume while guaranteeing zero overlap across orders of magnitude.

````csharp
new Beeswarm
{
    Label = "API endpoint latency (log ms, sized by req/min)",
    PlotHeight = 220,
    Scale = BeeswarmScale.Log,
    ValueFormatter = v => $"{v:0} ms",
    Categories = latencyCategories,
    Items = latencyItems,
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/Beeswarm.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
