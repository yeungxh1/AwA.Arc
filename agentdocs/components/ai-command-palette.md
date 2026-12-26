# AI command

> Natural-language AI action command bar.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AiCommandPalette`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/ai-command-palette
- Canonical markdown: https://awaui.com/arc/components/ai-command-palette.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need natural-language AI action command bar.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new AiCommandPalette
{
    Simulation = AiCommandPaletteSimulation.CreateDefault(),
    AutoPlay = true,
    OnItemInvoked = item => Console.WriteLine($"Invoked: {item.Label}"),
    OnActionCompletedDetail = (act, res) => Console.WriteLine($"{act.Label} -> {res}"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Plays a looping walkthrough under Full motion until first user input. |
| `DefaultMode` | `AiCommandPaletteMode` | `Search` | `set` | `configuration` | Initial palette mode (Search or Ask). |
| `IsElevated` | `bool` | `false` | `set` | `configuration` | Applies floating elevation shadow for dialog/popover presentation. |
| `Labels` | `AiCommandPaletteLabels` | `AiCommandPaletteLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Mode` | `AiCommandPaletteMode?` | `null` | `set` | `configuration` | Optional initial/controlled mode override. |
| `ModelName` | `string` | `"Claude Sonnet"` | `set` | `configuration` | Model name shown in the footer and answer header. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides theme motion level (Full, Reduced, Off). |
| `Query` | `string?` | `null` | `set` | `configuration` | Optional initial query text. |
| `ResultsHeight` | `float` | `392` | `set` | `configuration` | Fixed results viewport height in px; never resizes while typing or streaming. |
| `Simulation` | `AiCommandPaletteSimulation?` | `null` | `set` | `configuration` | Deterministic simulated workspace for demos, prototypes, and tests. |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `null` | `set` | `data` | Searchable command & navigation items; falls back to Simulation or default items. |
| `SuggestedQuestions` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Questions shown when Ask AI is open and empty. |
| `AnswerProvider` | `Func<string, string>?` | `null` | `set` | `callback` | Legacy synchronous answer provider; used when Responder is null. |
| `OnActionCompleted` | `Action<AiCommandPaletteAction>?` | `null` | `set` | `callback` | Raised when a suggested follow-up action completes. |
| `OnActionCompletedDetail` | `Action<AiCommandPaletteAction, string>?` | `null` | `set` | `callback` | Raised when a suggested follow-up action finishes, with the final result label. |
| `OnCloseRequested` | `Action?` | `null` | `set` | `callback` | Raised when Escape is pressed on an empty Search query. |
| `OnCopyAnswer` | `Action<string>?` | `null` | `set` | `callback` | Raised when the user copies the plain-text answer (citations stripped). |
| `OnItemInvoked` | `Action<AiCommandPaletteItem>?` | `null` | `set` | `callback` | Raised when a command row is activated. |
| `OnModeChanged` | `Action<AiCommandPaletteMode>?` | `null` | `set` | `callback` | Raised when switching between Search and Ask AI. |
| `OnReady` | `Action<AiCommandPalette>?` | `null` | `set` | `callback` | Called once mounted so callers/tests can invoke imperative APIs directly. |
| `OnSourceSelected` | `Action<AiCommandPaletteSource, bool>?` | `null` | `set` | `callback` | Raised when a source chip or inline `[n]` citation is selected: `(source, fromCitation)`. |
| `Responder` | `Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer>>?` | `null` | `set` | `callback` | Async streaming responder with SetSources/Append and follow-up actions. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AiCommandPaletteAction` (record)

