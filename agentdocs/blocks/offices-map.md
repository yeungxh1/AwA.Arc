# Offices map

> A dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Content`
- Class: `AwA.Arc.Blocks.OfficesMap`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/offices-map
- Canonical markdown: https://awaui.com/arc/blocks/offices-map.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city.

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
var block = new OfficesMap();
var byName = BlockRegistry.Create("OfficesMap");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Offices` | `IReadOnlyList<OfficePin>?` | `null` | `set` | `data` | Collection or structured offices data consumed by the component. |
| `OnReady` | `Action<OfficesMap>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveOfficeId` | `string` | `not extracted` | `get` | `read-only` | Read-only active office id state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `OfficePin` (record)

An office location pin displayed on OfficesMap.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `City` | `string` | `` | Text data supplied by the consuming application. |
| `Country` | `string` | `` | Text data supplied by the consuming application. |
| `Address` | `string` | `` | Text data supplied by the consuming application. |
| `TeamFocus` | `string` | `` | Text data supplied by the consuming application. |
| `Headcount` | `int` | `` | Numeric value supplied by the consuming application. |
| `UtcOffsetHours` | `int` | `` | Numeric value supplied by the consuming application. |
| `MapX` | `float` | `` | Numeric value supplied by the consuming application. |
| `MapY` | `float` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Dotted global offices map with daylight terminator band, interactive clickable city pins on a retained DrawingSurface (direct pin hit-testing, 60Hz selection pulse ring with 0 DOM rebuilds &amp; 0 idle timers), local times, and a city detail card.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Offices map

A dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new OfficesMap();
var byName = BlockRegistry.Create("OfficesMap");
````

## Related

- [Changelog feed](https://awaui.com/arc/blocks/changelog-feed.md): Release notes you can filter, open in place and scroll through month by month.
- [FAQ section](https://awaui.com/arc/blocks/faq-section.md): FAQs as an accordion, a topic rail, or a searchable list that highlights matches.
- [Contact section](https://awaui.com/arc/blocks/contact-section.md): A validated contact form that morphs into a confirmation, support channels, and office cards with local times.
- [Team showcase](https://awaui.com/arc/blocks/team-showcase.md): A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.
- [Blog grid](https://awaui.com/arc/blocks/blog-grid.md): A blog index with a featured post, a category filter, post cards, pagination and an in-place reader.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/OfficesMap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
