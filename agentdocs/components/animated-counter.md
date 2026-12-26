# Animated counter

> Spring-driven numeric readout powered by MotionValue and ArcFormatting.

## Identity

- Kind: `component`
- Section / category: `Components` / `Charts`
- Class: `AwA.Arc.AnimatedCounter`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/animated-counter
- Canonical markdown: https://awaui.com/arc/components/animated-counter.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/animated-counter (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need spring-driven numeric readout powered by MotionValue and ArcFormatting.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new AnimatedCounter
{
    Label = "Monthly recurring revenue",
    Value = 48_250,
    Prefix = "$",
    Decimals = 0,
    UseRollingDigits = true,
    Spring = ArcSpring.Smooth,
    Class = "text-4xl font-bold tracking-tight",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <AnimatedCounter Label="Monthly recurring revenue"
                     Value="@_value.Value"
                     Prefix="$"
                     UseRollingDigits="true"
                     Class="text-4xl font-bold tracking-tight" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v - 1_000))">-1,000</Button>
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 125))">+125</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 1_000))">+1,000</Button>
        <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => _value.Value = 48_250)">Reset</Button>
    </div>
</div>

@code {
    readonly State<double> _value = new(48_250);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateOnView` | `bool` | `false` | `set` | `configuration` | Rolls every digit up from zero with staggered reveal spring on first mount under Full motion. |
| `Compact` | `bool` | `false` | `set` | `configuration` | Formats large values via ArcFormatting.Compact (K/M/B). |
| `CultureName` | `string` | `"en-US"` | `set` | `configuration` | Formatting culture controlling decimal and grouping separators. |
| `Decimals` | `int?` | `null` | `set` | `configuration` | Digits after the decimal point (negative counts as 0). Overrides default Format when set. |
| `Falloff` | `RollingDigitsFalloff` | `Linear` | `set` | `configuration` | Opacity falloff curve for rolling glyphs (Linear, Eased, or None). |
| `Format` | `string` | `"N0"` | `set` | `configuration` | Standard .NET numeric format string used when Decimals is null and Compact is false. |
| `GlyphPitch` | `double` | `1.0` | `set` | `configuration` | Vertical spacing between neighbouring glyphs on a wheel in em. |
| `IsArmed` | `bool` | `false` | `set` | `configuration` | Holds wheels at zero until cleared to false to play the staggered zero-to-value reveal. |
| `IsInstant` | `bool` | `false` | `set` | `configuration` | Jumps immediately on value change without rolling (useful while typing). |
| `IsShortestTurn` | `bool` | `false` | `set` | `configuration` | Wraps each digit wheel the short way around (9 → 2 goes +3) instead of following value direction. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional accessible label rendered above the counter with blur-swap crossfade and 8px bottom margin. |
| `Prefix` | `string?` | `null` | `set` | `configuration` | Optional text placed before the number (e.g. "$", "€"). |
| `Spring` | `ArcSpring` | `Smooth` | `set` | `configuration` | Spring preset driving wheel turns and continuous counting. |
| `Suffix` | `string?` | `null` | `set` | `configuration` | Optional text placed after the number (e.g. "%", " USD", " ms"). |
| `UseGrouping` | `bool` | `true` | `set` | `configuration` | Enables thousand grouping separators when formatting via Decimals or default Format. |
| `UseRollingDigits` | `bool` | `true` | `set` | `configuration` | True = place-value directional odometer wheels; false = continuous spring numeric counting. |
| `Value` | `double` | `0` | `set` | `configuration` | Target numeric value that rolls or interpolates smoothly on change. |
| `WheelSpringSpec` | `SpringSpec?` | `null` | `set` | `configuration` | Optional custom SpringSpec overriding Spring for post-reveal updates. |
| `WheelTweenDuration` | `TimeSpan?` | `null` | `set` | `configuration` | Optional timed tween duration overriding spring physics for post-reveal updates (Reduced/Off motion still jump). |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom formatter taking highest precedence over Compact/Decimals/Format. |
| `WheelTweenEasing` | `Func<double, double>?` | `null` | `set` | `callback` | Optional easing function `t ∈ [0,1] → progress` paired with WheelTweenDuration (defaults to cubic ease-out). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | `get` | `read-only` | Read-only accessible name state exposed by the component. |
| `ActiveColumnCount` | `int` | `not extracted` | `get` | `read-only` | Read-only active column count state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays constant across all animation frames). |
| `ColumnPresences` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only column presences state exposed by the component. |
| `CurrentNumericValue` | `double` | `not extracted` | `get` | `read-only` | Read-only current numeric value state exposed by the component. |
| `Direction` | `int` | `not extracted` | `get` | `read-only` | Read-only direction state exposed by the component. |
| `DisplayText` | `string` | `not extracted` | `get` | `read-only` | Read-only display text state exposed by the component. |
| `FormattedValue` | `string` | `not extracted` | `get` | `read-only` | Read-only formatted value state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `LeavingColumnCount` | `int` | `not extracted` | `get` | `read-only` | Read-only leaving column count state exposed by the component. |
| `LiveFormattedValue` | `string` | `not extracted` | `get` | `read-only` | Read-only live formatted value state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |
| `WheelPositions` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only wheel positions state exposed by the component. |
| `WheelTargets` | `IReadOnlyList<double>` | `not extracted` | `get` | `read-only` | Read-only wheel targets state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcSpring` (enum)

Arc spring presets.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Smooth` | `` | `0` |  |
| `Snappy` | `` | `1` |  |
| `Morph` | `` | `2` |  |
| `Responsive` | `` | `3` |  |
| `Gentle` | `` | `4` |  |
| `Quick` | `` | `5` |  |
| `Settle` | `` | `6` |  |

### `RollingDigitsFalloff` (enum)

How a rolling digit glyph fades as it rolls away from the reading line (1:1 with TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Linear` | `` | `0` | Opacity falls linearly with distance: `1 - d`. |
| `Eased` | `` | `1` | Arc's number-field wheel: stays solid longer, then fades (`max(0, 1 - 1.1 * d^1.5)`). |
| `None` | `` | `2` | No fade: glyphs stay solid and are clipped strictly to the line box, like a CSS digit strip with `overflow: hidden`. |

### `SpringSpec` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Stiffness` | `double` | `` | Numeric value supplied by the consuming application. |
| `Damping` | `double` | `` | Numeric value supplied by the consuming application. |
| `Mass` | `double` | `` | Numeric value supplied by the consuming application. |
| `NaturalFrequency` | `double` | `` | Numeric value supplied by the consuming application. |
| `DampingRatio` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Odometer rolling-digit and spring-counting numeric display ported 1:1 from official `TKCode.Arc/Charts/AnimatedCounter` and `TKCode.Arc.Core/Primitives/RollingDigits`. Supports both true directional per-digit place-value-keyed rolling drums (UseRollingDigits = true) with smooth column width morphing on Morph and smooth analytical spring-driven continuous numeric counting (UseRollingDigits = false). Rendered via a retained DrawingSurface with cached tabular TextLayout glyphs so animation frames perform zero DOM rebuilds and stop the UIClock immediately upon settle or unmount.

Use AnimatedCounter for headline KPIs, live telemetry, and billing prices. Tabular cached glyphs keep column widths rock steady and animate at 60fps with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- Odometer rolling-digit and spring-counting numeric display ported 1:1 from official `TKCode.Arc/Charts/AnimatedCounter` and `TKCode.Arc.Core/Primitives/RollingDigits`.
- Supports both true directional per-digit place-value-keyed rolling drums (UseRollingDigits = true) with smooth column width morphing on Morph and smooth analytical spring-driven continuous numeric counting (UseRollingDigits = false).
- Rendered via a retained DrawingSurface with cached tabular TextLayout glyphs so animation frames perform zero DOM rebuilds and stop the UIClock immediately upon settle or unmount.

## Responsive and platform behavior

- Rendered via a retained DrawingSurface with cached tabular TextLayout glyphs so animation frames perform zero DOM rebuilds and stop the UIClock immediately upon settle or unmount.

## Performance

- Rendered via a retained DrawingSurface with cached tabular TextLayout glyphs so animation frames perform zero DOM rebuilds and stop the UIClock immediately upon settle or unmount.
- Tabular cached glyphs keep column widths rock steady and animate at 60fps with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Directional odometer & spring counter

Place-value-keyed rolling drums rendered on a retained DrawingSurface with zero per-frame DOM rebuilds. Watch individual digits turn in the direction of change and separator columns morph smoothly across digit-count boundaries (999 ↔ 1,000).

````csharp
new AnimatedCounter
{
    Label = "Monthly recurring revenue",
    Value = 48_250,
    Prefix = "$",
    Decimals = 0,
    UseRollingDigits = true,
    Spring = ArcSpring.Smooth,
    Class = "text-4xl font-bold tracking-tight",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <AnimatedCounter Label="Monthly recurring revenue"
                     Value="@_value.Value"
                     Prefix="$"
                     UseRollingDigits="true"
                     Class="text-4xl font-bold tracking-tight" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v - 1_000))">-1,000</Button>
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 125))">+125</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 1_000))">+1,000</Button>
        <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => _value.Value = 48_250)">Reset</Button>
    </div>