Follow-up action suggested beneath an AI answer and run in place (Idle → Running → Done/Failed). Preserves positional backward compatibility `(Id, Label, DoneLabel)`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Optional stable source identifier. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `DoneLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `` | Quiet detail shown after the label (e.g. "ENG · Billing"). |
| `Mark` | `SvgDocument?` | `` | Optional 13px stroked glyph for the source chip; null shows a document glyph. |
| `Run` | `Func<CancellationToken, Task<string>>?` | `` | Optional async execution delegate. Resolve with a done label (or null to use DoneLabel); throw to enter Failed (Enter retries). |
| `RunningLabel` | `string?` | `` | Optional label shown while running; null uses Running. |
| `ErrorLabel` | `string?` | `` | Optional label shown on failure; null uses ActionFailed. |
| `DoneMeta` | `string?` | `` | Optional meta text once done (e.g. "Simulated, nothing was sent"). |

### `AiCommandPaletteAnswer` (class)

Final payload resolved by Responder: full text (when not streamed via Append), cited sources, and suggested follow-up actions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `` | Plain text answer with `[n]` citations; used only when nothing was appended. |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `` | Cited sources; used only when none were set early via SetSources. |
| `Actions` | `IReadOnlyList<AiCommandPaletteAction>?` | `` | Follow-up actions listed beneath the answer. |

### `AiCommandPaletteAskContext` (class)

Streaming context passed to Responder for a single question.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `` | The trimmed question. |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the user asks again, switches back to Search, or unmounts the palette. |

### `AiCommandPaletteItem` (record)

Searchable command or navigation entry inside AiCommandPalette. Preserves full positional backward compatibility with existing callers while supporting optional icon, suggested flag, and direct action execution.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Optional stable source identifier. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Group` | `string` | `` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `` | Quiet detail shown after the label (e.g. "ENG · Billing"). |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Optional 16px stroked icon glyph; null renders a subtle command or circle glyph. |
| `IsSuggested` | `bool` | `` | When any item in the list sets IsSuggested, only suggested items show on an empty query. |
| `Execute` | `Action?` | `` | Optional direct callback executed when the item is invoked. |

### `AiCommandPaletteLabels` (class)

Every user-facing string AiCommandPalette displays or announces, matching official `TKCode.Arc.AiCommandPaletteLabels` 1:1. Replace the object to localize or customize copy.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PaletteName` | `string` | `` | The accessible name of the palette. |
| `SearchPlaceholder` | `string` | `` | The input placeholder in Search mode. |
| `AskPlaceholder` | `string` | `` | The input placeholder in Ask AI mode. |
| `SearchMode` | `string` | `` | The Search half of the mode toggle. |
| `AskMode` | `string` | `` | The Ask AI half of the mode toggle. |
| `AskAbout` | `Func<string, string>` | `` | The fallback row that asks the model about the query: "Ask AI about “billing”". |
| `AskGroup` | `string` | `` | The section heading over the row that asks the model. |
| `DefaultGroup` | `string` | `` | The heading of rows that have no group. |
| `NoResults` | `Func<string, string>` | `` | The line shown when nothing matches the query. |
| `SuggestedQuestions` | `string` | `` | The heading over the suggested questions. |
| `Thinking` | `string` | `` | The status while the model works, before any text arrives. |
| `SuggestedActions` | `string` | `` | The heading over the suggested actions under an answer. |
| `AnswerFailed` | `string` | `` | The title line of an answer that failed. |
| `Retry` | `string` | `` | The row that asks the failed question again. |
| `Running` | `Func<string, string>` | `` | An action's label while it runs, from its label: "Create issue in Linear…". |
| `Done` | `string` | `` | An action's label once done when it returned nothing. |
| `ActionFailed` | `string` | `` | An action's label after a failure. |
| `Simulated` | `string` | `` | What a simulated action reports as meta once done: nothing was sent. |
| `SourceName` | `Func<int, string, string>` | `` | Accessible name of a citation or chip: "Source 2: billing-api #1893". |
| `AnsweredBy` | `Func<string, string>` | `` | Accessible name of the model: "Answered by Claude Sonnet". |
| `Asking` | `Func<string, string>` | `` | Announcement when a question is asked. |
| `Copy` | `string` | `` | Copy answer button tooltip/label. |
| `Copied` | `string` | `` | Copied confirmation label. |
| `Regenerate` | `string` | `` | Regenerate answer button tooltip/label. |
| `HintNavigate` | `string` | `` | Footer hint for the arrow keys. |
| `HintOpen` | `string` | `` | Footer hint for Enter on a page or action. |
| `HintAsk` | `string` | `` | Footer hint for Enter on a question. |
| `HintRun` | `string` | `` | Footer hint for Enter on a suggested action. |
| `HintRetry` | `string` | `` | Footer hint for Enter on a failed answer or action. |
| `HintAskAi` | `string` | `` | Footer hint for Tab in Search mode. |
| `HintSearch` | `string` | `` | Footer hint for Tab in an empty Ask AI. |
| `HintBack` | `string` | `` | Footer hint for Escape in Ask AI. |
| `HintClear` | `string` | `` | Footer hint for Escape in Search with a query. |
| `HintClose` | `string` | `` | Footer hint for Escape in an empty Search. |

### `AiCommandPaletteMode` (enum)

Active mode of AiCommandPalette: searching pages/actions or asking the AI model.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Search` | `` | `0` | The query filters the pages and actions. |
| `Ask` | `` | `1` | The query is a question for the model; the answer streams in the palette. |

