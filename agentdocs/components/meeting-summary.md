# Meeting summary

> Structured AI meeting recap with decisions and action items.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.MeetingSummary`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/meeting-summary
- Canonical markdown: https://awaui.com/arc/components/meeting-summary.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need structured AI meeting recap with decisions and action items.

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
new MeetingSummary
{
    Simulation = MeetingSummarySimulation.CreateAnnualReview(),
    AutoPlay = true,
    ModelName = "Claude Sonnet 5.5",
    Compact = true,
    PreserveCheckedItems = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | `set` | `configuration` | Automatically plays the summarizing pass and word-chunk stream when mounted. |
| `Compact` | `bool` | `false` | `set` | `configuration` | Use a compact meeting header, inline task metadata and unboxed task rows. |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | Error message when status is Error. |
| `Labels` | `MeetingSummaryLabels` | `MeetingSummaryLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Meeting` | `MeetingSummaryData?` | `null` | `set` | `configuration` | Structured meeting notes; defaults to sample notes unless Simulation is explicitly set to null. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | `set` | `configuration` | Model name credited in the footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (defaults to current Current motion level). |
| `PreserveCheckedItems` | `bool` | `false` | `set` | `configuration` | Keep the checked state of matching action items across regeneration. |
| `SendTargetName` | `string` | `"Linear"` | `set` | `configuration` | Issue tracker target label shown on the primary Send button when SendTargets is null. |
| `Simulation` | `MeetingSummarySimulation?` | `null` | `set` | `configuration` | Simulation played when Meeting and Summarizer are null. Explicitly set to null to show the Empty (no-transcript) state. |
| `Status` | `MeetingSummaryStatus?` | `null` | `set` | `configuration` | Explicit status override (Summarizing / Ready / Error). Leave null for self-driven AutoPlay & Regenerate. |
| `StreamIn` | `bool` | `true` | `set` | `configuration` | Streams notes 3–8 words per 34 ms tick with 140 ms per-chunk fade-in when moving from Summarizing to Ready. |
| `TranscriptWords` | `int` | `0` | `set` | `configuration` | Optional transcript word count override; falls back to TranscriptWords. |
| `SendTargets` | `IReadOnlyList<MeetingSummarySendTarget>?` | `[Issues, Docs]` | `set` | `data` | Tracker/docs destinations for action items (Idle → Sending spinner → Sent chip / Failed Retry). |
| `OnActionItemChanged` | `Action<MeetingActionItem, bool>?` | `null` | `set` | `callback` | Invoked when an action item is checked or unchecked. |
| `OnActionItemSent` | `Action<MeetingActionItem, MeetingSummarySendTarget, MeetingSummarySendResult, bool>?` | `null` | `set` | `callback` | Invoked when an action item send completes (full TKCode.Arc signature). |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked with formatted plain-text notes when Copy is clicked. |
| `OnQuoteOpened` | `Action<MeetingSummaryPoint, MeetingSummaryQuote>?` | `null` | `set` | `callback` | Invoked when a transcript quote is opened. |
| `OnReady` | `Action<MeetingSummary>?` | `null` | `set` | `callback` | Invoked once the component is mounted. |
| `OnRegenerate` | `Action?` | `null` | `set` | `callback` | Invoked when Regenerate or Try again is clicked. |
| `OnSendActionItem` | `Action<MeetingActionItem, string>?` | `null` | `set` | `callback` | Invoked when an action item is exported with its resulting reference key. |
| `SendHandler` | `Func<MeetingActionItem, MeetingSummarySendTarget, CancellationToken, Task<MeetingSummarySendResult>>?` | `null` | `set` | `callback` | Custom async send handler; simulated on UIClock when null. |
| `Summarizer` | `Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>?` | `null` | `set` | `callback` | Async streaming delegate yielding progressive summary snapshots. |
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

### `MeetingActionItem` (record)

Action item extracted from the call with owner, due date, and completion flag.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier ("issues", "docs", "linear"). |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `OwnerId` | `string?` | `` | Text data supplied by the consuming application. |
| `Due` | `string?` | `` | Text data supplied by the consuming application. |
| `IsDone` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Quote` | `MeetingSummaryQuote?` | `` | Structured data supplied by the consuming application. |
| `DueDate` | `DateOnly?` | `` | Optional structured due date for locale-aware formatting via MeetingSummaryLabels. |

### `MeetingAttendee` (record)

Meeting participant displayed as an avatar chip / stack member.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier ("issues", "docs", "linear"). |
| `Name` | `string` | `` | Display name ("Issues", "Docs", "Linear"). |
| `Role` | `string?` | `` | Text data supplied by the consuming application. |
| `AvatarIndex` | `int?` | `` | Optional colour index for a local gradient avatar in samples. |
| `AvatarUrl` | `string?` | `` | Optional avatar image URL; initials are drawn when null. |

