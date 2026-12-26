# Progress ring

> Circular progress indicator with spring sweep and indeterminate spinner mode.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.ProgressRing`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/progress-ring
- Canonical markdown: https://awaui.com/arc/components/progress-ring.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/progress-ring (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need circular progress indicator with spring sweep and indeterminate spinner mode.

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
new Div
{
    Class = "flex flex-row items-center justify-center gap-7",
    Children =
    [
        new ProgressRing { IsIndeterminate = true, Label = "Loading" },
        new ProgressRing { Value = 68, IsValueVisible = true, Label = "Uploading" },
        new ProgressRing { Value = 100, IsValueVisible = true, Label = "Complete" },
    ],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Indeterminate` | `bool` | `false` | `set` | `configuration` | When true, displays a continuous spinning comet loading ring instead of determinate progress. |
| `IsIndeterminate` | `bool` | `false` | `set` | `configuration` | Alias for Indeterminate matching official Arc's `IsIndeterminate` property. |
| `IsValueVisible` | `bool` | `false` | `set` | `configuration` | Alias for ShowValue matching official Arc's `IsValueVisible` property. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional visible label centered below the ring; also supplies the accessible name. |
| `Max` | `double` | `100` | `set` | `configuration` | Maximum bound (default 100). |
| `Maximum` | `double` | `100` | `set` | `configuration` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | `set` | `configuration` | Minimum bound (default 0). |
| `Minimum` | `double` | `0` | `set` | `configuration` | Alias for Min matching official Arc's `Minimum` property. |
| `ShowCompleteCheck` | `bool?` | `auto` | `set` | `configuration` | Overrides the 200 ms delayed Success crossfade and Lucide completion checkmark at 100%. |
| `ShowValue` | `bool?` | `null` | `set` | `configuration` | Displays the counted percentage (and completion check at 100%) centered inside the ring in determinate mode. Defaults to true when the resolved diameter is at least 40 px and not indeterminate. |
| `Size` | `float` | `40 (from preset)` | `set` | `configuration` | Optional explicit outer diameter in logical pixels overriding SizePreset. |
| `SizePreset` | `ControlSize` | `Medium` | `set` | `configuration` | Preset ring size: Small (20 px), Medium (40 px), or Large (64 px); adapts to Compact density. |
| `StrokeWidth` | `float` | `3` | `set` | `configuration` | Stroke thickness of the ring track and indicator arc in logical pixels. When unset, resolves from SizePreset and active density (2 / 3 / 4 px comfortable). |
| `Thickness` | `double` | `3` | `set` | `configuration` | Alias for StrokeWidth matching official Arc's `Thickness` property. |
| `Tone` | `ProgressRingTone` | `Accent` | `set` | `configuration` | Semantic indicator tone: Accent, Success, Warning, Danger, or Neutral. |
| `Value` | `double` | `0` | `set` | `configuration` | Current progress value clamped to [Minimum, Maximum]. |
| `CenterContent` | `Node?` | `null` | `set` | `slot` | Optional custom node rendered centered inside the ring; takes precedence over the built-in readout. |
| `Content` | `Node?` | `null` | `set` | `slot` | Alias for CenterContent matching official Arc's `Content` property. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Optional custom text formatter for the built-in center readout. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsComplete` | `bool` | `false` | `get` | `read-only` | True when determinate Percentage reaches 100. |
| `Percentage` | `int` | `0..100` | `get` | `read-only` | Computed whole percentage clamped to 0–100. |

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

### `ProgressRingTone` (enum)

Semantic color tone for ProgressRing.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` |  |
| `Success` | `` | `1` |  |
| `Warning` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Neutral` | `` | `4` |  |

## Implementation notes

A circular progress and loading indicator matching official `TKCode.Arc` 1:1. In determinate mode (Indeterminate / IsIndeterminate is false), one smooth Smooth spring drives both the clockwise rounded arc and the cached tabular center percentage readout, crossfading to `Success` with a snappy completion checkmark after a 200 ms delay at 100%. In indeterminate mode, a smooth variable-sweep comet arc orbits continuously under full motion, breathes in opacity (`ArcBusyPulse`) under reduced motion, and rests cleanly when motion is off. All animation frames execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

Use ProgressRing when a compact circular footprint communicates ongoing activity or measurable completion better than a full-width Progress bar. Keep rings read-only (non-focusable) and pair with a short Label so assistive technology announces both name and current status.

## Accessibility and interaction

