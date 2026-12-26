# Speculative decoding

> Draft vs. verifier parallel verification laser beam speculative decoding diagram.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.SpeculativeDecoding`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/speculative-decoding
- Canonical markdown: https://awaui.com/arc/components/speculative-decoding.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need draft vs. verifier parallel verification laser beam speculative decoding diagram.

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

new SpeculativeDecoding();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Shows the playback icon buttons in the header (default true). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Plays automatically on mount under Full motion (default true). Under Reduced/Off motion waits for Play. |
| `CardWidthHint` | `float?` | `null` | `set` | `configuration` | Optional initial width hint (e.g. 380 for narrow previews) to avoid initial breakpoint jump. |
| `DraftCost` | `double` | `0.1` | `set` | `configuration` | Cost of one draft token as a share of one target pass, 0..1 (default 0.1). |
| `DraftDetail` | `string?` | `"Small, fast"` | `set` | `configuration` | Detail under the draft lane's name (default `"Small, fast"`). |
| `DraftLabel` | `string?` | `"Draft model"` | `set` | `configuration` | Name of the draft lane (default `"Draft model"`). |
| `DraftLength` | `int` | `4` | `set` | `configuration` | Tokens proposed by the draft model per round, 2 to 8 (default 4). |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | Error message when Status is Error. |
| `IsComparing` | `bool` | `false` | `set` | `configuration` | Shows the target-only line and races it on the same clock (default false). |
| `Labels` | `SpeculativeDecodingLabels` | `SpeculativeDecodingLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (e.g. for Reduced motion showcases and tests). |
| `PassDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Wall duration of one target pass (default 640 ms, clamped 50 ms..10 s). |
| `Seed` | `int` | `25` | `set` | `configuration` | Deterministic seed for simulated guesses (default Seed = 25). |
| `Speed` | `double` | `1` | `set` | `configuration` | Playback speed multiplier (default 1.0). |
| `Status` | `SpeculativeDecodingStatus` | `SpeculativeDecodingStatus.Ready` | `set` | `configuration` | Card status: Ready (default), Loading (dimmed lanes + shimmer), or Error (error status + optional Retry). |
| `TargetDetail` | `string?` | `"Large"` | `set` | `configuration` | Detail under the target lane's name (default `"Large"`). |
| `TargetLabel` | `string?` | `"Target model"` | `set` | `configuration` | Name of the target lane (default `"Target model"`). |
| `Title` | `string` | `"Speculative decoding"` | `set` | `configuration` | Card heading (default `"Speculative decoding"`). |
| `Rounds` | `IReadOnlyList<DecodeRound>?` | `null` | `set` | `data` | Recorded rounds to replay instead of simulating; non-empty hides the draft length slider. |
| `Tokens` | `IReadOnlyList<DecodeToken>?` | `null` | `set` | `data` | Answer tokens for a simulated run; null/empty uses Tokens. |
| `OnComparingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback invoked when the compare switch changes via UI or SetComparing. |
| `OnCompleted` | `Action<int, int, double>?` | `null` | `set` | `callback` | Backwards-compatible completion callback: `(tokens, passes, speedup)`. |
| `OnDraftLengthChanged` | `Action<int>?` | `null` | `set` | `callback` | Callback invoked when the draft length changes via slider or SetDraftLength. |
| `OnReady` | `Action<SpeculativeDecoding>?` | `null` | `set` | `callback` | Callback invoked once mounted so host demos/tests can drive playback or inspect stats. |
| `OnRetryRequested` | `Action?` | `null` | `set` | `callback` | Callback invoked when the Retry button is clicked in Error state; setting it makes Retry visible. |
| `OnRunCompleted` | `Action<DecodeStats>?` | `null` | `set` | `callback` | Official completion callback delivering full DecodeStats when the speculative run finishes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveDraftLength` | `int` | `not extracted` | `get` | `read-only` | Read-only effective draft length state exposed by the component. |
| `EffectiveIsComparing` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective is comparing state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `IsReplay` | `bool` | `not extracted` | `get` | `read-only` | True when replaying recorded Rounds (hides the draft length slider). |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Last accessibility announcement text. |
| `PlannedStats` | `DecodeStats?` | `not extracted` | `get` | `read-only` | Totals of the entire planned run ( if empty). |
| `Stats` | `DecodeStats?` | `not extracted` | `get` | `read-only` | Read-only stats state exposed by the component. |
| `StatusText` | `string` | `not extracted` | `get` | `read-only` | Read-only status text state exposed by the component. |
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

### `DecodeRound` (class)

One recorded round of a speculative run, for Rounds: the tokens the draft model proposed, how many of them the target accepted from the start, and the token the target wrote itself (the correction of the first rejected guess, or a bonus token when every guess was accepted).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Drafts` | `List<string>` | `` | The tokens the draft model proposed, in order, each with its leading space. |
| `Accepted` | `int` | `` | How many drafts the target accepted from the start (clamped to the number of drafts). |
| `TargetToken` | `string` | `` | The token the target model wrote itself, with its leading space. |

