# Slope chart

> Two-period before/after slopegraph with collision-relaxed labels, directional delta tinting and isolation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.SlopeChart`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/slope-chart
- Canonical markdown: https://awaui.com/arc/components/slope-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/slope-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need two-period before/after slopegraph with collision-relaxed labels, directional delta tinting and isolation.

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
new SlopeChart
{
    Label = "Conversion rate by channel",
    StartLabel = "Q1",
    EndLabel = "Q2",
    HighlightKey = "search",
    ValueFormatter = v => $"{v:0.0}%",
    ChangeFormatter = (d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts",
    Items = channelItems,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | `set` | `configuration` | Optional controlled active/spotlighted item key. |
| `AnimateReveal` | `bool` | `true` | `set` | `configuration` | Plays the staggered left-to-right spring reveal entrance on mount under Full motion. |
| `ColorMode` | `SlopeColorMode` | `Auto` | `set` | `configuration` | Coloring mode: Auto (Directional by default, Neutral when HighlightKey is set), Directional (Success/Danger/Neutral), or Neutral. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle displayed beneath Title. |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Message shown when there are no items (default "No data"). |
| `EndLabel` | `string` | `"After"` | `set` | `configuration` | Heading of the second period column (default "After"). |
| `Height` | `float` | `160` | `set` | `configuration` | Optional explicit chart height in logical pixels. When unset, auto-sizes from PlotHeight or item count. |
| `HighlightKey` | `string?` | `null` | `set` | `configuration` | Draws a story item in Series1 accent; in Auto color mode, softens peer lines into calm TKCode.Arc neutral ink. |
| `IsRankVisible` | `bool` | `true` | `set` | `configuration` | Displays up/down rank arrows and rolling rank deltas beside each end value. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name describing what is measured (e.g. "Conversion rate by channel"). Falls back to Title. |
| `LabelGap` | `double` | `20` | `set` | `configuration` | Minimum vertical gap in px between collision-relaxed labels in each column. |
| `NarrowBreakpoint` | `double` | `440` | `set` | `configuration` | Width below which label typography steps down to TypeXS and side columns narrow. |
| `PlotHeight` | `double` | `NaN (auto)` | `set` | `configuration` | Explicit plot height in px; NaN computes max(200, Items.Count * RowPitch). |
| `RowPitch` | `double` | `44` | `set` | `configuration` | Vertical pixels allocated per item when PlotHeight is auto. |
| `ShowCard` | `bool` | `false` | `set` | `configuration` | Wraps the chart in an Arc panel surface even when Title and Description are empty. |
| `ShowDeltaPill` | `bool` | `true` | `set` | `configuration` | Renders a compact inline delta pill at the midpoint of the spotlighted slope line. |
| `StartLabel` | `string` | `"Before"` | `set` | `configuration` | Heading of the first period column (default "Before"). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional card header title. When set (or ShowCard is true), wraps in an Arc panel card. |
| `Width` | `float` | `560` | `set` | `configuration` | Optional explicit chart width in logical pixels. When unset, fills container width (560 px unconstrained fallback). |
| `Items` | `IReadOnlyList<SlopeItem>` | `[]` | `set` | `data` | Before/after comparison items (Key, Label, Start, End, optional Color). Stable Keys morph seamlessly across dataset updates. |
| `ChangeFormatter` | `Func<double, SlopeItem, string>?` | `null` | `set` | `callback` | Formats the before→after delta in tooltips, pills, and accessible announcements. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Legacy alias for ValueFormatter. |
| `OnActiveChanged` | `Action<string, SlopeItem>?` | `null` | `set` | `callback` | Raised when pointer hover, click pin, or keyboard navigation changes the active item. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats values in columns, tooltips, and announcements (takes precedence over FormatValue). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only current active key state exposed by the component. |
| `Data` | `IReadOnlyList<SlopeItem>` | `not extracted` | `get` | `read-only` | Read-only data state exposed by the component. |
| `PinnedKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only pinned key state exposed by the component. |
| `PlotHeightResolved` | `double` | `not extracted` | `get` | `read-only` | Resolved plot height in logical pixels (excluding the 28 px column header band). |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Live accessible reading for the active item (matches TKCode.Arc 1:1). |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible chart summary in descending end-value order (matches TKCode.Arc 1:1). |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SlopeColorMode` (enum)

Coloring strategy for SlopeChart lines without an explicit Color.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Uses directional semantic colors (Success up / Danger down / Neutral flat) by default, and switches automatically to TKCode.Arc's calm neutral-plus-Series1 palette when HighlightKey is set. |
| `Directional` | `` | `1` | Colors lines semantically by before→after direction (Success up, Danger down, Neutral flat). |
| `Neutral` | `` | `2` | Draws non-highlighted lines in calm neutral ink brightening to Foreground on spotlight (official TKCode.Arc monochrome style). |

### `SlopeItem` (record)

One before/after comparison line in a SlopeChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Accessible name describing what is measured (e.g. "Conversion rate by channel"). Falls back to Title. |
| `Start` | `double` | `` | Numeric value supplied by the consuming application. |
| `End` | `double` | `` | Numeric value supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Two-period before/after slopegraph faithfully ported 1:1 from TKCode.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use SlopeChart to compare 3 to 10 items across exactly two periods when both magnitude and rank changes matter. Keep item Keys stable across period toggles so lines, dots, leaders, and rolling rank numbers morph smoothly. For three or more periods, use LineChart.

## Accessibility and interaction

- Two-period before/after slopegraph faithfully ported 1:1 from TKCode.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Motion

- Two-period before/after slopegraph faithfully ported 1:1 from TKCode.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep item Keys stable across period toggles so lines, dots, leaders, and rolling rank numbers morph smoothly.

## Responsive and platform behavior

- Two-period before/after slopegraph faithfully ported 1:1 from TKCode.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Performance

- Two-period before/after slopegraph faithfully ported 1:1 from TKCode.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Conversion rate by channel

Compare two periods on shared vertical rails with rolling rank badges, story-line HighlightKey emphasis, and smooth 4D morph-spring transitions when switching datasets. Hover, click to pin, or use ↑/↓/←/→/Home/End/Enter/Escape to inspect in end-value order.

````csharp
new SlopeChart
{
    Label = "Conversion rate by channel",
    StartLabel = "Q1",
    EndLabel = "Q2",
    HighlightKey = "search",
    ValueFormatter = v => $"{v:0.0}%",
    ChangeFormatter = (d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts",
    Items = channelItems,
};
````

### Directional delta coloring & click pinning

Without a HighlightKey, SlopeChart colors upward slopes in semantic Success, downward slopes in Danger, and flat items in neutral ink. Click any line or label to pin its spotlight and inline delta pill.

````csharp
new SlopeChart
{
    Title = "Quarterly package adoption (%)",
    Description = "Hover to preview · click or press Enter to pin",
    StartLabel = "Q1 2026",
    EndLabel = "Q4 2026",
    ValueFormatter = v => $"{v:0}%",
    Items = adoptionItems,
    OnActiveChanged = (key, item) => InspectDelta(item),
};
````

### Cluster-centered collision relaxation & elbow leaders

Even when five series start or finish within a few pixels of each other, cluster-centered SlopeLabelLayout.Relax keeps every label separated and draws crisp 3-segment elbow connectors back to each endpoint.

````csharp
new SlopeChart
{
    Title = "Lighthouse performance score",
    Description = "Clustered scores automatically spaced with elbow connectors",
    StartLabel = "Before",
    EndLabel = "After",
    ValueFormatter = v => $"{v:0}",
    Items = clusteredScores,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/SlopeChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
