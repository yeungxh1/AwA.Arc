# Chord diagram

> Circular bilateral flow matrix diagram with quadratic-Bézier ribbons, spotlighting and group isolation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.ChordDiagram`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/chord-diagram
- Canonical markdown: https://awaui.com/arc/components/chord-diagram.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/chord-diagram (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need circular bilateral flow matrix diagram with quadratic-Bézier ribbons, spotlighting and group isolation.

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
new ChordDiagram
{
    Label = "Product team handoffs",
    RingSize = 340,
    Categories =
    [
        new ChordCategory("product", "Product"),
        new ChordCategory("engineering", "Engineering"),
        new ChordCategory("customer", "Customer"),
    ],
    Groups =
    [
        new ChordGroup("product", "Product", "product"),
        new ChordGroup("design", "Design", "product"),
        new ChordGroup("frontend", "Frontend", "engineering"),
        new ChordGroup("backend", "Backend", "engineering"),
        new ChordGroup("platform", "Platform", "engineering"),
        new ChordGroup("support", "Support", "customer"),
    ],
    Matrix = period == "q2" ? Q2Handoffs : Q1Handoffs,
    ValueFormatter = v => $"{v:N0} handoffs",
    ActiveGroupId = selectedTeamId,
    ActiveGroupChanged = e => OnTeamIsolated(e),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveGroupId` | `string?` | `null` | `set` | `configuration` | Controlled isolated group id; null clears isolation. Uncontrolled when omitted. |
| `ArcCornerRadius` | `double` | `3` | `set` | `configuration` | Corner fillet radius of each outer group arc in logical pixels. |
| `ArcThickness` | `double` | `14` | `set` | `configuration` | Radial thickness of each outer group arc in logical pixels. |
| `DefaultActiveGroupId` | `string?` | `null` | `set` | `configuration` | Initial isolated group id for uncontrolled usage. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No flows yet"` | `set` | `configuration` | Message centered inside the muted ring when every flow is zero. |
| `Frameless` | `bool` | `false` | `set` | `configuration` | When true, omits the default card border/background/shadow so the diagram embeds seamlessly inside custom layouts. |
| `IsLegendVisible` | `bool?` | `null` | `set` | `configuration` | Official Arc alias for ShowLegend. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name for assistive technology (falls back to Title or "Chord diagram"). |
| `LabelGap` | `double` | `8` | `set` | `configuration` | Radial gap between the outer edge of the ring and tangential arc labels in pixels (default 8). |
| `PadAngle` | `double` | `0.04` | `set` | `configuration` | Angular gap in radians between neighbouring outer group arcs. |
| `RibbonColorMode` | `ChordRibbonColorMode` | `Dominant` | `set` | `configuration` | Dominant (official Arc sender hue) or Gradient (smooth source-to-target linear gradient). |
| `RibbonInset` | `double` | `3` | `set` | `configuration` | Radial gap between the inner edge of the outer ring and the chord ribbons. |
| `RingSize` | `double?` | `null` | `set` | `configuration` | Official Arc alias for Size (ring diameter in logical pixels). |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive group legend (default true). Overridden by IsLegendVisible when set. |
| `Size` | `float` | `340` | `set` | `configuration` | Ring diameter in logical pixels (default 340). Overridden by RingSize when set. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional visible title rendered above the diagram. |
| `Categories` | `IReadOnlyList<ChordCategory>?` | `null` | `set` | `data` | Optional categories mapping related groups to shared Series1..4 hues and rendering a category strip. |
| `Groups` | `IReadOnlyList<ChordGroup>` | `[]` | `set` | `data` | Groups arranged clockwise around the outer ring. Stable Ids preserve spring morphing across datasets. |
| `Matrix` | `IReadOnlyList<IReadOnlyList<double>>` | `[]` | `set` | `data` | Square N×N matrix where Matrix[i][j] is directed flow from Groups[i] to Groups[j]. Diagonal is ignored. |
| `ActiveGroupChanged` | `Action<ChordActiveGroupChangedEventArgs>?` | `null` | `set` | `callback` | Official Arc event callback raised with full ChordActiveGroupChangedEventArgs. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Formats flows and totals in tooltips, legend rows, and accessibility readings. |
| `OnActiveGroupChanged` | `Action<string, ChordGroup>?` | `null` | `set` | `callback` | Raised when isolation changes (legacy callback signature). |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Official Arc alias for FormatValue. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentActiveGroupId` | `string?` | `not extracted` | `get` | `read-only` | Read-only current active group id state exposed by the component. |
| `DimValue` | `double` | `not extracted` | `get` | `read-only` | Read-only dim value state exposed by the component. |
| `EffectiveHighlightedGroup` | `int` | `not extracted` | `get` | `read-only` | Read-only effective highlighted group state exposed by the component. |
| `EffectiveLockedGroupIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only effective locked group index state exposed by the component. |
| `FlowTable` | `string` | `not extracted` | `get` | `read-only` | Read-only flow table state exposed by the component. |
| `HoveredGroup` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered group state exposed by the component. |
| `HoveredRibbon` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered ribbon state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `KeyGroup` | `int` | `not extracted` | `get` | `read-only` | Read-only key group state exposed by the component. |
| `KeyRibbon` | `int` | `not extracted` | `get` | `read-only` | Read-only key ribbon state exposed by the component. |
| `Model` | `ChordLayoutModel` | `not extracted` | `get` | `read-only` | Read-only model state exposed by the component. |
| `RibbonRevealValue` | `double` | `not extracted` | `get` | `read-only` | Read-only ribbon reveal value state exposed by the component. |
| `RingRevealValue` | `double` | `not extracted` | `get` | `read-only` | Read-only ring reveal value state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible summary of groups, ribbons, total volume, and inbound/outbound totals. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only tooltip lines state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only tooltip rect state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ChordActiveGroupChangeSource` (enum)

What changed the isolated group of a ChordDiagram.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Code` | `` | `0` | ActiveGroupId was set from code or a binding. |
| `Arc` | `` | `1` | An outer ring arc was clicked or tapped. |
| `Ribbon` | `` | `2` | A chord ribbon was clicked or tapped. |
| `Legend` | `` | `3` | A legend row was clicked, tapped, or invoked. |
| `Keyboard` | `` | `4` | The keyboard locked or released isolation. |

