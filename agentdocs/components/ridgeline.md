# Ridgeline

> Overlapping Gaussian KDE distribution curves with Silverman bandwidth, median markers and ridge lifting.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.Ridgeline`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Charts`
- Gallery: https://awaui.com/arc/core/ridgeline
- Canonical markdown: https://awaui.com/arc/components/ridgeline.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/ridgeline (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need overlapping Gaussian KDE distribution curves with Silverman bandwidth, median markers and ridge lifting.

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
new Ridgeline
{
    Label = "Daily highs in Zurich",
    Unit = "°C",
    DomainMinimum = -5,
    DomainMaximum = 35,
    Series = zurichMonths,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | `set` | `configuration` | Optional controlled id of the lifted ridge. |
| `AxisHeight` | `double` | `28` | `set` | `configuration` | Height reserved for the X-axis ticks and labels beneath the last row (default 28). |
| `Bandwidth` | `double?` | `Auto (Silverman)` | `set` | `configuration` | Manual Gaussian kernel bandwidth in value units; null computes Silverman's rule per series. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle shown beneath Title. |
| `DomainMaximum` | `double` | `NaN` | `set` | `configuration` | Fixed upper end of the value axis (NaN: automatic). |
| `DomainMinimum` | `double` | `NaN` | `set` | `configuration` | Fixed lower end of the value axis (NaN: auto from data with 2.5× bandwidth room + nice rounding). |
| `EmptyLabel` | `string` | `"No data yet"` | `set` | `configuration` | Centered placeholder shown when no series contain finite observations. |
| `Height` | `float` | `160` | `set` | `configuration` | Optional explicit chart height in logical pixels. When unset, auto-sizes from row count, overlap, axis, and median scale. |
| `IsTinted` | `bool` | `true` | `set` | `configuration` | Shades each ridge by its median in OKLab and shows the right-aligned 5-swatch median scale. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible chart label (e.g. "Daily highs in Zurich"). Falls back to Title. |
| `Lift` | `double` | `6` | `set` | `configuration` | Upward elevation offset in pixels for the hovered or keyboard-selected lens ridge. |
| `Overlap` | `double` | `2.4` | `set` | `configuration` | How far the tallest density peak rises into rows above, in row-height units. |
| `RowHeight` | `double` | `30` | `set` | `configuration` | Vertical spacing per row in logical pixels. |
| `ShowCard` | `bool` | `false` | `set` | `configuration` | Wraps the chart in an Arc panel surface even when Title and Description are empty. |
| `ShowMedian` | `bool` | `true` | `set` | `configuration` | Draws the vertical median marker on resting and lifted ridges. |
| `TickSpacing` | `double` | `72` | `set` | `configuration` | Approximate pixels per axis tick (default 72). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional card header title. When null/empty along with Description, renders frameless unless ShowCard is true. |
| `Unit` | `string?` | `null` | `set` | `configuration` | Optional unit suffix appended after default formatted values (e.g. "°C"). |
| `Width` | `float` | `560` | `set` | `configuration` | Optional explicit chart width in logical pixels. When unset, fills container width (560 px fallback when unconstrained). |
| `Series` | `IReadOnlyList<RidgelineSeries>` | `[]` | `set` | `data` | Groups of raw observations drawn top-to-bottom as Gaussian kernel density curves. |
| `FormatValue` | `Func<double, string>?` | `null` | `set` | `callback` | Legacy alias for ValueFormatter. |
| `OnActiveChanged` | `Action<string, RidgelineSeries>?` | `null` | `set` | `callback` | Invoked when the active/lifted ridge changes. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats axis, tooltip, and accessible values (official Arc property name; takes precedence over FormatValue). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveId` | `string?` | `not extracted` | `get` | `read-only` | Read-only current active id state exposed by the component. |
| `CursorValue` | `double?` | `not extracted` | `get` | `read-only` | Read-only cursor value state exposed by the component. |
| `Domain` | `ValueTuple<double, double>` | `not extracted` | `get` | `read-only` | Read-only domain state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is morphing state exposed by the component. |
| `Reading` | `string?` | `not extracted` | `get` | `read-only` | Live accessible reading for the lifted ridge and optional cursor percentile. |
| `Summary` | `string` | `not extracted` | `get` | `read-only` | Accessible chart summary enumerating every ridge's median, middle half, range, and observation count. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RidgelineSeries` (record)

One distribution series of a Ridgeline plot.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible name describing what is measured (e.g. "Daily highs in Zurich"). Falls back to Title. |
| `Values` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from TKCode.Arc: per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing, median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight, vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding canvas tooltip — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use Ridgeline when comparing the shape, skew, and multimodality of four or more distributions on a common numeric scale. Keep DomainMinimum and DomainMaximum fixed whenever users switch datasets so curves morph in place against a steady axis.

## Accessibility and interaction

- Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from TKCode.Arc: per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing, median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight, vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding canvas tooltip — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Motion

- Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from TKCode.Arc: per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing, median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight, vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding canvas tooltip — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep DomainMinimum and DomainMaximum fixed whenever users switch datasets so curves morph in place against a steady axis.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from TKCode.Arc: per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing, median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight, vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding canvas tooltip — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Distributions by month

Twelve monthly daily-high distributions shaded by median on a fixed −5°C to 35°C axis. Switch cities to morph every density curve smoothly on a shared 96-point KDE grid; hover or use ↑ / ↓ and ← / → to lift a ridge, inspect its middle half, and read cumulative percentiles.

````csharp
new Ridgeline
{
    Label = "Daily highs in Zurich",
    Unit = "°C",
    DomainMinimum = -5,
    DomainMaximum = 35,
    Series = zurichMonths,
};
````

### Untinted

Disable median tinting when every group shares the same weight and the story is the shape itself — here three regional response-time distributions whose slow tail forms a distinct second hump.

````csharp
new Ridgeline
{
    Label = "Response time by region",
    IsTinted = false,
    RowHeight = 36,
    Overlap = 1.8,
    ValueFormatter = v => $"{v:0} ms",
    Series = regionResponseTimes,
};
````

### Overlap, bandwidth & median guides

Tune vertical overlap, toggle median reference lines, or override Silverman's rule-of-thumb bandwidth manually to inspect fine multimodal structure.

````csharp
new Ridgeline
{
    Title = "API latency distributions",
    Overlap = 2.4,
    ShowMedian = true,
    ValueFormatter = v => $"{v:0} ms",
    Series = regionResponseTimes,
};
````

## Related

- [Animated counter](https://awaui.com/arc/components/animated-counter.md): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.

## Source and validation

- `src/AwA.Arc.Charts/Charts/Ridgeline.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
