# Source cards

> Cited web/document source cards with relevance scores.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.SourceCards`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/source-cards
- Canonical markdown: https://awaui.com/arc/components/source-cards.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need cited web/document source cards with relevance scores.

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
new SourceCards
{
    Sources = sources,
    Duration = TimeSpan.FromMilliseconds(2100),
    Content = new Div
    {
        Class = "flex flex-wrap items-baseline gap-y-0.5 text-sm leading-[22px]",
        Children =
        [
            new Text("Read the raw body before parsing "),
            new SourceCitation { Number = 1 },
            new SourceCitation { Number = 2 },
            new Text(" and compare HMAC digests in constant time "),
            new SourceCitation { Number = 3 },
            new SourceCitation { Number = 6 },
            new Text("."),
        ],
    },
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | `set` | `configuration` | Shows `Retry` after a failed search and `Search again` when nothing was found. |
| `Duration` | `TimeSpan?` | `null` | `set` | `configuration` | The search duration shown after the count when done (`"7 sources · 2.1s"`). |
| `DurationMs` | `int` | `0` | `set` | `configuration` | Backward-compatible millisecond duration (used when Duration is not set). |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | The detail shown after `"Search failed"`. |
| `Highlighted` | `int?` | `null` | `set` | `configuration` | The 1-based highlighted source number, or `null`. Set directly to hold a highlight. |
| `IsExpanded` | `bool` | `false` | `set` | `configuration` | Whether the stack is open and every card is shown. |
| `IsStatusVisible` | `bool` | `true` | `set` | `configuration` | Whether the left status line shows; the `Show all` toggle and `Retry` stay visible when needed. |
| `Labels` | `SourceCardsLabels` | `Default` | `set` | `configuration` | Full localization table for status words, counts, durations, buttons, accessible names, and polite screen-reader announcements. |
| `Max` | `int` | `3` | `set` | `configuration` | Cards shown before the rest collapse into the overlapping favicon stack (coerced to `&gt;= 1`). |
| `MaxCollapsed` | `int` | `3` | `set` | `configuration` | Backward-compatible alias for Max. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `OpensLinks` | `bool` | `true` | `set` | `configuration` | Whether pressing a card opens its link when unhandled; reflected in card accessible names. |
| `Query` | `string?` | `null` | `set` | `configuration` | The search query shown muted after the status while searching or when nothing was found. |
| `Simulation` | `SourceCardsSimulation?` | `null` | `set` | `configuration` | Self-playing search, streaming answer with inline citations, citation tours, and loop replay (Live / Error / Empty) while Sources is null. |
| `Status` | `SourceCardsStatus` | `Done (Ready)` | `set` | `configuration` | Retrieval state: Searching (spinner + shimmering word + rolling count + pulsing skeletons), Done/Ready, or Error (keeps arrived sources + Retry). |
| `Total` | `int?` | `null` | `set` | `configuration` | Expected total sources while searching; drives `"Searching 3 of 7"` and reserves skeleton slots. |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `Default showcase` | `set` | `data` | Cited sources in 1-based citation order. Supports ObservableCollection/INotifyCollectionChanged for live streaming arrivals. Assign null or empty for 'No sources found'. |
| `Content` | `Node?` | `null` | `set` | `slot` | Optional AI answer placed between status line and grid; inline SourceCitation chips inside automatically register via component context. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback invoked when the stack opens or closes. |
| `OnHighlightChanged` | `Action<int?>?` | `null` | `set` | `callback` | Callback invoked when a citation highlights a card or the highlight ends. |
| `OnOpenSource` | `Action<SourceCardsSource, int>?` | `null` | `set` | `callback` | Backward-compatible callback invoked when a card is activated (source, 0-based index). |
| `OnReady` | `Action<SourceCards>?` | `null` | `set` | `callback` | Optional callback invoked after mount with this component instance. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Callback invoked when `Retry` or `Search again` is pressed. |
| `OnSourceInvoked` | `Action<SourceCardsSource, int>?` | `null` | `set` | `callback` | Callback invoked when a card is activated (source, 1-based citation number). |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `SourceCitation`

Full type: `AwA.Arc.Special.Ai.SourceCitation`

An inline `[n]` citation pill for AI answer text (1:1 port of official `TKCode.Arc.SourceCitation`), styled like the number chip on each card of a SourceCards. Inside a SourceCards answer (Content or simulated answer), it automatically connects via component context, names its source for screen readers (`"Source 2: Request: text() method, webref.dev"`), turns accent while its card is highlighted, highlights its card on hover (when HoverHighlight is true), and pressing it highlights the card for 2.6s (opening the stack when the card is inside it). Its transparent hit area reaches 4px horizontally and 6px vertically past the 16px chip without pushing surrounding text apart. Outside a SourceCards, it behaves as a plain interactive citation button.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `HoverHighlight` | `bool` | `true` | `set` | `configuration` | When `true` (default), hovering the citation highlights its linked card while the pointer rests on it. |
| `Number` | `int` | `1` | `set` | `configuration` | The 1-based number of the source it cites. |
| `OnClick` | `Action<int>?` | `null` | `set` | `callback` | Optional click callback invoked before the owning SourceCards highlights the card. |
| `OnReady` | `Action<SourceCitation>?` | `null` | `set` | `callback` | Optional callback invoked after mount with this component instance. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the outer button. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `NumberText` | `string` | `not extracted` | `get` | `read-only` | Read-only number text state exposed by the component. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `SourceCardsLabels` (class)

Every word SourceCards and SourceCitation show or say, in English by default (1:1 port of official `TKCode.Arc.SourceCardsLabels`). Replace the whole object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `List` | `string` | `` | The accessible name of the list of cards. |
| `Searching` | `string` | `` | The status word while the search runs. |
| `Progress` | `Func<int, int?, string>` | `` | The count while the search runs, from the sources so far and the expected total: "3 of 7"; "3 found" when the total is not known; empty before the first. |
| `Count` | `Func<int, string>` | `` | The count once the search is done: "1 source", "7 sources". |
| `Duration` | `Func<TimeSpan, string>` | `` | The time after the count when done: "2.1s", "1m 5s". |
| `Failed` | `string` | `` | The status word of a failed search. |
| `Empty` | `string` | `` | The status word of a search that found nothing. |
| `Retry` | `string` | `` | The button after a failed search. |
| `SearchAgain` | `string` | `` | The button after a search that found nothing. |
| `ShowAll` | `string` | `` | The toggle that opens the stack. |
| `ShowLess` | `string` | `` | The toggle that closes it again. |
| `More` | `Func<int, string>` | `` | The stack's count: "+4 more". |
| `CardName` | `Func<int, string, string, bool, string>` | `` | A card's name from its number, title and domain, and whether it opens a link: "2: Request: text() method, webref.example, opens in your browser". |
| `StackName` | `Func<int, string, string>` | `` | The stack's name from the hidden count and their sites: "4 more sources: WebRef, DevAnswers. Show all". |
| `CitationName` | `Func<int, string, string, string>` | `` | A citation's name from its number and its source's title and domain (null before the source arrived): "Source 2: Request: text() method, webref.example". |
| `Busy` | `string` | `` | What the list reports while it fills (its busy state). |
| `AnnounceSearching` | `Func<string, string>` | `` | Said once when a search starts: "Searching for webhook signature verification". |
| `AnnounceFound` | `Func<int, string>` | `` | Said once when the search is done: "7 sources found". |
| `AnnounceFailed` | `Func<string, string>` | `` | Said once when the search failed, with its detail: "Search failed. The provider timed out." |
| `AnnounceSimulated` | `string` | `` | Said when the self-playing sample starts. |

### `SourceCardsScenario` (enum)

Which story a SourceCardsSimulation tells.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Live` | `` | `0` | Searches, streams a cited answer and tours two citations, looping until someone interacts. |
| `Error` | `` | `1` | The search failed: what arrived stays, the reserved slots go, and "Search failed" shows with Retry. |
| `Empty` | `` | `2` | Finds nothing and offers Search again. |