### `ChordActiveGroupChangedEventArgs` (class)

Arguments of ActiveGroupChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `GroupId` | `string?` | `` | Id of the isolated group, or null when isolation was cleared. |
| `PreviousGroupId` | `string?` | `` | Id of the previously isolated group, or null. |
| `Group` | `ChordGroup?` | `` | The isolated group, or null when isolation was cleared or the id does not match a group. |
| `ChangeSource` | `ChordActiveGroupChangeSource` | `` | What changed the isolated group. |

### `ChordCategory` (record)

Named category grouping multiple ChordGroup arcs under one shared series hue.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `ChordGroup` (record)

One group arranged around the outer ring of a ChordDiagram.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Category` | `string?` | `` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `ChordLayoutModel` (class)

Pure, deterministic bilateral chord matrix layout matching TKCode.Arc's `ChordLayoutModel` 1:1: outbound-proportional outer arc spans with angular padding, reverse-cyclic non-crossing sub-arc sorting, stable canonical pair keys for spring morphing across datasets, rounded annular sector geometry, quadratic Bézier ribbons through the ring center, and zero-allocation point-in-ribbon hit testing.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Groups` | `IReadOnlyList<ChordModelGroup>` | `` | Collection data supplied by the consuming application. |
| `Categories` | `IReadOnlyList<ChordCategory>` | `` | Collection data supplied by the consuming application. |
| `Ribbons` | `IReadOnlyList<ChordModelRibbon>` | `` | Collection data supplied by the consuming application. |
| `Total` | `double` | `` | Numeric value supplied by the consuming application. |
| `HasCategories` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChordModelGroup` (class)

Resolved outer arc group in a ChordLayoutModel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Source` | `ChordGroup` | `` | Structured data supplied by the consuming application. |
| `CategoryId` | `string?` | `` | Text data supplied by the consuming application. |
| `CategoryIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Sent` | `double` | `` | Total outbound flow (row sum of the matrix, excluding the diagonal). |
| `Received` | `double` | `` | Total inbound flow (column sum of the matrix, excluding the diagonal). |
| `SentShare` | `double` | `` | Share of all flows that leave this group (0 to 1). |
| `ReceivedShare` | `double` | `` | Share of all flows that arrive at this group (0 to 1). |
| `StartAngle` | `double` | `` | Start angle in clockwise radians from 12 o'clock. |
| `EndAngle` | `double` | `` | End angle in clockwise radians from 12 o'clock. |
| `MidAngle` | `double` | `` | Numeric value supplied by the consuming application. |
| `SweepAngle` | `double` | `` | Numeric value supplied by the consuming application. |
| `RibbonIndices` | `int[]` | `` | Connected ribbon indices ordered largest total flow first, then outbound descending, then partner index. |

