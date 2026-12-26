# Agent loop

> Animated observe-think-act-reflect autonomous agent loop with comet glow trail.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.AgentLoop`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/agent-loop
- Canonical markdown: https://awaui.com/arc/components/agent-loop.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need animated observe-think-act-reflect autonomous agent loop with comet glow trail.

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

new AgentLoop();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Whether the playback and speed footer is shown (default true). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Starts playback automatically on mount in Full motion (default true). |
| `HideModel` | `bool` | `false` | `set` | `configuration` | When true, hides the model mark and name inside the ring (only the loop counter / status shows). |
| `IsLooping` | `bool` | `false` | `set` | `configuration` | Restarts automatically 4 seconds after finishing (default false, matching official Arc). |
| `Labels` | `AgentLoopLabels` | `AgentLoopLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Model` | `AgentLoopModel?` | `null` | `set` | `configuration` | Structured model descriptor (name, custom glyph, and optional tint). Overrides ModelName. |
| `ModelName` | `string` | `"Nimbus Pro 3"` | `set` | `configuration` | Model name shown at the center of the ring when Model is not set. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (e.g., Reduced). |
| `PlaybackLabels` | `AgentLoopPlaybackLabels` | `AgentLoopPlaybackLabels` | `set` | `configuration` | Controls the playback labels setting. |
| `Speed` | `double` | `1` | `set` | `configuration` | Story playback speed multiplier (0 to 4, default 1.0). |
| `Summary` | `string?` | `null` | `set` | `configuration` | Caption shown once the run ends. Null shows the sample summary or a generated Done/Stopped summary. |
| `Task` | `string?` | `null` | `set` | `configuration` | Caption shown while ready, running, or paused. Null shows the sample task for the built-in sample run. |
| `Title` | `string` | `"Agent loop"` | `set` | `configuration` | Card title (default "Agent loop"). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed card width in pixels (e.g., 340 for narrow layout). Default responsive up to 744px. |
| `Iterations` | `IReadOnlyList<AgentLoopIteration>?` | `null` | `set` | `data` | Custom loop iterations. Null plays the built-in 3-loop sample run; an empty list shows an empty resting card. |
| `OnFinished` | `Action<AgentLoopPhase>?` | `null` | `set` | `callback` | Invoked whenever the run reaches its end (Done or Stopped). |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever IsPlaying changes. |
| `OnReady` | `Action<AgentLoop>?` | `null` | `set` | `callback` | Invoked on mount with this live AgentLoop instance for imperative playback control. |
| `OnStationChanged` | `Action<int, AgentLoopStation>?` | `null` | `set` | `callback` | Invoked whenever the head arrives at a station with (zero-based loop index, station). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStation` | `AgentLoopStation?` | `not extracted` | `get` | `read-only` | Read-only active station state exposed by the component. |
| `CanStep` | `bool` | `not extracted` | `get` | `read-only` | Read-only can step state exposed by the component. |
| `CurrentLoop` | `int` | `not extracted` | `get` | `read-only` | Read-only current loop state exposed by the component. |
| `HoveredStation` | `AgentLoopStation?` | `not extracted` | `get` | `read-only` | Read-only hovered station state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `IsStepping` | `bool` | `not extracted` | `get` | `read-only` | Read-only is stepping state exposed by the component. |
| `Phase` | `AgentLoopPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `StoryTime` | `double` | `not extracted` | `get` | `read-only` | Read-only story time state exposed by the component. |
| `TotalTokens` | `long` | `not extracted` | `get` | `read-only` | Read-only total tokens state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AgentLoopCall` (record)

Single tool invocation performed during an AgentLoop iteration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Tool` | `string` | `` | Text data supplied by the consuming application. |
| `Action` | `string` | `` | Text data supplied by the consuming application. |
| `Result` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `AgentLoopCallStatus` | `` | Structured data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |

### `AgentLoopCheck` (record)

The check at the Verify station: passed, or a retry note that sends the loop round again.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Passed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Note` | `string` | `` | Text data supplied by the consuming application. |

### `AgentLoopContext` (record)

