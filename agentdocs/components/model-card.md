# Model card

> LLM capability card with context length, speed and pricing.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ModelCard`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/model-card
- Canonical markdown: https://awaui.com/arc/components/model-card.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need LLM capability card with context length, speed and pricing.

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
new ModelCard
{
    Model = ModelCardPresets.ClaudeSonnet4,
    Rivals = ModelCardPresets.AllSampleModels,
    Benchmarks = ModelCardPresets.DefaultBenchmarks,
    IsSample = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowEmpty` | `bool` | `false` | `set` | `configuration` | When true and Model is null, renders the empty "No model selected" card instead of the default sample model. |
| `Benchmark` | `string?` | `first scored` | `set` | `configuration` | Benchmark ID currently displayed in the Details bar chart. |
| `CanRetry` | `bool` | `false` | `set` | `configuration` | Shows a Retry button in the error state. |
| `CanSelect` | `bool` | `true` | `set` | `configuration` | Shows the Select model action in the footer (default true). |
| `CompareWith` | `string?` | `first rival` | `set` | `configuration` | Rival model ID selected in Compare view. |
| `Currency` | `string` | `"USD"` | `set` | `configuration` | ISO 4217 currency code used to format prices and cost estimates. |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | Replaces the body with an error message when non-empty. |
| `InputShare` | `double` | `0.75` | `set` | `configuration` | Share of monthly tokens billed at input price (remainder at output price). |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Displays the pulsing loading skeleton and disables view switching. |
| `IsSample` | `bool` | `false` | `set` | `configuration` | Marks prices and scores as samples in the benchmark caption and compare footnote. |
| `IsSelected` | `bool` | `false` | `set` | `configuration` | Selected state of the Select model button. |
| `Labels` | `ModelCardLabels` | `Default` | `set` | `configuration` | All visible copy and formatting functions for localization. |
| `Model` | `ModelCardModel?` | `ClaudeSonnet4 (sample)` | `set` | `configuration` | Primary model specification rendered by the card; null with AllowEmpty=true shows the empty state. |
| `MonthlyTokens` | `long` | `100_000_000` | `set` | `configuration` | Monthly token volume for the cost estimator, snapped to 9 geometric stops (1M..1B). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance override. |
| `Note` | `string?` | `null` | `set` | `configuration` | Optional footnote under the compare table; null falls back to sample footnote when IsSample is true. |
| `SelectLabel` | `string?` | `null` | `set` | `configuration` | Custom label for the Select button; null uses UseModel. |
| `View` | `ModelCardView` | `Details` | `set` | `configuration` | Active panel view: Details or Compare. |
| `Benchmarks` | `IReadOnlyList<ModelCardBenchmark>?` | `DefaultBenchmarks` | `set` | `data` | Ordered benchmarks offered in the switcher and Compare table. |
| `Rivals` | `IReadOnlyList<ModelCardModel>?` | `DefaultRivals` | `set` | `data` | Pool of rival models for benchmark rows and Compare mode; the primary model is automatically filtered out. |
| `OnBenchmarkChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when switching the active benchmark. |
| `OnCompareWithChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when switching the active rival model. |
| `OnIdCopied` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the model API ID is copied. |
| `OnMonthlyTokensChanged` | `Action<long>?` | `null` | `set` | `callback` | Invoked when the monthly token volume changes via the slider. |
| `OnReady` | `Action<ModelCard>?` | `null` | `set` | `callback` | Invoked once mounted with this instance for imperative control or testing. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Retry in the error state. |
| `OnSelect` | `Action<ModelCardModel>?` | `null` | `set` | `callback` | Invoked when the user clicks Select model. |
| `OnViewChanged` | `Action<ModelCardView>?` | `null` | `set` | `callback` | Invoked when switching between Details and Compare. |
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

### `ModelCardBenchmark` (record)

