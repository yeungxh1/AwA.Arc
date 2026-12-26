# Branch graph

> Interactive branching execution/commit graph illustration.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.BranchGraph`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/branch-graph
- Canonical markdown: https://awaui.com/arc/components/branch-graph.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need interactive branching execution/commit graph illustration.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new BranchGraph();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Controls the are controls visible behavior or state. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Controls the auto play behavior or state. |
| `DefaultStrategy` | `BranchGraphStrategy` | `BranchGraphStrategy.Before` | `set` | `configuration` | Selects the default strategy mode or option. |
| `Labels` | `BranchGraphLabels` | `BranchGraphLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `PullRequestNumber` | `int` | `0` | `set` | `configuration` | Controls the pull request number setting. |
| `PullRequestTitle` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's pull request title content. |
| `SelectedCommit` | `BranchGraphCommit?` | `null` | `set` | `configuration` | Controls the selected commit setting. |
| `ShowPlaybackControls` | `bool` | `true` | `set` | `configuration` | Controls whether the playback controls is visible. |
| `SourceBranch` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's source branch content. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `StartsFinished` | `bool` | `false` | `set` | `configuration` | Controls the starts finished behavior or state. |
| `Strategy` | `BranchGraphStrategy?` | `null` | `set` | `configuration` | Controls the strategy setting. |
| `TargetBranch` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's target branch content. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Commits` | `IReadOnlyList<BranchGraphCommit>?` | `null` | `set` | `data` | Collection or structured commits data consumed by the component. |
| `OnCommitDrawn` | `Action<BranchGraphCommit, int, BranchGraphCommitKind>?` | `null` | `set` | `callback` | Invoked when the commit drawn event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<BranchGraph>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSelectCommit` | `Action<BranchGraphCommit>?` | `null` | `set` | `callback` | Invoked when the select commit event occurs; inspect the delegate signature for its event payload. |
| `OnSelectedCommitChanged` | `Action<BranchGraphCommit>?` | `null` | `set` | `callback` | Invoked after selected commit changes; inspect the delegate signature for the updated value or event payload. |
| `OnStrategyChanged` | `Action<BranchGraphStrategy>?` | `null` | `set` | `callback` | Invoked after strategy changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline style declarations applied to the component root. |
| `CurrentStrategy` | `BranchGraphStrategy` | `not extracted` | `get` | `read-only` | Read-only current strategy state exposed by the component. |
| `HeadingText` | `string` | `not extracted` | `get` | `read-only` | Read-only heading text state exposed by the component. |
| `IsCycling` | `bool` | `not extracted` | `get` | `read-only` | Read-only is cycling state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `RevealedCount` | `int` | `not extracted` | `get` | `read-only` | Read-only revealed count state exposed by the component. |
| `SummaryText` | `string` | `not extracted` | `get` | `read-only` | Read-only summary text state exposed by the component. |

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

### `BranchGraphCommit` (record)

Single commit entry in a BranchGraph history (listed oldest first; newest renders on top).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Branch` | `string` | `` | Text data supplied by the consuming application. |
| `Message` | `string` | `` | Text data supplied by the consuming application. |
| `Author` | `string` | `` | Text data supplied by the consuming application. |
| `Hash` | `string?` | `` | Text data supplied by the consuming application. |
| `Date` | `string` | `` | Text data supplied by the consuming application. |
| `Kind` | `BranchGraphCommitKind` | `` | Structured data supplied by the consuming application. |
| `Tag` | `string?` | `` | Text data supplied by the consuming application. |
| `Additions` | `int?` | `` | Structured data supplied by the consuming application. |
| `Deletions` | `int?` | `` | Structured data supplied by the consuming application. |
| `Parents` | `string?` | `` | Parent commit ids separated by commas, spaces, or semicolons (first parent on this branch). |
| `Body` | `string?` | `` | Optional extended commit message body shown in the detail card (up to 2 lines). |
| `Files` | `int?` | `` | Optional number of files changed, displayed in the detail card footer. |
| `AuthorColor` | `Color?` | `` | Optional author avatar hue override when AuthorAvatar is not provided. |
| `AuthorAvatar` | `Bitmap?` | `` | Optional author avatar bitmap. |

### `BranchGraphCommitKind` (enum)

Visual role of a commit node inside BranchGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Commit` | `` | `0` |  |
| `Branch` | `` | `1` |  |
| `Merge` | `` | `2` |  |

### `BranchGraphLabels` (class)

Every word a BranchGraph shows or announces, in English by default. Replace the instance to translate or reword; texts with names or numbers are functions so word order can vary. 1:1 port of official Arc `BranchGraphLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Describe` | `Func<string, string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Before` | `string` | `` | Text data supplied by the consuming application. |
| `Merge` | `string` | `` | Text data supplied by the consuming application. |
| `Rebase` | `string` | `` | Text data supplied by the consuming application. |
| `Squash` | `string` | `` | Text data supplied by the consuming application. |
| `StrategyGroup` | `string` | `` | Text data supplied by the consuming application. |
| `JustNow` | `string` | `` | Text data supplied by the consuming application. |
| `CommitList` | `string` | `` | Text data supplied by the consuming application. |
| `GraphName` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `BeforeSummary` | `Func<string, string, int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HistorySummary` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MergeSummary` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RebaseSummary` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SquashSummary` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MergeMessage` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SquashMessage` | `Func<string, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Stats` | `Func<int, int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Files` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Heads` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `BranchGraphStrategy` (enum)

Git pull request integration strategy previewed by BranchGraph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Before` | `` | `0` |  |
| `Merge` | `` | `1` |  |
| `Rebase` | `` | `2` |  |
| `Squash` | `` | `3` |  |

## Implementation notes

Interactive git commit graph that previews how a pull request lands under Before, Merge, Rebase, and Squash strategies with dynamic lane allocation, S-curve cubic Bezier branch-off &amp; merge connectors, first-load sweep, lifted flying commit cards with landing rings, OKLab hash rewrite flash, branch ref pills, and floating commit detail inspection — rendered via a single DrawingSurface with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Interactive git commit graph that previews how a pull request lands under Before, Merge, Rebase, and Squash strategies with dynamic lane allocation, S-curve cubic Bezier branch-off &amp; merge connectors, first-load sweep, lifted flying commit cards with landing rings, OKLab hash rewrite flash, branch ref pills, and floating commit detail inspection — rendered via a single DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### BranchGraph

Interactive branching execution/commit graph illustration.

````csharp
using AwA.Arc.Special;

new BranchGraph();
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](https://awaui.com/arc/components/model-training.md): Live loss curve & gradient descent step training diagram.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/BranchGraph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
