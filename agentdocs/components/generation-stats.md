# Generation stats

> Tokens/sec, TTFT and total cost telemetry strip.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.GenerationStats`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/generation-stats
- Canonical markdown: https://awaui.com/arc/components/generation-stats.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need tokens/sec, TTFT and total cost telemetry strip.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new GenerationStats
{
    Simulation = GenerationStatsSimulation.CreateDefault(),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | `set` | `configuration` | Shows the Retry button inside the error row. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Automatically plays the simulation on mount when Status is null. |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional fixed width for testing 600 px / 440 px breakpoints. |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | Reason shown in the error row when Status is Error. |
| `IsExpanded` | `bool` | `false` | `set` | `configuration` | Whether the latency bar and token breakdown table are expanded. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Pauses simulation & frame clock with zero idle timers. |
| `Labels` | `GenerationStatsLabels` | `Default` | `set` | `configuration` | All visible and screen-reader copy & formatting callbacks. |
| `Model` | `GenerationModel?` | `null` | `set` | `configuration` | Model name, provider key, API id, and optional custom SvgDocument mark. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | `set` | `configuration` | Backward-compatible display name fallback when Model is null. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides Full / Reduced / Off motion behavior. |
| `Note` | `object?` | `null` | `set` | `configuration` | Footnote string or Node displayed beside the Copy JSON button. |
| `Pricing` | `GenerationPricing?` | `null` | `set` | `configuration` | Per-million-token USD rates (input, cachedInput, output); null hides Rate column. |
| `Simulation` | `GenerationStatsSimulation?` | `CreateDefault()` | `set` | `configuration` | Deterministic multi-run stream simulation; set null for Idle strip. |
| `StartedAt` | `DateTimeOffset?` | `null` | `set` | `configuration` | Request start timestamp used to count live TTFT and total latency. |
| `Status` | `GenerationStatus?` | `null` | `set` | `configuration` | Lifecycle phase (Idle, Waiting, Streaming, Done/Complete, Stopped, Error). Null plays Simulation. |
| `Usage` | `GenerationUsage?` | `null` | `set` | `configuration` | Token usage (input, cached, output, reasoning), TTFT, duration, speed, and reported cost. |
| `Variant` | `GenerationStatsVariant` | `Card` | `set` | `configuration` | Bordered four-cell Card or compact wrapping Inline strip. |
| `SpeedSamples` | `IReadOnlyList<double>?` | `null` | `set` | `data` | Explicit tokens/sec sparkline readings overriding the 160 ms EMA series. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | `set` | `callback` | Optional clock source for live TTFT/duration calculation (tests replace this; simulation uses its own virtual clock). |
| `OnCopyJson` | `Action<string>?` | `null` | `set` | `callback` | Callback receiving the AOT-safe indented JSON payload when copied. |
| `OnDetailsToggled` | `Action<bool>?` | `null` | `set` | `callback` | Callback when the user expands or collapses Details. |
| `OnReady` | `Action<GenerationStats>?` | `null` | `set` | `callback` | Invoked once mounted (useful for imperative control and testing). |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Callback when the user clicks Retry on a failed response. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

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

### `GenerationModel` (class)

The model that answered: its name as people know it, your key for its provider, its API id and, optionally, its mark.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The name as people know it; the strip is named after it and its monogram is the name's first letter. |
| `Provider` | `string?` | `` | Your key for the provider, written as given into the copied JSON; null or empty leaves it out. |
| `Id` | `string?` | `` | The API id, written into the copied JSON. |
| `Mark` | `SvgDocument?` | `` | An optional stroked SVG mark drawn as the model's mark; null draws a rounded monogram. |
| `MarkColor` | `Color?` | `` | The mark's tint color; null uses the secondary foreground color. |

### `GenerationPricing` (record)

Prices in US dollars per million tokens. Reasoning tokens bill at the output rate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `` | Input, per million tokens. |
| `CachedInput` | `double?` | `` | Cached input, per million tokens; null bills cached tokens at the input rate. |
| `Output` | `double` | `` | Output (and reasoning), per million tokens. |
| `InputPerMillion` | `double` | `` | Backward-compatible alias for Input. |
| `CachedInputPerMillion` | `double` | `` | Backward-compatible alias for CachedInput (defaults to Input when unset). |
| `OutputPerMillion` | `double` | `` | Backward-compatible alias for Output. |

### `GenerationStatsLabels` (class)

Every word GenerationStats shows or says, in English by default. Replace the whole object to localize or reword; the parts that hold a number or a name are format functions that receive it already formatted.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Group` | `Func<string, string>` | `` | The name of the strip, from the model's name: "{model} stats". |
| `UnknownModel` | `string` | `` | The name shown when no model is given. |
| `Idle` | `string` | `` | The status before the request is sent. |
| `Waiting` | `string` | `` | The status until the first token. |
| `Streaming` | `string` | `` | The status while tokens arrive. |
| `DoneIn` | `Func<string, string>` | `` | The status of a finished response, from its total time: "Done in 4.18s". |
| `Done` | `string` | `` | The status of a finished response whose time is not known. |
| `StoppedAt` | `Func<string, string>` | `` | The status of a stopped response, from its total time: "Stopped at 1.90s". |
| `Stopped` | `string` | `` | The status of a stopped response whose time is not known. |
| `Failed` | `string` | `` | The status of a failed request. |
| `DefaultError` | `string` | `` | The reason shown when a request failed without one. |
| `FirstToken` | `string` | `` | The label of the first cell. |
| `Speed` | `string` | `` | The label of the second cell. |
| `Output` | `string` | `` | The label of the third cell. |
| `Cost` | `string` | `` | The label of the fourth cell. |
| `SpeedUnit` | `string` | `` | The unit after a speed: "88 tok/s". |
| `ToFirstToken` | `string` | `` | The words after the time to first token on the inline line: "412ms to first token". |
| `TokensUnit` | `string` | `` | The words after the output tokens on the inline line: "284 tokens". |
| `Currency` | `string` | `` | The symbol before a cost. |
| `NoValue` | `string` | `` | What a value without data reads. |
| `Details` | `string` | `` | The Details button. |
| `ShowDetails` | `string` | `` | The name of the Details button while the breakdown is closed. |
| `HideDetails` | `string` | `` | The name of the Details button while the breakdown is open. |
| `Retry` | `string` | `` | The Retry button of a failed request. |
| `Latency` | `string` | `` | The heading of the latency bar. |
| `LatencyFirstToken` | `string` | `` | The first part of the latency bar: the wait for the first token. |
| `Generation` | `string` | `` | The second part of the latency bar: the time spent generating. |
| `Total` | `string` | `` | The whole time, in the latency legend and the table's last row. |
| `TokenUsage` | `string` | `` | The caption of the token table. |
| `TypeColumn` | `string` | `` | The table's first column header (the row names). |
| `TokensColumn` | `string` | `` | The table's token count column. |
| `RateColumn` | `string` | `` | The table's rate column (hidden without prices and below 440px). |
| `CostColumn` | `string` | `` | The table's cost column. |
| `InputRow` | `string` | `` | The input row (not cached). |
| `CachedRow` | `string` | `` | The cached input row. |
| `OutputRow` | `string` | `` | The output row. |
| `ReasoningRow` | `string` | `` | The reasoning row. |
| `Rate` | `Func<string, string>` | `` | A rate, from the formatted price per million tokens: "$3.00 / M". |
| `RateSpoken` | `Func<string, string>` | `` | A rate read aloud: "$3.00 per million tokens". |
| `CopyJson` | `string` | `` | The name of the copy button. |
| `CopiedJson` | `string` | `` | The name of the copy button right after copying. |
| `Cell` | `Func<string, string, string>` | `` | A cell read aloud, from its label and value: "First token, 412ms". |
| `DoneAnnouncement` | `Func<string, string, string, string, string, string>` | `` | The settled outcome read by the polite status region, from the model, the time, the output tokens, the speed and the cost (each formatted, or null when unknown): "{model} done in 4.18s, 284 output tokens at 88 tokens per second, $0.0077". |
| `StoppedAnnouncement` | `Func<string, string, string>` | `` | A stop read aloud, from the model and the time: "{model} stopped at 1.90s". |
| `FailedAnnouncement` | `Func<string, string, string>` | `` | A failure read aloud, from the model and the reason: "{model} failed: …". |
| `SimulatedAnnouncement` | `string` | `` | Said once by the self-playing preview. |
| `SimulatedNote` | `string` | `` | The footnote of the self-playing preview's breakdown. |

