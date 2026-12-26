# DNS resolution

> Animated recursive DNS resolver packet flow diagram.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.DnsResolution`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/dns-resolution
- Canonical markdown: https://awaui.com/arc/components/dns-resolution.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need animated recursive DNS resolver packet flow diagram.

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

new DnsResolution();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Address` | `string` | `"203.0.113.42"` | `set` | `configuration` | The address the authoritative server answers with (default 203.0.113.42, a documentation address). |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Shows the playback and speed controls in the footer (default true). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Starts the story automatically on mount under full motion (default true). |
| `Domain` | `string` | `"docs.lumen-garden.dev"` | `set` | `configuration` | The name being looked up (default an invented "docs.lumen-garden.dev"). Use a name with at least two labels. |
| `IsLooping` | `bool` | `false` | `set` | `configuration` | Plays the story again 4 seconds after it ends (default false). |
| `IsRepeatLookupShown` | `bool` | `true` | `set` | `configuration` | Ends the story with a second lookup answered from the cache (default true). |
| `Labels` | `DnsResolutionLabels` | `DnsResolutionLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for isolated demos/tests (e.g. Reduced). |
| `PlaybackLabels` | `DnsResolutionPlaybackLabels` | `DnsResolutionPlaybackLabels` | `set` | `configuration` | Controls the playback labels setting. |
| `Speed` | `double` | `1` | `set` | `configuration` | Multiplies the pace of the story (0 to 4; default 1.0). |
| `TimeToLive` | `int` | `300` | `set` | `configuration` | How long, in seconds, the resolver may keep the answer (default 300, clamped to 0..604800). |
| `Title` | `string` | `"DNS resolution"` | `set` | `configuration` | The card's title, also its accessible name. |
| `OnFinished` | `Action?` | `null` | `set` | `callback` | Raised each time the story reaches its end. |
| `OnReady` | `Action<DnsResolution>?` | `null` | `set` | `callback` | Optional callback receiving this component instance on mount for programmatic control. |
| `OnSpeedChanged` | `Action<double>?` | `null` | `set` | `callback` | Raised when the user selects a new speed from the footer segmented control. |
| `OnStepChanged` | `Action<DnsResolutionStep>?` | `null` | `set` | `callback` | Raised when the story enters a chapter (also at the end, with Done). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanStep` | `bool` | `not extracted` | `get` | `read-only` | Read-only can step state exposed by the component. |
| `EffectiveSpeed` | `double` | `not extracted` | `get` | `read-only` | Read-only effective speed state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `IsStepping` | `bool` | `not extracted` | `get` | `read-only` | Read-only is stepping state exposed by the component. |
| `Step` | `DnsResolutionStep` | `not extracted` | `get` | `read-only` | Read-only step state exposed by the component. |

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

### `DnsResolutionLabels` (class)

Every word a DnsResolution shows or announces, in English by default (the playback buttons are named by PlaybackLabels). Replace the instance to translate or reword; texts with names or numbers are functions so the word order can change.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `string` | `` | The status before the story starts. |
| `Resolving` | `string` | `` | The status while the story plays or steps. |
| `Paused` | `string` | `` | The status while paused. |
| `Resolved` | `string` | `` | The status once the story has ended. |
| `Speed` | `string` | `` | The words before the speed control, also its accessible name. |
| `Client` | `string` | `` | The browser's name in the diagram. |
| `Resolver` | `string` | `` | The recursive resolver's name. |
| `ResolverNote` | `string` | `` | The note under the resolver's name. |
| `Root` | `string` | `` | The root server's name. |
| `Tld` | `string` | `` | The top-level domain server's name. |
| `Authoritative` | `string` | `` | The authoritative server's name. |
| `Cache` | `string` | `` | The cache box's heading. |
| `CacheEmpty` | `string` | `` | The cache box while it holds nothing for the domain. |
| `RoundTrips` | `string` | `` | The readout of round trips the resolver made. |
| `LookupTime` | `string` | `` | The readout of the time the lookup took. |
| `Ask` | `Func<string, string>` | `` | The question every query asks; the argument is the domain. |
| `NotCached` | `string` | `` | The resolver's note when its cache has nothing. |
| `FoundInCache` | `string` | `` | The resolver's note when its cache has the answer. |
| `ReferToTld` | `Func<string, string>` | `` | The root server's referral; the argument is the top-level domain with its dot (".dev"). |
| `ReferToZone` | `Func<string, string>` | `` | The top-level domain server's referral; the argument is the domain's name server. |
| `Answer` | `Func<string, int, string>` | `` | The authoritative answer; the arguments are the address and the time to live in seconds. |
| `ReadyCaption` | `Func<string, string>` | `` | The caption before the story starts; the argument is the domain. |
| `QueryCaption` | `Func<string, string>` | `` | The caption of the first chapter; the argument is the domain. |
| `RootCaption` | `Func<string, string>` | `` | The caption of the root chapter; the argument is the top-level domain with its dot. |
| `TldCaption` | `Func<string, string, string>` | `` | The caption of the top-level domain chapter; the arguments are the top-level domain and the domain's zone. |
| `AuthoritativeCaption` | `Func<string, string, string>` | `` | The caption of the authoritative chapter; the arguments are the domain and the address. |
| `AnswerCaption` | `Func<string, int, string>` | `` | The caption of the answer chapter; the arguments are the address and the time to live in seconds. |
| `CachedCaption` | `string` | `` | The caption of the cached chapter. |
| `DoneCaption` | `Func<int, int, string>` | `` | The caption at the end; the arguments are the first lookup's and the cached lookup's time in milliseconds. |

