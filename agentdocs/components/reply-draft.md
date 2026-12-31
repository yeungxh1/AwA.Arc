# Reply draft

> Suggested AI email/chat reply draft with quick insert.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ReplyDraft`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/reply-draft
- Canonical markdown: https://awaui.com/arc/components/reply-draft.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need suggested AI email/chat reply draft with quick insert.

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
new ReplyDraft
{
    Simulation = ReplyDraftSimulation.CreateRenewal(),
    Length = ReplyDraftLength.Short,
    ShowCopyButton = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Tours Concise -> Formal -> Short -> 2nd quick reply -> Insert -> reset on a loop; stops on first pointer or key interaction. Null turns it on only while a Simulation plays. |
| `AutoStart` | `bool` | `true` | `set` | `configuration` | Starts the first draft automatically on mount when using Simulation or Generator. |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional container width override for deterministic responsive testing. |
| `IsSimulated` | `bool?` | `null` | `set` | `configuration` | Adds "Simulated, nothing was sent" to announcements and errors. |
| `Labels` | `ReplyDraftLabels` | `Default` | `set` | `configuration` | Full localization table for every visible string, shortcut hint, and polite announcement. |
| `Length` | `ReplyDraftLength` | `Medium` | `set` | `configuration` | Length target (Short, Medium, Long). Changing it rewrites a finished draft with a dimmed crossfade. |
| `Message` | `ReplyDraftMessage?` | `Default / Simulation` | `set` | `configuration` | Incoming email with sender, subject, multi-paragraph body, email address, recipient, and timestamp. |
| `Model` | `ReplyDraftModel?` | `null` | `set` | `configuration` | Model credit (name, optional mark glyph and color). |
| `ModelName` | `string` | `"Arc Writer"` | `set` | `configuration` | Model name credited on the reply (backward-compatible string shortcut for Model). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `SelectedSuggestionId` | `string?` | `First suggestion` | `set` | `configuration` | Currently active quick-reply suggestion id. |
| `ShowCopyButton` | `bool` | `true` | `set` | `configuration` | Whether the Copy button is shown alongside Regenerate and Insert (default true for backward compatibility). |
| `Simulation` | `ReplyDraftSimulation?` | `null` | `set` | `configuration` | Self-contained email, suggestions, model credit, and pre-written replies for offline previews. |
| `SourceMark` | `SvgDocument?` | `null` | `set` | `configuration` | Optional custom mail/source mark glyph shown before the subject. |
| `Tone` | `ReplyDraftTone` | `Friendly` | `set` | `configuration` | Voice tone (Friendly, Concise, Formal). Changing it rewrites a finished draft with a dimmed crossfade. |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `3 default chips` | `set` | `data` | Quick-reply intent chips shown above the draft box; selecting one streams a fresh draft. |
| `DraftBuilder` | `Func<string, ReplyDraftTone, ReplyDraftLength, string>?` | `null` | `set` | `callback` | Synchronous draft composer fallback for custom deterministic replies. |
| `Generator` | `ReplyDraftGenerator?` | `null` | `set` | `callback` | Async streaming generator returning IAsyncEnumerable<string> deltas (honors CancellationToken). |
| `InsertHandler` | `ReplyDraftInsertHandler?` | `null` | `set` | `callback` | Async insert handler showing Inserting status while running. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked when Copy is clicked with the current draft string (backward compatible). |
| `OnDraftCompleted` | `Action<ReplyDraftEventArgs>?` | `null` | `set` | `callback` | Invoked each time a draft or rewrite finishes. |
| `OnInsert` | `Action<string>?` | `null` | `set` | `callback` | Invoked when Insert is clicked with the current draft string (backward compatible). |
| `OnInsertRequested` | `Action<ReplyDraftEventArgs>?` | `null` | `set` | `callback` | Invoked when Insert is triggered (click or Cmd/Ctrl+Enter) before InsertHandler runs. |
| `OnLengthChanged` | `Action<ReplyDraftLength>?` | `null` | `set` | `callback` | Invoked when the reader picks a new length. |
| `OnReady` | `Action<ReplyDraft>?` | `null` | `set` | `callback` | Invoked once mounted (useful for tests &amp; imperative controllers). |
| `OnSuggestionSelected` | `Action<ReplyDraftSuggestion>?` | `null` | `set` | `callback` | Invoked when the reader selects a quick-reply chip. |
| `OnToneChanged` | `Action<ReplyDraftTone>?` | `null` | `set` | `callback` | Invoked when the reader picks a new tone. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Draft` | `string` | `not extracted` | `get` | `read-only` | Read-only draft state exposed by the component. |
| `IsRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is running state exposed by the component. |
| `Status` | `ReplyDraftStatus` | `not extracted` | `get` | `read-only` | Read-only status state exposed by the component. |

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

### `ReplyDraftEventArgs` (class)

Arguments of OnDraftCompleted and OnInsertRequested: the text and how it was written.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Draft` | `string` | `` | The reply text, including the reader's edits. |
| `Tone` | `ReplyDraftTone` | `` | The tone to write in. |
| `Length` | `ReplyDraftLength` | `` | The length to aim for. |
| `Suggestion` | `ReplyDraftSuggestion?` | `` | The quick reply steering the draft, or null when there are none. |
| `Mode` | `ReplyDraftMode` | `` | A fresh draft, or a rewrite of Previous. |
| `Handled` | `bool` | `` | Mark handled inside OnInsertRequested so the card does not announce it as simulated. |