### `AiCommandPaletteSimulation` (class)

Deterministic simulated workspace for AiCommandPalette (demos, prototypes, and tests), matching official `TKCode.Arc.AiCommandPaletteSimulation` 1:1. Searches for 700 ms, lands source chips, pauses 250 ms, streams text chunks every 45 ms, and offers simulated actions that run for 1.1 s and resolve with `"Simulated, nothing was sent"`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `` | Pages and actions to search. |
| `Questions` | `IReadOnlyList<string>?` | `` | Suggested questions offered in Ask AI when empty; the walkthrough asks the first. |
| `Answers` | `IReadOnlyList<AiCommandPaletteSimulationAnswer>?` | `` | Canned answers matched by keyword prefixes. |
| `SearchQuery` | `string?` | `` | Query typed during the looping walkthrough before switching to Ask AI. |

### `AiCommandPaletteSimulationAnswer` (class)

A canned answer inside AiCommandPaletteSimulation: keyword matcher, cited sources, multi-paragraph text with `[n]` inline citations, and simulated follow-up actions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Keywords` | `string?` | `` | Space-separated keyword prefixes that select this answer; null/empty acts as fallback. |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `` | Sources displayed as numbered chips above the answer. |
| `Text` | `string?` | `` | Plain text with `[n]` citations, blank lines for paragraphs, and optional `{question}`. |
| `Actions` | `IReadOnlyList<AiCommandPaletteSimulationAction>?` | `` | Simulated follow-up actions offered beneath the answer. |

### `AiCommandPaletteSource` (record)

Cited documentation or workspace source attached to an AI answer (cited as `[1]`, `[2]` in answer text). Preserves positional backward compatibility `(Title, Section)`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Section` | `string` | `` | Text data supplied by the consuming application. |
| `Id` | `string` | `` | Optional stable source identifier. |
| `Description` | `string?` | `` | Longer description for tooltips and accessibility; falls back to Section or Title. |
| `Mark` | `SvgDocument?` | `` | Optional 13px stroked glyph for the source chip; null shows a document glyph. |
| `Href` | `string?` | `` | Optional URI/href associated with the source. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Dual-mode Search &amp; Ask AI command palette (1:1 fidelity rebuild of official `TKCode.Arc.AiCommandPalette`) engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly 0 per-frame DOM rebuilds and 0 idle timers: Top bar with morphing Search / Ask AI glyph, focus-retaining UIInput, and gliding pill mode switcher (`160 ms` EaseStandard). Fixed-height results stage (ResultsHeight, default `392 px`) that never resizes while typing, switching modes, or streaming, crossfading views in place (`100 ms` out / `160 ms` in + `2 px` rise). Ranked fuzzy/word-prefix search with query match highlights, group headings, tabular keycaps, `130 ms` gliding active row highlight (instant jump on query change), and `Ask AI about “…”` fallback row. Ask AI streaming answer view: `1.4 s` OKLCH thinking shimmer, `160 ms` fading numbered source chips, word-paced streaming (`3–7 words / 34 ms` with `140 ms` per-batch fades; `24 words / 240 ms` under Reduced/Off), interactive inline `[n]` citations with bidirectional partner hover lighting, Copy → Check (`1.9 s`) &amp; Regenerate actions, error/retry state, and animated follow-up action rows (spinner → stroke-drawn check / alert). Responsive `40 px` footer with model mark + crossfading context-sensitive keyboard shortcut hints (hiding Navigate below `540 px`). Full keyboard workflow (`ArrowUp`/`ArrowDown`/`Enter`/`Tab`/`Escape`), optional looping walkthrough (AutoPlay), Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.

## Accessibility and interaction

