# Aurora hero

> A full-screen hero where rising aurora light illuminates the headline and catches the glass rim of a product window whose live triage list routes incoming issues to teams as you watch.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Heroes`
- Class: `AwA.Arc.Blocks.AuroraHero`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/hero-aurora
- Canonical markdown: https://awaui.com/arc/blocks/hero-aurora.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a full-screen hero where rising aurora light illuminates the headline and catches the glass rim of a product window whose live triage list routes incoming issues to teams as you watch.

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
var block = new AuroraHero();
var byName = BlockRegistry.Create("AuroraHero");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Eyebrow` | `string` | `"INTRODUCING ARC TRIAGE"` | `set` | `configuration` | Small leading text shown above the primary headline. |
| `Headline` | `string` | `"Route every issue before your team wakes up"` | `set` | `configuration` | Primary headline copy displayed by the component. |
| `Subheadline` | `string` | `"Aurora-lit clarity for product engineering: classify, assign, and verify incoming reports in milliseconds."` | `set` | `configuration` | Secondary headline copy displayed beneath the primary headline. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Full-bleed hero over an animated ArcGradientMesh aurora backdrop with headline, CTAs, and a glass product triage window routing live incoming issues to teams.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Full-bleed hero over an animated ArcGradientMesh aurora backdrop with headline, CTAs, and a glass product triage window routing live incoming issues to teams.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Aurora hero

A full-screen hero where rising aurora light illuminates the headline and catches the glass rim of a product window whose live triage list routes incoming issues to teams as you watch.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new AuroraHero();
var byName = BlockRegistry.Create("AuroraHero");
````

## Related

- [Hero section](https://awaui.com/arc/blocks/hero-section.md): Three full screen SaaS heroes: a live dashboard rising from the bottom edge over a drifting mesh, a workflow graph that routes sample events node by node, and editorial type over a mesh gradient.
- [Hero signup](https://awaui.com/arc/blocks/hero-signup.md): A landing hero with a large headline and an email field that validates, sends and confirms in place, over a quiet dot field with a row of faces as proof.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/AuroraHero.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