### `GenerationStatsRun` (record)

One response a GenerationStatsSimulation plays: the model and its prices, the token counts it ends on, how long the first token takes and the peak speed. Give FailAtTokens to make it fail once at that output count and succeed when retried.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Model` | `GenerationModel?` | `` | The model that answers; the strip is named after it. |
| `Pricing` | `GenerationPricing?` | `` | The prices the run's cost is worked out from; null leaves the Rate and Cost columns empty. |
| `InputTokens` | `long` | `` | Input (prompt) tokens, cached ones included. |
| `CachedTokens` | `long` | `` | The part of the input read from the prompt cache. |
| `OutputTokens` | `long` | `` | Output tokens the run ends on, reasoning tokens not included. |
| `ReasoningTokens` | `long` | `` | Reasoning (thinking) tokens; zero leaves the row out. |
| `TimeToFirstToken` | `TimeSpan` | `` | Time from the request to the first token. |
| `PeakTokensPerSecond` | `double` | `` | The speed the stream ramps up to, in tokens per second. |
| `FailAtTokens` | `long?` | `` | The output count at which the first attempt fails; null never fails. |
| `ErrorText` | `string?` | `` | The reason a failed attempt shows; null shows DefaultError. |

### `GenerationStatsSimulation` (class)

A simulated stream for a GenerationStats that has no Status: it plays Runs in order on its own virtual clock, which the strip advances in 40ms steps while it is on screen (full motion only), so leaving the screen pauses the run. A run waits for its first token, then streams with a ramp up and a few percent of waver, in chunks of four or more tokens, and settles; a run with FailAtTokens fails there once and succeeds when retried (by Retry, or on its own after a short wait). A settled run stays on screen while the breakdown is open. Nothing is sent anywhere. Create one per strip: it keeps the playback state.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Runs` | `IReadOnlyList<GenerationStatsRun>` | `` | The runs to play, in order. Setting it starts again from the first run. |
| `Loop` | `bool` | `` | Plays the runs in a loop (true by default); otherwise it stops on the last settled run. |
| `Hold` | `bool` | `` | Keeps a settled (or failed) run on screen instead of moving on; the strip sets it while the breakdown is open. |
| `Now` | `DateTimeOffset` | `` | The virtual clock. |
| `Run` | `GenerationStatsRun` | `` | The run on screen (an empty run while Runs is empty). |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Status` | `GenerationStatus` | `` | Where the run is. |
| `StartedAt` | `DateTimeOffset?` | `` | When the run's request was sent (virtual time). |
| `Usage` | `GenerationUsage` | `` | The run's usage so far. |
| `Error` | `string?` | `` | The reason of a failed run. |

### `GenerationStatsVariant` (enum)

Visual layout mode for GenerationStats.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Card` | `` | `0` | A bordered card with four cells, for dev panels and run views. |
| `Inline` | `` | `1` | One quiet wrapping line for the space under a chat message; the breakdown opens as a panel below it. |

