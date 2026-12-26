# Split bar

> 44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.Pro.SplitBar`
- Install package: `AwAUI.Arc.Pro`
- Gallery: https://awaui.com/arc/core/split-bar
- Canonical markdown: https://awaui.com/arc/components/split-bar.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/split-bar (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need 44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Pro;

new SplitBar
{
    Title = "Traffic by source",
    Description = "Sessions on northwind.shop",
    Unit = "sessions",
    Segments =
    [
        new("organic", "Organic search", 41600),
        new("direct", "Direct", 24800),
        new("paid", "Paid search", 19100),
        new("social", "Social", 9900),
        new("referral", "Referral", 3100),
        new("other", "Other", 1500),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.Pro

<SplitBar Title="Traffic by source"
          Description="Sessions on northwind.shop"
          Unit="sessions"
          Segments="@_segments" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `null` | `set` | `configuration` | Subtitle line under Title; null omits it. |
| `Frameless` | `bool` | `false` | `set` | `configuration` | When true, omits the default card border/background/padding container for seamless embedding. |
| `HighlightedIndex` | `int?` | `null` | `set` | `configuration` | Optional controlled highlighted segment index (-1 for none). |
| `RemainderLabel` | `string?` | `"Remaining"` | `set` | `configuration` | Legend label for the empty remainder when Total exceeds the visible sum; null omits it. |
| `ShowLegend` | `bool` | `true` | `set` | `configuration` | Shows the interactive toggleable legend below the bar. |
| `ShowReadout` | `bool` | `true` | `set` | `configuration` | Shows the rolling odometer readout beside the heading. |
| `ShowsPercent` | `bool` | `true` | `set` | `configuration` | Displays share percentages in the legend; false shows formatted values instead. |
| `Title` | `string?` | `null` | `set` | `configuration` | Heading above the bar (also the accessible name); null omits the heading. |
| `Total` | `double` | `NaN` | `set` | `configuration` | Optional capacity larger than the sum of visible parts; leaves the remainder empty on the track. |
| `TotalLabel` | `string` | `"Total"` | `set` | `configuration` | Readout label shown when no segment is highlighted. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Unit word appended after values in the readout and screen-reader announcements. |
| `ValueDecimals` | `int` | `0` | `set` | `configuration` | Decimal digits for formatted values (0..6, default 0). Shares always show 1 decimal. |
| `ValuePrefix` | `string?` | `null` | `set` | `configuration` | Optional prefix before every formatted value (e.g. "$"). |
| `ValueSuffix` | `string?` | `null` | `set` | `configuration` | Optional suffix after every formatted value (e.g. " GB"). |
| `Width` | `float` | `0` | `set` | `configuration` | Optional fixed track width in logical pixels; 0 fills the container responsively. |
| `Segments` | `IReadOnlyList<SplitBarSegment>` | `[]` | `set` | `data` | Proportional shares matched by stable Id for smooth spring reflow across updates. |
| `FormatValueFunc` | `Func<double, string>?` | `null` | `set` | `callback` | Custom formatter overriding built-in prefix/decimals/suffix formatting. |
| `OnHiddenChanged` | `Action<SplitBarSegment, bool>?` | `null` | `set` | `callback` | Raised when a segment is hidden or restored. |
| `OnHighlightedIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Raised when the highlighted segment index changes (-1 when cleared). |
| `OnSegmentClick` | `Action<SplitBarSegment>?` | `null` | `set` | `callback` | Raised when a segment or legend entry is clicked. |
| `OnSegmentInvoked` | `Action<SplitBarSegmentInvokeEventArgs>?` | `null` | `set` | `callback` | Raised on bar click or Enter/Space; set Handled = true to prevent keyboard toggle. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSlotCount` | `int` | `not extracted` | `get` | `read-only` | Read-only active slot count state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build has executed (remains constant across hover/animation ticks). |
| `CurrentHighlightedIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current highlighted index state exposed by the component. |
| `CurrentShares` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only current shares state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `LaneHeight` | `double` | `not extracted` | `get` | `read-only` | Read-only lane height state exposed by the component. |
| `LastAnnouncement` | `string?` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the track DrawingSurface has painted. |
| `ReadoutLine` | `int` | `not extracted` | `get` | `read-only` | Read-only readout line state exposed by the component. |
| `ReadoutText` | `string` | `not extracted` | `get` | `read-only` | Read-only readout text state exposed by the component. |
| `RemainderShare` | `double` | `not extracted` | `get` | `read-only` | Read-only remainder share state exposed by the component. |
| `Shares` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only shares state exposed by the component. |
| `TrackAccessibleName` | `string` | `not extracted` | `get` | `read-only` | Read-only track accessible name state exposed by the component. |
| `VisibleSum` | `double` | `not extracted` | `get` | `read-only` | Read-only visible sum state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SplitBarSegment` (record)

Single proportional segment inside an Arc Pro SplitBar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `IsHidden` | `bool` | `` | When true, the segment starts switched off (takes no room in the bar and reads "Off" in the legend). |

### `SplitBarSegmentInvokeEventArgs` (class)

Arguments passed to OnSegmentInvoked when a segment is clicked or activated via Enter/Space.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Segment` | `SplitBarSegment` | `` | The segment that was clicked or chosen with Enter/Space. |
| `Index` | `int` | `` | Its zero-based index among non-leaving segments. |
| `Share` | `double` | `` | Its base share of the bar (0..1). |
| `Handled` | `bool` | `` | Set to true to prevent Enter/Space on the track from toggling the segment off. |

