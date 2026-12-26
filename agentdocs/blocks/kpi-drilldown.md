# KPI drilldown

> KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Analytics`
- Class: `AwA.Arc.Blocks.KpiDrilldown`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/kpi-drilldown
- Canonical markdown: https://awaui.com/arc/blocks/kpi-drilldown.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new KpiDrilldown();
var byName = BlockRegistry.Create("KpiDrilldown");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Subtitle` | `string` | `"Select any headline KPI to inspect its trend, prior-period overlay, and dimension breakdown."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"KPI drilldown"` | `set` | `configuration` | Primary title displayed by the component. |
| `Metrics` | `IReadOnlyList<KpiDrilldownMetric>` | `4 items` | `set` | `data` | Collection or structured metrics data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `KpiDimensionItem` (record)

Breakdown bar item shown in the expanded drilldown of KpiDrilldown.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `double` | `` | Primary value carried by the model. |
| `ShareFraction` | `double` | `` | Fraction of the total represented by this item, normally in the range 0 to 1. |
| `DeltaPct` | `double` | `` | Percentage change relative to the comparison period, expressed as a signed percent value. |

### `KpiDrilldownMetric` (record)

Expandable KPI card dataset used by KpiDrilldown.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `FormattedValue` | `string` | `` | Display-ready formatted value shown in the UI. |
| `DeltaPct` | `double` | `` | Percentage change relative to the comparison period, expressed as a signed percent value. |
| `UnitPrefix` | `string` | `` | Text rendered before formatted numeric values. |
| `UnitSuffix` | `string` | `` | Text rendered after formatted numeric values. |
| `PeriodLabels` | `IReadOnlyList<string>` | `` | Labels corresponding to positions in the time-series data. |
| `CurrentSeries` | `IReadOnlyList<double>` | `` | Values for the current period or primary series. |
| `PriorSeries` | `IReadOnlyList<double>` | `` | Values for the comparison or prior-period series. |
| `Breakdown` | `IReadOnlyList<KpiDimensionItem>` | `` | Dimension breakdown values associated with the parent model. |

## Implementation notes

Row of KPI cards with inline Sparkline and period deltas. Clicking any card expands its in-place detail panel with a trend LineChart, prior-period overlay toggle, steppable cursor readout, and dimension breakdown bars.

## Accessibility and interaction

- KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### KPI drilldown

KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new KpiDrilldown();
var byName = BlockRegistry.Create("KpiDrilldown");
````

## Related

- [Metric explorer](https://awaui.com/arc/blocks/metric-explorer.md): A row of KPI cards that each open into a chart you can inspect by dragging: the card's surface grows into the panel, the tabs morph the line from metric to metric point by point, the range switch moves a camera window over the daily data, and this period is drawn against the one before it.
- [Revenue explorer](https://awaui.com/arc/blocks/revenue-explorer.md): Monthly recurring revenue as stacked new, expansion and churn layers with three headline numbers and an overview strip: drag its window or handles and the paths, axes and numbers slide to the new range, with range presets, series chips, a previous-period comparison and a crosshair readout for the pointer and the keyboard.
- [MRR waterfall](https://awaui.com/arc/blocks/mrr-waterfall.md): A recurring-revenue bridge from the start of a period to its end: floating bars for new business, expansion, reactivation, contraction and churn, a side panel that lists the accounts behind any bar, and period and unit switches that move every bar, tick and number on one spring.
- [Cohort retention](https://awaui.com/arc/blocks/cohort-retention.md): How many of each starting group stayed, month by month: a heatmap triangle that morphs into retention curves, headline numbers that compare the newest cohorts with the oldest, segments that repaint every cell, and a cell cursor for the pointer and the keyboard.
- [Usage forecast](https://awaui.com/arc/blocks/usage-forecast.md): A billing cycle against a budget: measured usage and a dashed forecast with its likely range, a budget line you drag or step with the keys while the headline, tiles, red overage and alert chips react, and a metric switch that morphs every path.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/KpiDrilldown.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
