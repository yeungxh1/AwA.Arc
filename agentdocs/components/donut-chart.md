# Donut chart

> Segmented circular ring chart with centered metric summary and legend.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.DonutChart`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/donut-chart
- Canonical markdown: https://awaui.com/arc/components/donut-chart.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/donut-chart (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need segmented circular ring chart with centered metric summary and legend.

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
new DonutChart
{
    Label = "Visits by source",
    TotalLabel = "Total",
    Unit = "visits",
    Data =
    [
        new("Search", 50),
        new("Direct", 30),
        new("Social", 14),
        new("Email", 3),
        new("Podcasts", 2),
        new("Print", 1),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<DonutChart Label="Visits by source"
            TotalLabel="Total"
            Unit="visits"
            Data="@_sources" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | `set` | `configuration` | Controlled/initial pinned segment key. |
| `AnimateOnMount` | `bool` | `true` | `set` | `configuration` | Plays the staggered spring sweep entrance animation on mount under Full motion. |
| `CenterLabel` | `string?` | `null` | `set` | `configuration` | Center label at rest (overrides TotalLabel when non-null). |
| `CenterValue` | `string?` | `null` | `set` | `configuration` | Optional override for the centered figure when no segment is active. |
| `Diameter` | `double` | `208` | `set` | `configuration` | Alias for Size matching official TKCode.Arc `DonutChart.Diameter`. |
| `EmptyLabel` | `string` | `"No data yet"` | `set` | `configuration` | Center label shown when the chart has no positive values (default "No data yet"). |
| `Frameless` | `bool` | `false` | `set` | `configuration` | When true, omits the default card border/background/shadow so the chart embeds seamlessly. |
| `GroupBelow` | `double` | `0.04` | `set` | `configuration` | Segments below this share fold into "Other" when at least two qualify. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart name used in ARIA labels and Summary. |
| `LegendAction` | `DonutLegendAction` | `Toggle` | `set` | `configuration` | Clicking a legend row toggles visibility (Toggle) or pins selection (Select). |
| `MaxSegments` | `int` | `6` | `set` | `configuration` | Maximum number of drawn segments, counting "Other". |
| `OtherLabel` | `string` | `"Other"` | `set` | `configuration` | Label for the grouped small-parts segment. |
| `RingThickness` | `double` | `24` | `set` | `configuration` | Alias for Thickness matching official TKCode.Arc `DonutChart.RingThickness`. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Displays the synchronized interactive DonutChartLegend. |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the live hover readout tooltip preview in the ring center when hovering slices (default true). |
| `Size` | `float` | `208` | `set` | `configuration` | Outer ring diameter in logical pixels (default 208, matching TKCode.Arc's Diameter). |
| `Thickness` | `float` | `24` | `set` | `configuration` | Ring stroke band thickness in logical pixels (default 24). |
| `TotalLabel` | `string` | `"Total"` | `set` | `configuration` | Center label at rest above the total (default "Total"). |
| `Unit` | `string?` | `null` | `set` | `configuration` | Unit word shown beneath the resting total and in screen-reader announcements. |
| `Data` | `IReadOnlyList<ChartDatum>` | `Empty` | `set` | `data` | Ring segments with labels, numeric values, and optional color overrides. |
| `HiddenKeys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled/initial hidden segment keys. |
| `OnActiveKeyChanged` | `Action<string>?` | `null` | `set` | `callback` | Raised when the pinned active segment key changes. |
| `OnHiddenKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Raised when legend toggles show or hide a segment. |
| `OnSliceClick` | `Action<DonutChartSlice>?` | `null` | `set` | `callback` | Raised when a slice is clicked on the ring. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Custom formatter for center and legend values (defaults to en-US grouped). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (constant across reveal, hover, pop-out, and toggle reflow). |
| `CenterLabelText` | `string` | `not extracted` | `get` | `read-only` | Read-only center label text state exposed by the component. |
| `CenterMetaText` | `string` | `not extracted` | `get` | `read-only` | Read-only center meta text state exposed by the component. |
| `CenterValueText` | `string` | `not extracted` | `get` | `read-only` | Read-only center value text state exposed by the component. |
| `CurrentActiveKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only current active key state exposed by the component. |
| `CurrentHiddenKeys` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only current hidden keys state exposed by the component. |
| `CurrentKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only current key state exposed by the component. |
| `DataTableText` | `string` | `not extracted` | `get` | `read-only` | Read-only data table text state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `LegendBuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only legend build count state exposed by the component. |
| `LegendPaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only legend paint count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the ring DrawingSurface painted. |
| `Slices` | `IReadOnlyList<DonutChartSlice>` | `not extracted` | `get` | `read-only` | Read-only slices state exposed by the component. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Read-only summary state exposed by the component. |
| `Total` | `double` | `not extracted` | `get` | `read-only` | Read-only total state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ChartDatum` (record)

