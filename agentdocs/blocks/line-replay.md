# Line replay

> Watch a day of data unfold: the line draws itself as a clock runs, events you mark pop up on the chart when it reaches them, and you can pause, drag to any moment or change the speed.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Line charts`
- Class: `AwA.Arc.Blocks.LineReplay`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/line-replay
- Canonical markdown: https://awaui.com/arc/blocks/line-replay.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need watch a day of data unfold: the line draws itself as a clock runs, events you mark pop up on the chart when it reaches them, and you can pause, drag to any moment or change the speed.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new LineReplay();
var byName = BlockRegistry.Create("LineReplay");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Subtitle` | `string` | `"Watch 24 hours of live requests unfold. Milestones reveal automatically as the playhead crosses them."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Launch day traffic replay"` | `set` | `configuration` | Primary title displayed by the component. |
| `Milestones` | `IReadOnlyList<ReplayMilestone>` | `4 items` | `set` | `data` | Collection or structured milestones data consumed by the component. |
| `TimeLabels` | `IReadOnlyList<string>` | `24 items` | `set` | `data` | Collection or structured time labels data consumed by the component. |
| `Values` | `IReadOnlyList<double>` | `24 items` | `set` | `data` | Collection or structured values data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BlockStatusTone` (enum)

Semantic tone for block badges, indicators, and status dots.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` |  |
| `Accent` | `` | `1` |  |
| `Success` | `` | `2` |  |
| `Warning` | `` | `3` |  |
| `Danger` | `` | `4` |  |

### `ReplayMilestone` (record)

Annotated milestone event that reveals when the playhead passes it in LineReplay.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PointIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `TimeLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Detail` | `string` | `` | Text data supplied by the consuming application. |
| `Tone` | `BlockStatusTone` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Steppable and animated day-in-the-life line chart with play/pause, speed selector (1x / 2x / 4x), timeline scrubber, and event milestone callouts that reveal as the playhead reaches them.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Steppable and animated day-in-the-life line chart with play/pause, speed selector (1x / 2x / 4x), timeline scrubber, and event milestone callouts that reveal as the playhead reaches them.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Line replay

Watch a day of data unfold: the line draws itself as a clock runs, events you mark pop up on the chart when it reaches them, and you can pause, drag to any moment or change the speed.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new LineReplay();
var byName = BlockRegistry.Create("LineReplay");
````

## Related

- [Small multiples](https://awaui.com/arc/blocks/small-multiples.md): A grid of small line charts, one per group, read as a single picture: one crosshair moves through every panel, the y axes switch between each group's own range and a common one, panels re-sort by value, growth or name, and flat groups can be faded.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/LineCharts/LineReplay.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
