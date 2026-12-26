# Heatmap

> Generic 2D category matrix heatmap with dense/sparse data, sequential/diverging/OKLCH scales, legend band filtering and SVG/PNG export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.Heatmap`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/heatmap
- Canonical markdown: https://awaui.com/arc/components/heatmap.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need generic 2D category matrix heatmap with dense/sparse data, sequential/diverging/OKLCH scales, legend band filtering and SVG/PNG export.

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
new Heatmap
{
    Title = "P95 Latency (ms)",
    XLabels = ["Mon", "Tue", "Wed", "Thu", "Fri"],
    YLabels = ["API", "Auth", "Billing"],
    Values = matrix,
    ColorScale = HeatmapColorScale.Sequential,
    ShowCellValues = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CellGap` | `float` | `2` | `set` | `configuration` | Spacing between adjacent cells in logical pixels (default 2). |
| `CellHeight` | `float` | `36` | `set` | `configuration` | Target height of each matrix cell in logical pixels (default 36). |
| `CellRadius` | `float` | `4` | `set` | `configuration` | Corner radius of matrix cells in logical pixels (default 4). |
| `CenterValue` | `double?` | `null` | `set` | `configuration` | Optional midpoint value for Diverging. |
| `ColorScale` | `HeatmapColorScale` | `Sequential` | `set` | `configuration` | Sequential, Diverging, or OKLCH ThemePalette. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle rendered beneath Title. |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Text displayed when a matrix has no rows or columns. |
| `HighColor` | `Color?` | `null` | `set` | `configuration` | Optional high-end color override. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name for the grid (falls back to Title or "Heatmap"). |
| `LowColor` | `Color?` | `null` | `set` | `configuration` | Optional low-end color override. |
| `MaxValue` | `double?` | `null` | `set` | `configuration` | Optional explicit upper bound for the color domain. |
| `MidColor` | `Color?` | `null` | `set` | `configuration` | Optional midpoint color override (used by Diverging). |
| `MinValue` | `double?` | `null` | `set` | `configuration` | Optional explicit lower bound for the color domain. |
| `MissingColor` | `Color?` | `null` | `set` | `configuration` | Optional fill color for missing (null/NaN) cells. |
| `MissingValueLabel` | `string` | `"No data"` | `set` | `configuration` | Label shown for missing (null/NaN) cells in tooltips and announcements. |
| `SelectedCell` | `ValueTuple<int, int>?` | `null` | `set` | `configuration` | Controls the selected cell setting. |
| `ShowCard` | `bool?` | `null` | `set` | `configuration` | Optional card frame wrapper; defaults to true when Title or Description is set. |
| `ShowCellValues` | `bool` | `false` | `set` | `configuration` | Draws formatted values inside cells with contrast-aware ink. |
| `ShowColumnLabels` | `bool` | `true` | `set` | `configuration` | Shows X-axis column labels above the matrix (default true). |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive color-scale legend range bar below the matrix (default true). |
| `ShowRowLabels` | `bool` | `true` | `set` | `configuration` | Shows Y-axis row labels left of the matrix (default true). |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the hover/focus tooltip readout card (default true). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional card heading rendered above the heatmap. |
| `Width` | `float` | `0` | `set` | `configuration` | Optional fixed width in logical pixels (0 fills container width). |
| `Cells` | `IReadOnlyList<HeatmapCell>?` | `null` | `set` | `data` | Sparse cell overrides. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | `set` | `data` | Optional custom color stops (length >= 2 overrides the preset scale stops). |
| `Values` | `IReadOnlyList<IReadOnlyList<double?>>?` | `null` | `set` | `data` | Dense 2D matrix values (null/NaN render as missing). |
| `XLabels` | `IReadOnlyList<string>` | `[]` | `set` | `data` | Column (X-axis) category labels. |
| `YLabels` | `IReadOnlyList<string>` | `[]` | `set` | `data` | Row (Y-axis) category labels. |
| `FormatTooltip` | `Func<HeatmapCellInfo, string>?` | `null` | `set` | `callback` | Optional custom tooltip formatter receiving HeatmapCellInfo. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom numeric formatter for cell labels and legend ticks. |
| `OnCellHovered` | `Action<HeatmapCellInfo>?` | `null` | `set` | `callback` | Raised when the hovered/focused cell changes (null when cleared). |
| `OnCellSelected` | `Action<HeatmapCellInfo>?` | `null` | `set` | `callback` | Raised when a user selects a cell via click, Enter, or Space. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedCell` | `ValueTuple<int, int>?` | `not extracted` | `get` | `read-only` | Read-only current selected cell state exposed by the component. |
| `FocusedCell` | `ValueTuple<int, int>?` | `not extracted` | `get` | `read-only` | Read-only focused cell state exposed by the component. |
| `HighlightedBand` | `int?` | `not extracted` | `get` | `read-only` | Read-only highlighted band state exposed by the component. |
| `HoveredCell` | `ValueTuple<int, int>?` | `not extracted` | `get` | `read-only` | Read-only hovered cell state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `Model` | `HeatmapModel` | `not extracted` | `get` | `read-only` | Read-only model state exposed by the component. |
| `PinnedBand` | `int?` | `not extracted` | `get` | `read-only` | Read-only pinned band state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Read-only reading state exposed by the component. |
| `TooltipPrimary` | `string?` | `not extracted` | `get` | `read-only` | Read-only tooltip primary state exposed by the component. |
| `TooltipSecondary` | `string?` | `not extracted` | `get` | `read-only` | Read-only tooltip secondary state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `HeatmapCell` (record)

Sparse cell entry for Cells.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |
| `Value` | `double?` | `` | Primary value carried by the model. |
| `Label` | `string?` | `` | Display label shown in the UI. |

### `HeatmapCellInfo` (record)

Resolved metadata for a cell in Heatmap (used by tooltips and callbacks).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowLabel` | `string` | `` | Text data supplied by the consuming application. |
| `ColumnLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `double?` | `` | Primary value carried by the model. |
| `Normalized` | `double?` | `` | Structured data supplied by the consuming application. |
| `CustomLabel` | `string?` | `` | Text data supplied by the consuming application. |

### `HeatmapColorScale` (enum)

Color ramp strategy for the generic 2D matrix Heatmap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sequential` | `` | `0` | Perceptually uniform single-direction OKLab ramp from low neutral/tint to high accent. |
| `Diverging` | `` | `1` | Three-stop OKLab diverging ramp centered on CenterValue (or 0 when domain spans zero). |
| `ThemePalette` | `` | `2` | Multi-stop OKLab ramp across the active theme's `Series1..Series4` palette (or Palette). |

