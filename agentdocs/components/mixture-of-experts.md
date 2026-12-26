# Mixture of experts

> Sparse MoE token router with glowing probability ribbons and photon trails.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.MixtureOfExperts`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/mixture-of-experts
- Canonical markdown: https://awaui.com/arc/components/mixture-of-experts.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need sparse MoE token router with glowing probability ribbons and photon trails.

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

new MixtureOfExperts();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Shows the Play / Pause / Route again control button in the header (default true). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Starts the story automatically in full motion (default true). |
| `CapacityFactor` | `double` | `1` | `set` | `configuration` | Capacity factor scaling `ceil(factor * tokens * k / experts)` (default 1.0). Pass PositiveInfinity to never drop tokens. |
| `CardWidthHint` | `float?` | `null` | `set` | `configuration` | Optional initial card width hint (e.g. 360 for narrow previews) to avoid initial-frame breakpoint jump. |
| `FirstChoiceColor` | `Color?` | `null` | `set` | `configuration` | Optional override color for the first-choice expert (defaults to `Series1`). |
| `IsLooping` | `bool` | `true` | `set` | `configuration` | Restarts automatically after the summary hold in full motion (default true). |
| `Labels` | `MixtureOfExpertsLabels` | `MixtureOfExpertsLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (used by the Reduced motion showcase tab). |
| `Parameters` | `MixtureOfExpertsParameters?` | `null` | `set` | `configuration` | Full model parameter breakdown (Total, Shared, PerExpert in billions); defaults to (480, 6, 12). |
| `SecondChoiceColor` | `Color?` | `null` | `set` | `configuration` | Optional override color for the second-choice expert (defaults to `Series2`). |
| `Speed` | `double` | `1` | `set` | `configuration` | Story playback speed multiplier (0..4, default 1.0). |
| `Title` | `string` | `"Mixture of experts routing"` | `set` | `configuration` | Accessible title of the illustration card. |
| `TopK` | `int` | `2` | `set` | `configuration` | Number of experts activated per token: 1 or 2 (default 2). |
| `TotalParametersB` | `double` | `480` | `set` | `configuration` | Legacy total parameter count in billions (used only when Parameters is null). |
| `Experts` | `IReadOnlyList<MixtureOfExpertsExpert>?` | `null` | `set` | `data` | Experts (2..12); null or fewer than 2 falls back to the 8 official default experts. |
| `Tokens` | `IReadOnlyList<MixtureOfExpertsToken>?` | `null` | `set` | `data` | Tokens to route in order; null or empty falls back to the 15 official default tokens. |
| `OnReady` | `Action<MixtureOfExperts>?` | `null` | `set` | `callback` | Callback fired once mounted so host demos can call Restart or inspect readouts. |
| `OnRouted` | `Action<MixtureOfExpertsTokenRoute>?` | `null` | `set` | `callback` | Official callback fired when a token leaves the router with its full MixtureOfExpertsTokenRoute. |
| `OnTokenRouted` | `Action<int, IReadOnlyList<MixtureOfExpertsRoute>>?` | `null` | `set` | `callback` | Backwards-compatible callback fired when a token leaves the router with its edge records. |
| `OnTopKChanged` | `Action<int>?` | `null` | `set` | `callback` | Callback fired when the user switches between Top 1 and Top 2. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveParameters` | `double` | `not extracted` | `get` | `read-only` | Read-only active parameters state exposed by the component. |
| `Capacity` | `int?` | `not extracted` | `get` | `read-only` | Read-only capacity state exposed by the component. |
| `CurrentTokenIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current token index state exposed by the component. |
| `FooterLineText` | `string` | `not extracted` | `get` | `read-only` | Read-only footer line text state exposed by the component. |
| `FooterNoteText` | `string` | `not extracted` | `get` | `read-only` | Read-only footer note text state exposed by the component. |
| `InspectedExpertIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only inspected expert index state exposed by the component. |
| `InspectedTokenIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only inspected token index state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `IsReducedRun` | `bool` | `not extracted` | `get` | `read-only` | Read-only is reduced run state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `LoadBalance` | `double?` | `not extracted` | `get` | `read-only` | Read-only load balance state exposed by the component. |
| `PlannedRoutes` | `IReadOnlyList<MixtureOfExpertsTokenRoute>` | `not extracted` | `get` | `read-only` | Read-only planned routes state exposed by the component. |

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

### `MixtureOfExpertsExpert` (record)

