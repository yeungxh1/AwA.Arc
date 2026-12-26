# Pivot builder

> Build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Analytics`
- Class: `AwA.Arc.Blocks.PivotBuilder`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/pivot-builder
- Canonical markdown: https://awaui.com/arc/blocks/pivot-builder.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals.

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
var block = new PivotBuilder();
var byName = BlockRegistry.Create("PivotBuilder");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Subtitle` | `string` | `"Assign dimensions to Rows or Columns and choose an aggregation to recompute the matrix live."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Interactive pivot builder"` | `set` | `configuration` | Primary title displayed by the component. |
| `Facts` | `IReadOnlyList<PivotFactRow>` | `15 items` | `set` | `data` | Collection or structured facts data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `PivotFactRow` (record)

Raw sales/usage fact row aggregated live by PivotBuilder.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `` | Text data supplied by the consuming application. |
| `Plan` | `string` | `` | Text data supplied by the consuming application. |
| `Channel` | `string` | `` | Text data supplied by the consuming application. |
| `Quarter` | `string` | `` | Text data supplied by the consuming application. |
| `Revenue` | `double` | `` | Numeric value supplied by the consuming application. |
| `Deals` | `int` | `` | Numeric value supplied by the consuming application. |
| `MarginPct` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Interactive pivot table builder: assign dimension fields to Rows or Columns, pick a value measure and aggregation function (Sum, Avg, Count, Max), and inspect the live recomputed pivot matrix with row, column, and grand totals.

## Accessibility and interaction

- Build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals.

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

### Pivot builder

Build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new PivotBuilder();
var byName = BlockRegistry.Create("PivotBuilder");
````

## Related

- [KPI drilldown](https://awaui.com/arc/blocks/kpi-drilldown.md): KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.
- [Metric explorer](https://awaui.com/arc/blocks/metric-explorer.md): A row of KPI cards that each open into a chart you can inspect by dragging: the card's surface grows into the panel, the tabs morph the line from metric to metric point by point, the range switch moves a camera window over the daily data, and this period is drawn against the one before it.
- [Revenue explorer](https://awaui.com/arc/blocks/revenue-explorer.md): Monthly recurring revenue as stacked new, expansion and churn layers with three headline numbers and an overview strip: drag its window or handles and the paths, axes and numbers slide to the new range, with range presets, series chips, a previous-period comparison and a crosshair readout for the pointer and the keyboard.
- [MRR waterfall](https://awaui.com/arc/blocks/mrr-waterfall.md): A recurring-revenue bridge from the start of a period to its end: floating bars for new business, expansion, reactivation, contraction and churn, a side panel that lists the accounts behind any bar, and period and unit switches that move every bar, tick and number on one spring.
- [Cohort retention](https://awaui.com/arc/blocks/cohort-retention.md): How many of each starting group stayed, month by month: a heatmap triangle that morphs into retention curves, headline numbers that compare the newest cohorts with the oldest, segments that repaint every cell, and a cell cursor for the pointer and the keyboard.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/PivotBuilder.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