### `MeetingSummaryData` (record)

Structured summary payload for one meeting.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `DateLabel` | `string` | `` | Text data supplied by the consuming application. |
| `DurationLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Attendees` | `IReadOnlyList<MeetingAttendee>` | `` | Collection data supplied by the consuming application. |
| `Summary` | `IReadOnlyList<MeetingSummaryPoint>` | `` | Collection data supplied by the consuming application. |
| `Decisions` | `IReadOnlyList<MeetingSummaryPoint>` | `` | Collection data supplied by the consuming application. |
| `ActionItems` | `IReadOnlyList<MeetingActionItem>` | `` | Collection data supplied by the consuming application. |
| `Platform` | `string` | `` | The meeting platform name ("Video call", "Google Meet", "Zoom"). Empty hides it. |
| `PlatformMark` | `SvgDocument?` | `` | Custom 24×24 stroked platform mark; null draws the default Lucide video glyph. |
| `StartsAt` | `DateTime?` | `` | Optional structured local start time; falls back to DateLabel when null. |
| `DurationMinutes` | `int` | `` | Optional structured call length in minutes; falls back to DurationLabel when 0. |
| `TranscriptWords` | `int` | `` | Transcript word count shown in the footer ("4,812 words"); 0 hides it. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `MeetingSummaryLabels` (class)

Every word MeetingSummary shows or announces, in English by default. Replace the whole object to localize or customize wording.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Summary` | `string` | `` | The Summary section heading. |
| `Decisions` | `string` | `` | The Decisions section heading. |
| `ActionItems` | `string` | `` | The Action items section heading. |
| `Summarizing` | `string` | `` | The shimmering label of the summarizing pass. |
| `ErrorTitle` | `string` | `` | The error state title. |
| `ErrorFallback` | `string` | `` | The error state fallback message when ErrorText is null. |
| `TryAgain` | `string` | `` | The error state retry button label. |
| `EmptyTitle` | `string` | `` | The empty / no-transcript state title. |
| `EmptyText` | `string` | `` | The empty / no-transcript state description. |
| `Regenerate` | `string` | `` | The regenerate button label / tooltip. |
| `Copy` | `string` | `` | The copy button label / tooltip. |
| `Copied` | `string` | `` | The copied confirmation label. |
| `SummarizedBy` | `Func<string, string>` | `` | The footer credit with the model name ("Summarized by Claude Sonnet 4"). |
| `Words` | `Func<int, string>` | `` | The transcript word count in the footer ("4,812 words"). |
| `Duration` | `Func<int, string>` | `` | The call duration in the header ("34 min", "1 h 05 min"). |
| `StartsAt` | `Func<DateTime, string>` | `` | The start time in the header ("Tue, Oct 28 · 2:00 PM"). |
| `Due` | `Func<DateOnly, string>` | `` | A structured due date under an action item ("Due Oct 31"). |
| `Attendees` | `string` | `` | Accessible name of the attendee stack. |
| `ShowQuote` | `Func<string, string>` | `` | A timestamp button's accessible name ("Show quote at 12:04"). |
| `UnknownSpeaker` | `string` | `` | The quote card's speaker line when the speaker is unknown. |
| `Check` | `Func<string, string>` | `` | A checkbox's accessible name. |
| `SendTo` | `Func<string, string, string>` | `` | A send button's accessible name. |
| `SendToShort` | `Func<string, string>` | `` | A send button's short tooltip. |
| `Sent` | `string` | `` | The sent chip label when the send returned no reference. |
| `Retry` | `string` | `` | The label of a failed send button. |
| `AnnounceSummarizing` | `string` | `` | Announced when summarizing starts. |
| `AnnounceReady` | `Func<int, int, int, string>` | `` | Announced when notes are ready. |
| `AnnounceEmpty` | `string` | `` | Announced when notes are empty. |
| `AnnounceError` | `string` | `` | Announced when summarizing failed. |
| `AnnounceChecked` | `Func<string, bool, string>` | `` | Announced when an item is checked or unchecked. |
| `AnnounceSent` | `Func<string, string, string>` | `` | Announced when an item was sent. |
| `AnnounceSimulated` | `string` | `` | Appended to the sent announcement when the send was simulated. |
| `AnnounceFailed` | `Func<string, string>` | `` | Announced when a send failed. |
| `AnnounceCopied` | `string` | `` | Announced when notes were copied. |

### `MeetingSummaryPoint` (record)

One bullet in the summary or decisions list.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier ("issues", "docs", "linear"). |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Quote` | `MeetingSummaryQuote?` | `` | Structured data supplied by the consuming application. |

### `MeetingSummaryQuote` (record)