### `DecodeStats` (record)

The totals of a speculative run (or of its rounds so far). The speedup counts the draft model's time: `tokens / (passes + draftCost * drafted)`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Passes` | `int` | `` | Target passes, one per round. |
| `Drafted` | `int` | `` | Tokens the draft model proposed. |
| `Accepted` | `int` | `` | How many drafts the target accepted from the start (clamped to the number of drafts). |
| `Tokens` | `int` | `` | Tokens written into the answer. |
| `Acceptance` | `double` | `` | The share of drafted tokens that were accepted, 0 to 1 (0 when nothing was drafted). |
| `TokensPerPass` | `double` | `` | Answer tokens per target pass. |
| `Speedup` | `double` | `` | How many times faster than the target alone (one token per pass), counting the draft model's time. |

### `DecodeToken` (record)

One token of the answer the target model writes, for the simulated run of a SpeculativeDecoding card. The text keeps its leading space, as tokenizers do (`" deploy"`); a token without one (punctuation) stays on the line of the word before it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The token's text, with its leading space. |
| `Ease` | `double?` | `` | How likely the draft model guesses this token, 0 to 1; uses DefaultEase (0.9). |
| `Miss` | `string?` | `` | What the draft model proposes when it misses this token; shows an ellipsis. |
| `WrongGuess` | `string?` | `` | Backwards-compatible alias for Miss. |

### `SpeculativeDecodingLabels` (class)

