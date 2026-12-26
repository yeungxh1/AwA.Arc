# Getting started

> Install AwA.Arc, register the Tailwind v4 theme sheet, and attach ArcTheme to your UIRoot.

## Identity

- Kind: `doc`
- Section / category: `Docs` / `Docs`
- Install package: `AwAUI.Arc`
- Gallery: https://awaui.com/arc/docs/getting-started
- Canonical markdown: https://awaui.com/arc/docs/getting-started.md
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
using AwA.Arc;
using AwAUI.UI;

public sealed class MyApp : Application
{
    public override void Initialize()
    {
        ArcControls.Register();
        ArcTheme.Register();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Inside your root component:
        // ArcTheme.Attach(Root);
        // ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue));
    }
}
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Card Elevated="true">
    <CardHeader>
        <CardTitle>Arc Runtime Connected</CardTitle>
        <CardDescription>Every attached AwA.Arc component updates immediately when theme tokens change.</CardDescription>
    </CardHeader>
    <CardFooter>
        <Button Variant="ButtonVariant.Primary" OnClick="@(_ => ArcTheme.Apply(t => t.Dark(!_isDark)))">
            Toggle appearance
        </Button>
    </CardFooter>
</Card>
````

## API reference

No public API table could be extracted for this item. Treat the gallery example and source reference as authoritative.

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Call ArcControls.Register() and ArcTheme.Register() inside Application.Initialize(), then attach your UIRoot once on mount.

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

AwA.Arc attaches computed OKLCH design tokens directly to your UIRoot. Try toggling live appearance, density, and toast feedback right here.

````csharp
using AwA.Arc;
using AwAUI.UI;

public sealed class MyApp : Application
{
    public override void Initialize()
    {
        ArcControls.Register();
        ArcTheme.Register();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Inside your root component:
        // ArcTheme.Attach(Root);
        // ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue));
    }
}
````

`.awaui` form:

````xml
@using AwA.Arc

<Card Elevated="true">
    <CardHeader>
        <CardTitle>Arc Runtime Connected</CardTitle>
        <CardDescription>Every attached AwA.Arc component updates immediately when theme tokens change.</CardDescription>
    </CardHeader>
    <CardFooter>
        <Button Variant="ButtonVariant.Primary" OnClick="@(_ => ArcTheme.Apply(t => t.Dark(!_isDark)))">
            Toggle appearance
        </Button>
    </CardFooter>
</Card>
````

### Fluent theme presets

Apply coordinated light/dark mode, accent presets, compact density, and corner styles in a single ArcTheme.Apply call.

````csharp
// Switch theme anywhere at runtime:
ArcTheme.Apply(t => t
    .Dark(true)
    .Accent(ArcAccentPreset.Violet)
    .Compact(false));
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2">
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Violet)))">Violet</Button>
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue)))">Blue</Button>
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Green)))">Green</Button>
</div>
````

## Related

- `design-tokens`
- `motion-and-corners`
- `pixel-theme`
- `localization`

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