- In indeterminate mode, a smooth variable-sweep comet arc orbits continuously under full motion, breathes in opacity (`ArcBusyPulse`) under reduced motion, and rests cleanly when motion is off.
- Keep rings read-only (non-focusable) and pair with a short Label so assistive technology announces both name and current status.

## Motion

- Circular progress indicator with spring sweep and indeterminate spinner mode.
- In determinate mode (Indeterminate / IsIndeterminate is false), one smooth Smooth spring drives both the clockwise rounded arc and the cached tabular center percentage readout, crossfading to `Success` with a snappy completion checkmark after a 200 ms delay at 100%.
- In indeterminate mode, a smooth variable-sweep comet arc orbits continuously under full motion, breathes in opacity (`ArcBusyPulse`) under reduced motion, and rests cleanly when motion is off.
- All animation frames execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- In determinate mode (Indeterminate / IsIndeterminate is false), one smooth Smooth spring drives both the clockwise rounded arc and the cached tabular center percentage readout, crossfading to `Success` with a snappy completion checkmark after a 200 ms delay at 100%.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Overview

Indeterminate comet loading, determinate spring-smoothed progress with tabular percentage readout, and 100% completion state with Success crossfade and checkmark.

````csharp
new Div
{
    Class = "flex flex-row items-center justify-center gap-7",
    Children =
    [
        new ProgressRing { IsIndeterminate = true, Label = "Loading" },
        new ProgressRing { Value = 68, IsValueVisible = true, Label = "Uploading" },
        new ProgressRing { Value = 100, IsValueVisible = true, Label = "Complete" },
    ],
};
````

### Sizes

Choose ControlSize.Small (20 px / 2 px stroke), ControlSize.Medium (40 px / 3 px stroke, default), or ControlSize.Large (64 px / 4 px stroke), scaling automatically in Compact density.

````csharp
new Div
{
    Class = "flex flex-row items-center justify-center gap-6",
    Children =
    [
        new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Small, Label = "Small" },
        new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Medium, Label = "Medium" },
        new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Large, Label = "Large" },
    ],
};
````

### Determinate progress

One smooth spring (ArcSpring.Smooth) drives both the clockwise rounded arc and the tabular center percentage. Reaching 100% transitions to Success after 200 ms and reveals the completion checkmark.

````csharp
new Div
{
    Class = "flex w-[280px] flex-col items-center gap-4",
    Children =
    [
        new Div
        {
            Class = "flex flex-row items-center justify-center gap-6",
            Children =
            [
                new ProgressRing { Value = value, SizePreset = ControlSize.Medium, IsValueVisible = true },
                new ProgressRing { Value = value, SizePreset = ControlSize.Large, IsValueVisible = true },
            ],
        },
        new Slider { Min = 0, Max = 100, Value = value, ValueChanged = v => value = v },
    ],
};
````

### Custom content

Set Content (or CenterContent) to place custom counts, metrics, or icons inside the ring. Custom content takes precedence over the built-in percentage readout.

````csharp
new Div
{
    Class = "flex flex-row items-center justify-center gap-7",
    Children =
    [
        new ProgressRing
        {
            Value = 3,
            Maximum = 5,
            SizePreset = ControlSize.Large,
            Label = "Files synced",
            Content = new Text("3/5") { Class = "text-[13px] font-medium text-foreground" },
        },
        new ProgressRing
        {
            Value = 82,
            SizePreset = ControlSize.Large,
            Thickness = 5,
            Label = "Storage",
            Content = new Text("82%") { Class = "text-[13px] font-medium text-foreground" },
        },
    ],
};
````

### Semantic tones

Pair Accent, Success, Warning, Danger, and Neutral tones with determinate or indeterminate rings to convey operational status at a glance.

````csharp
new ProgressRing { Value = 72, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Accent, IsValueVisible = true, Label = "Build" };
new ProgressRing { Value = 100, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Success, IsValueVisible = true, Label = "Tests" };
new ProgressRing { Value = 38, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Warning, IsValueVisible = true, Label = "Quota" };
new ProgressRing { Value = 86, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Danger, IsValueVisible = true, Label = "Disk" };
new ProgressRing { Value = 54, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Neutral, IsValueVisible = true, Label = "Archive" };
````

## Related

- [Progress](https://awaui.com/arc/components/progress.md): Determinate and indeterminate linear progress track with semantic tone colors.
- [Skeleton](https://awaui.com/arc/components/skeleton.md): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](https://awaui.com/arc/components/stepper.md): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](https://awaui.com/arc/components/wizard.md): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](https://awaui.com/arc/components/onboarding-checklist.md): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/ProgressRing.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
