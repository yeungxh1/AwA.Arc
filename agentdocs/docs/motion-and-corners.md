# Motion & corners

> Physical damped-harmonic springs, CSS linear() curves, Full/Reduced/Off levels, and AwA.Arc.Themes.Corners.

## Identity

- Kind: `doc`
- Section / category: `Docs` / `Docs`
- Install package: `AwAUI.Arc.Themes.Corners`
- Gallery: https://awaui.com/arc/docs/motion-and-corners
- Canonical markdown: https://awaui.com/arc/docs/motion-and-corners.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use this guide before composing components when the topic affects registration, theme tokens, motion, or visual setup.

### Do not use this when
- No negative selection rule is curated yet; compare the related items before choosing.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Themes.Corners
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
// This package does not expose an additional public control registrar;
// its Arc integration is self-contained or module-initialized.

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Themes.Corners;

ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default)); // 1.0x radii
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half));    // 0.5x radii (pills stay round)
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square));  // 0x sharp corners everywhere
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc
@using AwA.Arc.Themes.Corners

<div class="flex flex-wrap items-center gap-2">
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default)))">Default (1.0×)</Button>
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half)))">Half (0.5×)</Button>
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square)))">Square (0×)</Button>
</div>
````

## API reference

No public API table could be extracted for this item. Treat the gallery example and source reference as authoritative.

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Prefer ArcSpring.Smooth for continuous values (Gauge, AnimatedCounter) and ArcSpring.Snappy for interactive triggers and popovers.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Physical damped-harmonic springs, CSS linear() curves, Full/Reduced/Off levels, and AwA.Arc.Themes.Corners.
- Prefer ArcSpring.Smooth for continuous values (Gauge, AnimatedCounter) and ArcSpring.Snappy for interactive triggers and popovers.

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

Switch corner geometry globally with AwA.Arc.Themes.Corners (Default, Half, or Square) without altering colors, borders, or shadows.

````csharp
using AwA.Arc.Themes.Corners;

ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default)); // 1.0x radii
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half));    // 0.5x radii (pills stay round)
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square));  // 0x sharp corners everywhere
````

`.awaui` form:

````xml
@using AwA.Arc
@using AwA.Arc.Themes.Corners

<div class="flex flex-wrap items-center gap-2">
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default)))">Default (1.0×)</Button>
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half)))">Half (0.5×)</Button>
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square)))">Square (0×)</Button>
</div>
````

### Damped harmonic spring curves

Inspect all seven ArcMotionPresets spring curves plotted live via ArcSpringCurve, and test Full / Reduced / Off motion levels.

````csharp
using AwA.Arc.Motion;

SpringSpec spec = ArcMotionPresets.Get(ArcSpring.Snappy);
ArcSpringCurve curve = ArcSpringCurve.For(ArcSpring.Snappy);
string cssLinear = spec.ToCssLinear();

ArcTheme.Apply(t => t.Motion(ArcMotionLevel.Full));
````

`.awaui` form:

````xml
@using AwA.Arc
@using AwA.Arc.Motion

<div class="flex items-center gap-3">
    <AnimatedCounter Value="@_value.Value" Spring="ArcSpring.Snappy" Class="text-xl font-semibold" />
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Motion(ArcMotionLevel.Reduced)))">Reduced motion</Button>
</div>
````

## Related

- `getting-started`
- `design-tokens`
- `pixel-theme`
- `localization`

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