## Implementation notes

Arc Pro 100% proportional split bar matching official `TKCode.Arc.SplitBar` 1:1: OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps, 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance. Track, outside leader lane, and rolling readout paint natively on retained DrawingSurfaces with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Arc Pro 100% proportional split bar matching official `TKCode.Arc.SplitBar` 1:1: OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps, 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance.

## Motion

- Arc Pro 100% proportional split bar matching official `TKCode.Arc.SplitBar` 1:1: OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps, 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance.

## Responsive and platform behavior

- 44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend.
- Arc Pro 100% proportional split bar matching official `TKCode.Arc.SplitBar` 1:1: OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps, 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Traffic by source

Hover or arrow through segments to trigger +4.5% damped-harmonic hover widening with proportional sibling give-way, switch between 7d/30d/90d to watch shares and odometer digits reflow smoothly, or click legend entries to hide segments (try hiding the last remaining share for the refusal shake).

````csharp
using AwA.Arc.Pro;

new SplitBar
{
    Title = "Traffic by source",
    Description = "Sessions on northwind.shop",
    Unit = "sessions",
    Segments =
    [
        new("organic", "Organic search", 41600),
        new("direct", "Direct", 24800),
        new("paid", "Paid search", 19100),
        new("social", "Social", 9900),
        new("referral", "Referral", 3100),
        new("other", "Other", 1500),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc.Pro

<SplitBar Title="Traffic by source"
          Description="Sessions on northwind.shop"
          Unit="sessions"
          Segments="@_segments" />
````

### Capacity quota & remainder

Set Total larger than the sum of parts to leave the unused portion of the track open as a hollow remainder entry, and toggle ShowsPercent to switch legend readouts between percentages and formatted values.

````csharp
new SplitBar
{
    Title = "Cluster NVMe storage",
    Description = "512 GB provisioned volume",
    Total = 512,
    RemainderLabel = "Free space",
    ValueSuffix = " GB",
    ValueDecimals = 1,
    ShowsPercent = false,
    Segments = storageSegments,
};
````

`.awaui` form:

````xml
<SplitBar Title="Cluster NVMe storage"
          Description="512 GB provisioned volume"
          Total="512"
          RemainderLabel="Free space"
          ValueSuffix=" GB"
          ValueDecimals="1"
          ShowsPercent="false"
          Segments="@_storage" />
````

### Outside label lane & S-curve leaders

Shares too narrow to hold an inside label glide into the collision-avoided lane below the bar with cubic Bezier S-curve leader lines. Hovering any narrow sliver widens it just enough to reveal its label cleanly inside the track.

````csharp
new SplitBar
{
    Title = "Response status codes",
    Description = "Edge gateway requests (last 24h)",
    Unit = "req",
    Segments =
    [
        new("2xx", "200 OK", 91400),
        new("3xx", "304 Cache", 4200),
        new("404", "404 Miss", 2100),
        new("429", "429 Limit", 1400),
        new("5xx", "502 Edge", 900),
    ],
};
````

`.awaui` form:

````xml
<SplitBar Title="Response status codes"
          Description="Edge gateway requests (last 24h)"
          Unit="req"
          Segments="@_statusCodes" />
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Pro/Charts/SplitBar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
