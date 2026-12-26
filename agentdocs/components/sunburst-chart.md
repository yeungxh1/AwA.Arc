# Sunburst

> Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.SunburstChart`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/sunburst-chart
- Canonical markdown: https://awaui.com/arc/components/sunburst-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/sunburst (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.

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
new SunburstChart
{
    Label = "Larkspur Ferries annual costs",
    ValueFormatter = v => $"${v:#,0}K",
    Root = new SunburstNode("all", "All costs", children:
    [
        new SunburstNode("fleet", "Fleet", children:
        [
            new SunburstNode("fuel", "Fuel", children:
            [
                new SunburstNode("diesel", "Diesel", 1240),
                new SunburstNode("shore-power", "Shore power", 180),
            ]),
            new SunburstNode("upkeep", "Upkeep", children:
            [
                new SunburstNode("dry-dock", "Dry dock", 640),
                new SunburstNode("engine-overhaul", "Engine overhaul", 410),
                new SunburstNode("spare-parts", "Spare parts", 155),
            ]),
        ]),
        // ... People, Terminals, Digital
    ]),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultFocusedId` | `string?` | `null` | `set` | `configuration` | Initial focused node id for uncontrolled usage. |
| `Depth` | `int` | `3` | `set` | `configuration` | Maximum number of concentric rings visible at once (at least 1). |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data yet"` | `set` | `configuration` | Message centered inside the empty ring when the total value is zero. |
| `FocusedId` | `string?` | `null` | `set` | `configuration` | Controlled centre node id (null = root; leaf resolves to parent; unknown resolves to root). |
| `Frameless` | `bool` | `false` | `set` | `configuration` | When true, omits the default card border/background/shadow so the chart embeds seamlessly. |
| `HoleRatio` | `double` | `0.30` | `set` | `configuration` | Centre hole radius as a fraction of the outer ring radius. |
| `IsLegendVisible` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for ShowLegend. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name and first breadcrumb label when using inline Items. |
| `Root` | `SunburstNode?` | `null` | `set` | `configuration` | Root of the hierarchy tree; its Label names the first breadcrumb. Wins over Items. |
| `RootLabel` | `string` | `"All teams"` | `set` | `configuration` | Fallback root breadcrumb label when Root and Label are not set (default "All teams"). |
| `SegmentCorner` | `double` | `3.0` | `set` | `configuration` | Corner fillet radius in pixels for every annular sector. |
| `SegmentGap` | `double` | `2.0` | `set` | `configuration` | Parallel pixel gap between neighbouring segments radially and angularly. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Whether the synchronized legend of the centre's children is shown (default true). Overridden by IsLegendVisible. |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the floating 3-row tooltip when hovering or focusing segments (default true). |
| `Size` | `float` | `340` | `set` | `configuration` | Ring diameter in logical pixels (clamped to [120, 640]). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional visible title rendered above the chart. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit label (retained for backwards compatibility). |
| `Items` | `IReadOnlyList<SunburstNode>` | `[]` | `set` | `data` | Top-level nodes wrapped under a synthetic root named by Label/RootLabel when Root is null. |
| `FocusedIdChanged` | `Action<SunburstFocusedIdChangedEventArgs>?` | `null` | `set` | `callback` | Raised on every centre change with Id, PreviousId, Node, and ChangeSource. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Formats values in the centre, legend, tooltip, and accessible reading (legacy name). |
| `OnFocusedIdChanged` | `Action<string, SunburstNode>?` | `null` | `set` | `callback` | Convenience callback raised when the centre changes: (focusedIdOrNull, centerNode). |
| `OnNodeClick` | `Action<SunburstNode>?` | `null` | `set` | `callback` | Callback raised when a segment or legend row is clicked. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Official Arc alias for FormatValue. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active node id state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CenterPoint` | `Point` | `not extracted` | `get` | `read-only` | Read-only center point state exposed by the component. |
| `CurrentCenterNode` | `SunburstNode` | `not extracted` | `get` | `read-only` | Read-only current center node state exposed by the component. |
| `CurrentFocusedId` | `string?` | `not extracted` | `get` | `read-only` | Read-only current focused id state exposed by the component. |
| `DimValue` | `double` | `not extracted` | `get` | `read-only` | Read-only dim value state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `LabelFadeValue` | `double` | `not extracted` | `get` | `read-only` | Read-only label fade value state exposed by the component. |
| `Reading` | `string` | `not extracted` | `get` | `read-only` | Read-only reading state exposed by the component. |
| `RingRadius` | `double` | `not extracted` | `get` | `read-only` | Read-only ring radius state exposed by the component. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip presence state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SunburstFocusChangeSource` (enum)

