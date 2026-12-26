# Usage meter

> Quota bar that shifts automatically through normal, warning and danger thresholds.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.UsageMeter`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/usage-meter
- Canonical markdown: https://awaui.com/arc/components/usage-meter.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/usage-meter (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need quota bar that shifts automatically through normal, warning and danger thresholds.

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
new UsageMeter
{
    Label = "Cloud storage",
    Used = 62L * 1024 * 1024 * 1024,
    Total = 100L * 1024 * 1024 * 1024,
    FormatBytes = true,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<UsageMeter Label="Cloud storage"
            Used="@(62L * 1024 * 1024 * 1024)"
            Total="@(100L * 1024 * 1024 * 1024)"
            FormatBytes="true" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DangerThreshold` | `double` | `0.9` | `set` | `configuration` | Utilization ratio (0..1) at or above which the bar turns danger-colored (default 0.9). |
| `FormatBytes` | `bool` | `false` | `set` | `configuration` | Formats Used and Total via ArcFormatting.Bytes (KB, MB, GB). |
| `Label` | `string?` | `null` | `set` | `configuration` | Resource name shown at the top-left of the meter. |
| `Total` | `double` | `100` | `set` | `configuration` | Total available capacity (default 100). |
| `Unit` | `string?` | `null` | `set` | `configuration` | Suffix appended when FormatBytes is false (e.g. "req", "min"). |
| `Used` | `double` | `0` | `set` | `configuration` | Current amount consumed. |
| `WarningThreshold` | `double` | `0.75` | `set` | `configuration` | Utilization ratio (0..1) at or above which the bar turns warning-colored (default 0.75). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Quota and resource utilization meter with automatic normal, warning, and danger threshold coloring.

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

### Storage

Quota bar that transitions automatically from Accent to Warning (>= 75%) and Danger (>= 90%).

````csharp
new UsageMeter
{
    Label = "Cloud storage",
    Used = 62L * 1024 * 1024 * 1024,
    Total = 100L * 1024 * 1024 * 1024,
    FormatBytes = true,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<UsageMeter Label="Cloud storage"
            Used="@(62L * 1024 * 1024 * 1024)"
            Total="@(100L * 1024 * 1024 * 1024)"
            FormatBytes="true" />
````

### Threshold Tiers

Compare normal, warning (almost full), and danger (near limit) states side by side with unit and byte formatting.

````csharp
new UsageMeter { Label = "API Requests", Used = 420_000, Total = 1_000_000, Unit = "req" };
new UsageMeter { Label = "Build Minutes", Used = 810, Total = 1000, Unit = "min" };
new UsageMeter { Label = "Artifact Cache", Used = 9.4e9, Total = 10e9, FormatBytes = true };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex w-full max-w-lg flex-col gap-4">
    <UsageMeter Label="API Requests" Used="420000" Total="1000000" Unit="req" />
    <UsageMeter Label="Build Minutes" Used="810" Total="1000" Unit="min" />
    <UsageMeter Label="Artifact Cache" Used="9400000000" Total="10000000000" FormatBytes="true" />
</div>
````

## Related

- [Progress](https://awaui.com/arc/components/progress.md): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](https://awaui.com/arc/components/progress-ring.md): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](https://awaui.com/arc/components/skeleton.md): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](https://awaui.com/arc/components/stepper.md): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](https://awaui.com/arc/components/wizard.md): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/UsageMeter.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
