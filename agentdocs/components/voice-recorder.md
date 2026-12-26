# Voice recorder

> Interactive audio capture pill with live waveform, review playback, and send.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Audio and video`
- Class: `AwA.Arc.Special.VoiceRecorder`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/voice-recorder
- Canonical markdown: https://awaui.com/arc/components/voice-recorder.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need interactive audio capture pill with live waveform, review playback, and send.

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

new VoiceRecorder();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ContactName` | `string` | `"Tomas Novak"` | `set` | `configuration` | Header contact name (default "Tomas Novak"). |
| `Label` | `string` | `"Voice messages"` | `set` | `configuration` | Accessible label for the voice recorder. |
| `Labels` | `VoiceRecorderLabels` | `VoiceRecorderLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MaxDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Maximum allowed recording duration (default 60 seconds, coerced to at least 1 second). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (Full, Reduced, Off). |
| `SentMeta` | `string?` | `"Just now"` | `set` | `configuration` | The meta line under a bubble you send (default "Just now"). |
| `ShowHeader` | `bool` | `false` | `set` | `configuration` | When true (or when ContactName/Topic are customized without Header), renders the built-in contact header. |
| `Topic` | `string` | `"Garden fence"` | `set` | `configuration` | Header topic subtitle (default "Garden fence"). |
| `Variant` | `VoiceRecorderVariant` | `VoiceRecorderVariant.Card` | `set` | `configuration` | Framing variant (Card or Plain). |
| `Messages` | `IReadOnlyList<VoiceRecorderMessage>?` | `null` | `set` | `data` | Initial voice messages in the thread; when null defaults to Thread. |
| `Header` | `Node?` | `null` | `set` | `slot` | Optional custom header node above the thread, separated by a 1px hairline. |
| `LevelSource` | `VoiceRecorderLevelSource?` | `null` | `set` | `callback` | Supplies the 90ms input levels while recording; null uses deterministic simulated speech. |
| `OnCancelled` | `Action<VoiceRecorderMessage>?` | `null` | `set` | `callback` | Invoked when a recording or review take is discarded. |
| `OnMessageSent` | `Action<VoiceRecorderMessage>?` | `null` | `set` | `callback` | Invoked when a recorded take is sent. |
| `OnPhaseChanged` | `Action<VoiceRecorderPhase>?` | `null` | `set` | `callback` | Invoked whenever Phase transitions. |
| `OnReady` | `Action<VoiceRecorder>?` | `null` | `set` | `callback` | Invoked once mounted with this VoiceRecorder instance for imperative commands. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS style merged onto the root container (e.g., max-width/height). |
| `Elapsed` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only elapsed state exposed by the component. |
| `Phase` | `VoiceRecorderPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |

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

### `VoiceRecorderLabels` (class)

Every word VoiceRecorder shows or says, in English by default. Replace the whole object to localize or reword; sentences with a time or a name are format functions (times arrive as m:ss text).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Hint` | `string` | `` | The hint next to the mic while nothing is recorded. |
| `Record` | `string` | `` | Accessible name of the mic button. |
| `StopAt` | `Func<string, string>` | `` | Accessible name of the stop button, with the time recorded so far (updated every second). |
| `Discard` | `string` | `` | Accessible name of the trash button while recording or reviewing. |
| `Send` | `string` | `` | Accessible name of the send button. |
| `PlayPreview` | `string` | `` | Accessible name of the review's play button. |
| `PausePreview` | `string` | `` | Accessible name of the review's play button while the take plays. |
| `PlayIncoming` | `Func<string, string, string>` | `` | Accessible name of an incoming bubble's play button: the sender and the length. |
| `PauseIncoming` | `Func<string, string, string>` | `` | Accessible name of an incoming bubble's play button while it plays. |
| `PlayOwn` | `Func<string, string>` | `` | Accessible name of your own bubble's play button: the length. |
| `PauseOwn` | `Func<string, string>` | `` | Accessible name of your own bubble's play button while it plays. |
| `MessagesList` | `string` | `` | Accessible name of the message list. |
| `AnnounceRecording` | `string` | `` | Said when recording starts. |
| `AnnounceRecorded` | `Func<string, string>` | `` | Said when recording stops (by hand or at the time limit), with the take's length. |
| `AnnounceSent` | `string` | `` | Said when a take is sent. |
| `AnnounceDiscarded` | `string` | `` | Said when a take is discarded. |

### `VoiceRecorderMessage` (record)

One voice note in a VoiceRecorder conversation thread: its length, its waveform and, for messages from someone else, who sent it. A message with a From name or an Avatar is incoming (left, muted bubble); one without is yours (right, dark bubble).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Duration` | `TimeSpan` | `` | Structured data supplied by the consuming application. |
| `Peaks` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `From` | `string?` | `` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `` | Text data supplied by the consuming application. |
| `Avatar` | `Bitmap?` | `` | Optional sender picture, drawn in a 28px circle; null shows the initials of From. |
| `IsIncoming` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `VoiceRecorderPhase` (enum)

Current composer phase of VoiceRecorder.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | The hint and the mic button. |
| `Recording` | `` | `1` | Recording: discard, the live bar with its timer and waveform, and stop. |
| `Review` | `` | `2` | Reviewing the take: discard, playback with a scrubbable waveform, and send. |

### `VoiceRecorderVariant` (enum)

Framing variant of VoiceRecorder.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Card` | `` | `0` | A bordered, rounded card on the surface color. |
| `Plain` | `` | `1` | No border, corner or background, to sit inside a page or a phone-sized column. |

## Implementation notes

A voice note composer with its conversation thread matching official Arc `VoiceRecorder` 1:1. The thread lists voice bubbles (incoming on the left with a 28px avatar, yours on the right), each with play/pause and a dual-tone scrubbable waveform that fills in as it plays. Below it, the 48px mic stretches into a recording bar with a breathing rose REC dot, tabular `m:ss.d` timer, and live scrolling waveform; stop turns the bar into a review with a 40-bar flexible scrubbable waveform; send morphs the bubble up into the thread; trash or Escape folds the bar back into the mic. All frame-to-frame animations run via DrawingSurface + InvalidatePaint and style overrides with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Below it, the 48px mic stretches into a recording bar with a breathing rose REC dot, tabular `m:ss.d` timer, and live scrolling waveform; stop turns the bar into a review with a 40-bar flexible scrubbable waveform; send morphs the bubble up into the thread; trash or Escape folds the bar back into the mic.
- All frame-to-frame animations run via DrawingSurface + InvalidatePaint and style overrides with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### VoiceRecorder

Interactive audio capture pill with live waveform, review playback, and send.

````csharp
using AwA.Arc.Special;

new VoiceRecorder();
````

## Related

- [Now playing](https://awaui.com/arc/components/now-playing.md): Animated album bar & live audio visualizer pill.
- [Voice orb](https://awaui.com/arc/components/voice-orb.md): Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.

## Source and validation

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceRecorder.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