### `HeatmapModel` (class)

Resolved dense 2D matrix model for Heatmap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `XLabels` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `YLabels` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Columns` | `int` | `` | Numeric value supplied by the consuming application. |
| `Rows` | `int` | `` | Numeric value supplied by the consuming application. |
| `Min` | `double` | `` | Numeric value supplied by the consuming application. |
| `Max` | `double` | `` | Numeric value supplied by the consuming application. |
| `Center` | `double` | `` | Numeric value supplied by the consuming application. |
| `HasValues` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Scale` | `HeatmapColorScale` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Generic 2D category matrix Heatmap supporting arbitrary X×Y labels, dense or sparse numeric values with explicit missing-value handling, sequential / diverging / OKLCH theme color scales, contrast-aware optional cell value labels, interactive color-scale legend band filtering, hover/focus tooltip (FormatTooltip), selection callbacks, full keyboard grid navigation, WAI-ARIA semantics, Light/Dark reactivity, and standalone SVG / pure-C# PNG export via IChartExportable.

## Accessibility and interaction

- Generic 2D category matrix Heatmap supporting arbitrary X×Y labels, dense or sparse numeric values with explicit missing-value handling, sequential / diverging / OKLCH theme color scales, contrast-aware optional cell value labels, interactive color-scale legend band filtering, hover/focus tooltip (FormatTooltip), selection callbacks, full keyboard grid navigation, WAI-ARIA semantics, Light/Dark reactivity, and standalone SVG / pure-C# PNG export via IChartExportable.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Generic 2D category matrix Heatmap supporting arbitrary X×Y labels, dense or sparse numeric values with explicit missing-value handling, sequential / diverging / OKLCH theme color scales, contrast-aware optional cell value labels, interactive color-scale legend band filtering, hover/focus tooltip (FormatTooltip), selection callbacks, full keyboard grid navigation, WAI-ARIA semantics, Light/Dark reactivity, and standalone SVG / pure-C# PNG export via IChartExportable.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Service latency matrix

Generic 2D category heatmap with sequential scale, explicit missing cells, contrast-aware cell labels, interactive legend bands, and SVG/PNG export.

````csharp
new Heatmap
{
    Title = "P95 Latency (ms)",
    XLabels = ["Mon", "Tue", "Wed", "Thu", "Fri"],
    YLabels = ["API", "Auth", "Billing"],
    Values = matrix,
    ColorScale = HeatmapColorScale.Sequential,
    ShowCellValues = true,
};
````

### Diverging variance scale

Highlight positive and negative variance symmetrically around CenterValue = 0.

````csharp
new Heatmap
{
    ColorScale = HeatmapColorScale.Diverging,
    CenterValue = 0.0,
    ShowCellValues = true,
    FormatValue = v => $"{v:+0.0;-0.0;0}%",
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/Heatmap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
