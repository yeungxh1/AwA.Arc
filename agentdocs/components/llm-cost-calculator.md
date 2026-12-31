# LLM cost calculator

> Interactive input/output token pricing estimator.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.LlmCostCalculator`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/llm-cost-calculator
- Canonical markdown: https://awaui.com/arc/components/llm-cost-calculator.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need interactive input/output token pricing estimator.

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
LlmCostCalculator.CreateMonthlyComparison();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | `set` | `configuration` | Displays the Try again button in error state and invokes OnRetryRequested. |
| `CacheHitRate` | `double` | `0.60` | `set` | `configuration` | Fraction of input tokens billed at the cache read rate (0..1). |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Overrides responsive width for Narrow (< 600 px) and Compact (< 520 px) layouts. |
| `DaysPerMonth` | `double` | `30.0` | `set` | `configuration` | Billing days per month. |
| `Description` | `string` | `"List API prices per 1M tokens · 30-day month"` | `set` | `configuration` | Subtitle / pricing source note. Defaults to Description. |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | Shows the error state with optional Try again retry button. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Shows pulsing placeholder skeleton rows with exact list geometry and disables controls. |
| `Labels` | `LlmCostCalculatorLabels` | `Default` | `set` | `configuration` | Localization strings and format delegates. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides Arc theme motion level (Full, Reduced, Off). |
| `Note` | `string` | `"An estimate, not a quote. Calculated on this device, nothing was sent."` | `set` | `configuration` | Fine print at the bottom of the panel. Defaults to Note. |
| `SelectedId` | `string?` | `"claude-sonnet-4"` | `set` | `configuration` | Selected model id for the headline total and breakdown; unknown id falls back to cheapest. |
| `ShowCacheHitRateSlider` | `bool` | `true` | `set` | `configuration` | Displays the interactive prompt cache hit rate % slider. |
| `Title` | `string` | `"Estimated monthly cost"` | `set` | `configuration` | Card heading. Defaults to Title. |
| `Usage` | `LlmUsage?` | `(4000, 800, 2500, true)` | `set` | `configuration` | Workload tokens in/out per request, requests/day, and prompt caching flag. |
| `Models` | `IReadOnlyList<LlmModelPrice>?` | `Curated 6 models` | `set` | `data` | Models to rank and compare (USD per 1M tokens). Empty list shows the empty state. |
| `Presets` | `IReadOnlyList<LlmUsagePreset>?` | `4 presets` | `set` | `data` | Workload preset pills. Empty list hides the presets row; custom inputs light up Custom. |
| `OnCacheHitRateChanged` | `Action<double>?` | `null` | `set` | `callback` | Invoked when the cache hit rate slider changes. |
| `OnReady` | `Action<LlmCostCalculator>?` | `null` | `set` | `callback` | Invoked once mounted (useful for imperative control and fidelity testing). |
| `OnRetryRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Try again in the error state. |
| `OnSelectedModelChanged` | `Action<LlmModelPrice, LlmCost>?` | `null` | `set` | `callback` | Invoked when the user picks a different model row. |
| `OnUsageChanged` | `Action<LlmUsage>?` | `null` | `set` | `callback` | Invoked when any usage slider, preset, or cache toggle changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `SelectedCacheSavings` | `double` | `not extracted` | `get` | `read-only` | Read-only selected cache savings state exposed by the component. |
| `SelectedCost` | `LlmCost` | `not extracted` | `get` | `read-only` | Read-only selected cost state exposed by the component. |
| `SelectedModel` | `LlmModelPrice?` | `not extracted` | `get` | `read-only` | Read-only selected model state exposed by the component. |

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

### `LlmCost` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `` | Numeric value supplied by the consuming application. |
| `Cached` | `double` | `` | Numeric value supplied by the consuming application. |
| `Output` | `double` | `` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `` | Numeric value supplied by the consuming application. |
| `PerRequest` | `double` | `` | Numeric value supplied by the consuming application. |
| `CachedInput` | `double` | `` | Numeric value supplied by the consuming application. |

### `LlmCostCalculatorLabels` (class)