### `ReplyDraftLabels` (class)

Every word ReplyDraft shows or says, in English by default (1:1 port of `TKCode.Arc.ReplyDraftLabels`). Replace the whole object to localize or reword; the words that carry a name are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Article` | `Func<string, string>` | `` | The card's accessible name, from the sender ("Email from" and the name, or "Email" without one). |
| `ToMe` | `string` | `` | The recipient line when the message has no To. |
| `ReceivedAt` | `Func<DateTimeOffset, string>` | `` | The time the email arrived, as shown in its header. |
| `ReplySection` | `string` | `` | The reply area's accessible name. |
| `ReplyWith` | `Func<string, string>` | `` | The reply area's heading, from the model's name ("Reply with" and the name, or "Reply" without one). |
| `QuickReplies` | `string` | `` | The quick replies row's accessible name. |
| `DraftText` | `string` | `` | The draft text's accessible name. |
| `Tone` | `string` | `` | The tone group's label. |
| `Length` | `string` | `` | The length group's label. |
| `Friendly` | `string` | `` | The tone option names. |
| `Concise` | `string` | `` | Text data supplied by the consuming application. |
| `Formal` | `string` | `` | Text data supplied by the consuming application. |
| `Short` | `string` | `` | The length option names. |
| `Medium` | `string` | `` | Text data supplied by the consuming application. |
| `Long` | `string` | `` | Text data supplied by the consuming application. |
| `EmptyPrompt` | `Func<string, string>` | `` | The empty state's line, from the model's name, when the card does not start by itself or has nothing to draft from. |
| `DraftReply` | `string` | `` | The empty state's button. |
| `Reading` | `Func<string, string>` | `` | The line in the draft box while the model reads, from the sender's first name ("Reading Maya's email"). |
| `Drafting` | `string` | `` | The status while a fresh draft is written. |
| `Rewriting` | `string` | `` | The status while a tone or length rewrite runs. |
| `Ready` | `string` | `` | The status once the draft is finished and editable. |
| `NoDraft` | `string` | `` | The status before the first draft. |
| `Inserting` | `string` | `` | The status while the insert handler runs. |
| `Inserted` | `string` | `` | The status once the draft is inserted. |
| `Failed` | `string` | `` | The status after a failed draft. |
| `InsertFailed` | `string` | `` | The status after a failed insert. |
| `FailedMessage` | `string` | `` | The message of a failure that brought none of its own. |
| `TryAgain` | `string` | `` | The retry button of a failed draft. |
| `Regenerate` | `string` | `` | The Regenerate button. |
| `Copy` | `string` | `` | The Copy button. |
| `Copied` | `string` | `` | The Copy button while showing copied feedback. |
| `Insert` | `string` | `` | The Insert button. |
| `InsertShortcut` | `string?` | `` | The keyboard hint beside the buttons; null works it out from the platform (⌘ Enter or Ctrl Enter). |
| `Simulated` | `string` | `` | The words added when the card runs its built-in simulation. |
| `DraftingAnnouncement` | `Func<string, string>` | `` | Said when a fresh draft starts, from the model's name. |
| `RewritingAnnouncement` | `Func<string, string, string>` | `` | Said when a rewrite starts, from the tone and length names ("Rewriting: Formal, Short"). |
| `ReadyAnnouncement` | `string` | `` | Said when a draft or rewrite is finished. |
| `InsertedAnnouncement` | `string` | `` | Said when the draft is inserted. |

### `ReplyDraftLength` (enum)

How long a ReplyDraft reply is.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Short` | `` | `0` | One or two sentences. |
| `Medium` | `` | `1` | A short paragraph (the default). |
| `Long` | `` | `2` | A fuller reply with the details spelled out. |

