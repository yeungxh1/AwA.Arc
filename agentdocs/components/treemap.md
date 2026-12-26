# Treemap

> Squarified hierarchical treemap with drill-down navigation, breadcrumb trail and proportional tiles.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.Treemap`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/treemap
- Canonical markdown: https://awaui.com/arc/components/treemap.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/treemap (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need squarified hierarchical treemap with drill-down navigation, breadcrumb trail and proportional tiles.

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
new Treemap
{
    Label = "Revenue",
    ColorLabel = "Growth",
    ValueFormatter = v => $"${v:#,0}K",
    ColorFormatter = v => $"{(v >= 0 ? "+" : "−")}{Math.Abs(v):0}%",
    Root = revenueTree,
    OnFocusedNodeChanged = (id, node) => status = $"In view: {node?.Label}",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | `set` | `configuration` | When true, plays the 0.9 s largest-first wave reveal on initial mount. |
| `ColorDomainMaximum` | `double` | `NaN` | `set` | `configuration` | Optional upper bound for the shading domain (NaN derives from leaves). |
| `ColorDomainMinimum` | `double` | `NaN` | `set` | `configuration` | Optional lower bound for the shading domain (NaN derives from leaves). |
| `ColorLabel` | `string?` | `null` | `set` | `configuration` | Enables the 5-step OKLab shading channel and stepped swatch scale beneath the stage. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle rendered beneath Title. |
| `EmptyLabel` | `string` | `"No data yet"` | `set` | `configuration` | Centered prompt rendered when the tree has no positive leaf values. |
| `FigureGap` | `float` | `12` | `set` | `configuration` | Vertical spacing between breadcrumb bar, stage, and color scale (default 12). |
| `FocusedNodeId` | `string?` | `null` | `set` | `configuration` | Id of the branch currently filling the view (null = root). |
| `Height` | `float` | `420` | `set` | `configuration` | Backwards-compatible alias for PlotHeight. |
| `Label` | `string?` | `null` | `set` | `configuration` | Measure name announced to assistive technology and used as the first breadcrumb with Items. |
| `PlotHeight` | `float` | `420` | `set` | `configuration` | Height of the tile stage in logical pixels (default 420, matching TKCode.Arc). |
| `Root` | `TreemapNode?` | `null` | `set` | `configuration` | The root node of the hierarchy (TKCode.Arc canonical name; wins over RootNode and Items). |
| `RootNode` | `TreemapNode?` | `null` | `set` | `configuration` | Backwards-compatible alias for Root. |
| `ShowFrame` | `bool?` | `null` | `set` | `configuration` | Whether to render an outer bordered panel card (defaults to true when Title/Description is set). |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the stepped 5-swatch OKLab color scale legend when color shading is enabled (default true). |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the floating tabular tooltip when hovering or focusing tiles (default true). |
| `StageRadius` | `float` | `12` | `set` | `configuration` | Corner radius of the tile stage (default 12). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional visible heading rendered above the breadcrumb bar. |
| `Width` | `float` | `0 (auto)` | `set` | `configuration` | Optional fixed stage width in logical pixels; 0 fills the container responsively. |
| `Items` | `IReadOnlyList<TreemapNode>?` | `null` | `set` | `data` | Inline top-level nodes wrapped in a synthetic root labeled by Label when Root is unset. |
| `ColorFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats the shading measure in the tooltip and footer scale. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Backwards-compatible alias for ValueFormatter. |
| `OnFocusedNodeChanged` | `Action<string, TreemapNode>?` | `null` | `set` | `callback` | Invoked whenever drill-down or breadcrumb/keyboard zoom changes the node in view. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats tile values (TKCode.Arc canonical name; falls back to FormatValue then en-US grouped). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TreemapNode` (record)

Hierarchical node of a Treemap: a leaf with a value, or a branch summing its children.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Chart name &amp; first breadcrumb when using Items. |
| `Value` | `double?` | `` | Primary value carried by the model. |
| `ColorValue` | `double?` | `` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreemapNode>?` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use Treemap to show how a whole divides across a 2–3 level hierarchy where many leaves would overwhelm a bar chart, and optionally pair tile area with a directional second measure (such as YoY growth) via ColorLabel. Keep top-level branches to 4 or fewer so Series 1–4 hues stay distinct, and preserve stable node IDs across data updates so tiles morph smoothly in place.

## Accessibility and interaction

- Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Motion

- Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep top-level branches to 4 or fewer so Series 1–4 hues stay distinct, and preserve stable node IDs across data updates so tiles morph smoothly in place.

## Responsive and platform behavior

- Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Performance

- Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Revenue by region

Click a region or country to drill down on a single 0.62 s affine spring; use the breadcrumb, Escape, or Backspace to zoom back out. Switch between Revenue and Seats to watch tiles with matching IDs morph smoothly in place while Growth deepens each tile across 5 OKLab steps.

````csharp
new Treemap
{
    Label = "Revenue",
    ColorLabel = "Growth",
    ValueFormatter = v => $"${v:#,0}K",
    ColorFormatter = v => $"{(v >= 0 ? "+" : "−")}{Math.Abs(v):0}%",
    Root = revenueTree,
    OnFocusedNodeChanged = (id, node) => status = $"In view: {node?.Label}",
};
````

### One-level flat items

Without ColorLabel, every leaf renders at a uniform 34% OKLab mix into Surface. The first four items take Series 1–4 in order while a fifth and sixth stay neutral rather than reusing a hue.

````csharp
new Treemap
{
    Label = "Storage by folder",
    PlotHeight = 260,
    Items =
    [
        new TreemapNode("photos", "Photos", 48),
        new TreemapNode("video", "Video", 112),
        new TreemapNode("docs", "Documents", 12),
        new TreemapNode("music", "Music", 26),
        new TreemapNode("apps", "Applications", 64),
        new TreemapNode("other", "Other", 9),
    ],
};
````

### Q2 2026 finance review

A two-level quarterly review sized by revenue ($K) and shaded by year-over-year growth (%). Negative growth (United Kingdom, −2%) reads cleanly at the light end of the scale, while narrow tiles hide their inline label and stay inspectable in the floating tabular tooltip.

````csharp
new Treemap
{
    Label = "Revenue, $K, Q2 2026",
    ColorLabel = "Growth, %",
    PlotHeight = 320,
    Items = financeQ2Regions,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/Treemap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
