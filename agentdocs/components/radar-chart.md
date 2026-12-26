# Radar chart

> Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.RadarChart`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/radar-chart
- Canonical markdown: https://awaui.com/arc/components/radar-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/radar-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.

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
new RadarChart
{
    Label = "Staff engineer panel scores",
    AxisDefinitions =
    [
        new RadarAxis("design", "System design"),
        new RadarAxis("delivery", "Delivery"),
        new RadarAxis("debugging", "Debugging"),
        new RadarAxis("mentoring", "Mentoring"),
        new RadarAxis("writing", "Writing"),
        new RadarAxis("product", "Product sense"),
    ],
    Series = [maya, selectedCandidate],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveAxis` | `string?` | `null` | `set` | `configuration` | Controlled active axis key being read, or null. |
| `AnimateOnMount` | `bool` | `true` | `set` | `configuration` | Whether the web blooms from center on mount when motion is enabled (default true). |
| `CompactLabelGap` | `double` | `6` | `set` | `configuration` | Controls the compact label gap setting. |
| `CompactLabelWidth` | `double` | `68` | `set` | `configuration` | Controls the compact label width setting. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Message centered when fewer than 3 axes or no series are present. |
| `FillOpacity` | `double` | `0.18` | `set` | `configuration` | Fill opacity of each series polygon in [0, 1]. |
| `Frameless` | `bool` | `false` | `set` | `configuration` | Omits the outer card chrome for embedding inside custom containers. |
| `GridShape` | `RadarGridShape` | `Circle` | `set` | `configuration` | Concentric Circle rings (default) or Polygon rings with corners on each axis. |
| `IsLegendVisible` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for ShowLegend. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart title announced by assistive technology. |
| `LabelGap` | `double` | `12` | `set` | `configuration` | Controls the label gap setting. |
| `LabelWidth` | `double` | `112` | `set` | `configuration` | Controls the label width setting. |
| `LegendGap` | `double` | `14` | `set` | `configuration` | Controls the legend gap setting. |
| `LineKeyWidth` | `double` | `22` | `set` | `configuration` | Controls the line key width setting. |
| `MarkerRadius` | `double` | `4` | `set` | `configuration` | Controls the marker radius setting. |
| `MaxValue` | `double` | `100` | `set` | `configuration` | Outer ring maximum value (default 100). Overridden by Maximum and Maximum. |
| `Maximum` | `double?` | `null` | `set` | `configuration` | Official Arc alias for MaxValue (value at the outer ring when an axis has no Maximum). |
| `Rings` | `int` | `4` | `set` | `configuration` | Number of concentric rings in the web. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive legend with line keys below the web (default true). Overridden by IsLegendVisible when set. |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the comparative floating multi-series tooltip when hovering or focusing axes (default true). |
| `Size` | `float` | `320` | `set` | `configuration` | Largest diameter of the web in logical pixels; automatically shrinks so exterior labels never clip. |
| `StrokeThickness` | `double` | `2` | `set` | `configuration` | Controls the stroke thickness setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional visible title rendered above the chart. |
| `TooltipGap` | `double` | `10` | `set` | `configuration` | Controls the tooltip gap setting. |
| `Axes` | `IReadOnlyList<string>` | `[]` | `set` | `data` | Simple axis label strings clockwise from top (legacy backwards-compatible API). When AxisDefinitions is set, AxisDefinitions takes precedence. |
| `AxisDefinitions` | `IReadOnlyList<RadarAxis>?` | `null` | `set` | `data` | Official Arc axis definitions with stable Key, display Label, and optional per-axis Maximum. |
| `Series` | `IReadOnlyList<RadarSeries>` | `[]` | `set` | `data` | Profiles in drawing, color, and line-key order. Replacing a slot morphs its vertices on a bouncing spring. |
| `ActiveAxisChanged` | `Action<RadarChartActiveAxisChangedEventArgs>?` | `null` | `set` | `callback` | Raised when the axis being read changes (official Arc event signature). |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Simple value formatter (legacy API). Overridden by ValueFormatter when set. |
| `OnActiveAxisChanged` | `Action<string, RadarAxis>?` | `null` | `set` | `callback` | Convenience callback raised when the active reading axis changes. |
| `ValueFormatter` | `Func<double, RadarAxis, string>?` | `null` | `set` | `callback` | Official Arc axis-aware formatter receiving both the raw value and its RadarAxis. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveAxisIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active axis index state exposed by the component. |
| `AxisPositionValue` | `double` | `not extracted` | `get` | `read-only` | Read-only axis position value state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentActiveAxis` | `string?` | `not extracted` | `get` | `read-only` | Read-only current active axis state exposed by the component. |
| `CurrentLabelGap` | `double` | `not extracted` | `get` | `read-only` | Read-only current label gap state exposed by the component. |
| `DimValue` | `double` | `not extracted` | `get` | `read-only` | Read-only dim value state exposed by the component. |
| `ForwardSeriesKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only forward series key state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `MarkerFadeValue` | `double` | `not extracted` | `get` | `read-only` | Read-only marker fade value state exposed by the component. |
| `MorphValue` | `double` | `not extracted` | `get` | `read-only` | Read-only morph value state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Accessible readout for the active axis, or null when no axis is active. |
| `RevealFadeValue` | `double` | `not extracted` | `get` | `read-only` | Read-only reveal fade value state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible summary listing every profile's value on every axis (1:1 with TKCode.Arc). |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip presence state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only tooltip rect state exposed by the component. |
| `UnfoldValue` | `double` | `not extracted` | `get` | `read-only` | Read-only unfold value state exposed by the component. |
| `WebCenter` | `Point` | `not extracted` | `get` | `read-only` | Read-only web center state exposed by the component. |
| `WebRadius` | `double` | `not extracted` | `get` | `read-only` | Read-only web radius state exposed by the component. |
| `WebRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only web rect state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RadarAxis` (record)

