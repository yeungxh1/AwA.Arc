# Funnel chart

> Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.FunnelChart`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/funnel-chart
- Canonical markdown: https://awaui.com/arc/components/funnel-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/funnel-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.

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
using AwA.Arc;
using AwA.Arc.AdvancedCharts;

new FunnelChart
{
    Label = "Quillpad signups this quarter",
    View = view,
    Segments =
    [
        new FunnelSegment("search", "Search"),
        new FunnelSegment("ads", "Ads"),
        new FunnelSegment("friends", "Friends"),
    ],
    Stages =
    [
        new FunnelStage("landing", "Opened the landing page", 5200, 3100, 1540),
        new FunnelStage("account", "Created an account", 3120, 1420, 1110),
        new FunnelStage("verified", "Verified their email", 1690, 640, 790),
        new FunnelStage("notebook", "Wrote a first note", 860, 260, 520),
        new FunnelStage("invite", "Invited a teammate", 410, 96, 332),
    ],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveIndex` | `int?` | `null` | `set` | `configuration` | Controlled active step index, or null for uncontrolled hover and keyboard scrubbing. |
| `AnimateReveal` | `bool` | `false` | `set` | `configuration` | When true, swells the band out of its centerline on initial mount (0.9 s physical spring). |
| `BandHeight` | `float?` | `null` | `set` | `configuration` | Thickness of the band at the first step when running left to right (default 200). |
| `DefaultView` | `string` | `"total"` | `set` | `configuration` | Initial uncontrolled view (default `"total"`). |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional card subtitle rendered below Title. |
| `DotRadius` | `float` | `2.5` | `set` | `configuration` | Radius in pixels of the flowing dots (default 2.5). |
| `EmptyLabel` | `string` | `"No data"` | `set` | `configuration` | Message displayed when there are no stages or the first stage count is zero. |
| `Flow` | `bool` | `true` | `set` | `configuration` | Legacy alias for IsFlowEnabled (default true). |
| `HeaderGap` | `float` | `10` | `set` | `configuration` | Space in pixels between stage labels and the band (default 10). |
| `Height` | `float` | `200` | `set` | `configuration` | Legacy band height alias (default 200). |
| `HighlightRadius` | `float` | `12` | `set` | `configuration` | Corner radius in pixels of the gliding column highlight (default 12). |
| `IsFlowEnabled` | `bool?` | `null` | `set` | `configuration` | Streams dots through the band; they leave at each step with its real drop-off. Off under reduced motion. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name describing what the funnel measures. |
| `Orientation` | `FunnelOrientation` | `Auto` | `set` | `configuration` | Auto (vertical below 420 px), Horizontal (labels above band), or Vertical (labels beside band). |
| `ShowControls` | `bool` | `false` | `set` | `configuration` | When true, renders built-in view and flow pill controls above the chart (default false). |
| `ShowLegend` | `bool` | `false` | `set` | `configuration` | Shows a segment color legend beneath the funnel when segments are configured (default false). |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the floating tabular tooltip when hovering or focusing funnel stages (default true). |
| `SplitGap` | `float` | `6` | `set` | `configuration` | Pixel gap separating adjacent segment bands in split view. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional card title rendered above the funnel (legacy convenience property). |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit appended after formatted counts (e.g. "chats" or "sessions"). |
| `VerticalRowHeight` | `float` | `100` | `set` | `configuration` | Height of each step row in vertical orientation. |
| `View` | `string?` | `"total"` | `set` | `configuration` | "total", "split" for gapped segment bands, or a segment key to isolate and rescale that segment. |
| `Width` | `float` | `0` | `set` | `configuration` | Optional fixed width in logical pixels; 0 fills the container responsively. |
| `Segments` | `IReadOnlyList<FunnelSegment>?` | `null` | `set` | `data` | Optional audience parts (e.g. Search, Ads, Friends) that can be split into gapped bands or isolated. |
| `Stages` | `IReadOnlyList<FunnelStage>` | `[]` | `set` | `data` | Ordered steps from first to last, each with a stable Key/Id, Label, Value, and optional per-segment Values or SegmentValues. |
| `OnActiveIndexChanged` | `Action<FunnelActiveIndexChangedEventArgs>?` | `null` | `set` | `callback` | Invoked when the focused/hovered step changes. |
| `OnStageClick` | `Action<FunnelStage>?` | `null` | `set` | `callback` | Invoked when a stage is clicked or activated via Enter/Space. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom count formatter overriding grouped en-US formatting. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentActiveIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only current active index state exposed by the component. |
| `FlowSim` | `FunnelFlowSim` | `not extracted` | `get` | `read-only` | Read-only flow sim state exposed by the component. |
| `HighlightAt` | `double` | `not extracted` | `get` | `read-only` | Read-only highlight at state exposed by the component. |
| `HighlightOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only highlight opacity state exposed by the component. |
| `IsEmptyView` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty view state exposed by the component. |
| `IsFlowRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is flow running state exposed by the component. |
| `IsHighlightShown` | `bool` | `not extracted` | `get` | `read-only` | Read-only is highlight shown state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is morphing state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is tooltip open state exposed by the component. |
| `IsVertical` | `bool` | `not extracted` | `get` | `read-only` | Read-only is vertical state exposed by the component. |
| `Model` | `FunnelModel` | `not extracted` | `get` | `read-only` | Read-only model state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Read-only reading state exposed by the component. |
| `ResolvedView` | `string` | `not extracted` | `get` | `read-only` | Read-only resolved view state exposed by the component. |
| `SplitAmount` | `double` | `not extracted` | `get` | `read-only` | Read-only split amount state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible summary: every step's count with both retention rates. |
| `TooltipBox` | `Rect?` | `not extracted` | `get` | `read-only` | Read-only tooltip box state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only tooltip presence state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `FunnelActiveIndexChangedEventArgs` (class)

