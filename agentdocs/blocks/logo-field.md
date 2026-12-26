# Logo field

> A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Social proof`
- Class: `AwA.Arc.Blocks.LogoField`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/logo-field
- Canonical markdown: https://awaui.com/arc/blocks/logo-field.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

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
var block = new LogoField();
var byName = BlockRegistry.Create("LogoField");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Heading` | `string` | `"Trusted by product-obsessed teams"` | `set` | `configuration` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Select any customer wordmark to read their verified impact metrics."` | `set` | `configuration` | Secondary heading displayed beneath the primary heading. |
| `Customers` | `IReadOnlyList<CustomerLogoStory>?` | `null` | `set` | `data` | Collection or structured customers data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CustomerLogoStory` (record)

A customer logo with its case study details in LogoField.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Brand` | `string` | `` | Text data supplied by the consuming application. |
| `Industry` | `string` | `` | Text data supplied by the consuming application. |
| `MetricLift` | `string` | `` | Text data supplied by the consuming application. |
| `Quote` | `string` | `` | Text data supplied by the consuming application. |
| `Author` | `string` | `` | Text data supplied by the consuming application. |
| `AccentHex` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Customer brand logo wall with interactive selection opening a concise customer case study card (quote, metric lift, industry) for any clicked logo.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## Responsive and platform behavior

- A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Logo field

A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new LogoField();
var byName = BlockRegistry.Create("LogoField");
````

## Related

- [Logo marquee](https://awaui.com/arc/blocks/logo-marquee.md): A quiet, continuously moving row of marks with a pause control.
- [Studio perspectives](https://awaui.com/arc/blocks/studio-perspectives.md): A testimonial stage that shows one large quote at a time with the person and their company, moving on by itself with a blur-and-rise change, progress bars, arrows and a pause button.
- [Stats band](https://awaui.com/arc/blocks/stats-band.md): Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoField.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