One measure of a RadarChart; axes run clockwise from the top in the order given.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Key of the axis being read, or null when the reading was cleared. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Maximum` | `double?` | `` | Structured data supplied by the consuming application. |

### `RadarChartActiveAxisChangedEventArgs` (class)

Arguments raised when the active reading axis of a RadarChart changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string?` | `` | Key of the axis being read, or null when the reading was cleared. |
| `Axis` | `RadarAxis?` | `` | The axis being read, or null. |
| `AxisIndex` | `int` | `` | Zero-based index of the active axis, or -1 when cleared. |

### `RadarGridShape` (enum)

How the concentric guide rings of a RadarChart are drawn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Circle` | `` | `0` | Concentric circles (official Arc default). |
| `Polygon` | `` | `1` | Concentric polygons with one corner on each axis. |

### `RadarSeries` (record)

Data series plotted on an Arc Pro RadarChart: a closed profile with a value per axis. Supports both legacy positional values (`new RadarSeries(id, label, [..])`) and official Arc axis-keyed values (`new RadarSeries(key, label, dictionary)`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Values` | `IReadOnlyList<double>` | `` | Raw values per axis (NaN when missing), used for tooltip and accessibility readings. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `AxisValues` | `IReadOnlyDictionary<string, double>?` | `` | Optional axis-keyed values map (used when constructed from key-value pairs). |
| `Key` | `string` | `` | Key of the axis being read, or null when the reading was cleared. |

## Implementation notes

Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke &amp; gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation &amp; series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

Use RadarChart to compare 2–3 profiles across 5–8 independent measures (skill assessments, product comparisons, before/after reviews). For exact ranking on one measure use BarChart; for change over time use LineChart; for parts of a whole use DonutChart.

## Accessibility and interaction

- Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke &amp; gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation &amp; series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke &amp; gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation &amp; series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke &amp; gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation &amp; series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke &amp; gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation &amp; series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Staff engineer panel scores

Official Arc preview (TeamSkills): switch between Theo, Ines, and Kofi to morph the second profile on a gently bouncing spring, sweep the web or use arrow keys to read each axis with gliding markers and a non-occluding comparison tooltip, hover a legend entry to isolate a profile, or click to toggle visibility.

````csharp
new RadarChart
{
    Label = "Staff engineer panel scores",
    AxisDefinitions =
    [
        new RadarAxis("design", "System design"),
        new RadarAxis("delivery", "Delivery"),
        new RadarAxis("debugging", "Debugging"),
        new RadarAxis("mentoring", "Mentoring"),
        new RadarAxis("writing", "Writing"),
        new RadarAxis("product", "Product sense"),
    ],
    Series = [maya, selectedCandidate],
};
````

### Polygonal grid & stronger fills

Official Arc PolygonGrid demo: GridShape = RadarGridShape.Polygon draws concentric pentagons with corners on each axis, paired with 5 rings, FillOpacity = 0.32, Maximum = 10, and distinct solid/dashed line keys.

````csharp
new RadarChart
{
    Label = "Two hiking routes, scored out of ten",
    GridShape = RadarGridShape.Polygon,
    Rings = 5,
    FillOpacity = 0.32,
    Maximum = 10,
    Size = 280,
    AxisDefinitions = hikingAxes,
    Series = [ridgeLoop, valleyPath],
};
````

### Per-axis scales & custom units

Official Arc ProductCompare demo: each axis defines its own Maximum (30 h, 256 GB, 300 ppi, 100, 10) and ValueFormatter attaches the matching unit in the comparative tooltip across three profiles with solid, dashed, and dotted line keys.

````csharp
new RadarChart
{
    Label = "Note-taking tablets compared",
    AxisDefinitions =
    [
        new RadarAxis("battery", "Battery life", 30),
        new RadarAxis("storage", "Storage", 256),
        new RadarAxis("screen", "Screen sharpness", 300),
        new RadarAxis("pen", "Pen response", 100),
        new RadarAxis("value", "Value for money", 10),
    ],
    Series = [fernpad2, quillboxAir, marloNote],
    ValueFormatter = (value, axis) => axis.Key switch
    {
        "battery" => $"{value:0} h",
        "storage" => $"{value:0} GB",
        "screen" => $"{value:0} ppi",
        "pen" => $"{value:0} / 100",
        _ => $"{value:0.0} / 10",
    },
};
````

### Compact & empty states

Below 360px wide, RadarChart automatically tightens its label gap to 6px and wraps exterior axis labels onto two lines. With fewer than three axes or no series, it centers EmptyLabel and hides the legend.

````csharp
new RadarChart
{
    Title = "Awaiting scores",
    EmptyLabel = "No data",
    AxisDefinitions = teamSkillAxes,
    Series = [],
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](https://awaui.com/arc/components/race-bar-chart.md): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/RadarChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
