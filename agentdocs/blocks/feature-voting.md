# Feature voting

> A compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Support`
- Class: `AwA.Arc.Blocks.FeatureVoting`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/feature-voting
- Canonical markdown: https://awaui.com/arc/blocks/feature-voting.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new FeatureVoting();
var byName = BlockRegistry.Create("FeatureVoting");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `PollSubtitle` | `string` | `"Cast your vote to help prioritize Q3 engineering work."` | `set` | `configuration` | Text value controlling the component's poll subtitle content. |
| `PollTitle` | `string` | `"What should we ship next?"` | `set` | `configuration` | Text value controlling the component's poll title content. |
| `Options` | `IReadOnlyList<ProposalOption>` | `4 items` | `set` | `data` | Selectable options rendered by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ProposalOption` (record)

Public record used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string` | `` | Text data supplied by the consuming application. |
| `BaseVotes` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Compact feature poll card: selectable proposals with rolling vote counts & share bars, Submit vote transitioning to results state.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results.
- Compact feature poll card: selectable proposals with rolling vote counts & share bars, Submit vote transitioning to results state.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Feature voting

A compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new FeatureVoting();
var byName = BlockRegistry.Create("FeatureVoting");
````

## Related

- [Activity feed](https://awaui.com/arc/blocks/activity-feed.md): What happened in a workspace, grouped by day: who did what with an icon per kind, filter chips and a person picker, and new items that slide in live or wait behind a pill while paused.
- [Support widget](https://awaui.com/arc/blocks/support-widget.md): The floating help widget a customer opens from the corner of a site: a greeting, article search and recent articles, a chat with the team that shows typing and replies, and the history of earlier conversations.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/Support/FeatureVoting.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
