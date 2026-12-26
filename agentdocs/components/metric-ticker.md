# Metric ticker

> Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Cards`
- Class: `AwA.Arc.MetricTicker`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/metric-ticker
- Canonical markdown: https://awaui.com/arc/components/metric-ticker.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/metric-ticker (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.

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
new MetricTicker
{
    Items =
    [
        new("arr", "ARR", "$4.82M", +12.4),
        new("p99", "P99 Latency", "24ms", -8.1),
        new("err", "Error Rate", "0.02%", -0.4),
        new("dau", "Active Users", "84.2k", +5.7),
    ],
    OnItemClick = item => InspectMetric(item),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoRotate` | `bool` | `false` | `set` | `configuration` | Rotates the ticker automatically via UIClock when true. |
| `IntervalMs` | `int` | `3000` | `set` | `configuration` | Rotation interval in milliseconds when AutoRotate is enabled (default 3000). |
| `PauseOnHover` | `bool` | `true` | `set` | `configuration` | Pauses rotation when hovered. |
| `Items` | `IReadOnlyList<MetricTickerItem>` | `[]` | `set` | `data` | KPI cells with Label, Value, Change, and optional ChangeText. |
| `OnItemClick` | `Action<MetricTickerItem>?` | `null` | `set` | `callback` | Invoked when a metric cell is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the ticker container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `MetricTickerItem` (record)

Single live metric entry shown inside MetricTicker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Change` | `double` | `` | Numeric value supplied by the consuming application. |
| `ChangeText` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Horizontal KPI / telemetry ticker strip displaying live values and colored trend deltas, with optional UIClock-driven auto-rotation, smooth zero-rebuild FLIP transitions, and hover pause.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Horizontal KPI / telemetry ticker strip displaying live values and colored trend deltas, with optional UIClock-driven auto-rotation, smooth zero-rebuild FLIP transitions, and hover pause.

## Responsive and platform behavior

- Horizontal KPI / telemetry ticker strip displaying live values and colored trend deltas, with optional UIClock-driven auto-rotation, smooth zero-rebuild FLIP transitions, and hover pause.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive KPI telemetry strip

Click any metric cell to inspect its detail, or optionally enable auto-rotation (off by default to avoid idle background timers).

````csharp
new MetricTicker
{
    Items =
    [
        new("arr", "ARR", "$4.82M", +12.4),
        new("p99", "P99 Latency", "24ms", -8.1),
        new("err", "Error Rate", "0.02%", -0.4),
        new("dau", "Active Users", "84.2k", +5.7),
    ],
    OnItemClick = item => InspectMetric(item),
};
````

### Custom delta labels

Override ChangeText when showing absolute point or basis-point deltas.

````csharp
new MetricTicker
{
    Items = [new("uptime", "Global SLO", "99.99%", +0.02, "+2 bps")],
};
````

## Related

- [Card](https://awaui.com/arc/components/card.md): Modular Arc surface container with Header, Title, Description, Content and Footer slots.
- [Metric card](https://awaui.com/arc/components/metric-card.md): KPI showcase tile with display metric, trend delta pill and optional sparkline footer.
- [Empty state](https://awaui.com/arc/components/empty-state.md): Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

## Source and validation

- `src/AwA.Arc.Primitives/Cards/MetricTicker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
