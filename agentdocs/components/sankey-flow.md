# Sankey flow

> Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.SankeyFlow`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/sankey-flow
- Canonical markdown: https://awaui.com/arc/components/sankey-flow.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/sankey-flow (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.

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
new SankeyFlow
{
    Label = "Lumen Notes trials, third quarter",
    Columns = ["Channel", "Onboarding", "Outcome"],
    Unit = " trials",
    TotalLabel = "all trials",
    Nodes = TrialNodes,
    Links = TrialQ3Links,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No flows yet"` | `set` | `configuration` | Centered message shown when there are no positive flows. |
| `FigureGap` | `double` | `10` | `set` | `configuration` | Gap between headers/plot and plot/toggle in logical pixels (default 10). |
| `Frameless` | `bool` | `false` | `set` | `configuration` | When true, omits the outer card border/background/shadow so the diagram embeds cleanly inside custom layouts. |
| `Height` | `float` | `340` | `set` | `configuration` | Plot height in logical pixels (default 340). Overridden by PlotHeight when set. |
| `IsParticleToggleVisible` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for ShowParticleToggle. Reduced/Off motion hides the switch. |
| `IsParticlesEnabled` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for Particles. Reduced/Off motion never draws particles. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name for assistive technology (falls back to Title or "Flow chart"). |
| `NodeGap` | `double` | `14` | `set` | `configuration` | Space between neighbouring nodes in a column in logical pixels (default 14). |
| `NodeRadius` | `double` | `3` | `set` | `configuration` | Corner radius of a node bar in logical pixels (default 3). |
| `NodeThickness` | `double` | `12` | `set` | `configuration` | Thickness of a node bar along the flow in logical pixels (default 12). |
| `ParticleRadius` | `double` | `1.75` | `set` | `configuration` | Radius of each drifting particle in logical pixels (default 1.75). |
| `ParticleToggleLabel` | `string` | `"Particles"` | `set` | `configuration` | Accessible label text for the particle switch. |
| `Particles` | `bool` | `true` | `set` | `configuration` | Whether particles drift along the ribbons (default true). Overridden by IsParticlesEnabled when set. |
| `PlotHeight` | `double?` | `null` | `set` | `configuration` | Official Arc alias for Height (plot height in logical pixels). |
| `ShowLegend` | `bool` | `false` | `set` | `configuration` | Shows a compact node legend strip below the flow diagram (default false). |
| `ShowParticleToggle` | `bool` | `true` | `set` | `configuration` | Shows the switch that toggles drifting particles (default true). Overridden by IsParticleToggleVisible when set. |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the floating tabular tooltip when tracing nodes or ribbons (default true). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional visible title rendered above the diagram. |
| `TotalLabel` | `string` | `"the total"` | `set` | `configuration` | Names the whole in tooltip & accessible share readouts (e.g. "42% of all trials"). |
| `Unit` | `string?` | `null` | `set` | `configuration` | Suffix appended after formatted values, such as " trials", " kWh", or "k". |
| `Columns` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Stage headers printed above each column (or above each row in upright layout below 420 px). |
| `Links` | `IReadOnlyList<SankeyLink>?` | `[]` | `set` | `data` | Directed weighted flows. Unknown endpoints become implicit nodes; duplicate pairs sum; non-positive values and self-loops are ignored. |
| `Nodes` | `IReadOnlyList<SankeyNode>?` | `[]` | `set` | `data` | Stage nodes with stable Id, Label, optional explicit Column (null = longest-path auto-column), and optional Color. |
| `OnNodeClick` | `Action<SankeyNode>?` | `null` | `set` | `callback` | Raised when a node is clicked or activated via keyboard Enter/Space. |
| `ParticlesChanged` | `Action<SankeyFlowParticlesChangedEventArgs>?` | `null` | `set` | `callback` | Raised when particle flow is toggled on or off. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Custom numeric formatter overriding grouped en-US numbers + Unit. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveTrace` | `SankeyFlowTrace?` | `not extracted` | `get` | `read-only` | Read-only active trace state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentParticlesEnabled` | `bool` | `not extracted` | `get` | `read-only` | Read-only current particles enabled state exposed by the component. |
| `DimValue` | `double` | `not extracted` | `get` | `read-only` | Read-only dim value state exposed by the component. |
| `IsDrawingParticles` | `bool` | `not extracted` | `get` | `read-only` | Read-only is drawing particles state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |
| `IsToggleShown` | `bool` | `not extracted` | `get` | `read-only` | Read-only is toggle shown state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `IsUpright` | `bool` | `not extracted` | `get` | `read-only` | Read-only is upright state exposed by the component. |
| `KeyNode` | `int` | `not extracted` | `get` | `read-only` | Read-only key node state exposed by the component. |
| `Model` | `SankeyFlowModel` | `not extracted` | `get` | `read-only` | Read-only model state exposed by the component. |
| `ParticleClock` | `double` | `not extracted` | `get` | `read-only` | Read-only particle clock state exposed by the component. |
| `ParticleKeepOutCount` | `int` | `not extracted` | `get` | `read-only` | Read-only particle keep out count state exposed by the component. |
| `Placement` | `SankeyFlowPlacement?` | `not extracted` | `get` | `read-only` | Read-only placement state exposed by the component. |
| `PourValue` | `double` | `not extracted` | `get` | `read-only` | Read-only pour value state exposed by the component. |
| `ProgressValue` | `double` | `not extracted` | `get` | `read-only` | Read-only progress value state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Read-only reading state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible summary: total flow and every node's value &amp; share, or the empty label. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip presence state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only tooltip rect state exposed by the component. |
| `Traced` | `SankeyTraceTarget?` | `not extracted` | `get` | `read-only` | Read-only traced state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SankeyFlowModel` (class)

Pure, deterministic Sankey graph resolver ported 1:1 from `TKCode.Arc.SankeyFlowModel`: unknown link ends become implicit nodes, duplicate pairs accumulate, self-loops and non-positive/non-finite values are dropped, cycles are broken via SankeyLayeredGraph, columns follow the longest path, and proportional upstream+downstream traces stop cycles after one lap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<SankeyFlowModelNode>` | `` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<SankeyFlowModelLink>` | `` | Collection data supplied by the consuming application. |
| `ColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `` | What enters the journey: the outflow of every node that nothing flows into (ignoring back-edges). |
| `Columns` | `int[][]` | `` | Node indices per column, ordered by initial barycenter seed. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SankeyFlowModelLink` (class)

A resolved directed flow; IsBack marks a cycle-closing link.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Source` | `int` | `` | Numeric value supplied by the consuming application. |
| `Target` | `int` | `` | Numeric value supplied by the consuming application. |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `double` | `` | Primary value carried by the model. |
| `IsBack` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SankeyFlowModelNode` (class)

A resolved Sankey node with accumulated flows, assigned column, and optional explicit color.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `ExplicitColumn` | `int?` | `` | Structured data supplied by the consuming application. |
| `ExplicitColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `SourceNode` | `SankeyNode?` | `` | Structured data supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |
| `In` | `double` | `` | Numeric value supplied by the consuming application. |
| `Out` | `double` | `` | Numeric value supplied by the consuming application. |
| `Seed` | `double` | `` | Numeric value supplied by the consuming application. |
| `InLinks` | `List<int>` | `` | Collection data supplied by the consuming application. |
| `OutLinks` | `List<int>` | `` | Collection data supplied by the consuming application. |
| `Value` | `double` | `` | Primary value carried by the model. |

