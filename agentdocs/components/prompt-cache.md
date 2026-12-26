# Prompt cache

> Prefix KV-cache hit/miss latency savings visualizer.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.PromptCache`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/prompt-cache
- Canonical markdown: https://awaui.com/arc/components/prompt-cache.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need prefix KV-cache hit/miss latency savings visualizer.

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

new PromptCache();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Whether header playback buttons (Play/Pause, Step, Restart) are shown (default true). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Starts playback automatically on mount in Full motion (default true). |
| `ChangeSegmentId` | `string?` | `"rules"` | `set` | `configuration` | Id of the segment the edit toggle invalidates (default "rules"). Null or unmatched hides the toggle. |
| `HideModel` | `bool` | `false` | `set` | `configuration` | When true, hides the model mark and name from the header. |
| `IsChangeArmed` | `bool` | `false` | `set` | `configuration` | Optional initial/controlled armed state for the prefix edit toggle. |
| `IsLooping` | `bool` | `true` | `set` | `configuration` | Loops into a new round after the cache expires (default true, matching official Arc). |
| `Labels` | `PromptCacheLabels` | `PromptCacheLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Model` | `PromptCacheModel?` | `null` | `set` | `configuration` | Structured model descriptor (name, custom mark, mark color). Overrides ModelName. |
| `ModelName` | `string` | `"Nimbus 4 Pro"` | `set` | `configuration` | Model name shown in the header when Model is not set (default "Nimbus 4 Pro"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (e.g. Reduced). |
| `PlaybackLabels` | `PromptCachePlaybackLabels` | `PromptCachePlaybackLabels` | `set` | `configuration` | Controls the playback labels setting. |
| `Pricing` | `PromptCachePricing?` | `null` | `set` | `configuration` | Dollars per million tokens (input / cache write / cache read). Null uses $3.00 / $3.75 / $0.30. |
| `Speed` | `double` | `1` | `set` | `configuration` | Story playback speed multiplier (0..4, default 1.0). |
| `Title` | `string` | `"Prompt cache"` | `set` | `configuration` | Card title (default "Prompt cache"). |
| `Ttl` | `double?` | `null` | `set` | `configuration` | Optional alias for TtlSeconds matching official `TKCode.Arc.PromptCache.Ttl`. |
| `TtlSeconds` | `double` | `300` | `set` | `configuration` | Simulated seconds the cache lives after its last use (default 300). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed card width in pixels (e.g. 420 for narrow layout). Default responsive up to 744px. |
| `Requests` | `IReadOnlyList<PromptCacheRequest>?` | `null` | `set` | `data` | Up to four requests per round. Null or empty uses the built-in 4-question story. |
| `Segments` | `IReadOnlyList<PromptCacheSegment>?` | `null` | `set` | `data` | The stable prefix segments in prompt order. Null or empty uses the built-in 4-segment story. |
| `FirstTokenEstimator` | `PromptCacheFirstTokenEstimator?` | `null` | `set` | `callback` | Custom TTFT estimator (seconds from processed and cached tokens). Null uses the built-in model. |
| `OnChangeArmedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised whenever the armed state of the edit toggle changes (including automatic reset when consumed). |
| `OnExpired` | `Action?` | `null` | `set` | `callback` | Raised when the cache expires. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised whenever IsPlaying changes. |
| `OnReady` | `Action<PromptCache>?` | `null` | `set` | `callback` | Raised on mount with this live PromptCache instance for imperative playback control. |
| `OnRequestCompleted` | `Action<int, PromptCacheState, double>?` | `null` | `set` | `callback` | Backwards-compatible request completion callback: (requestIndex, state, costDollars). |
| `OnRequestResult` | `Action<PromptCacheResult>?` | `null` | `set` | `callback` | Rich official request completion callback with the full PromptCacheResult. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CacheState` | `PromptCacheState` | `not extracted` | `get` | `read-only` | Read-only cache state state exposed by the component. |
| `CanStep` | `bool` | `not extracted` | `get` | `read-only` | Read-only can step state exposed by the component. |
| `Caption` | `string` | `not extracted` | `get` | `read-only` | Caption text rendered with the component. |
| `ChangeArmed` | `bool` | `not extracted` | `get` | `read-only` | Read-only change armed state exposed by the component. |
| `HoveredRow` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered row state exposed by the component. |
| `HoveredSegment` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered segment state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsLow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is low state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `IsStepping` | `bool` | `not extracted` | `get` | `read-only` | Read-only is stepping state exposed by the component. |
| `Results` | `IReadOnlyList<PromptCacheResult>` | `not extracted` | `get` | `read-only` | Read-only results state exposed by the component. |
| `RingShown` | `double` | `not extracted` | `get` | `read-only` | Read-only ring shown state exposed by the component. |
| `SimulatedTime` | `double` | `not extracted` | `get` | `read-only` | Read-only simulated time state exposed by the component. |
| `StoryTime` | `double` | `not extracted` | `get` | `read-only` | Read-only story time state exposed by the component. |
| `WidthMode` | `PromptCacheWidthMode` | `not extracted` | `get` | `read-only` | Read-only width mode state exposed by the component. |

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

### `PromptCacheLabels` (class)

Every word a PromptCache shows or speaks, in English by default, matching official `TKCode.Arc.PromptCacheLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TtlNote` | `Func<double, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LegendName` | `string` | `` | Text data supplied by the consuming application. |
| `MessageLabel` | `string` | `` | Text data supplied by the consuming application. |
| `ProcessedKey` | `string` | `` | Text data supplied by the consuming application. |
| `CachedKey` | `string` | `` | Text data supplied by the consuming application. |
| `ProcessedColumn` | `string` | `` | Text data supplied by the consuming application. |
| `CostColumn` | `string` | `` | Text data supplied by the consuming application. |
| `FirstTokenColumn` | `string` | `` | Text data supplied by the consuming application. |
| `RequestsName` | `string` | `` | Text data supplied by the consuming application. |
| `RequestTitle` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Processing` | `string` | `` | Text data supplied by the consuming application. |
| `ReadingCache` | `string` | `` | Text data supplied by the consuming application. |
| `CacheWrite` | `string` | `` | Text data supplied by the consuming application. |
| `CacheHit` | `string` | `` | Text data supplied by the consuming application. |
| `PartialHit` | `string` | `` | Text data supplied by the consuming application. |
| `CacheName` | `string` | `` | Text data supplied by the consuming application. |
| `Empty` | `string` | `` | Nothing has been written yet. |
| `Writing` | `string` | `` | A request is writing (part of) the prefix. |
| `Reading` | `string` | `` | A request is reading the cached prefix. |
| `ExpiresIn` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Expired` | `string` | `` | The time to live ran out; the next request writes again. |
| `TokensCached` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `InputPrice` | `string` | `` | Dollars per million uncached input tokens (default 3.00). |
| `WritePrice` | `string` | `` | Text data supplied by the consuming application. |
| `ReadPrice` | `string` | `` | Text data supplied by the consuming application. |
| `PriceUnit` | `string` | `` | Text data supplied by the consuming application. |
| `LowerCost` | `string` | `` | Text data supplied by the consuming application. |
| `HigherCost` | `string` | `` | Text data supplied by the consuming application. |
| `CostDetail` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NoRequests` | `string` | `` | Text data supplied by the consuming application. |
| `FasterFirstToken` | `string` | `` | Text data supplied by the consuming application. |
| `SpeedDetail` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NoHits` | `string` | `` | Text data supplied by the consuming application. |
| `ChangeToggle` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Opening` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `WriteStarted` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `WriteDone` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HitStarted` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HitDone` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PartialStarted` | `Func<string, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PartialDone` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Idle` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ExpiredCaption` | `string` | `` | Text data supplied by the consuming application. |
| `ChangeArmed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ChangeArmedCold` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ChangeReleased` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Paused` | `string` | `` | Text data supplied by the consuming application. |
| `Restarted` | `string` | `` | Text data supplied by the consuming application. |
| `Simulated` | `string` | `` | Text data supplied by the consuming application. |
| `RowPending` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RowDone` | `Func<PromptCacheRowText, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Outcome` | `Func<PromptCacheRequestKind, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `PromptCacheModel` (record)

The model named in the header of a PromptCache.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `PromptCachePlaybackLabels` (class)

Names and accessible labels for the playback buttons in a PromptCache.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `` | Text data supplied by the consuming application. |
| `Pause` | `string` | `` | Text data supplied by the consuming application. |
| `Replay` | `string` | `` | Text data supplied by the consuming application. |
| `Step` | `string` | `` | Text data supplied by the consuming application. |
| `Restart` | `string` | `` | Text data supplied by the consuming application. |

### `PromptCachePricing` (class)

The prices behind every cost a PromptCache shows, in dollars per million input tokens. Defaults follow a common pattern: cache writes at 1.25× input price and cache reads at 0.1× input price.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `InputPrice` | `double` | `` | Dollars per million uncached input tokens (default 3.00). |
| `CacheWritePrice` | `double` | `` | Dollars per million tokens written to the cache (default 3.75). |
| `CacheReadPrice` | `double` | `` | Dollars per million tokens read from the cache (default 0.30). |

### `PromptCacheRequest` (record)

One request of a PromptCache round: the prefix plus a new message at the end.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Prompt` | `string` | `` | Text data supplied by the consuming application. |
| `Tokens` | `int` | `` | Numeric value supplied by the consuming application. |
| `DelaySeconds` | `double` | `` | Numeric value supplied by the consuming application. |
| `Message` | `string?` | `` | The request's message. |
| `Gap` | `double` | `` | Numeric value supplied by the consuming application. |