### `DnsResolutionPlaybackLabels` (class)

The names the playback buttons of DnsResolution carry (and their tooltips / accessible names).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `` | The play button while the story is paused or ready. |
| `Pause` | `string` | `` | The play button while the story plays. |
| `Replay` | `string` | `` | The play button once the story has finished. |
| `Step` | `string` | `` | The chapter the story entered. |
| `Restart` | `string` | `` | The restart button. |

### `DnsResolutionStep` (enum)

The chapters of a DnsResolution story.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `` | `0` | The status before the story starts. |
| `Query` | `` | `1` | The browser asks its resolver, which finds nothing in its cache. |
| `Root` | `` | `2` | The root server's name. |
| `Tld` | `` | `3` | The top-level domain server's name. |
| `Authoritative` | `` | `4` | The authoritative server's name. |
| `Answer` | `` | `5` | The authoritative answer; the arguments are the address and the time to live in seconds. |
| `Cached` | `` | `6` | A second lookup is answered from the resolver's cache. |
| `Done` | `` | `7` | The story has ended. |
| `ClientQuery` | `` | `100` |  |
| `CacheMiss` | `` | `101` |  |
| `RootQuery` | `` | `102` |  |
| `RootReferral` | `` | `103` |  |
| `TldQuery` | `` | `104` |  |
| `TldReferral` | `` | `105` |  |
| `AuthQuery` | `` | `106` |  |
| `AuthAnswer` | `` | `107` |  |
| `CacheStore` | `` | `108` |  |
| `ClientAnswer` | `` | `109` |  |
| `RepeatCached` | `` | `110` |  |

## Implementation notes

An animated explainer of how a domain name is resolved: the browser asks its recursive resolver, the resolver finds nothing in its cache and walks the name servers from the top (a root server refers it to the top-level domain's servers, those refer it to the domain's own name servers, which answer with the address), stores the answer for its time to live and hands it back; asked again, it answers from the cache. Packets travel between the parts, a message log names each exchange, and two readouts count the round trips and the lookup time. Play, pause, step, restart and a 0.5× / 1× / 2× speed control drive it; under reduced motion it opens on its end and steps apply in place. Timings and addresses are illustrative.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated recursive DNS resolver packet flow diagram.
- An animated explainer of how a domain name is resolved: the browser asks its recursive resolver, the resolver finds nothing in its cache and walks the name servers from the top (a root server refers it to the top-level domain's servers, those refer it to the domain's own name servers, which answer with the address), stores the answer for its time to live and hands it back; asked again, it answers from the cache.
- Play, pause, step, restart and a 0.5× / 1× / 2× speed control drive it; under reduced motion it opens on its end and steps apply in place.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- An animated explainer of how a domain name is resolved: the browser asks its recursive resolver, the resolver finds nothing in its cache and walks the name servers from the top (a root server refers it to the top-level domain's servers, those refer it to the domain's own name servers, which answer with the address), stores the answer for its time to live and hands it back; asked again, it answers from the cache.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### DnsResolution

Animated recursive DNS resolver packet flow diagram.

````csharp
using AwA.Arc.Special;

new DnsResolution();
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](https://awaui.com/arc/components/model-training.md): Live loss curve & gradient descent step training diagram.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/DnsResolution.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