Every word LlmCostCalculator shows or speaks, in English by default (1:1 port of official `TKCode.Arc.LlmCostCalculatorLabels`). Replace the whole object to localize or reword; counts, prices, and sentences are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The heading, unless Title is explicitly set. |
| `Description` | `string` | `` | The line under the heading, unless Description is explicitly set. |
| `Note` | `string` | `` | The fine print, unless Note is explicitly set. |
| `PerMonth` | `string` | `` | The unit after the large total. |
| `Workload` | `string` | `` | The accessible name of the presets row. |
| `Custom` | `string` | `` | The segment that lights up when the sliders match no preset. |
| `InputTokens` | `string` | `` | The input tokens per request slider label. |
| `OutputTokens` | `string` | `` | The output tokens per request slider label. |
| `RequestsPerDay` | `string` | `` | The requests per day slider label. |
| `CacheHitRate` | `string` | `` | The prompt cache hit rate percentage slider label. |
| `Count` | `Func<int, string>` | `` | Formats a slider's token or request count (e.g. `"16,000"`). |
| `CachedInput` | `string` | `` | The cache switch label. |
| `CacheShare` | `Func<double, string>` | `` | The note beside the cache switch, from the cache hit rate (0 to 1): `"60% at the cache rate"`. |
| `CacheSavings` | `Func<string, string>` | `` | Formats cache savings callout from the saved monthly amount (already formatted): `"Saves $420/mo"`. |
| `ModelList` | `string` | `` | The accessible name of the ranked model list. |
| `Row` | `Func<string, string, int, int, string, string>` | `` | A row's accessible name, from model, provider, 1-based rank, model count, and monthly cost. |
| `Selected` | `Func<string, string, string>` | `` | The selected model subtitle under the total: `"{name} · {provider}"`. |
| `Input` | `string` | `` | The breakdown label for uncached input. |
| `Cached` | `string` | `` | The breakdown label for cached input. |
| `Output` | `string` | `` | The breakdown label for output. |
| `PerRequest` | `string` | `` | The breakdown label for per-request cost. |
| `PriceLine` | `Func<string, string, string, string>` | `` | The selected model's price line from input, optional cached input, and output prices. |
| `Loading` | `string` | `` | The accessible name of the list area while prices load. |
| `ErrorTitle` | `string` | `` | The error state's heading. |
| `TryAgain` | `string` | `` | The error state's retry button text. |
| `EmptyTitle` | `string` | `` | The empty state's heading. |
| `EmptyText` | `string` | `` | The empty state's description. |
| `Status` | `Func<string, string, int, int, string>` | `` | What the status region announces once the numbers settle (450 ms debounce). |

### `LlmModelPrice` (record)

