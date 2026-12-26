# Reasoning tree

> Tree-of-thought branching candidate exploration diagram.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.ReasoningTree`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/reasoning-tree
- Canonical markdown: https://awaui.com/arc/components/reasoning-tree.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need tree-of-thought branching candidate exploration diagram.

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

new ReasoningTree();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional override for the kept-thought / winning-path accent color (default Series1). |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Shows the playback and beam width footer (default true). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Starts playing automatically on mount in Full motion (default true). |
| `BeamWidth` | `int` | `2` | `set` | `configuration` | How many thoughts survive each depth (1 to 3, default 2). |
| `IsLooping` | `bool` | `false` | `set` | `configuration` | Restarts automatically 4 seconds after finishing (default false, matching official Arc). |
| `Labels` | `ReasoningTreeLabels` | `ReasoningTreeLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `ModelName` | `string` | `"Lumen 4"` | `set` | `configuration` | Model name shown beside the sparkle mark in the header (default "Lumen 4"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (e.g. Reduced). |
| `PlaybackLabels` | `ReasoningTreePlaybackLabels` | `ReasoningTreePlaybackLabels` | `set` | `configuration` | Controls the playback labels setting. |
| `Question` | `string` | `"How should we move the photo archive?"` | `set` | `configuration` | Short question on the root node (default photo archive sample question). |
| `QuestionDetail` | `string?` | `null` | `set` | `configuration` | Full question shown in the root's hover/focus tag; null uses the sample detail or Question. |
| `Seed` | `int` | `7` | `set` | `configuration` | Seed for thoughts without an explicit score (default 7). |
| `Speed` | `double` | `1` | `set` | `configuration` | Story playback speed multiplier (0 to 4, default 1.0). |
| `Title` | `string` | `"Tree of thoughts"` | `set` | `configuration` | Header title (default "Tree of thoughts"; hidden on compact cards under 520px). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed card width in pixels (e.g. 360 for narrow outline layout). Default responsive up to 744px. |
| `Thoughts` | `IReadOnlyList<ReasoningThought>?` | `null` | `set` | `data` | Depth-1 thoughts with nested children up to depth 3. Null or empty plays the built-in 21-thought archive move story. |
| `OnAnswered` | `Action<ReasoningThought>?` | `null` | `set` | `callback` | Backwards-compatible callback invoked with the winning ReasoningThought when the search reaches its answer. |
| `OnAnsweredDetail` | `Action<ReasoningTreeAnsweredEventArgs>?` | `null` | `set` | `callback` | Official Arc detailed callback invoked with answer, winning path, beam width, and effective score. |
| `OnBeamWidthChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked whenever the user or code changes the active beam width (1..3). |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever IsPlaying changes. |
| `OnReady` | `Action<ReasoningTree>?` | `null` | `set` | `callback` | Invoked on mount with this live ReasoningTree instance for imperative control. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBeamWidth` | `int` | `not extracted` | `get` | `read-only` | Read-only active beam width state exposed by the component. |
| `ActiveSeed` | `int` | `not extracted` | `get` | `read-only` | Read-only active seed state exposed by the component. |
| `ActiveTagNodeIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active tag node index state exposed by the component. |
| `Answer` | `ReasoningThought?` | `not extracted` | `get` | `read-only` | Read-only answer state exposed by the component. |
| `CanStep` | `bool` | `not extracted` | `get` | `read-only` | Read-only can step state exposed by the component. |
| `FocusedNodeIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only focused node index state exposed by the component. |
| `HoveredNodeIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered node index state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `StoryTime` | `double` | `not extracted` | `get` | `read-only` | Read-only story time state exposed by the component. |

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

### `ReasoningThought` (record)

One thought of a ReasoningTree: a short label for the node, the full sentence for the inspection tag and assistive text, an optional illustrative score (null receives a deterministic seeded score), and the thoughts it leads to (read to depth 3).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Score` | `double?` | `` | The answer's score: its own, or the seeded one when it has none. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Children` | `IReadOnlyList<ReasoningThought>?` | `` | Collection data supplied by the consuming application. |
| `Key` | `string?` | `` | Text data supplied by the consuming application. |
| `Text` | `string?` | `` | Text data supplied by the consuming application. |

### `ReasoningTreeAnsweredEventArgs` (class)

Event payload emitted when ReasoningTree reaches its answer, matching official `TKCode.Arc.ReasoningTreeAnsweredEventArgs` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Answer` | `ReasoningThought` | `` | The thought the search chose as its answer. |
| `Path` | `IReadOnlyList<ReasoningThought>` | `` | The winning path from depth 1 to the answer (the answer is last). |
| `BeamWidth` | `int` | `` | The beam width the search ran with (1 to 3). |
| `Score` | `double` | `` | The answer's score: its own, or the seeded one when it has none. |

### `ReasoningTreeLabels` (class)

Every word a ReasoningTree shows or announces, in English by default, matching official `TKCode.Arc.ReasoningTreeLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `QuestionColumn` | `string` | `` | The header of the question column (wide layout). |
| `DepthColumn` | `Func<int, string>` | `` | The header of a depth column; the argument is the depth (1 to 3). |
| `KeptCount` | `Func<int, int, string>` | `` | The count beside a depth header once that depth is pruned; the arguments are kept and candidates. |
| `BestOf` | `Func<int, string>` | `` | The count beside the last depth's header once the answer is chosen; the argument is the candidates. |
| `Ready` | `string` | `` | The header status before the search starts (and while it waits at its first beat). |
| `Reading` | `string` | `` | The header status while the question is read, before the first thoughts appear. |
| `Proposing` | `Func<int, string>` | `` | The header status while thoughts are proposed; the argument is how many. |
| `Proposed` | `Func<int, string>` | `` | The header status when paused or stepping after thoughts were proposed; the argument is how many. |
| `Scoring` | `Func<int, string>` | `` | The header status while thoughts are scored; the argument is how many. |
| `Scored` | `Func<int, string>` | `` | The header status when paused or stepping after thoughts were scored; the argument is how many. |
| `Keeping` | `Func<int, string>` | `` | The header status while the best thoughts are kept; the argument is how many survive. |
| `KeptBest` | `Func<int, string>` | `` | The header status when paused or stepping after the best thoughts were kept; the argument is how many. |
| `AnswerFound` | `string` | `` | The header status once the answer is found. |
| `NothingToSearch` | `string` | `` | The header status of a tree without thoughts. |
| `PlaybackGroup` | `string` | `` | The accessible name of the group of playback buttons. |
| `BeamWidth` | `string` | `` | The beam width the search ran with (1 to 3). |
| `BeamWidthShort` | `string` | `` | The label before the beam width control on compact cards (under 520px). |
| `NotScored` | `string` | `` | The fate of a thought that is shown but not scored yet. |
| `FateScored` | `string` | `` | The fate of a scored thought whose depth is not pruned yet. |
| `FateKept` | `string` | `` | The fate of a thought that survived its depth. |
| `FatePruned` | `string` | `` | The fate of a thought that was pruned. |
| `FateOnPath` | `string` | `` | The fate of a kept thought on the path from the question to the answer. |
| `FateAnswer` | `string` | `` | The fate of the answer. |
| `QuestionMeta` | `string` | `` | The second line of the question's tag. |
| `ScoreMeta` | `Func<string, string, string>` | `` | The second line of a scored thought's tag; the arguments are the formatted score and the fate. |
| `FormatScore` | `Func<double, string>` | `` | Formats a score (default two decimals, "0.82"). |
| `ThoughtName` | `Func<string, string, string>` | `` | The accessible name of a thought; the arguments are its full text and its tag's second line. |
| `QuestionName` | `Func<string, string>` | `` | The accessible name of the question node; the argument is the full question. |
| `TreeName` | `Func<string, string>` | `` | The accessible name of the tree; the argument is the full question. |
| `ThoughtPosition` | `Func<int, int, int, string>` | `` | The help text of a thought: its depth, its place among the shown siblings and their number. |
| `ReadyAnnouncement` | `string` | `` | Announced when the reader pauses or restarts before the first thoughts. |
| `ProposedAnnouncement` | `Func<int, int, string>` | `` | Announced after thoughts are proposed; the arguments are the depth and how many. |
| `ScoredAnnouncement` | `Func<int, int, string, string, string>` | `` | Announced after thoughts are scored; the arguments are the depth, how many, the best label and its score. |
| `KeptAnnouncement` | `Func<int, int, int, string>` | `` | Announced after a depth is pruned; the arguments are the depth, the kept and the candidates. |
| `AnswerAnnouncement` | `Func<string, string, string>` | `` | Announced when the search ends; the arguments are the answer's score and full text. |
| `BeamWidthAnnouncement` | `Func<int, string>` | `` | Announced when the beam width changes; the argument is the new width. |

### `ReasoningTreePlaybackLabels` (class)

Playback button accessible labels and tooltips for ReasoningTree, matching official `TKCode.Arc.ExplainerPlaybackLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `` | Text data supplied by the consuming application. |
| `Pause` | `string` | `` | Text data supplied by the consuming application. |
| `Replay` | `string` | `` | Text data supplied by the consuming application. |
| `Step` | `string` | `` | Text data supplied by the consuming application. |
| `Restart` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Interactive Tree-of-Thoughts beam search explainer matching official `TKCode.Arc.ReasoningTree` 1:1: each depth proposes candidate thoughts as horizontal S-curve cubic-Bézier edges (or indented rounded elbows in narrow columns) draw out of their parents, scores them with bars filling while tabular digits count up, keeps the best BeamWidth survivors and prunes the rest (fading to 40% while edges retract), expands survivors up to depth 3, and illuminates the winning path from question to answer with a leading-head sheen, success settlement, and tactile press micro-animation. All 60fps rendering runs via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Interactive Tree-of-Thoughts beam search explainer matching official `TKCode.Arc.ReasoningTree` 1:1: each depth proposes candidate thoughts as horizontal S-curve cubic-Bézier edges (or indented rounded elbows in narrow columns) draw out of their parents, scores them with bars filling while tabular digits count up, keeps the best BeamWidth survivors and prunes the rest (fading to 40% while edges retract), expands survivors up to depth 3, and illuminates the winning path from question to answer with a leading-head sheen, success settlement, and tactile press micro-animation.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- All 60fps rendering runs via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ReasoningTree

Tree-of-thought branching candidate exploration diagram.

````csharp
using AwA.Arc.Special;

new ReasoningTree();
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/ReasoningTree.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