- Dual-mode Search &amp; Ask AI command palette (1:1 fidelity rebuild of official `TKCode.Arc.AiCommandPalette`) engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly 0 per-frame DOM rebuilds and 0 idle timers: Top bar with morphing Search / Ask AI glyph, focus-retaining UIInput, and gliding pill mode switcher (`160 ms` EaseStandard).
- Responsive `40 px` footer with model mark + crossfading context-sensitive keyboard shortcut hints (hiding Navigate below `540 px`).
- Full keyboard workflow (`ArrowUp`/`ArrowDown`/`Enter`/`Tab`/`Escape`), optional looping walkthrough (AutoPlay), Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.

## Motion

- Dual-mode Search &amp; Ask AI command palette (1:1 fidelity rebuild of official `TKCode.Arc.AiCommandPalette`) engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly 0 per-frame DOM rebuilds and 0 idle timers: Top bar with morphing Search / Ask AI glyph, focus-retaining UIInput, and gliding pill mode switcher (`160 ms` EaseStandard).
- Ranked fuzzy/word-prefix search with query match highlights, group headings, tabular keycaps, `130 ms` gliding active row highlight (instant jump on query change), and `Ask AI about “…”` fallback row.
- Ask AI streaming answer view: `1.4 s` OKLCH thinking shimmer, `160 ms` fading numbered source chips, word-paced streaming (`3–7 words / 34 ms` with `140 ms` per-batch fades; `24 words / 240 ms` under Reduced/Off), interactive inline `[n]` citations with bidirectional partner hover lighting, Copy → Check (`1.9 s`) &amp; Regenerate actions, error/retry state, and animated follow-up action rows (spinner → stroke-drawn check / alert).
- Full keyboard workflow (`ArrowUp`/`ArrowDown`/`Enter`/`Tab`/`Escape`), optional looping walkthrough (AutoPlay), Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.

## Responsive and platform behavior

- Fixed-height results stage (ResultsHeight, default `392 px`) that never resizes while typing, switching modes, or streaming, crossfading views in place (`100 ms` out / `160 ms` in + `2 px` rise).
- Ask AI streaming answer view: `1.4 s` OKLCH thinking shimmer, `160 ms` fading numbered source chips, word-paced streaming (`3–7 words / 34 ms` with `140 ms` per-batch fades; `24 words / 240 ms` under Reduced/Off), interactive inline `[n]` citations with bidirectional partner hover lighting, Copy → Check (`1.9 s`) &amp; Regenerate actions, error/retry state, and animated follow-up action rows (spinner → stroke-drawn check / alert).
- Responsive `40 px` footer with model mark + crossfading context-sensitive keyboard shortcut hints (hiding Navigate below `540 px`).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Search & Ask AI command palette

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with strictly 0 per-frame DOM rebuilds: ranked fuzzy/word-prefix search with match highlights, 130 ms gliding active row highlight, 160 ms gliding Search / Ask AI mode pill, fixed 392 px crossfading results stage, 1.4 s OKLCH thinking shimmer, numbered source chips with bidirectional [n] citation lighting, word-paced streaming (140 ms per-batch fades), Copy → Check & Regenerate controls, and animated follow-up actions.

````csharp
new AiCommandPalette
{
    Simulation = AiCommandPaletteSimulation.CreateDefault(),
    AutoPlay = true,
    OnItemInvoked = item => Console.WriteLine($"Invoked: {item.Label}"),
    OnActionCompletedDetail = (act, res) => Console.WriteLine($"{act.Label} -> {res}"),
};
````

### Ask AI mode with suggested questions

Starting directly in Ask AI mode displays curated workspace questions. Press Enter or click any suggestion to stream a cited answer with interactive [n] citations and one-click follow-up actions.

````csharp
new AiCommandPalette
{
    Simulation = AiCommandPaletteSimulation.CreateDefault(),
    DefaultMode = AiCommandPaletteMode.Ask,
    IsElevated = true,
};
````

### Compact width & Reduced motion

Below 540 px the footer automatically hides the ↑ ↓ Navigate hint to keep keyboard hints legible. Under Reduced motion, streaming reveals in large 24-word steps without per-chunk fades.

````csharp
new AiCommandPalette
{
    Simulation = AiCommandPaletteSimulation.CreateDefault(),
    ResultsHeight = 320f,
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiCommandPalette.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