Arguments of ActiveIndexChanged and OnActiveIndexChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int?` | `` | The focused step, or null when the reading was cleared. |
| `Stage` | `FunnelStage?` | `` | The focused stage, or null. |
| `Count` | `double` | `` | The step's count in the current view (0 when cleared). |
| `RetentionFromPrevious` | `double` | `` | Share of the previous step that reached this one, from 0 to 1 (the first step is 1). |
| `RetentionFromFirst` | `double` | `` | Share of the first step that reached this one, from 0 to 1. |

### `FunnelDot` (struct)

One flowing dot. Position is in columns along the band and 0 to 1 across its layer.

### `FunnelFlowSim` (class)

The dot stream: a fixed pool, so a frame allocates nothing. A dot picks its segment by the share of the first step, and at each step leaves with exactly that step's drop-off, so what it shows over time is the real conversion. Exact 1:1 port of official `TKCode.Arc` `FunnelFlowSim`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dots` | `ReadOnlySpan<FunnelDot>` | `` | Structured data supplied by the consuming application. |
| `AliveCount` | `int` | `` | Numeric value supplied by the consuming application. |

### `FunnelModel` (class)

The funnel's numbers: cleaned counts per segment and stage, the counts, retention and drop-off of a view, and the band edges of a view in band units (the band's full thickness is 1, the centre line is 0). Exact 1:1 port of official `TKCode.Arc` `FunnelModel`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Stages` | `IReadOnlyList<FunnelStage>` | `` | Collection data supplied by the consuming application. |
| `Segments` | `IReadOnlyList<FunnelSegment>` | `` | Collection data supplied by the consuming application. |
| `StageCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `LayerCount` | `int` | `` | Bands the geometry holds: one per segment, or one without segments. |
| `SpringLength` | `int` | `` | Numeric value supplied by the consuming application. |

### `FunnelOrientation` (enum)

Which way a FunnelChart runs.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Left to right, and top to bottom when the chart is narrower than 420 pixels. |
| `Horizontal` | `` | `1` | Always left to right, with the stage labels above the band. |
| `Vertical` | `` | `2` | Always top to bottom, with the stage labels to the right of the band. |