### `GenerationStatus` (enum)

Lifecycle phase of an AI response tracked by GenerationStats.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing has been sent yet: every value reads a dash. |
| `Waiting` | `` | `1` | The request is out and no token has arrived: time to first token counts live. |
| `Streaming` | `` | `2` | Tokens are arriving: output, speed and cost count up and the sparkline draws. |
| `Done` | `` | `3` | The response finished: every value settles on its exact number ("Done in 4.18s"). |
| `Complete` | `` | `3` | Backward-compatible alias for Done. |
| `Error` | `` | `4` | The request failed: "Failed", with the reason and Retry in a row under the stats. |
| `Stopped` | `` | `5` | The person stopped the response ("Stopped at 1.90s"). |

### `GenerationUsage` (record)

The token usage and timing of one response, all optional. Make a new one (or a copy with `with`) whenever a value changes: update OutputTokens as chunks arrive, set Ttft on the first token and Duration on the last. Speed and cost are derived unless you pass TokensPerSecond or CostUsd. Also supports the legacy 6-argument positional constructor and millisecond aliases.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `InputTokens` | `long?` | `` | Input (prompt) tokens, cached ones included. |
| `CachedTokens` | `long?` | `` | The part of the input read from the prompt cache. |
| `OutputTokens` | `long?` | `` | Output tokens so far, reasoning tokens not included. |
| `ReasoningTokens` | `long?` | `` | Reasoning (thinking) tokens; they bill at the output rate. |
| `Ttft` | `TimeSpan?` | `` | Time to the first token, from when the request was sent. |
| `Duration` | `TimeSpan?` | `` | Total time, from when the request was sent to the last token. |
| `TokensPerSecond` | `double?` | `` | The speed your provider reports; null derives it from the output tokens and the generation time. |
| `CostUsd` | `double?` | `` | The cost your provider reports, in US dollars; null derives it from Pricing. |
| `TimeToFirstTokenMs` | `double?` | `` | Backward-compatible millisecond alias for Ttft. |
| `DurationMs` | `double?` | `` | Backward-compatible millisecond alias for Duration. |

## Implementation notes