Specialist sub-network inside MixtureOfExperts: a short name, a sentence on what it tends to handle, and an optional 24×24 stroked Lucide SvgDocument icon (null renders its initial).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Handles` | `string?` | `` | Text data supplied by the consuming application. |

### `MixtureOfExpertsLabels` (class)

Every visible and spoken string used by MixtureOfExperts, ported 1:1 from `TKCode.Arc`. Footer notes may include `{token}`, which renders as an inline surface-muted chip.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `TopOne` | `string` | `` | Text data supplied by the consuming application. |
| `TopTwo` | `string` | `` | Text data supplied by the consuming application. |
| `TopKGroup` | `string` | `` | Text data supplied by the consuming application. |
| `ActiveParameters` | `string` | `` | Text data supplied by the consuming application. |
| `OfTotal` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ParametersSpoken` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Input` | `string` | `` | Text data supplied by the consuming application. |
| `Router` | `string` | `` | Text data supplied by the consuming application. |
| `Experts` | `string` | `` | Text data supplied by the consuming application. |
| `Output` | `string` | `` | Text data supplied by the consuming application. |
| `Scoring` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ScoringNote` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Full` | `string` | `` | Text data supplied by the consuming application. |
| `NotePair` | `Func<string, string, int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NoteSingle` | `Func<string, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NoteDropped` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NotePassThrough` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `And` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SummaryNote` | `Func<int, int, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NoTokens` | `string` | `` | Text data supplied by the consuming application. |
| `ExpertLoad` | `Func<int, int?, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LoadBalance` | `string` | `` | Load balance once this token is routed: `(E - max / mean) / (E - 1)` clamped to [0, 1]; null while nothing has been routed. |
| `NothingRouted` | `string` | `` | Text data supplied by the consuming application. |
| `LoadBalanceSpoken` | `Func<int, int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Play` | `string` | `` | Text data supplied by the consuming application. |
| `Pause` | `string` | `` | Text data supplied by the consuming application. |
| `Replay` | `string` | `` | Text data supplied by the consuming application. |
| `Paused` | `string` | `` | Text data supplied by the consuming application. |
| `Resumed` | `string` | `` | Text data supplied by the consuming application. |
| `Restarted` | `string` | `` | Text data supplied by the consuming application. |
| `Pinned` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `UnpinnedResumed` | `string` | `` | Text data supplied by the consuming application. |
| `Unpinned` | `string` | `` | Text data supplied by the consuming application. |
| `TopKChanged` | `Func<int, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `MixtureOfExpertsParameters` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Total` | `double` | `` | Numeric value supplied by the consuming application. |
| `Shared` | `double` | `` | Numeric value supplied by the consuming application. |
| `PerExpert` | `double` | `` | Numeric value supplied by the consuming application. |

### `MixtureOfExpertsRoute` (record)

Single routed edge between a token and an expert (backwards-compatible event payload).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `TokenIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `ExpertIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Weight` | `double` | `` | Numeric value supplied by the consuming application. |
| `Rank` | `int` | `` | Numeric value supplied by the consuming application. |
| `Dropped` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `MixtureOfExpertsToken` (record)

One token routed by MixtureOfExperts: its text (spaces kept) and optional raw gate scores per expert. When Scores is null or empty, stable example scores are synthesized from Text.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Scores` | `IReadOnlyList<double>?` | `` | The gate's normalized score for every expert (sums to 1). |

### `MixtureOfExpertsTokenRoute` (class)

How one token was routed in a MixtureOfExperts plan: normalized gate scores, chosen Top-K experts (best first), renormalized weights, dropped experts at capacity, cumulative loads, total routes, and resulting load balance.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | The token's position in the sequence. |
| `Token` | `string` | `` | The token's text (including leading/trailing whitespace). |
| `Scores` | `IReadOnlyList<double>` | `` | The gate's normalized score for every expert (sums to 1). |
| `Experts` | `IReadOnlyList<int>` | `` | Collection data supplied by the consuming application. |
| `Weights` | `IReadOnlyList<double>` | `` | Renormalized weights within the chosen experts, in the order of Experts. |
| `Dropped` | `IReadOnlyList<int>` | `` | Collection data supplied by the consuming application. |
| `IsPassThrough` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Loads` | `IReadOnlyList<int>` | `` | Cumulative token count per expert once this token has been routed. |
| `Routes` | `int` | `` | Total accepted expert assignments up to and including this token. |
| `LoadBalance` | `double?` | `` | Load balance once this token is routed: `(E - max / mean) / (E - 1)` clamped to [0, 1]; null while nothing has been routed. |

## Implementation notes

Animated explainer of a sparse Mixture-of-Experts layer ported 1:1 from official `TKCode.Arc`. Tokens enter one at a time; a router scores every expert with animated bars and percentages; packets with two-part arc-length trails travel to the Top-K experts (stopping 5 px short of full experts); active tiles light in first/second choice colors and roll their counters; outputs curve along cubic Béziers to a merge joint and slide into the output chip. Hovering or pinning any token or expert holds the story on its route or load. Rendered natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated explainer of a sparse Mixture-of-Experts layer ported 1:1 from official `TKCode.Arc`.
- Tokens enter one at a time; a router scores every expert with animated bars and percentages; packets with two-part arc-length trails travel to the Top-K experts (stopping 5 px short of full experts); active tiles light in first/second choice colors and roll their counters; outputs curve along cubic Béziers to a merge joint and slide into the output chip.

## Responsive and platform behavior

- Hovering or pinning any token or expert holds the story on its route or load.

## Performance

- Rendered natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### MixtureOfExperts

Sparse MoE token router with glowing probability ribbons and photon trails.

````csharp
using AwA.Arc.Special;

new MixtureOfExperts();
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Model training](https://awaui.com/arc/components/model-training.md): Live loss curve & gradient descent step training diagram.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/MixtureOfExperts.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