### `FunnelSegment` (record)

One part of the audience that a FunnelChart can split or isolate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `FunnelStage` (record)

One step of a FunnelChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `SegmentValues` | `IReadOnlyDictionary<string, double>?` | `` | Collection data supplied by the consuming application. |
| `Values` | `IReadOnlyList<double>?` | `` | Collection data supplied by the consuming application. |
| `Key` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

A tapered conversion funnel with the drop-off at each step. Every step is a column with its name, count, retention and drop-off; the band's thickness follows the count. View shows the total, a gapped split by segment, or one segment rescaled to the full band, and the band morphs between them on a closed-form physical spring. Dots stream through the band and leave at each step with that step's real drop-off. Below 420 pixels of width Auto runs top to bottom. All vector, typography, rolling digits, flow particles, column highlight, and floating tooltip rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use FunnelChart to show sequential conversion drop-off from start to finish — such as signup flows, checkout steps, or support outcomes. Keep 3 to 6 ordered steps with stable Keys, add Segments when comparing channels or devices, and let Orientation.Auto switch cleanly to vertical on narrow viewports.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- View shows the total, a gapped split by segment, or one segment rescaled to the full band, and the band morphs between them on a closed-form physical spring.

## Responsive and platform behavior

- Keep 3 to 6 ordered steps with stable Keys, add Segments when comparing channels or devices, and let Orientation.Auto switch cleanly to vertical on narrow viewports.

## Performance

- All vector, typography, rolling digits, flow particles, column highlight, and floating tooltip rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Signup funnel

Switch between Total, Split, and individual acquisition channels (Search, Ads, Friends) to morph the tapered band on physical springs while numbers roll and dots exit at each step's real drop-off rate. Hover or use arrow keys to inspect every stage.

````csharp
using AwA.Arc;
using AwA.Arc.AdvancedCharts;

new FunnelChart
{
    Label = "Quillpad signups this quarter",
    View = view,
    Segments =
    [
        new FunnelSegment("search", "Search"),
        new FunnelSegment("ads", "Ads"),
        new FunnelSegment("friends", "Friends"),
    ],
    Stages =
    [
        new FunnelStage("landing", "Opened the landing page", 5200, 3100, 1540),
        new FunnelStage("account", "Created an account", 3120, 1420, 1110),
        new FunnelStage("verified", "Verified their email", 1690, 640, 790),
        new FunnelStage("notebook", "Wrote a first note", 860, 260, 520),
        new FunnelStage("invite", "Invited a teammate", 410, 96, 332),
    ],
};
````

### Single series

A single-series funnel with a unit suffix ("chats") and a more compact 160 px band height.

````csharp
new FunnelChart
{
    Label = "Help chat outcomes in June",
    Unit = "chats",
    BandHeight = 160f,
    Stages =
    [
        new FunnelStage("opened", "Opened the chat", 4200),
        new FunnelStage("asked", "Asked a question", 2980),
        new FunnelStage("agent", "Reached an agent", 1640),
        new FunnelStage("solved", "Problem solved", 1210),
        new FunnelStage("rated", "Left a rating", 380),
    ],
};
````

### Vertical orientation

Runs top to bottom with stage labels, counts, retention percentages, and drop-off readouts aligned beside each band row. Auto orientation switches to this layout automatically below 420 px.

````csharp
new FunnelChart
{
    Label = "Pottery course completion",
    Orientation = FunnelOrientation.Vertical,
    IsFlowEnabled = false,
    Width = 440f,
    Stages =
    [
        new FunnelStage("enrolled", "Enrolled", 1280),
        new FunnelStage("first", "Finished the first lesson", 1010),
        new FunnelStage("midway", "Fired a first bowl", 640),
        new FunnelStage("final", "Handed in the final piece", 430),
        new FunnelStage("certificate", "Collected the certificate", 355),
    ],
};
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](https://awaui.com/arc/components/race-bar-chart.md): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/FunnelChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