Live AI generation telemetry strip (1:1 port of official `TKCode.Arc.GenerationStats`) built on retained DrawingSurface layers driven by a single UIClock loop with zero per-frame DOM rebuilds: Model mark (custom SVG or rounded monogram), truncated model name, crossfading status glyph + word (`Waiting`, `Streaming`, `Done in 4.18s`, `Stopped at 1.90s`, `Failed`, `Idle`) with 0.8 s quarter-arc spinner, 330 ms self-drawing Done checkmark, and Details disclosure button. Four hairline-separated cells (`First token`, `Speed` with 56×20 EMA-smoothed sparkline, `Output`, `Cost`) with 100 ms linear-gliding tabular digits (`tnum`) and monotonic width reservation; collapses to a 2×2 grid below 600 px and icon-only Details + hidden Rate column below 440 px. Quiet wrapping Inline strip variant for under chat messages. Expandable breakdown with two-segment pill latency bar (`First token`, `Generation`, `Total`), 6-row token/rate/cost table, footnote, and AOT-safe JSON copy button. Deterministic multi-run GenerationStatsSimulation with error + retry recovery, Light/Dark OKLCH palette, `Full`/`Reduced`/`Off` motion compliance, and zero idle timers when settled.

## Accessibility and interaction

- Quiet wrapping Inline strip variant for under chat messages.

## Motion

- Four hairline-separated cells (`First token`, `Speed` with 56×20 EMA-smoothed sparkline, `Output`, `Cost`) with 100 ms linear-gliding tabular digits (`tnum`) and monotonic width reservation; collapses to a 2×2 grid below 600 px and icon-only Details + hidden Rate column below 440 px.
- Deterministic multi-run GenerationStatsSimulation with error + retry recovery, Light/Dark OKLCH palette, `Full`/`Reduced`/`Off` motion compliance, and zero idle timers when settled.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live simulated generation telemetry

Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: plays four deterministic runs (cached prompt, reasoning tokens, fast mini burst, and a transient provider error that recovers on retry) with 100 ms linear-gliding tabular numbers, EMA-smoothed sparkline, and 0.8 s quarter-arc spinner. Open Details to hold the settled run and inspect latency + token costs.

````csharp
new GenerationStats
{
    Simulation = GenerationStatsSimulation.CreateDefault(),
};
````

### Expanded latency bar and token breakdown

Details opens a two-segment pill latency bar (First token vs Generation) and a 6-row fixed-column tabular token/rate/cost table with an AOT-safe JSON copy button.

````csharp
new GenerationStats
{
    Status = GenerationStatus.Done,
    Model = new GenerationModel("Atlas 3 Pro", "anthropic", "atlas-3-pro"),
    Pricing = new GenerationPricing(3.0, 15.0, 0.3),
    Usage = new GenerationUsage
    {
        InputTokens = 3_682,
        CachedTokens = 2_816,
        OutputTokens = 284,
        ReasoningTokens = 128,
        Ttft = TimeSpan.FromMilliseconds(412),
        Duration = TimeSpan.FromMilliseconds(4_180),
    },
    IsExpanded = true,
};
````

### Inline strip under a chat message

Variant=Inline drops the card chrome into one quiet wrapping line sized for beneath an AI reply; Details opens the breakdown as a bordered 14 px rounded panel below it.

````csharp
new GenerationStats
{
    Variant = GenerationStatsVariant.Inline,
    Status = GenerationStatus.Done,
    Model = new GenerationModel("Atlas 3 Pro"),
    Pricing = new GenerationPricing(3.0, 15.0, 0.3),
    Usage = new GenerationUsage
    {
        InputTokens = 3_682,
        CachedTokens = 2_816,
        OutputTokens = 284,
        Ttft = TimeSpan.FromMilliseconds(412),
        Duration = TimeSpan.FromMilliseconds(4_180),
    },
};
````

### Lifecycle states: Waiting, Stopped, and Error with Retry

Every status has a distinct geometric glyph so color is never the only cue: spinning quarter-arc for Waiting/Streaming, self-drawing check for Done, square for Stopped, and CircleAlert with a Retry row for Error.

````csharp
new GenerationStats
{
    Status = GenerationStatus.Error,
    Model = new GenerationModel("Atlas Vision"),
    ErrorText = "The provider closed the stream.",
    OnRetry = () => RestartRequest(),
};
````

### Responsive breakpoints: Narrow (2×2 grid) & Compact (< 440 px)

Below 600 px the four cells rearrange into a 2×2 hairline cross so the speed sparkline keeps room; below 440 px Details becomes an icon-only chevron and the token table hides its Rate column.

````csharp
// Automatically responds to container width (< 600px: 2x2 grid; < 440px: compact Details & no Rate column)
new GenerationStats { Status = GenerationStatus.Done, ContainerWidthOverride = 400.0, IsExpanded = true };
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/GenerationStats.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
