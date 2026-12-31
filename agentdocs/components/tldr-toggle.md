# TL;DR toggle

> One-click toggle switching between full copy and TL;DR summary.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.TldrToggle`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/tldr-toggle
- Canonical markdown: https://awaui.com/arc/components/tldr-toggle.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need one-click toggle switching between full copy and TL;DR summary.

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
new TldrToggle
{
    Simulation = TldrToggleSimulation.CreateWorkspaceArticle(),
    Mode = TldrMode.Summary,
    Length = 2,
    ShowReductionPill = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Article` | `TldrArticle?` | `Default / Simulation` | `set` | `configuration` | Article title, paragraphs with stable ids, source, author, date, and optional reading time. |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Automatically opens Summary 1 second after mounting unless the reader interacts first. |
| `IsSimulated` | `bool?` | `null` | `set` | `configuration` | Marks announcements and errors as simulated; null infers from simulation/summarizer presence. |
| `Labels` | `TldrToggleLabels` | `Default` | `set` | `configuration` | Complete localization table for all visible strings, tooltips, and live announcements. |
| `Length` | `int` | `2` | `set` | `configuration` | Summary length 1–5 (~35, 60, 85, 100, 130 words; or 3–7 key points). |
| `Mode` | `TldrMode` | `Full` | `set` | `configuration` | Active reading view: Full article, streaming Summary prose, or KeyPoints checklist. |
| `Model` | `TldrModel?` | `Simulation model` | `set` | `configuration` | Model name, mark, and optional accent tint credited in the footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `ShowCopyButton` | `bool` | `true` | `set` | `configuration` | Shows the Copy → Check spring-morph action button in the footer. |
| `ShowReductionPill` | `bool` | `true` | `set` | `configuration` | Shows the word and reading-time reduction badge (e.g. -74% · ~1 min saved). |
| `Simulation` | `TldrToggleSimulation?` | `Default` | `set` | `configuration` | Self-contained article, model credit, 5 length-tuned summaries, and ranked key points. |
| `OnCompleted` | `Action<TldrCompletedEvent>?` | `null` | `set` | `callback` | Raised when a summary or key-points run finishes and is cached. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Raised when the Copy button is activated with the copied text. |
| `OnJumpToParagraph` | `Action<string>?` | `null` | `set` | `callback` | Raised when a key point's `¶` jump link navigates back to a source paragraph. |
| `OnLengthChanged` | `Action<int>?` | `null` | `set` | `callback` | Raised when the summary length (1–5) changes. |
| `OnModeChanged` | `Action<TldrMode>?` | `null` | `set` | `callback` | Raised when the reading mode changes. |
| `OnReady` | `Action<TldrToggle>?` | `null` | `set` | `callback` | Invoked once when mounted, exposing the live component instance. |
| `Summarizer` | `TldrSummarizer?` | `null` | `set` | `callback` | Async streaming summarizer yielding TldrStreamEvent chunks (honors CancellationToken). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS utility classes on the root card. |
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

### `TldrArticle` (record)

Article content displayed and summarized by TldrToggle: its title, paragraphs with stable ids, and optional source, author, date, reading time, and pre-written summary/key-points metadata.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Paragraphs` | `IReadOnlyList<TldrParagraph>` | `` | Collection data supplied by the consuming application. |
| `SourceName` | `string?` | `` | Text data supplied by the consuming application. |
| `AuthorName` | `string?` | `` | Text data supplied by the consuming application. |
| `Date` | `string?` | `` | Text data supplied by the consuming application. |
| `ReadingTime` | `string?` | `` | Text data supplied by the consuming application. |
| `SummaryText` | `string?` | `` | Text data supplied by the consuming application. |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `` | A checklist of key points, each linking back to the paragraph it came from. |
| `SourceMark` | `SvgDocument?` | `` | Optional 14×14 stroked source mark; null shows the source's first letter in a tinted monogram square. |
| `AuthorAvatarUrl` | `string?` | `` | Optional author avatar URL; null shows the author's initials. |

### `TldrCompletedEvent` (record)

Payload emitted when a TldrToggle run completes and is cached.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Mode` | `TldrMode` | `` | Summary for prose or KeyPoints for a checklist. |
| `Length` | `int` | `` | The requested length from 1 (shortest) to 5 (longest). |
| `Text` | `string` | `` | The text of a Text event. |
| `Points` | `IReadOnlyList<TldrKeyPoint>?` | `` | Collection data supplied by the consuming application. |
| `Words` | `int` | `` | Numeric value supplied by the consuming application. |

