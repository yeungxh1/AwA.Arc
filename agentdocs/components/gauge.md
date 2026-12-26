# Gauge

> 220-degree radial arc gauge with smooth track and centered value readout.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.Gauge`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/gauge
- Canonical markdown: https://awaui.com/arc/components/gauge.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/gauge (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need 220-degree radial arc gauge with smooth track and centered value readout.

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
new Gauge
{
    Value = 72,
    Label = "Disk usage",
    Detail = "360 of 500 GB",
    Thresholds =
    [
        new(0, GaugeTone.Success, "Healthy"),
        new(60, GaugeTone.Warning, "Filling up"),
        new(85, GaugeTone.Danger, "Critical"),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Gauge Value="@_value.Value"
       Label="Disk usage"
       Detail="360 of 500 GB"
       Thresholds="@GaugeDemo.DiskThresholds" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowHoverInspect` | `bool` | `true` | `set` | `configuration` | Enables interactive pointer hover inspection along the radial arc (default true, zero DOM rebuilds). |
| `AnimateOnMount` | `bool` | `true` | `set` | `configuration` | Plays the critically-damped first-view reveal fill on mount under Full motion. |
| `CaptionGap` | `double` | `10` | `set` | `configuration` | Vertical space between the bottom of the dial and the caption (default 10 px). |
| `Detail` | `string?` | `null` | `set` | `configuration` | Secondary muted caption below Label (e.g. "360 of 500 GB"). |
| `DialMaxWidth` | `double` | `176` | `set` | `configuration` | Alias for Size matching official `TKCode.Arc` `DialMaxWidth`. |
| `FillColor` | `Color?` | `null` | `set` | `configuration` | Optional explicit ring color override. |
| `Label` | `string?` | `null` | `set` | `configuration` | Primary caption under the dial and accessible meter name. |
| `Max` | `double` | `100` | `set` | `configuration` | Upper bound of the scale (default 100). |
| `Maximum` | `double` | `100` | `set` | `configuration` | Alias for Max matching official `TKCode.Arc.Gauge.Maximum`. |
| `Min` | `double` | `0` | `set` | `configuration` | Lower bound of the scale (default 0). |
| `Minimum` | `double` | `0` | `set` | `configuration` | Alias for Min matching official `TKCode.Arc.Gauge.Minimum`. |
| `RingThickness` | `double` | `9` | `set` | `configuration` | Ring stroke width in the 100-wide viewBox when StrokeWidth is not explicitly set (default 9). |
| `ShowAsPercent` | `bool?` | `null` | `set` | `configuration` | Explicitly chooses percentage readout (0..100%) vs raw value readout. When null (default), shows percentages when Unit is null or "%", and raw values for custom units. |
| `ShowLegend` | `bool` | `false` | `set` | `configuration` | Shows a compact threshold band legend beneath the dial when thresholds are configured (default false). |
| `ShowNeedle` | `bool` | `false` | `set` | `configuration` | Draws a precision pointer indicator tracking the animated sweep angle. |
| `ShowThresholdBands` | `bool` | `false` | `set` | `configuration` | Renders tinted threshold zone segments and boundary notches along the track. |
| `ShowTicks` | `bool` | `false` | `set` | `configuration` | Draws delicate radial scale ticks along the inner edge of the arc (including major ticks at threshold boundaries). |
| `ShowTooltip` | `bool` | `true` | `set` | `configuration` | Shows the interactive hover inspection tooltip along the radial arc (default true). |
| `Size` | `float` | `176` | `set` | `configuration` | Dial width in logical pixels (default 176, matching TKCode.Arc `DialMaxWidth`). |
| `StartAngle` | `double?` | `null` | `set` | `configuration` | Optional start angle in degrees clockwise from 12 o'clock (null centers the arc symmetrically over the top). |
| `StrokeWidth` | `float` | `15.84` | `set` | `configuration` | Ring stroke thickness in logical pixels. When unset, scales proportionally from RingThickness (default 9 in the 100-wide viewBox => 15.84 px at 176 px). |
| `SweepAngle` | `double` | `270` | `set` | `configuration` | Radial arc sweep in degrees (180° semi-circle, 220° dial, 270° Arc default, up to 360°). |
| `Target` | `double?` | `null` | `set` | `configuration` | Optional benchmark value rendered as a crisp notch across the ring. |
| `Thickness` | `float` | `15.84` | `set` | `configuration` | Alias for StrokeWidth. |
| `TickCount` | `int` | `10` | `set` | `configuration` | Number of scale tick divisions drawn when ShowTicks is true (default 10). |
| `Tone` | `GaugeTone` | `Accent` | `set` | `configuration` | Semantic tone (Accent, Success, Warning, Danger) when no threshold band applies. |
| `TrackColor` | `Color?` | `null` | `set` | `configuration` | Optional background track color override (defaults to TKCode.Arc's 13% opacity ring color). |
| `Unit` | `string?` | `"%"` | `set` | `configuration` | Baseline-aligned unit suffix; custom units automatically display raw values. |
| `Value` | `double` | `0` | `set` | `configuration` | Current reading clamped between Min and Max; animates with Morph sweep and Smooth counting. |
| `Thresholds` | `IList<GaugeThreshold>` | `Empty` | `set` | `data` | Named bands (From, Tone, Label, Color) driving live OKLab ring color and status subtitle. |
| `OnInspectChanged` | `Action<GaugeInspectInfo?>?` | `null` | `set` | `callback` | Raised when pointer hover inspection enters, moves along, or leaves the arc. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom formatter for the centered numeric readout. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (strictly constant across animation frames and hover). |
| `CurrentRingColor` | `Color` | `not extracted` | `get` | `read-only` | Read-only current ring color state exposed by the component. |
| `CurrentTextColor` | `Color` | `not extracted` | `get` | `read-only` | Read-only current text color state exposed by the component. |
| `CurrentThreshold` | `GaugeThreshold?` | `not extracted` | `get` | `read-only` | Read-only current threshold state exposed by the component. |
| `DialCenter` | `Point` | `not extracted` | `get` | `read-only` | Read-only dial center state exposed by the component. |
| `DigitsText` | `string` | `not extracted` | `get` | `read-only` | Read-only digits text state exposed by the component. |
| `DisplayValue` | `double` | `not extracted` | `get` | `read-only` | Read-only display value state exposed by the component. |
| `DrawnSweep` | `double` | `not extracted` | `get` | `read-only` | Read-only drawn sweep state exposed by the component. |
| `HoveredInfo` | `GaugeInspectInfo?` | `not extracted` | `get` | `read-only` | Read-only hovered info state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |
| `Percent` | `int` | `not extracted` | `get` | `read-only` | Read-only percent state exposed by the component. |
| `ReadoutInk` | `Rect` | `not extracted` | `get` | `read-only` | Read-only readout ink state exposed by the component. |
| `StatusText` | `string` | `not extracted` | `get` | `read-only` | Read-only status text state exposed by the component. |
| `ValueText` | `string` | `not extracted` | `get` | `read-only` | Read-only value text state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GaugeInspectInfo` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Fraction` | `double` | `` | Numeric value supplied by the consuming application. |
| `Percent` | `int` | `` | Numeric value supplied by the consuming application. |
| `Threshold` | `GaugeThreshold?` | `` | Structured data supplied by the consuming application. |
| `RingPoint` | `Point` | `` | Structured data supplied by the consuming application. |

### `GaugeThreshold` (class)

A named threshold band starting at From (in value units). The highest band the value reaches sets the ring's tone and names the state under the number, so state never rests on color alone. Mirrors `TKCode.Arc.GaugeThreshold` 1:1 with an optional custom Color override.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `From` | `double` | `` | Lowest value of the band, in the gauge's value units. |
| `Tone` | `GaugeTone` | `` | Ring and status label tone while the value is in this band. |
| `Label` | `string` | `` | State name shown under the number, such as "Healthy", "Filling up", or "Critical". |
| `Color` | `Color?` | `` | Optional explicit color override for this threshold band. |

### `GaugeTone` (enum)

Color family of a Gauge ring and its state label (1:1 with `TKCode.Arc.GaugeTone`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` | The theme accent (ring `Accent`, status label `AccentStrong`). |
| `Success` | `` | `1` | Semantic success color. |
| `Warning` | `` | `2` | Semantic warning color. |
| `Danger` | `` | `3` | Semantic danger color. |

## Implementation notes

High-performance 1:1 port of official `TKCode.Arc/Charts/Gauge` built on a retained DrawingSurface with zero per-frame DOM rebuilds. Supports configurable radial sweep angles (270° Arc default, 220° classic, 180° semi-circle), rounded-cap track &amp; leading-cap fade-in, named GaugeThreshold bands with optional color bands and radial scale ticks, target benchmark marker, needle indicator, spring-animated value sweep &amp; rolling-digit counter, perceptually uniform OKLab color transitions triggered exactly when the moving count crosses a threshold boundary, BlurSwap status/caption lines, interactive pointer hover inspection, Light/Dark OKLCH tokens, and Full/Reduced/Off motion compliance.

Pair Gauge with named GaugeThreshold bands whenever a bounded reading has operational limits (disk, CPU, quota, health score) so state communicates through both OKLab color and text.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Supports configurable radial sweep angles (270° Arc default, 220° classic, 180° semi-circle), rounded-cap track &amp; leading-cap fade-in, named GaugeThreshold bands with optional color bands and radial scale ticks, target benchmark marker, needle indicator, spring-animated value sweep &amp; rolling-digit counter, perceptually uniform OKLab color transitions triggered exactly when the moving count crosses a threshold boundary, BlurSwap status/caption lines, interactive pointer hover inspection, Light/Dark OKLCH tokens, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Supports configurable radial sweep angles (270° Arc default, 220° classic, 180° semi-circle), rounded-cap track &amp; leading-cap fade-in, named GaugeThreshold bands with optional color bands and radial scale ticks, target benchmark marker, needle indicator, spring-animated value sweep &amp; rolling-digit counter, perceptually uniform OKLab color transitions triggered exactly when the moving count crosses a threshold boundary, BlurSwap status/caption lines, interactive pointer hover inspection, Light/Dark OKLCH tokens, and Full/Reduced/Off motion compliance.

## Performance

- High-performance 1:1 port of official `TKCode.Arc/Charts/Gauge` built on a retained DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Thresholds & OKLab live sweep

270° Arc ring gauge with critically-damped first-view reveal, rolling digits, BlurSwap threshold status, and perceptually uniform OKLab color interpolation triggered the instant the moving count crosses a band. Hover anywhere along the arc to inspect scale values.

````csharp
new Gauge
{
    Value = 72,
    Label = "Disk usage",
    Detail = "360 of 500 GB",
    Thresholds =
    [
        new(0, GaugeTone.Success, "Healthy"),
        new(60, GaugeTone.Warning, "Filling up"),
        new(85, GaugeTone.Danger, "Critical"),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Gauge Value="@_value.Value"
       Label="Disk usage"
       Detail="360 of 500 GB"
       Thresholds="@GaugeDemo.DiskThresholds" />
````

### Sweep geometry, bands, ticks, target & needle

Configure SweepAngle for 180° semi-circles, 220° radial dials, or 270° Arc rings, and layer cached threshold zone bands, scale ticks, target benchmark notches, and a precision needle indicator.

````csharp
new Gauge
{
    Value = 64,
    Label = "220° Telemetry",
    SweepAngle = 220,
    ShowThresholdBands = true,
    ShowTicks = true,
    ShowNeedle = true,
    Target = 75,
    Thresholds = GaugeDemo.DiskThresholds,
};
````

### Custom ranges & multi-metric cluster

Map arbitrary domains (such as 300–850 health scores) to whole percentages or display custom units like ms and GB directly beside the rolling readout.

````csharp
new Gauge
{
    Value = 740,
    Min = 300,
    Max = 850,
    Label = "Health score",
    Detail = "740 of 850",
    Thresholds = GaugeDemo.HealthScoreThresholds,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/Gauge.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