### `ChordModelRibbon` (class)

One bilateral chord ribbon connecting an unordered pair of groups (`GroupA &lt; GroupB`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Key` | `string` | `` | Order-independent canonical pair key for matching across datasets. |
| `GroupA` | `int` | `` | Numeric value supplied by the consuming application. |
| `GroupB` | `int` | `` | Numeric value supplied by the consuming application. |
| `GroupAId` | `string` | `` | Text data supplied by the consuming application. |
| `GroupBId` | `string` | `` | Text data supplied by the consuming application. |
| `ValueAB` | `double` | `` | Directed flow from GroupA to GroupB. |
| `ValueBA` | `double` | `` | Directed flow from GroupB to GroupA. |
| `Total` | `double` | `` | Numeric value supplied by the consuming application. |
| `DominantGroup` | `int` | `` | Numeric value supplied by the consuming application. |
| `SourceStartAngle` | `double` | `` | Sub-arc start on GroupA in clockwise radians from 12 o'clock. |
| `SourceEndAngle` | `double` | `` | Sub-arc end on GroupA in clockwise radians from 12 o'clock. |
| `TargetStartAngle` | `double` | `` | Sub-arc start on GroupB in clockwise radians from 12 o'clock. |
| `TargetEndAngle` | `double` | `` | Sub-arc end on GroupB in clockwise radians from 12 o'clock. |

### `ChordRibbonColorMode` (enum)

Coloring mode for bilateral chord ribbons.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dominant` | `` | `0` | Official Arc default: each ribbon takes the hue of its dominant sender. |
| `Gradient` | `` | `1` | Smooth linear gradient interpolating between source and target group hues. |

## Implementation notes

Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

Use ChordDiagram to map mutual, two-way flows inside a closed set of 4 to 12 groups (team handoffs, microservice RPC traffic, regional trade, account switching). For one-way progression across stages use SankeyFlow; for nested hierarchies use SunburstChart.

## Accessibility and interaction

- Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Product team handoffs

Official Arc preview: switch between Q1 · Redesign and Q2 · Launch to morph every outer arc and bilateral ribbon on a single spring, hover arcs or ribbons for a gliding in-ring tooltip, and click any arc, ribbon, or legend row to isolate a team.

````csharp
new ChordDiagram
{
    Label = "Product team handoffs",
    RingSize = 340,
    Categories =
    [
        new ChordCategory("product", "Product"),
        new ChordCategory("engineering", "Engineering"),
        new ChordCategory("customer", "Customer"),
    ],
    Groups =
    [
        new ChordGroup("product", "Product", "product"),
        new ChordGroup("design", "Design", "product"),
        new ChordGroup("frontend", "Frontend", "engineering"),
        new ChordGroup("backend", "Backend", "engineering"),
        new ChordGroup("platform", "Platform", "engineering"),
        new ChordGroup("support", "Support", "customer"),
    ],
    Matrix = period == "q2" ? Q2Handoffs : Q1Handoffs,
    ValueFormatter = v => $"{v:N0} handoffs",
    ActiveGroupId = selectedTeamId,
    ActiveGroupChanged = e => OnTeamIsolated(e),
};
````

### Microservice RPC traffic (gradient ribbons)

Enable ChordRibbonColorMode.Gradient to smoothly blend each bilateral ribbon from its source service hue to its target service hue, with wider arc padding to emphasize cluster separation.

````csharp
new ChordDiagram
{
    Title = "Cross-service RPC calls (k/min)",
    RingSize = 320,
    PadAngle = 0.065,
    RibbonColorMode = ChordRibbonColorMode.Gradient,
    ValueFormatter = v => $"{v:0}k/min",
    Groups = serviceGroups,
    Matrix = rpcMatrix,
};
````

### Regional trade & empty state

Without categories, groups cycle through Series1..4 hues automatically. When every flow is zero, ChordDiagram renders a calm empty ring centered on EmptyLabel and hides the legend.

````csharp
new ChordDiagram
{
    Title = "Pending period",
    RingSize = 240,
    EmptyLabel = "No flows yet",
    Groups = regionGroups,
    Matrix = [],
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/ChordDiagram.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
