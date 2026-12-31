# Dictation button

> Voice-to-text microphone dictation trigger with waveform.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.DictationButton`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Multimodal`
- Gallery: https://awaui.com/arc/ai/dictation-button
- Canonical markdown: https://awaui.com/arc/components/dictation-button.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need voice-to-text microphone dictation trigger with waveform.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new DictationButton
{
    Model = new DictationModel("Claude Sonnet 5.5"),
    Placeholder = "Message Claude",
    Simulation = SimulatedDictationRecognizer.CreateComposer(),
    MinRows = 2,
    AutoPlay = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentPreset` | `ArcAccentPreset?` | `null` | `set` | `configuration` | Optional local accent for the retained waveform and buttons. |
| `AutoPlay` | `bool` | `false` | `set` | `configuration` | Automatically starts a scripted dictation demo pass on mount (loops until first user interaction when LoopAutoPlay is true). |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional explicit card width override (px) for deterministic responsive breakpoint verification. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables the field, mic, and send controls. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes all animations and simulation timers cleanly with zero active timers. |
| `Labels` | `DictationButtonLabels` | `Default` | `set` | `configuration` | Full localization table for tooltips, key hints, time formatter, error/short-error copy, and live-region announcements. |
| `LoopAutoPlay` | `bool` | `true` | `set` | `configuration` | When AutoPlay is true, loops listen → insert → send until pointer, key, or focus touches the card (default true). |
| `MaxDuration` | `double` | `120` | `set` | `configuration` | Alias for MaxDurationSeconds matching official `TKCode.Arc.DictationButton.MaxDuration`. |
| `MaxDurationSeconds` | `double` | `120` | `set` | `configuration` | Maximum recording duration in seconds before auto-finalizing (0 or less disables the limit). |
| `MinRows` | `int` | `1` | `set` | `configuration` | Minimum visible lines of editable or live speech, from one to six. |
| `Model` | `DictationModel?` | `null` | `set` | `configuration` | Rich model label (name + optional 24×24 SVG mark) at the start of the toolbar; overrides ModelName. |
| `ModelName` | `string?` | `"Whisper v3"` | `set` | `configuration` | Recognizer/assistant model name shown in the toolbar when Model is not explicitly set. Set both Model and ModelName to null/empty to hide the toolbar model label. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `Placeholder` | `string?` | `"Speak or type a message..."` | `set` | `configuration` | Placeholder shown when empty (set null to show none). |
| `Recognizer` | `IDictationRecognizer?` | `null` | `set` | `configuration` | Custom speech adapter supplying audio levels and cumulative transcripts. |
| `Simulation` | `SimulatedDictationRecognizer?` | `Built-in default` | `set` | `configuration` | Scripted offline speech simulation with interim guesses, self-corrections, and syllable levels. Set null explicitly to mark mic unavailable. |
| `Text` | `string?` | `null` | `set` | `configuration` | Initial or controlled text in the composer field. |
| `Phrases` | `IReadOnlyList<DictationPhrase>?` | `null` | `set` | `data` | Optional scripted phrases used by the built-in simulated recognizer. |
| `OnCancelled` | `Action?` | `null` | `set` | `callback` | Invoked when an active dictation is cancelled. |
| `OnCommitted` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a dictation pass commits finalized text. |
| `OnDictationCommitted` | `Action<DictationCommittedEventArgs>?` | `null` | `set` | `callback` | Invoked with rich DictationCommittedEventArgs when a dictation pass commits finalized text. |
| `OnDictationStatusChanged` | `Action<DictationStatusChangedEventArgs>?` | `null` | `set` | `callback` | Invoked with rich DictationStatusChangedEventArgs (including error code) on status transitions. |
| `OnLiveTranscriptChanged` | `Action<DictationTranscriptEventArgs>?` | `null` | `set` | `callback` | Invoked when live dictation interim/final transcript words update. |
| `OnReady` | `Action<DictationButton>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnSend` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user sends the composed message. |
| `OnSendRequested` | `Action<DictationSendEventArgs>?` | `null` | `set` | `callback` | Rich send handler supporting async Completion tasks with spinner state. |
| `OnSpeechEnded` | `Action?` | `null` | `set` | `callback` | Invoked when the recognizer detects end of speech. |
| `OnStatusChanged` | `Action<DictationStatus>?` | `null` | `set` | `callback` | Invoked when dictation status transitions. |
| `OnTranscriptChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked whenever the composer text value changes (typing, commit, or clear after send). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AutoPlays` | `bool` | `not extracted` | `get` | `read-only` | Read-only auto plays state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `Controller` | `DictationController` | `not extracted` | `get` | `read-only` | Read-only controller state exposed by the component. |
| `CurrentText` | `string` | `not extracted` | `get` | `read-only` | Read-only current text state exposed by the component. |
| `Elapsed` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only elapsed state exposed by the component. |
| `Error` | `DictationErrorCode?` | `not extracted` | `get` | `read-only` | Read-only error state exposed by the component. |
| `IsAutoPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is auto playing state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `IsSending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is sending state exposed by the component. |
| `LabelKind` | `string` | `not extracted` | `get` | `read-only` | Read-only label kind state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `Level` | `double` | `not extracted` | `get` | `read-only` | Read-only level state exposed by the component. |
| `Status` | `DictationStatus` | `not extracted` | `get` | `read-only` | Read-only status state exposed by the component. |
| `TimerText` | `string` | `not extracted` | `get` | `read-only` | Read-only timer text state exposed by the component. |
| `Transcript` | `DictationTranscript` | `not extracted` | `get` | `read-only` | Read-only transcript state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `DictationControl`

Full type: `AwA.Arc.Special.Ai.DictationControl`

Standalone morphing dictation mic and recording pill control ported 1:1 from official `TKCode.Arc.DictationControl`, rendered on a retained DrawingSurface driven by UIClock with zero per-frame DOM rebuilds. At rest, renders a 36 px ghost mic button. Starting springs it leftward into a 216 px recording pill containing Cancel (28 px), a live traveling audio waveform, a tabular elapsed timer, and Insert (28 px accent, anchored where the mic was). Processing crossfades Insert into a spinning transcribing arc; Denied/Error morphs into Try again.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction when true. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes all animations and simulation ticks with zero active timers. |
| `Labels` | `DictationButtonLabels` | `DictationButtonLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MaxDuration` | `double` | `120` | `set` | `configuration` | Seconds before listening stops and inserts automatically; 0 or less disables the limit. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `Recognizer` | `IDictationRecognizer?` | `null` | `set` | `configuration` | The speech source. Null falls back to Simulation; with neither, starting fails as unavailable. |
| `Simulation` | `SimulatedDictationRecognizer?` | `null` | `set` | `configuration` | Optional simulated speech source used while Recognizer is null. |
| `OnCancelled` | `Action?` | `null` | `set` | `callback` | Invoked when dictation is cancelled. |
| `OnCommitted` | `Action<DictationCommittedEventArgs>?` | `null` | `set` | `callback` | Invoked with finalized text when dictation commits. |
| `OnReady` | `Action<DictationControl>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnSpeechEnded` | `Action?` | `null` | `set` | `callback` | Invoked when the recognizer detects the end of an utterance. |
| `OnStatusChanged` | `Action<DictationStatusChangedEventArgs>?` | `null` | `set` | `callback` | Invoked on every status change (including denied/error codes). |
| `OnTranscriptChanged` | `Action<DictationTranscriptEventArgs>?` | `null` | `set` | `callback` | Invoked whenever the live transcript changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `Controller` | `DictationController` | `not extracted` | `get` | `read-only` | Read-only controller state exposed by the component. |
| `Elapsed` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only elapsed state exposed by the component. |
| `Error` | `DictationErrorCode?` | `not extracted` | `get` | `read-only` | Read-only error state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `Level` | `double` | `not extracted` | `get` | `read-only` | Read-only level state exposed by the component. |
| `Status` | `DictationStatus` | `not extracted` | `get` | `read-only` | Read-only status state exposed by the component. |
| `TimerText` | `string` | `not extracted` | `get` | `read-only` | Read-only timer text state exposed by the component. |
| `Transcript` | `DictationTranscript` | `not extracted` | `get` | `read-only` | Read-only transcript state exposed by the component. |

#### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

#### `DictationButtonLabels` (class)

Every word DictationButton and DictationControl show or announce, in English by default. Replace the whole object to localize or reword; counts, times, and errors are format functions. Matches official `TKCode.Arc.DictationButtonLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dictate` | `string` | `` | Accessible name and tooltip of the mic. |
| `Cancel` | `string` | `` | Accessible name and tooltip of the pill's cancel button. |
| `Insert` | `string` | `` | Accessible name and tooltip of the pill's insert button. |
| `SpeakNow` | `string` | `` | Shown before the first words arrive in the composer. |
| `Transcribing` | `string` | `` | Accessible name and tooltip of the insert button while the last words settle. |
| `TryAgain` | `string` | `` | The button that retries after a denied or failed start. |
| `Send` | `string` | `` | Accessible name and tooltip of the send button. |
| `Field` | `string` | `` | Accessible name of the composer's field. |
| `Elapsed` | `string` | `` | Accessible name of the elapsed time. |
| `InsertKey` | `string` | `` | The key cap of the insert hint. |
| `InsertHint` | `string` | `` | The words after the insert key cap. |
| `CancelKey` | `string` | `` | The key cap of the cancel hint. |
| `CancelHint` | `string` | `` | The words after the cancel key cap. |
| `Time` | `Func<TimeSpan, string>` | `` | The elapsed time in the pill: "0:07", "1:05". |
| `Error` | `Func<DictationErrorCode, string>` | `` | What an error says in the toolbar, with where to fix it. |
| `ErrorShort` | `Func<DictationErrorCode, string>` | `` | The short form of an error, for a narrow composer (under 400px). |
| `ListeningAnnouncement` | `string` | `` | Announced when listening starts. |
| `SimulatedAnnouncement` | `string` | `` | Announced when listening starts with the simulated recognizer. |
| `TranscribingAnnouncement` | `string` | `` | Announced while the last words settle. |
| `InsertedAnnouncement` | `Func<int, string>` | `` | Announced after an insert, from the word count. |
| `CancelledAnnouncement` | `string` | `` | Announced when the dictation is cancelled. |
| `SimulatedSent` | `string` | `` | Announced when a message has been sent. |
| `SentAnnouncement` | `string` | `` | The announcement after sending a message. |
| `ErrorAnnouncement` | `Func<DictationErrorCode, string>` | `` | Announced for an error, with how to fix it. |

#### `DictationCommittedEventArgs` (class)

Arguments for committed dictation text.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The final text, trimmed. |
| `WordCount` | `int` | `` | Numeric value supplied by the consuming application. |

#### `DictationController` (class)

The headless state machine behind DictationControl and DictationButton: idle, starting, listening, processing, then idle, or denied and error. Drives an IDictationRecognizer, tracks the live Transcript and latest audio Level, enforces MaxDuration, and raises events on every transition. Matches official `TKCode.Arc.DictationController` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Recognizer` | `IDictationRecognizer?` | `` | The speech source; null makes every start fail with Unsupported. |
| `MaxDuration` | `TimeSpan` | `` | How long listening may run before it stops and inserts on its own; zero or less turns the limit off. |
| `Status` | `DictationStatus` | `` | Where the dictation currently is. |
| `Transcript` | `DictationTranscript` | `` | The live transcript of the current session (empty when idle). |
| `Error` | `DictationErrorCode?` | `` | The error of a denied or failed dictation, otherwise null. |
| `Level` | `double` | `` | Numeric value supplied by the consuming application. |
| `Elapsed` | `TimeSpan` | `` | How long the current session has listened; stops counting when listening stops. |
| `IsActive` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSimulated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `DictationErrorCode` (enum)

Why a dictation could not start or stopped early.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `NotAllowed` | `` | `0` | The person or the system blocked the microphone. The status becomes Denied. |
| `Unsupported` | `` | `1` | Speech recognition is not available on this platform or in this app. |
| `NoSpeech` | `` | `2` | The recognizer heard no speech. |
| `AudioCapture` | `` | `3` | No microphone was found, or it could not be opened. |
| `Network` | `` | `4` | The speech service could not be reached. |
| `Failed` | `` | `5` | Any other failure. |

#### `DictationPhrase` (record)

One phrase of a scripted dictation: the words the simulated recognizer settles on, and optionally the guess it shows first (a misheard word that it then corrects, the way a real recognizer revises its interim results).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The final text, trimmed. |
| `Guess` | `string?` | `` | Text data supplied by the consuming application. |

#### `DictationStatus` (enum)

Lifecycle state of DictationButton and DictationControl: idle, starting, listening, processing (aliased as Finalizing for backward compatibility), then idle again, or denied and error.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing is recorded; the mic waits. |
| `Starting` | `` | `1` | The recognizer is starting (asking for the microphone). |
| `Listening` | `` | `2` | Audio flows: the pill shows the waveform and the timer, words stream in. |
| `Processing` | `` | `3` | Listening stopped; the recognizer settles the last words before they are inserted. |
| `Finalizing` | `` | `3` | Backward-compatible alias for Processing. |
| `Error` | `` | `4` | The error code for Denied and Error, otherwise null. |
| `Denied` | `` | `5` | The microphone is blocked (NotAllowed). |

#### `DictationStatusChangedEventArgs` (class)

Arguments for status transitions, carrying the error code for denied/error states.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Status` | `DictationStatus` | `` | The current status. |
| `Error` | `DictationErrorCode?` | `` | The error code for Denied and Error, otherwise null. |

#### `DictationTranscript` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Final` | `string` | `` | Text data supplied by the consuming application. |
| `Interim` | `string` | `` | Text data supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |

#### `DictationTranscriptEventArgs` (class)

Arguments for live transcript updates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Transcript` | `DictationTranscript` | `` | The cumulative transcript so far. |
| `Final` | `string` | `` | Text data supplied by the consuming application. |
| `Interim` | `string` | `` | Text data supplied by the consuming application. |

#### `SimulatedDictationRecognizer` (class)

A recognizer that never touches the microphone: it speaks Scripts as scripted speech with interim guesses, self-corrections, and syllable-like audio levels. Supports both standard async StartAsync and deterministic frame-clock stepping when driven by DictationButton or DictationControl. Matches official `TKCode.Arc.SimulatedDictationRecognizer` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scripts` | `IReadOnlyList<IReadOnlyList<DictationPhrase>>` | `` | The scripts, played in turn, one per start. Empty speaks nothing: listening shows only a quiet noise floor. |
| `Deny` | `bool` | `` | Rejects every start with NotAllowed, like a blocked microphone. |
| `StartDelay` | `TimeSpan` | `` | How long starting takes (asking for the microphone). |
| `FinalizeDelay` | `TimeSpan` | `` | How long the recognizer takes to settle the last words after listening stops. |
| `WordInterval` | `TimeSpan` | `` | The base time between spoken words. |
| `IsSimulated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcAccentPreset` (enum)

The eight accent presets shipped by Arc.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` |  |
| `Violet` | `` | `1` |  |
| `Blue` | `` | `2` |  |
| `Green` | `` | `3` |  |
| `Amber` | `` | `4` |  |
| `Orange` | `` | `5` |  |
| `Coral` | `` | `6` |  |
| `Rose` | `` | `7` |  |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `DictationButtonLabels` (class)

Every word DictationButton and DictationControl show or announce, in English by default. Replace the whole object to localize or reword; counts, times, and errors are format functions. Matches official `TKCode.Arc.DictationButtonLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dictate` | `string` | `` | Accessible name and tooltip of the mic. |
| `Cancel` | `string` | `` | Accessible name and tooltip of the pill's cancel button. |
| `Insert` | `string` | `` | Accessible name and tooltip of the pill's insert button. |
| `SpeakNow` | `string` | `` | Shown before the first words arrive in the composer. |
| `Transcribing` | `string` | `` | Accessible name and tooltip of the insert button while the last words settle. |
| `TryAgain` | `string` | `` | The button that retries after a denied or failed start. |
| `Send` | `string` | `` | Accessible name and tooltip of the send button. |
| `Field` | `string` | `` | Accessible name of the composer's field. |
| `Elapsed` | `string` | `` | Accessible name of the elapsed time. |
| `InsertKey` | `string` | `` | The key cap of the insert hint. |
| `InsertHint` | `string` | `` | The words after the insert key cap. |
| `CancelKey` | `string` | `` | The key cap of the cancel hint. |
| `CancelHint` | `string` | `` | The words after the cancel key cap. |
| `Time` | `Func<TimeSpan, string>` | `` | The elapsed time in the pill: "0:07", "1:05". |
| `Error` | `Func<DictationErrorCode, string>` | `` | What an error says in the toolbar, with where to fix it. |
| `ErrorShort` | `Func<DictationErrorCode, string>` | `` | The short form of an error, for a narrow composer (under 400px). |
| `ListeningAnnouncement` | `string` | `` | Announced when listening starts. |
| `SimulatedAnnouncement` | `string` | `` | Announced when listening starts with the simulated recognizer. |
| `TranscribingAnnouncement` | `string` | `` | Announced while the last words settle. |
| `InsertedAnnouncement` | `Func<int, string>` | `` | Announced after an insert, from the word count. |
| `CancelledAnnouncement` | `string` | `` | Announced when the dictation is cancelled. |
| `SimulatedSent` | `string` | `` | Announced when a message has been sent. |
| `SentAnnouncement` | `string` | `` | The announcement after sending a message. |
| `ErrorAnnouncement` | `Func<DictationErrorCode, string>` | `` | Announced for an error, with how to fix it. |

### `DictationCommittedEventArgs` (class)

Arguments for committed dictation text.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The final text, trimmed. |
| `WordCount` | `int` | `` | Numeric value supplied by the consuming application. |

### `DictationController` (class)

The headless state machine behind DictationControl and DictationButton: idle, starting, listening, processing, then idle, or denied and error. Drives an IDictationRecognizer, tracks the live Transcript and latest audio Level, enforces MaxDuration, and raises events on every transition. Matches official `TKCode.Arc.DictationController` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Recognizer` | `IDictationRecognizer?` | `` | The speech source; null makes every start fail with Unsupported. |
| `MaxDuration` | `TimeSpan` | `` | How long listening may run before it stops and inserts on its own; zero or less turns the limit off. |
| `Status` | `DictationStatus` | `` | Where the dictation currently is. |
| `Transcript` | `DictationTranscript` | `` | The live transcript of the current session (empty when idle). |
| `Error` | `DictationErrorCode?` | `` | The error of a denied or failed dictation, otherwise null. |
| `Level` | `double` | `` | Numeric value supplied by the consuming application. |
| `Elapsed` | `TimeSpan` | `` | How long the current session has listened; stops counting when listening stops. |
| `IsActive` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSimulated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DictationErrorCode` (enum)

Why a dictation could not start or stopped early.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `NotAllowed` | `` | `0` | The person or the system blocked the microphone. The status becomes Denied. |
| `Unsupported` | `` | `1` | Speech recognition is not available on this platform or in this app. |
| `NoSpeech` | `` | `2` | The recognizer heard no speech. |
| `AudioCapture` | `` | `3` | No microphone was found, or it could not be opened. |
| `Network` | `` | `4` | The speech service could not be reached. |
| `Failed` | `` | `5` | Any other failure. |

### `DictationModel` (class)

The model label at the start of the DictationButton toolbar: a mark and a name.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The model's name. |
| `Mark` | `SvgDocument?` | `` | A 24 × 24 stroked glyph before the name; defaults to Sparkles when null. |

### `DictationPhrase` (record)

One phrase of a scripted dictation: the words the simulated recognizer settles on, and optionally the guess it shows first (a misheard word that it then corrects, the way a real recognizer revises its interim results).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The final text, trimmed. |
| `Guess` | `string?` | `` | Text data supplied by the consuming application. |

### `DictationSendEventArgs` (class)

Arguments for OnSendRequested. Set Completion to the sending task: the send button shows a spinner until it finishes and clears the field on success. When neither Completion nor Handled is set (and no legacy OnSend handler is attached), sending is simulated.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The final text, trimmed. |
| `Completion` | `Task?` | `` | The sending task; the field clears when it completes without an exception. |
| `Handled` | `bool` | `` | Set true if the handler completed synchronously without supplying a Completion task. |

### `DictationStatus` (enum)

Lifecycle state of DictationButton and DictationControl: idle, starting, listening, processing (aliased as Finalizing for backward compatibility), then idle again, or denied and error.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing is recorded; the mic waits. |
| `Starting` | `` | `1` | The recognizer is starting (asking for the microphone). |
| `Listening` | `` | `2` | Audio flows: the pill shows the waveform and the timer, words stream in. |
| `Processing` | `` | `3` | Listening stopped; the recognizer settles the last words before they are inserted. |
| `Finalizing` | `` | `3` | Backward-compatible alias for Processing. |
| `Error` | `` | `4` | The error code for Denied and Error, otherwise null. |
| `Denied` | `` | `5` | The microphone is blocked (NotAllowed). |

### `DictationStatusChangedEventArgs` (class)

Arguments for status transitions, carrying the error code for denied/error states.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Status` | `DictationStatus` | `` | The current status. |
| `Error` | `DictationErrorCode?` | `` | The error code for Denied and Error, otherwise null. |

### `DictationTranscript` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Final` | `string` | `` | Text data supplied by the consuming application. |
| `Interim` | `string` | `` | Text data supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |

### `DictationTranscriptEventArgs` (class)

Arguments for live transcript updates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Transcript` | `DictationTranscript` | `` | The cumulative transcript so far. |
| `Final` | `string` | `` | Text data supplied by the consuming application. |
| `Interim` | `string` | `` | Text data supplied by the consuming application. |

### `SimulatedDictationRecognizer` (class)

A recognizer that never touches the microphone: it speaks Scripts as scripted speech with interim guesses, self-corrections, and syllable-like audio levels. Supports both standard async StartAsync and deterministic frame-clock stepping when driven by DictationButton or DictationControl. Matches official `TKCode.Arc.SimulatedDictationRecognizer` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scripts` | `IReadOnlyList<IReadOnlyList<DictationPhrase>>` | `` | The scripts, played in turn, one per start. Empty speaks nothing: listening shows only a quiet noise floor. |
| `Deny` | `bool` | `` | Rejects every start with NotAllowed, like a blocked microphone. |
| `StartDelay` | `TimeSpan` | `` | How long starting takes (asking for the microphone). |
| `FinalizeDelay` | `TimeSpan` | `` | How long the recognizer takes to settle the last words after listening stops. |
| `WordInterval` | `TimeSpan` | `` | The base time between spoken words. |
| `IsSimulated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Voice-to-text chat composer card ported 1:1 from official `TKCode.Arc.DictationButton` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: Integrated chrome-less multiline `DictationButtonField` (16/24 px, 1–6 lines, then scrolls) with seamless live-word streaming (settled words in `Foreground`, interim guesses in OKLab-mixed `InterimForeground`, 140 ms per-word fade-in, and selective refade of only corrected words). Morphing right-anchored recording pill (36 px ghost mic → 216 px `SurfaceMuted` pill via 240 ms critically damped spring) with pulsing recording ring, 60 ms traveling audio waveform ring buffer, tabular elapsed timer, Cancel, and Accent Insert/Transcribing spinner. Responsive toolbar label with `Narrow` (&lt;460 px), `Compact` (&lt;400 px), and `Tiny` (≤360 px) breakpoints showing model mark, keyboard hints (`Enter to insert`, `Esc to cancel`), or error status. Full keyboard workflow (Space/Enter on mic, Enter anywhere while listening to insert, Esc to cancel/dismiss, Enter in field to send, Shift+Enter for newline), optional looping AutoPlay interrupted on first user interaction, Light/Dark OKLCH palette, and Full/Reduced/Off compliance.

Use DictationButton as a drop-in AI chat composer with voice dictation, or embed DictationControl directly into your own custom input bar. Connect Recognizer to Whisper, Web Speech, or native OS speech APIs while keeping the 240 ms spring pill, 60 ms waveform ring buffer, and zero-rebuild rendering.

## Accessibility and interaction

- Responsive toolbar label with `Narrow` (&lt;460 px), `Compact` (&lt;400 px), and `Tiny` (≤360 px) breakpoints showing model mark, keyboard hints (`Enter to insert`, `Esc to cancel`), or error status.
- Full keyboard workflow (Space/Enter on mic, Enter anywhere while listening to insert, Esc to cancel/dismiss, Enter in field to send, Shift+Enter for newline), optional looping AutoPlay interrupted on first user interaction, Light/Dark OKLCH palette, and Full/Reduced/Off compliance.

## Motion

- Voice-to-text chat composer card ported 1:1 from official `TKCode.Arc.DictationButton` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: Integrated chrome-less multiline `DictationButtonField` (16/24 px, 1–6 lines, then scrolls) with seamless live-word streaming (settled words in `Foreground`, interim guesses in OKLab-mixed `InterimForeground`, 140 ms per-word fade-in, and selective refade of only corrected words).
- Morphing right-anchored recording pill (36 px ghost mic → 216 px `SurfaceMuted` pill via 240 ms critically damped spring) with pulsing recording ring, 60 ms traveling audio waveform ring buffer, tabular elapsed timer, Cancel, and Accent Insert/Transcribing spinner.
- Connect Recognizer to Whisper, Web Speech, or native OS speech APIs while keeping the 240 ms spring pill, 60 ms waveform ring buffer, and zero-rebuild rendering.

## Responsive and platform behavior

- Responsive toolbar label with `Narrow` (&lt;460 px), `Compact` (&lt;400 px), and `Tiny` (≤360 px) breakpoints showing model mark, keyboard hints (`Enter to insert`, `Esc to cancel`), or error status.

## Performance

- Connect Recognizer to Whisper, Web Speech, or native OS speech APIs while keeping the 240 ms spring pill, 60 ms waveform ring buffer, and zero-rebuild rendering.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive voice composer with live word streaming

Watch a simulated mic transcribe, correct, and insert words. Press Enter to insert, Escape to cancel, or try blocked microphone access. No audio is recorded.

````csharp
new DictationButton
{
    Model = new DictationModel("Claude Sonnet 5.5"),
    Placeholder = "Message Claude",
    Simulation = SimulatedDictationRecognizer.CreateComposer(),
    MinRows = 2,
    AutoPlay = true,
};
````

### Standalone DictationControl pill

Drop just the morphing 36→216 px dictation control into an existing input toolbar. Words stream via OnTranscriptChanged and finalize through OnCommitted.

````csharp
new DictationControl
{
    Simulation = SimulatedDictationRecognizer.CreateDefault(),
    OnTranscriptChanged = e => Console.WriteLine($"{e.Final} [{e.Interim}]"),
    OnCommitted = e => Console.WriteLine($"Inserted {e.WordCount} words: {e.Text}"),
};
````

### Blocked microphone & error recovery

When microphone permission is denied (DictationErrorCode.NotAllowed), the pill morphs into a Try again button with a mic-off glyph while the toolbar explains how to fix it. Press Escape to dismiss or click Try again.

````csharp
new DictationButton
{
    Model = new DictationModel("Atlas 3 Pro"),
    Simulation = new SimulatedDictationRecognizer { Deny = true },
};
````

### Motion compliance (Reduced & Off)

Reduced motion keeps informative audio feedback by pulsing waveform bars in place along a centered hump profile without horizontal travel or pill spring overshoot. Motion Off renders still dots and instant face transitions.

````csharp
new DictationButton
{
    Model = new DictationModel("Whisper v3"),
    MotionLevelOverride = ArcMotionLevel.Reduced,
    AutoPlay = true,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DictationButton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
