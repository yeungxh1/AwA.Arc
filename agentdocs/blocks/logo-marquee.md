# Logo marquee

> A quiet, continuously moving row of marks with a pause control.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Social proof`
- Class: `AwA.Arc.Blocks.LogoMarquee`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/logo-marquee
- Canonical markdown: https://awaui.com/arc/blocks/logo-marquee.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a quiet, continuously moving row of marks with a pause control.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new LogoMarquee();
var byName = BlockRegistry.Create("LogoMarquee");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Eyebrow` | `string` | `"Powering modern engineering teams worldwide"` | `set` | `configuration` | Small leading text shown above the primary headline. |
| `Logos` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured logos data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Continuous horizontal row of customer wordmarks with Play/Pause toggle, hover pause, speed selector, soft edge masks, and zero-rebuild 60Hz+ seamless `translate3d` scrolling.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Continuous horizontal row of customer wordmarks with Play/Pause toggle, hover pause, speed selector, soft edge masks, and zero-rebuild 60Hz+ seamless `translate3d` scrolling.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Logo marquee

A quiet, continuously moving row of marks with a pause control.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new LogoMarquee();
var byName = BlockRegistry.Create("LogoMarquee");
````

## Related

- [Studio perspectives](https://awaui.com/arc/blocks/studio-perspectives.md): A testimonial stage that shows one large quote at a time with the person and their company, moving on by itself with a blur-and-rise change, progress bars, arrows and a pause button.
- [Stats band](https://awaui.com/arc/blocks/stats-band.md): Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid.
- [Logo field](https://awaui.com/arc/blocks/logo-field.md): A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoMarquee.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
