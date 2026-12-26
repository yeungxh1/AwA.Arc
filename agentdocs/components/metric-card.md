# Metric card

> KPI showcase tile with display metric, trend delta pill and optional sparkline footer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Cards`
- Class: `AwA.Arc.MetricCard`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/metric-card
- Canonical markdown: https://awaui.com/arc/components/metric-card.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/metric-card (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need KPI showcase tile with display metric, trend delta pill and optional sparkline footer.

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
new MetricCard
{
    Label = "Orders",
    Value = "1,204",
    Delta = "+12%",
    DeltaPositive = true,
    Subtext = "vs last week",
    Icon = ArcIcons.DollarSign,
    Footer = new Sparkline { Values = [820, 910, 870, 990, 1040, 1010, 1204], Width = 180f, Height = 30f },
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="grid w-full grid-cols-1 gap-4 md:grid-cols-3">
    <MetricCard Label="Uptime" Value="99.98%" Delta="+0.02%" DeltaPositive="true" Subtext="Last 30 days" Icon="@ArcIcons.Activity" />
    <MetricCard Label="Orders" Value="1,204" Delta="+12%" DeltaPositive="true" Subtext="vs last week" Icon="@ArcIcons.DollarSign" Footer="@ordersSparkline" />
    <MetricCard Label="p95 latency" Value="182 ms" Delta="-8%" DeltaPositive="false" Subtext="vs yesterday" Icon="@ArcIcons.Clock" />
</div>

@code {
    Node ordersSparkline => new Sparkline { Values = [820, 910, 870, 990, 1040, 1010, 1204], Width = 180f, Height = 30f };
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Delta` | `string?` | `null` | `set` | `configuration` | Trend delta label rendered inside a rounded pill next to Value. |
| `DeltaPositive` | `bool?` | `null` | `set` | `configuration` | true = success pill + TrendingUp, false = danger + TrendingDown, null = neutral. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional top-right Lucide icon badge. |
| `Label` | `string?` | `null` | `set` | `configuration` | Metric title rendered in muted secondary typography. |
| `Subtext` | `string?` | `null` | `set` | `configuration` | Optional explanatory subtext beneath the figure. |
| `Value` | `string?` | `null` | `set` | `configuration` | Primary formatted figure rendered in bold tabular numerals. |
| `Footer` | `Node?` | `null` | `set` | `slot` | Optional bottom slot separated by a subtle hairline divider (e.g. Sparkline). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root card. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

KPI metric card with a large tabular figure, colored trend delta pill, optional icon, and footer slot.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Default

KPI showcase tiles with tabular display figures, directional trend delta pills, icons, and optional Sparkline footers.

````csharp
new MetricCard
{
    Label = "Orders",
    Value = "1,204",
    Delta = "+12%",
    DeltaPositive = true,
    Subtext = "vs last week",
    Icon = ArcIcons.DollarSign,
    Footer = new Sparkline { Values = [820, 910, 870, 990, 1040, 1010, 1204], Width = 180f, Height = 30f },
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="grid w-full grid-cols-1 gap-4 md:grid-cols-3">
    <MetricCard Label="Uptime" Value="99.98%" Delta="+0.02%" DeltaPositive="true" Subtext="Last 30 days" Icon="@ArcIcons.Activity" />
    <MetricCard Label="Orders" Value="1,204" Delta="+12%" DeltaPositive="true" Subtext="vs last week" Icon="@ArcIcons.DollarSign" Footer="@ordersSparkline" />
    <MetricCard Label="p95 latency" Value="182 ms" Delta="-8%" DeltaPositive="false" Subtext="vs yesterday" Icon="@ArcIcons.Clock" />
</div>

@code {
    Node ordersSparkline => new Sparkline { Values = [820, 910, 870, 990, 1040, 1010, 1204], Width = 180f, Height = 30f };
}
````

## Related

- [Card](https://awaui.com/arc/components/card.md): Modular Arc surface container with Header, Title, Description, Content and Footer slots.
- [Metric ticker](https://awaui.com/arc/components/metric-ticker.md): Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.
- [Empty state](https://awaui.com/arc/components/empty-state.md): Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

## Source and validation

- `src/AwA.Arc.Primitives/Cards/MetricCard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