### `SourceCardsSimulation` (class)

A simulated search for SourceCards (1:1 port of official `TKCode.Arc.SourceCardsSimulation`), for demos, prototypes, and deterministic tests. In Live, Sources stream into reserved slots (first at 0.45s, then every 0.33s), the search finishes at 2.4s, Answer streams one word every 70ms with inline `[n]` citations, the cards tour two citations (one in the row, one inside the stack), close the stack, and loop until someone interacts. In Error the search fails after 2 sources at 2.6s; in Empty it finishes with 0 sources at 1.9s.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scenario` | `SourceCardsScenario` | `` | Which story to tell: a live search with a cited answer, a failed search, or an empty one. |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `` | The sources the search finds, in citation order (source 1 is cited as [1]). |
| `Query` | `string?` | `` | The query shown while searching. |
| `EmptyQuery` | `string?` | `` | The query of the empty scenario, one that finds nothing; Query when not set. |
| `Answer` | `string?` | `` | The answer the live scenario streams, words separated by spaces; a word written as `[n]` (optionally followed by punctuation, as in `[3].`) becomes a SourceCitation of source n. |
| `Duration` | `TimeSpan?` | `` | The search time the live scenario reports when it finishes ("6 sources · 2.1s"). |
| `ErrorText` | `string?` | `` | The detail the error scenario shows after "Search failed". |
| `HasStarted` | `bool` | `` | Whether the story has started since the simulation was made. |
| `Time` | `double` | `` | The story time in seconds. |
| `Interacted` | `bool` | `` | Whether someone has pressed or typed inside the cards: the live story then stops touring and looping. |

### `SourceCardsSource` (record)

One cited web or documentation source rendered by SourceCards. Sources are numbered by their place in Sources, so the first is cited as [1].

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Url` | `string` | `` | Text data supplied by the consuming application. |
| `Site` | `string?` | `` | Text data supplied by the consuming application. |
| `Snippet` | `string?` | `` | Text data supplied by the consuming application. |
| `Published` | `string?` | `` | Text data supplied by the consuming application. |
| `Id` | `string?` | `` | A stable key; Url when not set. |
| `Icon` | `SvgDocument?` | `` | The site's mark as a 24 × 24 stroked glyph (Lucide style), drawn at 14px on the card and 16px in the preview. Without it the card draws a lettered disc. |
| `Relevance` | `double?` | `` | Optional relevance score (0..1) shown as a quiet badge in the preview when provided. |