Benchmark metadata displayed in ModelCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The API model id, shown in the footer and copied by Copy model id. |
| `Name` | `string` | `` | The model's display name. |
| `ShortName` | `string?` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Max` | `double` | `` | Numeric value supplied by the consuming application. |
| `Unit` | `string` | `` | Text data supplied by the consuming application. |

### `ModelCardLabels` (class)

Every word ModelCard shows or announces, in English by default (1:1 port of `TKCode.Arc.ModelCardLabels`). Replace the whole object to localize or reword; sentences carrying values are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `NoModel` | `string` | `` | The name the header shows while the card has no model. |
| `Details` | `string` | `` | The label of the Details view tab. |
| `Compare` | `string` | `` | The label of the Compare switch/tab in the header. |
| `Text` | `string` | `` | The modality chips, in order: text, image, PDF, audio, video, tools, reasoning. |
| `Image` | `string` | `` | Text data supplied by the consuming application. |
| `Pdf` | `string` | `` | Text data supplied by the consuming application. |
| `Audio` | `string` | `` | Text data supplied by the consuming application. |
| `Video` | `string` | `` | Text data supplied by the consuming application. |
| `Tools` | `string` | `` | Text data supplied by the consuming application. |
| `Reasoning` | `string` | `` | Text data supplied by the consuming application. |
| `Supported` | `string` | `` | What screen readers add to a chip the model supports. |
| `NotSupported` | `string` | `` | What screen readers add to a chip the model does not support. |
| `ContextWindow` | `string` | `` | The spec labels. |
| `MaxOutput` | `string` | `` | Text data supplied by the consuming application. |
| `KnowledgeCutoff` | `string` | `` | Text data supplied by the consuming application. |
| `Pages` | `string` | `` | The unit after the page count under the context window ("≈ 1,500 pages"). |
| `PricesHeading` | `string` | `` | The heading of the prices. |
| `Input` | `string` | `` | The price labels. |
| `Output` | `string` | `` | Text data supplied by the consuming application. |
| `CachedInput` | `string` | `` | Text data supplied by the consuming application. |
| `EstimateHeading` | `string` | `` | The heading of the cost estimator. |
| `MonthlyVolume` | `string` | `` | The name of the volume slider. |
| `InputMix` | `Func<double, string>` | `` | The line under the estimate, from the input share (0.75): "Billed as 75% input, 25% output". |
| `EstimateName` | `Func<string, string, string>` | `` | The estimate's name for screen readers: (cost, volume) -> "Estimated $270.00 a month at 50M tokens". |
| `PerMonth` | `string` | `` | The suffix after the estimated cost. |
| `BenchmarksHeading` | `string` | `` | The heading of the benchmark bars. |
| `BenchmarkSwitcher` | `string` | `` | The name of the benchmark switcher. |
| `SampleScores` | `string` | `` | The words after the benchmark caption while IsSample is on. |
| `NotListed` | `string` | `` | A missing value in the details view and the compare table. |
| `None` | `string` | `` | A benchmark row without a score. |
| `Rank` | `Func<int, int, string>` | `` | A rank: (rank, count) -> "1st of 4". |
| `Leads` | `Func<string, string, string>` | `` | The gap of the leader: (margin, runner-up name) -> "leads {name} by 2.3". |
| `Behind` | `Func<string, string, string>` | `` | The gap to the leader: (margin, leader name) -> "2.3 behind {name}". |
| `Readout` | `Func<string, string, string, string, string>` | `` | A row's readout: (name, score, rank, gap) -> "{name}: 82.1%, 1st of 4, leads {runner-up} by 2.3". |
| `NoScore` | `Func<string, string>` | `` | The readout of a row without a score: (name) -> "{name} has no score on this benchmark". |
| `CompareWith` | `string` | `` | The label of the rival selector in the compare view. |
| `InputPrice` | `string` | `` | The price rows of the compare table. |
| `OutputPrice` | `string` | `` | Text data supplied by the consuming application. |
| `CachedPrice` | `string` | `` | Text data supplied by the consuming application. |
| `CostAt` | `Func<string, string>` | `` | The cost row of the compare table: (volume) -> "Cost at 50M/mo". |
| `Better` | `string` | `` | What screen readers hear after the better value in the compare table. |
| `Tally` | `Func<string, int, int, string>` | `` | The tally under the table: (leader, wins, rows) -> "{name} leads on 6 of 10". |
| `Tied` | `Func<int, int, string>` | `` | The tally when both lead on the same number of rows: (wins, rows) -> "Tied, 4 each of 10". |
| `SampleFootnote` | `string` | `` | The footnote of the compare table while IsSample is on. |
| `CopyId` | `string` | `` | The copy button in the footer. |
| `Copied` | `string` | `` | The copy button once it has copied. |
| `UseModel` | `string` | `` | The select button; SelectLabel overrides it. |
| `Selected` | `string` | `` | The select button once the model is selected. |
| `Retry` | `string` | `` | The Retry button of the error state. |
| `Loading` | `string` | `` | What the status region says while loading. |
| `Comparing` | `Func<string, string, string>` | `` | What the status region says when the compare view opens: (model, rival). |
| `ShowingDetails` | `Func<string, string>` | `` | What the status region says when the details view opens: (model). |
| `ShowingBenchmark` | `Func<string, string>` | `` | What the status region says when the benchmark changes: (benchmark). |

### `ModelCardModalities` (enum)

Input/capability flags supported by a model in ModelCard. The card always shows all seven chips.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Nothing listed. |
| `Text` | `` | `1` | Text in and out. |
| `Image` | `` | `2` | Images as input. |
| `Pdf` | `` | `4` | PDF documents as input. |
| `Audio` | `` | `8` | Audio as input. |
| `Video` | `` | `16` | Video as input. |
| `Tools` | `` | `32` | Tool (function) calling. |
| `Reasoning` | `` | `64` | Extended reasoning. |

### `ModelCardModel` (record)

Model specification record rendered or compared by ModelCard. Every value except Id and Name is optional; missing values read as "Not listed".

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The API model id, shown in the footer and copied by Copy model id. |
| `Name` | `string` | `` | The model's display name. |
| `Provider` | `string?` | `` | Who makes the model. |
| `Mark` | `SvgDocument?` | `` | Optional 24×24 stroked SVG mark (Lucide style). Null shows the first letter of the name in a tinted rounded square. |
| `MarkColor` | `Color?` | `` | Optional mark color and tint of its square; null uses the theme accent. |
| `Summary` | `string?` | `` | One-sentence summary (two reserved lines; three on compact cards). |
| `Modalities` | `ModelCardModalities` | `` | Capabilities and input modalities supported by the model. |
| `ContextWindow` | `long?` | `` | The context window in tokens (e.g. 1_000_000 reads as 1M). |
| `MaxOutput` | `long?` | `` | The maximum tokens one response can hold. |
| `KnowledgeCutoff` | `string?` | `` | Training cutoff as ISO month ("2026-03" -> "Mar 2026") or display text as-is. |
| `Pricing` | `ModelCardPricing?` | `` | Prices per million tokens. |
| `Scores` | `IReadOnlyDictionary<string, double>?` | `` | Benchmark scores keyed by Id. |

### `ModelCardPricing` (record)

Per-million-token pricing for a ModelCardModel in the card's Currency.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `` | Numeric value supplied by the consuming application. |
| `Output` | `double` | `` | Numeric value supplied by the consuming application. |
| `CachedInput` | `double?` | `` | Structured data supplied by the consuming application. |

### `ModelCardView` (enum)

Active view of ModelCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Details` | `` | `0` | The model's summary, modalities, limits, prices, cost estimate and benchmarks. |
| `Compare` | `` | `1` | A side-by-side table against one rival. |