### `SankeyFlowParticlesChangedEventArgs` (class)

Arguments raised when SankeyFlow particle flow is toggled.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `` | True when drifting flow particles are enabled. |

### `SankeyFlowPlacement` (record)

Resolved node and ribbon poses plus column orders sorted across the flow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Nodes` | `SankeyNodePose[]` | `` | Collection data supplied by the consuming application. |
| `Links` | `SankeyLinkPose[]` | `` | Collection data supplied by the consuming application. |
| `Columns` | `int[][]` | `` | Collection data supplied by the consuming application. |
| `Scale` | `double` | `` | Numeric value supplied by the consuming application. |

### `SankeyFlowTrace` (class)

The proportional share of the journey that passes through a traced node or ribbon.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Amount` | `double` | `` | Numeric value supplied by the consuming application. |
| `NodeFlow` | `double[]` | `` | Collection data supplied by the consuming application. |
| `NodeHop` | `int[]` | `` | Collection data supplied by the consuming application. |
| `LinkFlow` | `double[]` | `` | Collection data supplied by the consuming application. |
| `LinkHop` | `int[]` | `` | Collection data supplied by the consuming application. |
| `LinkUpstream` | `bool[]` | `` | Collection data supplied by the consuming application. |
| `MaxHop` | `int` | `` | Numeric value supplied by the consuming application. |

