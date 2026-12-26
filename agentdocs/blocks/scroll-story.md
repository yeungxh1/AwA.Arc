# Scroll story

> A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Features`
- Class: `AwA.Arc.Blocks.ScrollStory`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/scroll-story
- Canonical markdown: https://awaui.com/arc/blocks/scroll-story.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.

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
var block = new ScrollStory();
var byName = BlockRegistry.Create("ScrollStory");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Heading` | `string` | `"From raw event to decisive action"` | `set` | `configuration` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Step through each chapter to watch the pinned preview stage adapt."` | `set` | `configuration` | Secondary heading displayed beneath the primary heading. |
| `Chapters` | `IReadOnlyList<ScrollStoryChapter>?` | `null` | `set` | `data` | Collection or structured chapters data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ScrollStoryChapter` (record)

A chapter step in ScrollStory.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Eyebrow` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Body` | `string` | `` | Text data supplied by the consuming application. |
| `MetricLabel` | `string` | `` | Text data supplied by the consuming application. |
| `MetricValue` | `string` | `` | Text data supplied by the consuming application. |
| `SparkValues` | `double[]` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Narrative feature walkthrough with clickable/steppable story chapters alongside a pinned preview stage that switches visual content per active step.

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
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Scroll story

A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new ScrollStory();
var byName = BlockRegistry.Create("ScrollStory");
````

## Related

- [Spotlight grid](https://awaui.com/arc/blocks/spotlight-grid.md): Feature cards lit by one soft light that follows the pointer or the keyboard focus across the grid, warming the faces and lighting the borders it passes.
- [Feature bento](https://awaui.com/arc/blocks/feature-bento.md): A bento grid of features in cards of different sizes, each with a small live drawing that moves only while on screen.
- [Comparison table](https://awaui.com/arc/blocks/comparison-table.md): An us versus them table with a pinned header, a highlighted column and a stacked phone view.
- [Zoom into UI](https://awaui.com/arc/blocks/zoom-into-ui.md): A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ScrollStory.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