Transcript quote backing a summary point, decision, or action item.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SpeakerId` | `string` | `` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `At` | `TimeSpan?` | `` | Optional structured recording offset; formatted via Timestamp when set. |
| `EffectiveTimestamp` | `string` | `` | Text data supplied by the consuming application. |

### `MeetingSummarySendResult` (record)

Result returned by sending an action item to a target.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reference` | `string?` | `` | Text data supplied by the consuming application. |
| `Url` | `Uri?` | `` | Structured data supplied by the consuming application. |

### `MeetingSummarySendTarget` (class)

Destination where an action item can be sent (an issue tracker or a docs app). Defaults are Issues and Docs.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier ("issues", "docs", "linear"). |
| `Name` | `string` | `` | Display name ("Issues", "Docs", "Linear"). |
| `Mark` | `SvgDocument?` | `` | Optional 24×24 stroked mark; null draws Send. |

### `MeetingSummarySimulation` (class)

Scripted call simulation played when Meeting and Summarizer are null. Plays the summarizing pass, streams the notes in, and (unless the user interacts first) checks off the second action item and sends the first one.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DemonstrateTasks` | `bool` | `` | Whether auto-play should demonstrate checking and sending after the notes finish. |
| `SummarizingDuration` | `TimeSpan` | `` | Delay before the simulated notes begin to stream. |
| `Meeting` | `MeetingSummaryData?` | `` | The notes of the simulated call. |
| `ModelName` | `string?` | `` | The model name credited in the footer when ModelName is not overridden. |
| `ReferenceFormats` | `IReadOnlyDictionary<string, string>?` | `` | Reference format string per Id (e.g. `"ARC-{0}"` or `"ISS-{0}"`). A target without one shows "Sent". |
| `FirstReferenceNumber` | `int` | `` | Number of the first simulated send (default 411). |

### `MeetingSummaryStatus` (enum)

Processing status of MeetingSummary.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Summarizing` | `` | `0` | The transcript is being summarized: a shimmering label and skeleton bars in place of the notes. |
| `Ready` | `` | `1` | The notes are ready (with empty lists the card shows its no-transcript state). |
| `Error` | `` | `2` | Summarizing failed: an error title, the message in ErrorText and Try again. |

## Implementation notes

1:1 fidelity rebuild of official `TKCode.Arc.MeetingSummary` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Structured header with 36 px platform mark tile, title, platform/date/duration metadata, and attendee avatar stack. Summarizing pass with retained shimmering label + 3 breathing skeleton bars, followed by word-chunk streaming (MeetingSummaryStream, 3–8 words / 34 ms tick, 140 ms per-chunk fade-in). Summary, Decisions, and interactive Action items with 16 px stroke-drawn checkboxes (160 ms fill, 200 ms check draw-in, 240 ms left-to-right 1 px strikethrough sweep, 200 ms muted color ease, 120 ms reverse), rolling tabular completion counter, multi-target Send buttons (Idle → Sending spinner → Sent chip / Failed Retry), and clickable timestamped transcript quotes. Footer crediting the model &amp; transcript word count with Copy → Check morph button and Regenerate control, plus Error (+ Try again) and Empty (no-transcript) states, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Summarizing pass with retained shimmering label + 3 breathing skeleton bars, followed by word-chunk streaming (MeetingSummaryStream, 3–8 words / 34 ms tick, 140 ms per-chunk fade-in).
- Footer crediting the model &amp; transcript word count with Copy → Check morph button and Regenerate control, plus Error (+ Try again) and Empty (no-transcript) states, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- 1:1 fidelity rebuild of official `TKCode.Arc.MeetingSummary` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Structured header with 36 px platform mark tile, title, platform/date/duration metadata, and attendee avatar stack.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Open a timestamp to inspect a quote, check off a task or simulate sending it to Linear and Notion. Regenerating preserves your completed work.

````csharp
new MeetingSummary
{
    Simulation = MeetingSummarySimulation.CreateAnnualReview(),
    AutoPlay = true,
    ModelName = "Claude Sonnet 5.5",
    Compact = true,
    PreserveCheckedItems = true,
};
````

### Streaming Pass & Replay

Plays the 1 s shimmering summarizing pass, streams every note in 3–8 word chunks with 140 ms opacity fade-ins, and lets you replay on demand.

````csharp
new MeetingSummary
{
    AutoPlay = true,
    StreamIn = true,
};
````

### Summarizing, Error & Empty States

Explicit status views for active synthesis, recoverable failure with Try again, and recordings too short to summarize.

````csharp
new Div
{
    Class = "flex w-full min-w-0 flex-col gap-4",
    Children =
    [
        new MeetingSummary { Status = MeetingSummaryStatus.Summarizing },
        new MeetingSummary { Status = MeetingSummaryStatus.Error, ErrorText = "Transcript service timed out." },
        new MeetingSummary { Simulation = null },
    ],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/MeetingSummary.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