### `ReplyDraftMessage` (record)

Incoming message that ReplyDraft composes a reply to: sender, subject, body (blank lines split paragraphs), optional email address, recipient line, and arrival timestamp or label.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FromName` | `string` | `` | Text data supplied by the consuming application. |
| `Subject` | `string` | `` | Text data supplied by the consuming application. |
| `Body` | `string` | `` | Text data supplied by the consuming application. |
| `FromEmail` | `string?` | `` | Text data supplied by the consuming application. |
| `ReceivedLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `To` | `string?` | `` | Who the message was sent to ("me", "Design team"); null shows ToMe. |
| `ReceivedAt` | `DateTimeOffset?` | `` | When the message arrived; takes precedence when ReceivedLabel is null. |
| `Paragraphs` | `IReadOnlyList<string>` | `` | The body's paragraphs: split on blank lines, trimmed, empty ones dropped. |

### `ReplyDraftMode` (enum)

What a ReplyDraftRequest asks the generator for.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Draft` | `` | `0` | The reply text, including the reader's edits. |
| `Rewrite` | `` | `1` | Restyle Previous (the current text, with the reader's edits) for a new tone or length. The card collects the whole text and swaps it in with one crossfade. |

### `ReplyDraftModel` (record)

Model credit shown in the ReplyDraft reply header.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `ReplyDraftSimulation` (class)

An email a ReplyDraft plays without a generator, from data you give it (1:1 port of `TKCode.Arc.ReplyDraftSimulation`): the received message, quick replies, model credited, and replies per quick reply, tone, and length. Nothing is sent.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FailNextRequest` | `bool` | `` | Simulate a timeout on the next generation. The prior draft remains editable. |
| `OnFailure` | `Action?` | `` | Raised when the simulated timeout occurs. |
| `Message` | `ReplyDraftMessage?` | `` | The received email. |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `` | The quick replies shown as chips; null or empty hides the row. |
| `Model` | `ReplyDraftModel?` | `` | The model credited on the reply when the card has no Model. |
| `Replies` | `IReadOnlyList<ReplyDraftVersion>?` | `` | The replies, one per quick reply, tone and length. A request takes the reply for its quick reply, tone and length; else one for its tone and length with no quick reply; else the first for its tone and length. |

### `ReplyDraftStatus` (enum)

Where a ReplyDraft is in its lifecycle. Streaming is an alias for Drafting for 100% backward compatibility.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | No draft yet: waiting to start, or showing Draft reply. |
| `Drafting` | `` | `1` | A fresh draft is being written and streams into the draft box. |
| `Streaming` | `` | `1` | Legacy alias for Drafting. |
| `Rewriting` | `` | `2` | A tone or length rewrite runs; the old draft is dimmed until the new one crossfades in. |
| `Ready` | `` | `3` | The draft is finished and editable. |
| `Inserting` | `` | `4` | The insert handler runs; Insert shows a spinner. |
| `Inserted` | `` | `5` | The draft was inserted (or, without a handler, the insert was simulated). |
| `Failed` | `` | `6` | The generator failed; the draft box offers Try again. |