### `SankeyLink` (record)

One directed flow of a SankeyFlow, drawn as a smooth cubic Bézier ribbon from SourceId to TargetId with thickness proportional to Value. Zero, negative, non-finite values, and self-loops are ignored; repeated pairs are summed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SourceId` | `string` | `` | Text data supplied by the consuming application. |
| `TargetId` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `double` | `` | Primary value carried by the model. |

### `SankeyLinkPose` (struct)

A ribbon's pose in flow coordinates: its centerline runs from `(M0, C0)` to `(M1, C1)` with Thick across the flow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reach` | `double` | `` | Numeric value supplied by the consuming application. |

### `SankeyNode` (record)

One stage node of a SankeyFlow diagram. When Column is `null`, the node is placed one column after the furthest node that flows into it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Column` | `int?` | `` | Structured data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `SankeyNodePose` (struct)

A node's pose in flow coordinates: Main runs along the flow and Cross runs across it; both are leading edges.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CrossCenter` | `double` | `` | Numeric value supplied by the consuming application. |

### `SankeyTraceTarget` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Node` | `int` | `` | Numeric value supplied by the consuming application. |
| `Link` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsNode` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsLink` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover &amp; keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance &amp; dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

Use SankeyFlow to trace how a conserved quantity splits and merges across 2 to 5 ordered stages (acquisition funnels, budgets, energy flows). For two-way bilateral transfers inside a closed group use ChordDiagram; for nested part-to-whole hierarchies use SunburstChart.

## Accessibility and interaction

- Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover &amp; keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance &amp; dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover &amp; keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance &amp; dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover &amp; keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance &amp; dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover &amp; keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance &amp; dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Trial journey

Official Arc preview: Lumen Notes trials flowing from acquisition channel through onboarding to plan outcome. Hover any node bar or ribbon to pour its proportional share upstream and downstream in the accent color, switch quarters to morph every ribbon on a single spring, or toggle drifting particles below.

````csharp
new SankeyFlow
{
    Label = "Lumen Notes trials, third quarter",
    Columns = ["Channel", "Onboarding", "Outcome"],
    Unit = " trials",
    TotalLabel = "all trials",
    Nodes = TrialNodes,
    Links = TrialQ3Links,
};
````

### City budget (implicit nodes & formatter)

Official CityBudget demo: omit Nodes entirely and supply only weighted Links — every endpoint automatically becomes a node named after its id, ordered by Sugiyama barycenter sweeps and 8-pass value-weighted relaxation, with custom ValueFormatter currency output.

````csharp
new SankeyFlow
{
    Label = "Harbor Falls city budget",
    Columns = ["Revenue", "Department", "Spent on"],
    TotalLabel = "the city budget",
    PlotHeight = 320,
    ValueFormatter = millions => $"${millions:0.#}M",
    Links = cityBudgetLinks,
};
````

### Home energy (particles off & explicit columns)

Official ParticlesOff demo: pin explicit column indices so cross-column flows (Rooftop solar → House) span smoothly over intermediate stages (Home battery), with drifting particles and the toggle switch disabled.

````csharp
new SankeyFlow
{
    Label = "Home energy on a clear day",
    Unit = " kWh",
    TotalLabel = "all energy",
    PlotHeight = 260,
    IsParticlesEnabled = false,
    IsParticleToggleVisible = false,
    Nodes = energyNodes,
    Links = energyLinks,
};
````

### Empty state

When no positive flows are provided, SankeyFlow renders a calm centered EmptyLabel and automatically hides the particle toggle switch.

````csharp
new SankeyFlow
{
    Label = "Pending cohort",
    PlotHeight = 200,
    EmptyLabel = "No flows yet",
    Links = [],
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](https://awaui.com/arc/components/race-bar-chart.md): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/SankeyFlow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
