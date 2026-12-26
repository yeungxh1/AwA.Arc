# FAQ section

> FAQs as an accordion, a topic rail, or a searchable list that highlights matches.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Content`
- Class: `AwA.Arc.Blocks.FaqSection`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/faq-section
- Canonical markdown: https://awaui.com/arc/blocks/faq-section.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need FAQs as an accordion, a topic rail, or a searchable list that highlights matches.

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
var block = new FaqSection();
var byName = BlockRegistry.Create("FaqSection");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Heading` | `string` | `"Frequently asked questions"` | `set` | `configuration` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Everything you need to know about licensing, NativeAOT, theming, and support."` | `set` | `configuration` | Secondary heading displayed beneath the primary heading. |
| `Items` | `IReadOnlyList<FaqEntry>?` | `null` | `set` | `data` | Items rendered or managed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `FaqEntry` (record)

A single question/answer entry in FaqSection.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Topic` | `string` | `` | Text data supplied by the consuming application. |
| `Question` | `string` | `` | Text data supplied by the consuming application. |
| `Answer` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

FAQ showcase with layout switcher (Accordion, Topic Rail, Searchable List), live search highlighting match count, and expandable Q&amp;A items.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- FAQ showcase with layout switcher (Accordion, Topic Rail, Searchable List), live search highlighting match count, and expandable Q&amp;A items.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### FAQ section

FAQs as an accordion, a topic rail, or a searchable list that highlights matches.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new FaqSection();
var byName = BlockRegistry.Create("FaqSection");
````

## Related

- [Changelog feed](https://awaui.com/arc/blocks/changelog-feed.md): Release notes you can filter, open in place and scroll through month by month.
- [Contact section](https://awaui.com/arc/blocks/contact-section.md): A validated contact form that morphs into a confirmation, support channels, and office cards with local times.
- [Team showcase](https://awaui.com/arc/blocks/team-showcase.md): A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.
- [Blog grid](https://awaui.com/arc/blocks/blog-grid.md): A blog index with a featured post, a category filter, post cards, pagination and an in-place reader.
- [Manifesto scroll](https://awaui.com/arc/blocks/manifesto-scroll.md): A manifesto in large display type whose words slide into place and illuminate as you scroll, lock sentence by sentence, and end with a signature that draws itself.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/FaqSection.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