Every word SpeculativeDecoding shows or announces, apart from the title and lane names. English by default; replace the instance to translate or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `Func<int, string>` | `` | The status line before the run starts; the argument is the draft length. |
| `Drafting` | `Func<int, string>` | `` | The status line while the draft model proposes; the argument is the number of drafts this round. |
| `Verifying` | `Func<int, string>` | `` | The status line while the target checks the drafts; the argument is the number of drafts. |
| `LastToken` | `string` | `` | The status line of a round without drafts (one token left, which the target writes). |
| `Kept` | `Func<int, int, string>` | `` | The status line after a round kept some guesses; the arguments are the kept and the drafted count. |
| `FirstMissed` | `string` | `` | The status line after a round whose first guess was rejected. |
| `AllKept` | `Func<int, string>` | `` | The status line after a round kept every guess; the argument is the number of drafts. |
| `Done` | `Func<int, string>` | `` | The status line at the end; the argument is the number of target passes. |
| `SpeculationDone` | `Func<int, string>` | `` | The status line when the speculative line is done and the target-only line still writes. |
| `CompareDone` | `Func<int, int, string>` | `` | The status line when both lines are done; the arguments are speculative passes and target-only passes. |
| `Loading` | `string` | `` | The status line while Status is Loading. |
| `Error` | `string` | `` | The status line in the error state when ErrorText is empty. |
| `Retry` | `string` | `` | The retry button in the error state. |
| `Output` | `string` | `` | The name of the answer line. |
| `Speculative` | `string` | `` | The name of the answer line while the target-only line is shown. |
| `TargetOnly` | `string` | `` | The name of the target-only line. |
| `PassCount` | `Func<int, string>` | `` | The pass count under a line's name; the argument is the number of passes. |
| `DraftSummary` | `Func<int, int, string>` | `` | The first summary line in the lanes at the end; the arguments are the drafted and the accepted count. |
| `PassSummary` | `Func<int, int, string>` | `` | The second summary line in the lanes at the end; the arguments are the passes and the answer's tokens. |
| `Speedup` | `string` | `` | How many times faster than the target alone (one token per pass), counting the draft model's time. |
| `Acceptance` | `string` | `` | The share of drafted tokens that were accepted, 0 to 1 (0 when nothing was drafted). |
| `TokensPerPass` | `string` | `` | Answer tokens per target pass. |
| `SpeedupSpoken` | `Func<double, string>` | `` | The spoken speedup; the argument is the speedup rounded to one decimal. |
| `AcceptanceSpoken` | `Func<int, string>` | `` | The spoken acceptance; the argument is the percentage. |
| `TokensPerPassSpoken` | `Func<double, string>` | `` | The spoken tokens per pass; the argument is the value rounded to one decimal. |
| `NotYet` | `string` | `` | The spoken value of a statistic before the first round has settled. |
| `DraftLength` | `string` | `` | The label of the draft length slider. |
| `DraftLengthValue` | `Func<int, string>` | `` | The slider's readout; the argument is the draft length. |
| `Compare` | `string` | `` | The compare switch label. |
| `OutputName` | `Func<string, string>` | `` | The accessible name of the answer line. |
| `TargetOnlyName` | `Func<string, string>` | `` | The accessible name of the target-only line. |
| `RoundCorrected` | `Func<int, string, int, string, string, string>` | `` | The hidden summary of a round that corrected a guess. |
| `RoundAllKept` | `Func<int, string, int, string, string>` | `` | The hidden summary of a round that kept every guess. |
| `RoundTargetOnly` | `Func<int, string, string>` | `` | The hidden summary of a round without drafts. |
| `Playing` | `string` | `` | Announced when playback resumes. |
| `Paused` | `string` | `` | Announced when playback pauses. |
| `Restarted` | `string` | `` | Announced when the run restarts. |
| `PlayingFromStart` | `string` | `` | Announced when a finished run plays again. |
| `DraftLengthChanged` | `Func<int, int, double, string>` | `` | Announced when the draft length changes. |
| `CompareOn` | `string` | `` | Announced when the target-only line is turned on. |
| `CompareOff` | `string` | `` | Announced when the target-only line is turned off. |
| `Finished` | `Func<int, int, double, string>` | `` | Announced at the end of the speculative run. |
| `TargetOnlyFinished` | `Func<int, string>` | `` | Announced when the target-only line is done. |

### `SpeculativeDecodingStatus` (enum)

Whether a SpeculativeDecoding card can run, is waiting for its data, or failed to get it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `` | `0` | The status line before the run starts; the argument is the draft length. |
| `Loading` | `` | `1` | The status line while Status is Loading. |
| `Error` | `` | `2` | The status line in the error state when ErrorText is empty. |
| `Running` | `` | `3` | Backwards-compatible alias treated identically to Ready. |
| `Completed` | `` | `4` | Backwards-compatible alias treated identically to Ready. |

## Implementation notes

Animated explainer of speculative decoding ported 1:1 from official `TKCode.Arc`. A small draft model proposes ghost tokens rapidly under a shimmer wave; the large target model checks them in one parallel verification sweep. Accepted guesses earn a check and fly along a critically damped spring into the pre-laid-out answer, the first rejected guess is struck through and replaced by the target's own token, guesses after it fade, and a full-accept round earns a target bonus token. A toggle races a target-only line on the same clock while Speedup, Drafts accepted, and Tokens per pass roll up below. All continuous animation paints natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated explainer of speculative decoding ported 1:1 from official `TKCode.Arc`.
- Accepted guesses earn a check and fly along a critically damped spring into the pre-laid-out answer, the first rejected guess is struck through and replaced by the target's own token, guesses after it fade, and a full-accept round earns a target bonus token.
- All continuous animation paints natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### SpeculativeDecoding

Draft vs. verifier parallel verification laser beam speculative decoding diagram.

````csharp
using AwA.Arc.Special;

new SpeculativeDecoding();
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/SpeculativeDecoding.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