A block of context gathered at the start of a loop: a label, an optional detail, its size in tokens, and a 24×24 glyph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Tokens` | `int` | `` | Numeric value supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |

### `AgentLoopIteration` (record)

One Gather → Act → Verify iteration in an AgentLoop run.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ContextTitle` | `string` | `` | Text data supplied by the consuming application. |
| `ContextDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Tokens` | `int` | `` | Numeric value supplied by the consuming application. |
| `Calls` | `IReadOnlyList<AgentLoopCall>` | `` | Collection data supplied by the consuming application. |
| `CheckPassed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CheckNote` | `string` | `` | Text data supplied by the consuming application. |
| `ContextMark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Gather` | `AgentLoopContext` | `` | Gather context: a block joins the context stack (12 o'clock). |
| `Verify` | `AgentLoopCheck` | `` | Verify: a check passes or sends the loop round again (lower left). |

### `AgentLoopLabels` (class)

Every word an AgentLoop shows or announces, in English by default. Matches official `TKCode.Arc.AgentLoopLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Gather` | `string` | `` | Gather context: a block joins the context stack (12 o'clock). |
| `Act` | `string` | `` | Take action: one to three tool calls drop out of the ring and resolve (lower right). |
| `Verify` | `string` | `` | Verify: a check passes or sends the loop round again (lower left). |
| `Ready` | `string` | `` | Before the first beat (or with no iterations). |
| `Running` | `string` | `` | Playing on its own or playing a step. |
| `Paused` | `string` | `` | Paused between beats. |
| `Done` | `string` | `` | The last check passed: the ring is drawn in and the summary shows. |
| `Stopped` | `string` | `` | The last check failed: the ring stays neutral and the stopped summary shows. |
| `LoopCounter` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneIn` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneInShort` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StoppedAfter` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StoppedAfterShort` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ChecksPlaceholder` | `string` | `` | Text data supplied by the consuming application. |
| `CallsPlaceholder` | `string` | `` | Text data supplied by the consuming application. |
| `LanePlaceholder` | `string` | `` | Text data supplied by the consuming application. |
| `Context` | `string` | `` | Text data supplied by the consuming application. |
| `Tokens` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TokensUnit` | `string` | `` | Text data supplied by the consuming application. |
| `ContextPlaceholder` | `string` | `` | Text data supplied by the consuming application. |
| `ContextList` | `string` | `` | Text data supplied by the consuming application. |
| `Calling` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Returned` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Failed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CheckPassed` | `string` | `` | Text data supplied by the consuming application. |
| `Retry` | `string` | `` | Text data supplied by the consuming application. |
| `Speed` | `string` | `` | Text data supplied by the consuming application. |
| `GatheredAnnouncement` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CallingAnnouncement` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ReturnedAnnouncement` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `FailedAnnouncement` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PassedAnnouncement` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RetryAnnouncement` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneSummary` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StoppedSummary` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `FormatTokens` | `Func<double, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `AgentLoopModel` (record)

The model named at the center of an AgentLoop ring.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `AgentLoopPhase` (enum)

Lifecycle phase of an AgentLoop run; the status line in the header shows it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `` | `0` | Before the first beat (or with no iterations). |
| `Running` | `` | `1` | Playing on its own or playing a step. |
| `Paused` | `` | `2` | Paused between beats. |
| `Done` | `` | `3` | The last check passed: the ring is drawn in and the summary shows. |
| `Stopped` | `` | `4` | The last check failed: the ring stays neutral and the stopped summary shows. |

### `AgentLoopPlaybackLabels` (class)

The names the playback buttons of an AgentLoop carry (and their accessible labels).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `` | Text data supplied by the consuming application. |
| `Pause` | `string` | `` | Text data supplied by the consuming application. |
| `Replay` | `string` | `` | Text data supplied by the consuming application. |
| `Step` | `string` | `` | Text data supplied by the consuming application. |
| `Restart` | `string` | `` | Text data supplied by the consuming application. |

### `AgentLoopStation` (enum)

The three stations of an AgentLoop, in the order the head visits them.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Gather` | `` | `0` | Gather context: a block joins the context stack (12 o'clock). |
| `GatherContext` | `` | `0` | Backwards-compatible alias for Gather. |
| `Act` | `` | `1` | Take action: one to three tool calls drop out of the ring and resolve (lower right). |
| `TakeAction` | `` | `1` | Backwards-compatible alias for Act. |
| `Verify` | `` | `2` | Verify: a check passes or sends the loop round again (lower left). |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Animated explainer of the agent loop matching official `TKCode.Arc.AgentLoop` 1:1: a luminous head with a gradient comet trail circles a ring past three stations (Gather context, Take action, Verify) around the model. At Gather a context block joins the stack and tokens count up; at Take action tool calls drop out of the ring on a live pin and resolve; at Verify a check passes or sends the loop round again. Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- Animated explainer of the agent loop matching official `TKCode.Arc.AgentLoop` 1:1: a luminous head with a gradient comet trail circles a ring past three stations (Gather context, Take action, Verify) around the model.
- Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### AgentLoop

Animated observe-think-act-reflect autonomous agent loop with comet glow trail.

````csharp
using AwA.Arc.Special;

new AgentLoop();
````

## Related

- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](https://awaui.com/arc/components/model-training.md): Live loss curve & gradient descent step training diagram.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/AgentLoop.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
