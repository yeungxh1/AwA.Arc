# Progress

> Determinate and indeterminate linear progress track with semantic tone colors.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.Progress`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/progress
- Canonical markdown: https://awaui.com/arc/components/progress.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/progress (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need determinate and indeterminate linear progress track with semantic tone colors.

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
new Progress
{
    Label = "Uploading 4 files",
    Value = 64,
    Max = 100,
    ShowLabel = true,
    Tone = ProgressTone.Accent,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Progress Label="Uploading 4 files" Value="64" Max="100" ShowLabel="true" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Indeterminate` | `bool` | `false` | `set` | `configuration` | Displays an animated shimmer bar when total duration is unknown. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional descriptive label displayed above the track. |
| `Max` | `double` | `100` | `set` | `configuration` | Maximum progress value (default 100). |
| `ShowLabel` | `bool` | `false` | `set` | `configuration` | When true, shows a header row with percentage readout (and Label if provided). |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Track thickness preset (Small, Medium, Large). |
| `Tone` | `ProgressTone` | `ProgressTone.Accent` | `set` | `configuration` | Fill color tone: Accent, Success, Warning, or Danger. |
| `Value` | `double` | `0` | `set` | `configuration` | Current progress value between 0 and Max. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `ProgressTone` (enum)

Semantic fill tone for Progress.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` |  |
| `Success` | `` | `1` |  |
| `Warning` | `` | `2` |  |
| `Danger` | `` | `3` |  |

## Implementation notes

Arc linear progress bar with pill track, smooth fill bar, and optional label readout.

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

### Preview

Determinate and indeterminate linear progress track with semantic tones and live percentage readout.

````csharp
new Progress
{
    Label = "Uploading 4 files",
    Value = 64,
    Max = 100,
    ShowLabel = true,
    Tone = ProgressTone.Accent,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Progress Label="Uploading 4 files" Value="64" Max="100" ShowLabel="true" />
````

### Counted Value

Advance, complete, or toggle indeterminate mode interactively to see smooth fill transitions.

````csharp
new Progress
{
    Label = "Uploading 4 files",
    Value = _value.Value,
    Max = 100,
    ShowLabel = true,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex w-full max-w-lg flex-col gap-4">
    <Progress Label="Uploading 4 files" Value="@_value.Value" Max="100" ShowLabel="true" />
    <div class="flex items-center gap-2">
        <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small" @onclick="Advance">Advance</Button>
        <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small" @onclick="() => _value.Value = 100">Complete</Button>
        <Button Variant="@ButtonVariant.Ghost" Size="@ControlSize.Small" @onclick="() => _value.Value = 35">Reset</Button>
    </div>
</div>

@code {
    readonly State<double> _value = new(35);
    void Advance() => _value.Value = Math.Min(100, _value.Peek() + 20);
}
````

### Tones, Sizes & Indeterminate

Choose from Accent, Success, Warning, and Danger tones, three track heights, or Indeterminate shimmer.

````csharp
new Progress { Label = "Success", Value = 100, ShowLabel = true, Tone = ProgressTone.Success };
new Progress { Label = "Warning", Value = 78, ShowLabel = true, Tone = ProgressTone.Warning };
new Progress { Label = "Syncing", Indeterminate = true };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex w-full max-w-lg flex-col gap-4">
    <Progress Label="Accent (Small)" Value="42" ShowLabel="true" Size="@ControlSize.Small" />
    <Progress Label="Success (Medium)" Value="100" ShowLabel="true" Tone="@ProgressTone.Success" />
    <Progress Label="Warning (Medium)" Value="78" ShowLabel="true" Tone="@ProgressTone.Warning" />
    <Progress Label="Danger (Large)" Value="94" ShowLabel="true" Tone="@ProgressTone.Danger" Size="@ControlSize.Large" />
    <Progress Label="Syncing index" Indeterminate="true" />
</div>
````

## Related

- [Progress ring](https://awaui.com/arc/components/progress-ring.md): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](https://awaui.com/arc/components/skeleton.md): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](https://awaui.com/arc/components/stepper.md): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](https://awaui.com/arc/components/wizard.md): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](https://awaui.com/arc/components/onboarding-checklist.md): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/Progress.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