### `PromptCacheRequestKind` (enum)

What a request of a PromptCache did with the cache.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Write` | `` | `0` | Nothing usable was cached: the whole prompt was processed and the prefix written to the cache. |
| `Hit` | `` | `1` | Legacy alias: full prefix hit outcome. |
| `Partial` | `` | `2` | A changed segment broke the match: the prefix before it was read, the rest processed and written again. |

### `PromptCacheResult` (class)

The outcome of one simulated request of a PromptCache.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `` | The request's position in its round, from 0. |
| `Time` | `double` | `` | The simulated seconds since the round started when the request was sent. |
| `Kind` | `PromptCacheRequestKind` | `` | Write, hit or partial hit. |
| `BreakIndex` | `int?` | `` | For a partial hit, the index of the first segment that did not match; otherwise null. |
| `BreakSegmentId` | `string?` | `` | For a partial hit, the id of the first segment that did not match; otherwise null. |
| `CachedTokens` | `int` | `` | Tokens read from the cache. |
| `WrittenTokens` | `int` | `` | Tokens written to the cache. |
| `ProcessedTokens` | `int` | `` | Tokens processed: everything not read from the cache, the new message included. |
| `Cost` | `double` | `` | Input cost in dollars with the cache. |
| `UncachedCost` | `double` | `` | Input cost in dollars of the same prompt without any cache. |
| `FirstToken` | `double` | `` | Estimated seconds to the first output token. |
| `UncachedFirstToken` | `double` | `` | Estimated seconds to the first output token without any cache. |
| `IsChanged` | `bool` | `` | True when the change toggle was armed for this request. |
| `IsCold` | `bool` | `` | True when the cache was empty or had expired, so the request had to write the prefix. |
| `Message` | `string?` | `` | The request's message. |

### `PromptCacheRowText` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Number` | `int` | `` | Numeric value supplied by the consuming application. |
| `Time` | `string` | `` | Text data supplied by the consuming application. |
| `Message` | `string?` | `` | Text data supplied by the consuming application. |
| `Outcome` | `string` | `` | Text data supplied by the consuming application. |
| `CachedTokens` | `string` | `` | Text data supplied by the consuming application. |
| `ProcessedTokens` | `string` | `` | Text data supplied by the consuming application. |
| `Cost` | `string` | `` | Text data supplied by the consuming application. |
| `FirstToken` | `string` | `` | Text data supplied by the consuming application. |