### `ReplyDraftSuggestion` (record)

Quick-reply intent chip for ReplyDraft.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |

### `ReplyDraftTone` (enum)

The voice tone of a ReplyDraft reply.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Friendly` | `` | `0` | Warm and personal (the default). |
| `Concise` | `` | `1` | Straight to the point, no pleasantries. |
| `Formal` | `` | `2` | Polite and businesslike. |

### `ReplyDraftVersion` (record)

One reply of a ReplyDraftSimulation: the quick reply, tone and length it answers, and its text.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SuggestionId` | `string?` | `` | Text data supplied by the consuming application. |
| `Tone` | `ReplyDraftTone` | `` | Structured data supplied by the consuming application. |
| `Length` | `ReplyDraftLength` | `` | Structured data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

AI email/message reply drafter (1:1 port of official `TKCode.Arc.ReplyDraft`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Incoming email context header with source mail mark, subject, arrival timestamp, sender avatar/initials, name, address, recipient line, and multi-paragraph body indented under the avatar (drops below 480 px). AI reply section with model mark, heading, right-aligned retained status line (glyph + crossfading word with calm shimmer while Drafting/Rewriting/Inserting), and quick-reply intent chips. Retained streaming draft surface with shimmering "Reading Maya's email" line, 3–8 word chunks fading in over 140 ms via `ParagraphBuilder.BuildOrUpdateInPlace`, dimmed rewrite crossfade (100 ms out / 160 ms in + 2 px rise), critically damped 0.26 s settle-spring height box, empty prompt, error alert with Try again, and editable plain-text editor. Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (&lt; 460 px). Footer with platform shortcut hint (`⌘ Enter` / `Ctrl Enter`), Regenerate, Copy → Check spring-morph button, and Insert button (with async InsertHandler support and Cmd/Ctrl+Enter shortcut).

## Accessibility and interaction

- Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (&lt; 460 px).

## Motion

- Retained streaming draft surface with shimmering "Reading Maya's email" line, 3–8 word chunks fading in over 140 ms via `ParagraphBuilder.BuildOrUpdateInPlace`, dimmed rewrite crossfade (100 ms out / 160 ms in + 2 px rise), critically damped 0.26 s settle-spring height box, empty prompt, error alert with Try again, and editable plain-text editor.
- Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (&lt; 460 px).
- Footer with platform shortcut hint (`⌘ Enter` / `Ctrl Enter`), Regenerate, Copy → Check spring-morph button, and Insert button (with async InsertHandler support and Cmd/Ctrl+Enter shortcut).

## Responsive and platform behavior

- Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (&lt; 460 px).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Choose a day or include a specialist, then adjust the tone and length. An unsuccessful rewrite keeps your previous draft available.

````csharp
new ReplyDraft
{
    Simulation = ReplyDraftSimulation.CreateRenewal(),
    Length = ReplyDraftLength.Short,
    ShowCopyButton = false,
};
````

### Scripted AutoPlay Tour

Streams the initial reply and then tours Concise, Formal, Short, a second quick reply, Insert, and a fresh reset on a loop. Any pointer or keyboard interaction stops the tour immediately.

````csharp
new ReplyDraft
{
    Simulation = ReplyDraftSimulation.CreateDefault(),
    AutoPlay = true,
};
````

### Manual Start (AutoStart = false)

Starts in Idle with an empty prompt and a Draft reply button so the user explicitly opts in before invoking the model.

````csharp
new ReplyDraft
{
    Simulation = ReplyDraftSimulation.CreateDefault(),
    AutoStart = false,
    AutoPlay = false,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/ReplyDraft.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