## Implementation notes

Rich AI model specification and side-by-side comparison card (1:1 fidelity rebuild of official `TKCode.Arc.ModelCard`) engineered on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers when settled or unmounted: Header: 36×36 crossfading mark square (Lucide glyph or monogram on 14% tint), crossfading model name &amp; provider, and Details/Compare switcher. Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge &amp; rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank &amp; gap readout). Compare panel: rival selector, side-by-side metric &amp; benchmark table with 36×4 px mini spring bars, green checkmarks + formatted margins (`+25%`, `2.5x`, `−20%`, `+2.3`, `+3 mo`), win tally, and optional footnote. Loading &amp; Error panels: pulsing skeleton (1.6 s cosine in Full motion, static in Reduced/Off) and centered error state with Retry action. Footer: monospace API model ID, Copy model ID button with 1.5 s Copy → Check morph, and Select model action.

1:1 fidelity Arc ModelCard built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

## Accessibility and interaction

- Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge &amp; rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank &amp; gap readout).

## Motion

- Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge &amp; rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank &amp; gap readout).
- Compare panel: rival selector, side-by-side metric &amp; benchmark table with 36×4 px mini spring bars, green checkmarks + formatted margins (`+25%`, `2.5x`, `−20%`, `+2.3`, `+3 mo`), win tally, and optional footnote.
- Loading &amp; Error panels: pulsing skeleton (1.6 s cosine in Full motion, static in Reduced/Off) and centered error state with Retry action.
- Footer: monospace API model ID, Copy model ID button with 1.5 s Copy → Check morph, and Select model action.

## Responsive and platform behavior

- Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge &amp; rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank &amp; gap readout).

## Performance

- Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge &amp; rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank &amp; gap readout).

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive model switcher & live cost estimator

Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: switch models in place to watch every spec, price, cost, and benchmark bar roll and spring smoothly without layout shift, drag the 9-stop geometric volume slider, hover benchmark rows for rank & gap readouts, or flip to Compare mode.

````csharp
new ModelCard
{
    Model = ModelCardPresets.ClaudeSonnet4,
    Rivals = ModelCardPresets.AllSampleModels,
    Benchmarks = ModelCardPresets.DefaultBenchmarks,
    IsSample = true,
};
````

### Side-by-side Compare mode

Compare crossfades (100 ms out / 160 ms in) to a side-by-side table against any rival in the pool, highlighting winning values with a green checkmark, formatted margin (+25%, 2.5x, −20%, +2.3, +3 mo), 36×4 px mini benchmark bars, and a win tally.

````csharp
new ModelCard
{
    Model = ModelCardPresets.ClaudeSonnet4,
    Rivals = ModelCardPresets.AllSampleModels,
    Benchmarks = ModelCardPresets.DefaultBenchmarks,
    View = ModelCardView.Compare,
    CompareWith = ModelCardPresets.Gemini25Pro.Id,
    IsSample = true,
};
````

### Loading skeleton, Error & Empty states

All four stacked panels keep a stable frame: Loading pulses between 0.5 and 1.0 over 1.6 s in Full motion; Error presents a Danger alert glyph and Retry action; Empty preserves the card chrome with "No model selected" and "Not listed" placeholders.

````csharp
new ModelCard
{
    Model = ModelCardPresets.ClaudeSonnet4,
    ErrorText = "Model registry timed out after 5 seconds.",
    CanRetry = true,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/ModelCard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
