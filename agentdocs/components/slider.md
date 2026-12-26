# Slider

> Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.

## Identity

- Kind: `component`
- Section / category: `Components` / `Sliders`
- Class: `AwA.Arc.Slider`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/slider
- Canonical markdown: https://awaui.com/arc/components/slider.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/slider (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.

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
new Slider
{
    DefaultValue = 64,
    ShowValue = true,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Slider DefaultValue="64" ShowValue="true" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | `set` | `configuration` | Initial value when uncontrolled (defaults to Min). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Max` | `double` | `100` | `set` | `configuration` | Maximum value accepted by the control. |
| `Min` | `double` | `0` | `set` | `configuration` | Minimum value accepted by the control. |
| `ShowValue` | `bool` | `false` | `set` | `configuration` | Displays a tabular-nums value label beside the track. |
| `Step` | `double` | `1` | `set` | `configuration` | Snap increment for pointer drag and arrow keys. |
| `Value` | `double?` | `null` | `set` | `configuration` | Controlled numeric value clamped to [Min, Max]. |
| `ValueChanged` | `Action<double>?` | `null` | `set` | `callback` | Callback fired as the thumb drags or steps. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Arc range slider with custom track, accent fill, elevated thumb, pointer drag, and keyboard control.

## Accessibility and interaction

- Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- Arc range slider with custom track, accent fill, elevated thumb, pointer drag, and keyboard control.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- Arc range slider with custom track, accent fill, elevated thumb, pointer drag, and keyboard control.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Playground

Pointer-captured range slider with keyboard stepping and optional tabular value readout.

````csharp
new Slider
{
    DefaultValue = 64,
    ShowValue = true,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Slider DefaultValue="64" ShowValue="true" />
````

### Presets & Readout

Bind Value and ValueChanged to pair a slider with quick preset buttons.

````csharp
new Slider
{
    Value = volume.Value,
    ValueChanged = v => volume.Value = v,
    Min = 0,
    Max = 100,
    Step = 1,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-3 w-full max-w-md">
    <div class="flex items-center justify-between">
        <text class="text-sm font-medium">Output gain</text>
        <Badge Variant="BadgeVariant.Secondary">@Math.Round(_gain.Value)%</Badge>
    </div>
    <Slider Value="@_gain.Value" ValueChanged="v => _gain.Value = v" Min="0" Max="100" Step="1" />
</div>

@code {
    readonly State<double> _gain = new(65);
}
````

### Stepped & Disabled

Custom negative-to-positive stepped ranges and disabled state.

````csharp
new Slider { Min = -50, Max = 50, Step = 10, DefaultValue = 10, ShowValue = true };
new Slider { DefaultValue = 40, ShowValue = true, Disabled = true };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-4 w-full max-w-md">
    <Slider Min="-50" Max="50" Step="10" DefaultValue="10" ShowValue="true" />
    <Slider DefaultValue="40" ShowValue="true" Disabled="true" />
</div>
````

## Related

- [Elastic slider](https://awaui.com/arc/components/elastic-slider.md): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Lens range](https://awaui.com/arc/components/lens-range.md): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](https://awaui.com/arc/components/range-histogram-slider.md): Binned distribution histogram integrated directly above a dual-thumb range slider.
- [Ruler slider](https://awaui.com/arc/components/ruler-slider.md): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source and validation

- `src/AwA.Arc.Primitives/Sliders/Slider.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