Single labeled numeric datum for BarChart and DonutChart.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Accessible chart name (e.g. "Active minutes"). |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `DonutChartSlice` (class)

A resolved slice of a DonutChart (a data item, or "Other" holding grouped small parts).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `DataIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Members` | `IReadOnlyList<DonutSliceMember>?` | `` | Collection data supplied by the consuming application. |

### `DonutLegendAction` (enum)

What clicking a DonutChart legend row does.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Toggle` | `` | `0` | Shows or hides the segment; the rest of the ring redistributes smoothly. |
| `Select` | `` | `1` | Pins or unpins the segment as the selected one (ActiveKey). |

### `DonutSliceMember` (record)

An original datum folded into the synthetic "Other" slice.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `double` | `` | Primary value carried by the model. |

## Implementation notes

Segmented circular donut ring chart ported 1:1 from official `TKCode.Arc/Charts/DonutChart`. Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift &amp; +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share &amp; label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

Use DonutChart for 2–6 parts of a single whole where share comparisons and interactive slice filtering matter. Small parts below GroupBelow automatically fold into Other when two or more qualify.

## Accessibility and interaction

- Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift &amp; +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share &amp; label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Motion

- Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift &amp; +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share &amp; label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift &amp; +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share &amp; label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Performance

- Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift &amp; +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share &amp; label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Visits by source

Segmented ring with parallel 3px gaps, rounded fillets, staggered sweep entrance, radial pop-out (+4px lift & +2px growth) with sibling dimming, automatic "Other" grouping of small parts, rolling-drum center readout, and synchronized toggle legend.

````csharp
new DonutChart
{
    Label = "Visits by source",
    TotalLabel = "Total",
    Unit = "visits",
    Data =
    [
        new("Search", 50),
        new("Direct", 30),
        new("Social", 14),
        new("Email", 3),
        new("Podcasts", 2),
        new("Print", 1),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<DonutChart Label="Visits by source"
            TotalLabel="Total"
            Unit="visits"
            Data="@_sources" />
````

### Select mode (pinned slice)

Set LegendAction to Select so clicking a legend row or ring segment pins ActiveKey while hovering other rows previews them smoothly without clearing the pin.

````csharp
new DonutChart
{
    Label = "Team allocation",
    TotalLabel = "Seats",
    Unit = "seats",
    Data = DonutChartDemo.TeamSeats,
    LegendAction = DonutLegendAction.Select,
    ActiveKey = "Design",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<DonutChart Label="Team allocation"
            TotalLabel="Seats"
            Unit="seats"
            LegendAction="DonutLegendAction.Select"
            ActiveKey="Design"
            Data="@_teams" />
````

### Ring only

Hide the legend and override CenterValue / CenterLabel for compact quota gauges; the ring remains directly keyboard-navigable with arrow keys, Enter, and Escape.

````csharp
new DonutChart
{
    Label = "Storage quota",
    Size = 156f,
    Thickness = 16f,
    CenterValue = "84%",
    CenterLabel = "Allocated",
    ShowLegend = false,
    Data = [new("Used", 84), new("Free", 16)],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<DonutChart Label="Storage quota"
            Size="156"
            Thickness="16"
            CenterValue="84%"
            CenterLabel="Allocated"
            ShowLegend="false"
            Data="@_quota" />
````

### Empty state

When no positive values are present, DonutChart displays a calm muted track ring with the customizable EmptyLabel centered inside.

````csharp
new DonutChart
{
    Label = "Spend",
    EmptyLabel = "No data yet",
    Data = Array.Empty<ChartDatum>(),
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Gauge](https://awaui.com/arc/components/gauge.md): 220-degree radial arc gauge with smooth track and centered value readout.

## Source and validation

- `src/AwA.Arc.Charts/Charts/DonutChart.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