### `SourceCardsStatus` (enum)

Where the search behind a SourceCards stands.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Searching` | `` | `0` | The model is searching: a spinner, a shimmering "Searching", a rolling count and reserved slots. |
| `Done` | `` | `1` | The search has finished: "7 sources" and the time, or "No sources found" when nothing came back. |
| `Ready` | `` | `1` | Backward-compatible alias for Done. |
| `Error` | `` | `2` | The search failed: what arrived stays, the reserved slots go, and "Search failed" shows with Retry. |

## Implementation notes

Grounded citation cards for AI answers (1:1 fidelity rebuild of official `TKCode.Arc.SourceCards`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Status line: retained SourceCardsStatusLineEngine with 14px crossfading status icon (450°/s spinner, globe, circle-alert, search-x), shimmering `"Searching"` word, rolling tabular count (`"3 of 7"` / `"7 sources"`), and crossfading muted meta (query / `"· 2.1s"` / error detail), paired with `Retry` / `Search again` and `Show all` / `Show less` pill toggles. Answer box: hosts user Content or live streaming SourceCardsSimulation answer with inline SourceCitation pills automatically linked via component context. Responsive card grid (`Max + 1` columns at `&gt;= 540px`, 2 columns below 540px): 78px cards with 14px site mark/monogram, domain, citation chip, 2-line title, 4px entrance rise, 160ms hover wash, and 2px accent highlight outline; pulsing 1.6s reserved skeleton slots while searching; and overlapping ringed favicon stack tile (`"+4 more"`) with rolling count. Interactive hover/focus preview (SourceCardsPreviewEngine): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, `Escape` dismiss, and automatic left/right edge alignment.

Place SourceCards directly beneath a grounded AI answer (or pass the answer into Content with inline SourceCitation pills) so readers can verify claims via linked highlights, hover/focus passage previews, and overlapping overflow stacks.

## Accessibility and interaction

- Interactive hover/focus preview (SourceCardsPreviewEngine): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, `Escape` dismiss, and automatic left/right edge alignment.
- Place SourceCards directly beneath a grounded AI answer (or pass the answer into Content with inline SourceCitation pills) so readers can verify claims via linked highlights, hover/focus passage previews, and overlapping overflow stacks.

## Motion

- Interactive hover/focus preview (SourceCardsPreviewEngine): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, `Escape` dismiss, and automatic left/right edge alignment.

## Responsive and platform behavior

- Responsive card grid (`Max + 1` columns at `&gt;= 540px`, 2 columns below 540px): 78px cards with 14px site mark/monogram, domain, citation chip, 2-line title, 4px entrance rise, 160ms hover wash, and 2px accent highlight outline; pulsing 1.6s reserved skeleton slots while searching; and overlapping ringed favicon stack tile (`"+4 more"`) with rolling count.
- Interactive hover/focus preview (SourceCardsPreviewEngine): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, `Escape` dismiss, and automatic left/right edge alignment.
- Place SourceCards directly beneath a grounded AI answer (or pass the answer into Content with inline SourceCitation pills) so readers can verify claims via linked highlights, hover/focus passage previews, and overlapping overflow stacks.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Grounded AI answer with inline SourceCitation pills

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: hover or click inline [n] citations to highlight their card (auto-expanding the overlapping +3 more favicon stack for citations [4]–[6]), hover/focus any card for the floating excerpt preview, and toggle Show all / Show less.

````csharp
new SourceCards
{
    Sources = sources,
    Duration = TimeSpan.FromMilliseconds(2100),
    Content = new Div
    {
        Class = "flex flex-wrap items-baseline gap-y-0.5 text-sm leading-[22px]",
        Children =
        [
            new Text("Read the raw body before parsing "),
            new SourceCitation { Number = 1 },
            new SourceCitation { Number = 2 },
            new Text(" and compare HMAC digests in constant time "),
            new SourceCitation { Number = 3 },
            new SourceCitation { Number = 6 },
            new Text("."),
        ],
    },
};
````

### Live SourceCardsSimulation replay (Live / Error / Empty)

Watches sources stream into reserved pulsing skeleton slots under 'Searching 3 of 6', finishes with rolling count & duration, streams the cited answer word-by-word with interactive SourceCitation chips, tours two citations (opening the stack), and loops until you interact.

````csharp
new SourceCards
{
    Simulation = SourceCardsSimulation.CreateDefault(SourceCardsScenario.Live),
};
````

### Searching, Error with partial results, Empty & Narrow (< 540px)

All official lifecycle states: shimmering 'Searching' with synchronized 1.6s pulsing reserved slots, Error keeping arrived sources with Retry, Empty ('No sources found') with Search again, and automatic 2-column responsive layout below 540px.

````csharp
new SourceCards
{
    Sources = partialSources,
    Status = SourceCardsStatus.Searching,
    Total = 6,
    Query = "webhook signature verification",
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/SourceCards.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