</div>

@code {
    readonly State<double> _value = new(48_250);
}
````

### Billing headline trio

Roll Revenue, Active users, and Conversion simultaneously with tabular numeral alignment so neighbouring KPI cards never jitter.

````csharp
new AnimatedCounter { Label = "Revenue", Value = revenue, Prefix = "$", Decimals = 0 };
new AnimatedCounter { Label = "Active users", Value = users, Decimals = 0 };
new AnimatedCounter { Label = "Conversion", Value = rate, Decimals = 2, Suffix = "%" };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center justify-center gap-4">
    <AnimatedCounter Label="Revenue" Value="@_revenue.Value" Prefix="$" Decimals="0" Class="text-3xl font-bold" />
    <AnimatedCounter Label="Active users" Value="@_users.Value" Decimals="0" Class="text-3xl font-bold" />
    <AnimatedCounter Label="Conversion" Value="@_rate.Value" Decimals="2" Suffix="%" Class="text-3xl font-bold" />
</div>
````

### Falloff curves & shortest-turn wheels

Compare Linear (1 - d), Eased (number-field curve), and None (solid clipped strip) falloffs alongside shortest-turn wheel wrapping and staggered zero-to-value reveal.

````csharp
new AnimatedCounter { Value = count, Falloff = RollingDigitsFalloff.Linear };
new AnimatedCounter { Value = count, Falloff = RollingDigitsFalloff.Eased };
new AnimatedCounter { Value = count, Falloff = RollingDigitsFalloff.None, GlyphPitch = 1.15 };
new AnimatedCounter { Value = count, IsShortestTurn = true };
````

### Compact, locale & custom formatters

Switch between Compact K/M/B notation, locale-aware separators (en-US / de-DE), negative deltas, and arbitrary ValueFormatter lambdas.

````csharp
new AnimatedCounter { Value = 148_200, Compact = true };
new AnimatedCounter { Value = 12_480.75, Decimals = 2, Prefix = "€", CultureName = "de-DE" };
new AnimatedCounter { Value = -14.2, Format = "+0.0;-0.0;0.0", Suffix = " ms" };
new AnimatedCounter { Value = 99.94, ValueFormatter = v => $"SLA {v:0.00}%" };
````

## Related

- [Sparkline](https://awaui.com/arc/components/sparkline.md): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](https://awaui.com/arc/components/bar-chart.md): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](https://awaui.com/arc/components/line-chart.md): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](https://awaui.com/arc/components/donut-chart.md): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](https://awaui.com/arc/components/gauge.md): 220-degree radial arc gauge with smooth track and centered value readout.

## Source and validation

- `src/AwA.Arc.Primitives/Charts/AnimatedCounter.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
