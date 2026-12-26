# Design tokens

> Semantic OKLCH color ramps, 8 accent presets, elevation shadows, radii, and density scales.

## Identity

- Kind: `doc`
- Section / category: `Docs` / `Docs`
- Install package: `AwAUI.Arc`
- Gallery: https://awaui.com/arc/docs/design-tokens
- Canonical markdown: https://awaui.com/arc/docs/design-tokens.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use this guide before composing components when the topic affects registration, theme tokens, motion, or visual setup.

### Do not use this when
- No negative selection rule is curated yet; compare the related items before choosing.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcBundleControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
// Inside any Component.Build() — automatically reactive:
ArcDesignTokens tokens = ArcTheme.Tokens;

Color bg = tokens.Background;
Color surface = tokens.Surface;
Color accent = tokens.Accent;
Color[] chartSeries = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
Color[] status = [tokens.Success, tokens.Warning, tokens.Danger];
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="rounded-panel border border-border bg-surface p-4 shadow-resting">
    <span class="text-sm font-semibold text-foreground">Reactive OKLCH Surface</span>
    <span class="text-xs text-accent">Accent: @Oklch.ToCssHex(ArcTheme.Tokens.Accent)</span>
</div>
````

## API reference

No public API table could be extracted for this item. Treat the gallery example and source reference as authoritative.

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Read ArcTheme.Tokens inside Build() or reference Tailwind token utilities (bg-surface, text-secondary, border-border) so components react automatically to theme changes.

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

Live semantic OKLCH token swatches read reactively from ArcTheme.Tokens. Switch accents or light/dark mode below to watch every swatch recompute.

````csharp
// Inside any Component.Build() — automatically reactive:
ArcDesignTokens tokens = ArcTheme.Tokens;

Color bg = tokens.Background;
Color surface = tokens.Surface;
Color accent = tokens.Accent;
Color[] chartSeries = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
Color[] status = [tokens.Success, tokens.Warning, tokens.Danger];
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="rounded-panel border border-border bg-surface p-4 shadow-resting">
    <span class="text-sm font-semibold text-foreground">Reactive OKLCH Surface</span>
    <span class="text-xs text-accent">Accent: @Oklch.ToCssHex(ArcTheme.Tokens.Accent)</span>
</div>
````

### Density & geometry tokens

Comfortable and Compact densities adjust control heights, typography steps, and corner radii together.

````csharp
ArcTheme.Apply(t => t.Compact(true));
var tokens = ArcTheme.Tokens;
// tokens.ControlSizeMD -> 34px (Compact) vs 44px (Comfortable)
// tokens.RadiusControl -> 10px (Compact) vs 18px (Comfortable)
````

`.awaui` form:

````xml
@using AwA.Arc

<SegmentedControl Size="ControlSize.Small"
                  Options="@_densityOptions"
                  Value="@(ArcTheme.Tokens.Density == ArcDensity.Compact ? "compact" : "comfortable")"
                  ValueChanged="@(v => ArcTheme.Apply(t => t.Compact(v == "compact")))" />
````

## Related

- `getting-started`
- `motion-and-corners`
- `pixel-theme`
- `localization`

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