Per-million-token pricing entry for a model in LlmCostCalculator (100% backward compatible with existing AwA.Arc callers and 1:1 with `TKCode.Arc.LlmModelPrice`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Provider` | `string` | `` | Text data supplied by the consuming application. |
| `Input` | `double` | `` | Numeric value supplied by the consuming application. |
| `Output` | `double` | `` | Numeric value supplied by the consuming application. |
| `CachedInput` | `double?` | `` | Structured data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `` | Optional 16px vector mark drawn beside the model name; null renders a provider monogram square. |
| `MarkColor` | `Color?` | `` | Optional tint color for Mark; null uses the row's secondary text color. |

### `LlmUsage` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `InputTokens` | `int` | `` | Numeric value supplied by the consuming application. |
| `OutputTokens` | `int` | `` | Numeric value supplied by the consuming application. |
| `RequestsPerDay` | `int` | `` | Numeric value supplied by the consuming application. |
| `Cached` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `LlmUsagePreset` (record)

Named workload preset button in LlmCostCalculator.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Usage` | `LlmUsage` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Interactive LLM workload pricing calculator (1:1 port of official `TKCode.Arc.LlmCostCalculator`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Headline monthly total with 240 ms ease-out rolling odometer digits, crossfading selected model subtitle, and monthly prompt-cache savings callout. Workload preset pills (`Support bot`, `Code assistant`, `Document RAG`, `Batch classifier`) plus an automatic `Custom` indicator when inputs diverge. Interactive drag &amp; keyboard stepped sliders (with `-`/`+` steppers) for input tokens, output tokens, requests/day, and prompt cache hit rate %, plus a prompt-caching switch. Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s spring (`translateY`) without reflow or focus loss, spring-animated relative spend bars with cache-savings ghost segments, provider marks/monograms, and rolling monthly figures. Loading skeleton pulse, error + retry, and empty states holding constant list height; 4-column (2×2 compact) rolling breakdown; responsive Narrow (&lt; 600 px) and Compact (&lt; 520 px) breakpoints; 450 ms debounced status announcements; Light/Dark OKLCH palette; and `Full`/`Reduced`/`Off` motion compliance.

Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.

## Accessibility and interaction

- Interactive drag &amp; keyboard stepped sliders (with `-`/`+` steppers) for input tokens, output tokens, requests/day, and prompt cache hit rate %, plus a prompt-caching switch.
- Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s spring (`translateY`) without reflow or focus loss, spring-animated relative spend bars with cache-savings ghost segments, provider marks/monograms, and rolling monthly figures.
- Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.

## Motion

- Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s spring (`translateY`) without reflow or focus loss, spring-animated relative spend bars with cache-savings ghost segments, provider marks/monograms, and rolling monthly figures.
- Loading skeleton pulse, error + retry, and empty states holding constant list height; 4-column (2×2 compact) rolling breakdown; responsive Narrow (&lt; 600 px) and Compact (&lt; 520 px) breakpoints; 450 ms debounced status announcements; Light/Dark OKLCH palette; and `Full`/`Reduced`/`Off` motion compliance.
- Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.

## Responsive and platform behavior

- Loading skeleton pulse, error + retry, and empty states holding constant list height; 4-column (2×2 compact) rolling breakdown; responsive Narrow (&lt; 600 px) and Compact (&lt; 520 px) breakpoints; 450 ms debounced status announcements; Light/Dark OKLCH palette; and `Full`/`Reduced`/`Off` motion compliance.

## Performance

- Interactive LLM workload pricing calculator (1:1 port of official `TKCode.Arc.LlmCostCalculator`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Headline monthly total with 240 ms ease-out rolling odometer digits, crossfading selected model subtitle, and monthly prompt-cache savings callout.
- Interactive drag &amp; keyboard stepped sliders (with `-`/`+` steppers) for input tokens, output tokens, requests/day, and prompt cache hit rate %, plus a prompt-caching switch.
- Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s spring (`translateY`) without reflow or focus loss, spring-animated relative spend bars with cache-savings ghost segments, provider marks/monograms, and rolling monthly figures.
- Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive LLM Cost Estimator

Compare eight example prices across four workloads, adjust usage and cache hits, or try loading and retry states.

````csharp
LlmCostCalculator.CreateMonthlyComparison();
````

### Custom model catalog & monogram fallback

Pass any custom pricing catalog with optional SVG marks (models without a mark automatically display a provider monogram square) and custom cache hit rate. Cache-enabled bars show a subtle green savings ghost segment.

````csharp
new LlmCostCalculator
{
    Title = "Enterprise Inference Estimate",
    Models = [
        new("atlas-mini", "Atlas Mini", "Northwind", 0.15, 0.60, 0.015) { Mark = ArcIcons.Sparkles },
        new("cirrus-flash", "Cirrus Flash", "Lumen Labs", 0.30, 2.50, 0.03) { Mark = ArcIcons.Zap },
        new("orca-open", "Orca Open 70B", "Tidewater", 0.60, 0.80),
        new("kestrel-r", "Kestrel Reasoner", "Halcyon", 0.55, 2.20, 0.14) { Mark = ArcIcons.Cpu },
        new("atlas-pro", "Atlas Pro", "Northwind", 2.50, 10.00, 0.25) { Mark = ArcIcons.Sparkles },
        new("vega-large", "Vega Large", "Meridian", 3.00, 15.00, 0.30) { Mark = ArcIcons.Brain },
    ],
    Usage = new LlmUsage(32_000, 1_000, 5_000, true),
    CacheHitRate = 0.75,
};
````

### Compact responsive layout (< 520 px)

Below 520 px the headline total stacks beneath the heading, each model's relative spend bar wraps cleanly to its own line (58 px rows), sliders stack vertically, and the breakdown wraps into a 2×2 grid.

````csharp
new LlmCostCalculator
{
    ContainerWidthOverride = 460,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/LlmCostCalculator.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