### `TldrKeyPoint` (record)

Bullet takeaway linked back to a source paragraph in TldrArticle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SourceId` | `string?` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | The text of a Text event. |
| `Source` | `string?` | `` | The source paragraph id of a Point event. |

### `TldrMode` (enum)

Display mode of TldrToggle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | The article itself, paragraph by paragraph. |
| `Summary` | `` | `1` | A prose summary, streamed in place of the article. |
| `KeyPoints` | `` | `2` | A checklist of key points, each linking back to the paragraph it came from. |

### `TldrModel` (record)

Model credit shown in the TldrToggle footer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `TldrParagraph` (record)

One paragraph of a TldrArticle addressable by Id.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Text` | `string` | `` | The text of a Text event. |

### `TldrToggleLabels` (class)

Every word TldrToggle shows or announces, in English by default (1:1 port of official `TKCode.Arc.TldrToggleLabels`). Replace the whole object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `string` | `` | The mode switch's segment for the article. |
| `Summary` | `string` | `` | The mode switch's segment for the summary. |
| `KeyPoints` | `string` | `` | The mode switch's segment for the key points. |
| `ModeGroup` | `string` | `` | The accessible name of the mode switch. |
| `Length` | `string` | `` | The length slider's label. |
| `LengthValue` | `Func<TldrMode, int, string>` | `` | The length slider's value, shown and spoken: "~60 words" for a summary, "4 points" for key points. |
| `ReadingTime` | `Func<int, string>` | `` | The worked-out reading time from whole minutes: "5 min read". |
| `Reading` | `string` | `` | The shimmering line in the body while the model thinks. |
| `Thinking` | `string` | `` | The footer while the model thinks. |
| `Writing` | `string` | `` | The footer's shimmering label while text arrives. |
| `FullArticle` | `string` | `` | The footer in Full mode. |
| `Words` | `Func<int, string>` | `` | The footer of a finished summary, from its words: "58 words". |
| `Points` | `Func<int, string>` | `` | The footer of a finished list, from its points: "4 key points". |
| `Stopped` | `string` | `` | The footer of a stopped result. |
| `Failed` | `string` | `` | The footer of a failed result. |
| `Stop` | `string` | `` | The Stop button while a result streams. |
| `Regenerate` | `string` | `` | The name and tooltip of the regenerate button. |
| `Copy` | `string` | `` | The name of the copy button. |
| `Copied` | `string` | `` | The label shown while the copy confirmation holds. |
| `TryAgain` | `string` | `` | The button of a failed result. |
| `FailedMessage` | `string` | `` | The message of a failure that carries none. |
| `StoppedEarly` | `string` | `` | The body of a result stopped before any text arrived. |
| `Empty` | `string` | `` | The body of an article with no paragraphs. |
| `JumpTo` | `Func<int, string, string>` | `` | The name of a key point's jump link, from the paragraph's number and the point. |
| `JumpTip` | `Func<int, string>` | `` | The tooltip of a key point's jump link: "Jump to paragraph 3". |
| `Summarizing` | `Func<string, string>` | `` | Announced when a run starts, from the model's name. |
| `SummaryReady` | `Func<int, string>` | `` | Announced when a summary is done, from its words. |
| `PointsReady` | `Func<int, string>` | `` | Announced when a list is done, from its points. |
| `Simulated` | `string` | `` | Added to announcements and error text while the built-in simulation runs. |
| `ReductionPill` | `Func<int, int, string>` | `` | Formats the word/reading-time reduction pill shown when a summary or key-points view compresses the full article. |

### `TldrToggleSimulation` (class)