### `PromptCacheSegment` (record)

One part of the stable prompt prefix of a PromptCache (tool schemas, instructions, documents, the chat so far). Segments are matched against the cache from left to right, so put what changes least first.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Tokens` | `int` | `` | Numeric value supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `PromptCacheState` (enum)

What the cache of a PromptCache is doing (includes legacy aliases for backwards compatibility).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Empty` | `` | `0` | Nothing has been written yet. |
| `Writing` | `` | `1` | A request is writing (part of) the prefix. |
| `Reading` | `` | `2` | A request is reading the cached prefix. |
| `Warm` | `` | `3` | The prefix is cached and its time to live counts down. |
| `Expired` | `` | `4` | The time to live ran out; the next request writes again. |
| `Cold` | `` | `5` | Legacy alias: cold write outcome. |
| `Hit` | `` | `6` | Legacy alias: full prefix hit outcome. |
| `Invalidated` | `` | `7` | Legacy alias: partial hit / prefix invalidation outcome. |

### `PromptCacheWidthMode` (enum)

How a PromptCache part lays out at the card's content width.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Wide` | `` | `0` | 660px of content and more. |
| `Narrow` | `` | `1` | 480px..659px of content. |
| `Compact` | `` | `2` | Under 480px of content. |

## Implementation notes

Animated explainer of prompt caching matching official `TKCode.Arc.PromptCache` 1:1. Up to four requests share a prompt prefix (tool schemas, instructions, knowledge base, chat history) and add a new message each. The first processes every segment in one steady sweep and carries the prefix into the cache panel where a time-to-live ring fills; later requests read the prefix back under one passing band and only process their message while tokens, cost and first-token time roll down. Toggling the edit button breaks the prefix match at that segment on the next request, raising a warning break marker and re-storing the changed suffix. Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated explainer of prompt caching matching official `TKCode.Arc.PromptCache` 1:1.
- Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Prefix KV-cache hit/miss latency savings visualizer.
- Animated explainer of prompt caching matching official `TKCode.Arc.PromptCache` 1:1.
- The first processes every segment in one steady sweep and carries the prefix into the cache panel where a time-to-live ring fills; later requests read the prefix back under one passing band and only process their message while tokens, cost and first-token time roll down.
- Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### PromptCache

Prefix KV-cache hit/miss latency savings visualizer.

````csharp
using AwA.Arc.Special;

new PromptCache();
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/PromptCache.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