What moved the centre of a SunburstChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Code` | `` | `0` | FocusedId was set from code or a binding. |
| `Segment` | `` | `1` | A segment was clicked or tapped, or the keyboard moved through the rings. |
| `Breadcrumb` | `` | `2` | A breadcrumb was chosen. |
| `Legend` | `` | `3` | A legend row was chosen. |
| `Center` | `` | `4` | The centre was clicked or tapped, or Escape or Backspace zoomed out. |

### `SunburstFocusedIdChangedEventArgs` (class)

Arguments of FocusedIdChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Id of the node now at the centre (the root's own id at the root). |
| `PreviousId` | `string` | `` | Id of the node that was at the centre. |
| `Node` | `SunburstNode` | `` | The node now at the centre. |
| `ChangeSource` | `SunburstFocusChangeSource` | `` | What moved the centre. |

### `SunburstNode` (record)

Hierarchical node in an Arc SunburstChart: a leaf with a value, or a branch whose value is the sum of its children.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Id of the node now at the centre (the root's own id at the root). |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<SunburstNode>?` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

Use SunburstChart when a total divides across 2 to 4 hierarchical levels and both top-level groups and nested sub-parts matter on one circle (budget breakdowns, storage trees, cloud spend). Use DonutChart for a single level, Treemap when many small leaves all need visible labels, and BarChart when close values must be compared precisely.

## Accessibility and interaction

- Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Annual cost breakdown

Official Arc CostBreakdown preview: three concentric rings showing Larkspur Ferries annual costs. Click any branch segment or legend row to zoom smoothly on a shared spring, click the centre or breadcrumb to zoom back out, and hover any segment to spotlight its root-to-leaf ancestor chain.

````csharp
new SunburstChart
{
    Label = "Larkspur Ferries annual costs",
    ValueFormatter = v => $"${v:#,0}K",
    Root = new SunburstNode("all", "All costs", children:
    [
        new SunburstNode("fleet", "Fleet", children:
        [
            new SunburstNode("fuel", "Fuel", children:
            [
                new SunburstNode("diesel", "Diesel", 1240),
                new SunburstNode("shore-power", "Shore power", 180),
            ]),
            new SunburstNode("upkeep", "Upkeep", children:
            [
                new SunburstNode("dry-dock", "Dry dock", 640),
                new SunburstNode("engine-overhaul", "Engine overhaul", 410),
                new SunburstNode("spare-parts", "Spare parts", 155),
            ]),
        ]),
        // ... People, Terminals, Digital
    ]),
};
````

### Controlled focus

Official Arc ControlledFocus demo: bind FocusedId and listen to FocusedIdChanged to jump between branches from external buttons while staying synced with segment, centre, breadcrumb, and legend clicks.

````csharp
new SunburstChart
{
    Label = "Library loans this month",
    Size = 300,
    ValueFormatter = v => $"{v:#,0} loans",
    Root = libraryLoansRoot,
    FocusedId = focusedId,
    FocusedIdChanged = e => status = $"Centre: {e.Node.Label} (from {e.ChangeSource}, was {e.PreviousId})",
};
````

### Custom depth, inline nodes & empty state

Official Arc CustomDepth demo: Depth=2 shows two rings at a time and grows them to fill the circle when drilling deeper; IsLegendVisible=false gives full width to the ring. When total is zero, the chart renders a muted empty ring centered on EmptyLabel.

````csharp
new SunburstChart
{
    Label = "Storage by folder, GB",
    Depth = 2,
    Size = 280,
    IsLegendVisible = false,
    Items = storageByFolderItems,
};
````

## Related

- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](https://awaui.com/arc/components/race-bar-chart.md): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/SunburstChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