An article a TldrToggle plays without a live summarizer, from data you give it: the article, the model credited, a summary written for each length (1–5), and key points ranked by weight (returned in article order). 1:1 port of official `TKCode.Arc.TldrToggleSimulation`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SimulateFailure` | `bool` | `` | Keep simulating timeouts, including retries, until the example switch is turned off. |
| `FailNextRequest` | `bool` | `` | Simulate a timeout on the next uncached generation, then allow retry. |
| `OnFailure` | `Action?` | `` | Notifies the host that the one-shot failure was consumed. |
| `Article` | `TldrArticle?` | `` | The article to show and summarize. |
| `Model` | `TldrModel?` | `` | The model credited in the footer when the card has no Model. |
| `Summaries` | `IReadOnlyList<string>?` | `` | The summaries written for lengths 1 to 5, shortest first (aim for about 35, 60, 85, 100 and 130 words). A length without one falls back to the article's lead sentences. |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `` | The key points, most important first, each naming the paragraph it came from. A list of N (3 to 7, from the length) takes the first N and shows them in article order. |
| `ThinkTime` | `TimeSpan` | `` | The thinking pause before the first chunk (0.7s by default). |

## Implementation notes

AI article reader &amp; summarizer card (1:1 port of official `TKCode.Arc.TldrToggle`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Editorial header with source mark or tinted monogram, source name, publication date, automatic or explicit reading time (at 230 WPM), 20/28 headline, and author initials + name row. Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words / 3–7 points) that stacks responsively below 520 px. Retained streaming body surface with shimmering "Reading the article" line, 3–8 word chunked reveal with 140 ms per-chunk fades, dashed-circle → check key-point checklist, interactive `¶ N` jump links with smooth 160 ms / 1400 ms / 600 ms paragraph highlight, error alert with Try again, and a bounce-free 0.26s height spring morphing smoothly between Full article and TL;DR. Footer with semantic status glyph + shimmering Writing/Thinking label, word &amp; reading-time reduction pill, model credit, Stop (plus Escape key), Regenerate, and Copy → Check spring morph. Per-(Mode, Length) result caching, optional AutoPlay, full Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.

## Accessibility and interaction

- Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words / 3–7 points) that stacks responsively below 520 px.

## Motion

- Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words / 3–7 points) that stacks responsively below 520 px.
- Retained streaming body surface with shimmering "Reading the article" line, 3–8 word chunked reveal with 140 ms per-chunk fades, dashed-circle → check key-point checklist, interactive `¶ N` jump links with smooth 160 ms / 1400 ms / 600 ms paragraph highlight, error alert with Try again, and a bounce-free 0.26s height spring morphing smoothly between Full article and TL;DR.
- Footer with semantic status glyph + shimmering Writing/Thinking label, word &amp; reading-time reduction pill, model credit, Stop (plus Escape key), Regenerate, and Copy → Check spring morph.
- Per-(Mode, Length) result caching, optional AutoPlay, full Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.

## Responsive and platform behavior

- Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words / 3–7 points) that stacks responsively below 520 px.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Read a summary of the workspace sync article, adjust the length or follow a key point to the source paragraph.

````csharp
new TldrToggle
{
    Simulation = TldrToggleSimulation.CreateWorkspaceArticle(),
    Mode = TldrMode.Summary,
    Length = 2,
    ShowReductionPill = false,
};
````

### AutoPlay Editorial Simulation

Automatically opens the streaming TL;DR summary 1 second after mounting unless the reader interacts first, then caches results per mode and length for instant switching.

````csharp
new TldrToggle
{
    Simulation = TldrToggleSimulation.CreateReleaseNote(),
    AutoPlay = true,
};
````

### Key Points Checklist & Source Jump

Streams ranked takeaways in article order, ticking each item from a dashed circle to a check mark and revealing ¶ jump links that highlight the source paragraph in Full mode.

````csharp
new TldrToggle
{
    Simulation = TldrToggleSimulation.CreateDefault(),
    Mode = TldrMode.KeyPoints,
    Length = 3,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/TldrToggle.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
