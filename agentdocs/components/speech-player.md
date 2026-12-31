# Speech player

> Text-to-speech playback strip with sentence highlight.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.SpeechPlayer`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Multimodal`
- Gallery: https://awaui.com/arc/ai/speech-player
- Canonical markdown: https://awaui.com/arc/components/speech-player.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need text-to-speech playback strip with sentence highlight.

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
new SpeechPlayer
{
    Simulation = SpeechSimulation.CreateFlight(),
    Variant = SpeechPlayerVariant.Plain,
    ScrubberStyle = SpeechScrubberStyle.Track,
    ShowsSkipControls = false,
    DurationSeconds = 10,
    Class = "w-full px-4 pt-4 pb-3",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AuthorMark` | `SvgDocument?` | `SvgDocument` | `set` | `configuration` | Optional author mark SVG glyph (24×24 stroked, drawn at 16 px). Defaults to Sparkles; set null to hide. |
| `AuthorMarkColor` | `Color?` | `null` | `set` | `configuration` | Optional custom color for AuthorMark; defaults to theme `Accent`. |
| `AuthorName` | `string?` | `"Arc Assistant"` | `set` | `configuration` | Who wrote the reply, shown above it with a 16 px mark. Set null to hide the author line. |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Starts reading automatically on mount. Null: on while a Simulation plays, off when Text is set. |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional container width override (px) for deterministic responsive narrow-breakpoint testing. |
| `DurationSeconds` | `double` | `9` | `set` | `configuration` | Explicit simulated duration override in seconds (backward-compatible property). When explicitly set, estimated timings are fitted to this duration. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes all playback timers and animations cleanly with zero active timers. |
| `IsSimulated` | `bool?` | `null` | `set` | `configuration` | Notes in the voice menu and announcements that no audio plays. Null: true when Synthesize is null. |
| `Labels` | `SpeechPlayerLabels` | `Default` | `set` | `configuration` | Full localization table for dock labels, error copy, speed text, and polite screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `ScrubberStyle` | `SpeechScrubberStyle` | `SpeechScrubberStyle.Waveform` | `set` | `configuration` | Visual style of the timeline scrubber: Waveform or minimal Track. |
| `SelectedVoiceId` | `string?` | `null` | `set` | `configuration` | The selected voice ID. Null or unknown picks the first available voice. Changing while open switches voices and resumes from the current word. |
| `ShowRemainingTime` | `bool` | `false` | `set` | `configuration` | Displays remaining countdown (-0:18) instead of total duration; clicking the right timestamp toggles it live. |
| `ShowsDefaultActions` | `bool` | `true` | `set` | `configuration` | Shows default Copy, Good response, and Bad response buttons when Actions is null (default true). |
| `ShowsSkipControls` | `bool` | `true` | `set` | `configuration` | Shows skip backward/forward (±SkipStepSeconds s) buttons in the player dock when wide enough (default true). |
| `Simulation` | `SpeechSimulation?` | `null` | `set` | `configuration` | Self-playing demo simulation shown while Text is not explicitly set (or explicitly null). |
| `SkipStepSeconds` | `double` | `5` | `set` | `configuration` | Skip step in seconds for the skip back/forward buttons (default 5 s). |
| `Speed` | `SpeechSpeed` | `SpeechSpeed.Normal` | `set` | `configuration` | Playback rate preset (`0.75×`, `1×`, `1.25×`, `1.5×`, `2×`). |
| `Text` | `string?` | `"Streaming audio synthesis pairs word-level alignment timings with a lightweight waveform scrubber so readers can jump directly to any phrase."` | `set` | `configuration` | The reply to read. Blank lines start new paragraphs; each whitespace-separated word is one highlight step. Null reads Simulation if set. |
| `Variant` | `SpeechPlayerVariant` | `SpeechPlayerVariant.Card` | `set` | `configuration` | Card (bordered surface with padding) or Plain (borderless, zero padding, for chat columns). |
| `SpeedPresets` | `IReadOnlyList<SpeechSpeed>?` | `null` | `set` | `data` | Speed presets cycled by the speed button (defaults to AllSpeedPresets: 0.75×, 1×, 1.25×, 1.5×, 2×). |
| `Voices` | `IReadOnlyList<SpeechVoice>?` | `null` | `set` | `data` | Voices offered in the voice picker. Null or empty uses Simulation's voices (or default voices in standalone mode). |
| `Actions` | `Node?` | `null` | `set` | `slot` | Optional custom action buttons after Read aloud in the action row, replacing default Copy/Good/Bad buttons. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user clicks Copy with the spoken reply text. |
| `OnReady` | `Action<SpeechPlayer>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnSpeedChanged` | `Action<SpeechSpeed>?` | `null` | `set` | `callback` | Invoked whenever the playback speed changes. |
| `OnStateChanged` | `Action<SpeechPlayerState>?` | `null` | `set` | `callback` | Invoked whenever State transitions. |
| `OnVoiceChanged` | `Action<SpeechVoice>?` | `null` | `set` | `callback` | Invoked whenever the selected voice changes. |
| `OnWordChanged` | `Action<SpeechWordEventArgs>?` | `null` | `set` | `callback` | Invoked whenever the active spoken word changes. |
| `Synthesize` | `Func<SpeechRequest, Task<SpeechAudio>>?` | `null` | `set` | `callback` | Cancellable TTS provider returning ISpeechAudio, word timings, and/or duration. Null uses deterministic timed simulation. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `CurrentWordIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current word index state exposed by the component. |
| `Duration` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only duration state exposed by the component. |
| `EffectiveVoice` | `SpeechVoice` | `not extracted` | `get` | `read-only` | The voice that reads: the selected one, or the first available (or default voice when none). |
| `IsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open state exposed by the component. |
| `Position` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only position state exposed by the component. |
| `State` | `SpeechPlayerState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |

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

### `SpeechAudio` (class)

What your text-to-speech service returned: the playback, the word timings, and the length. Each part is optional: without Audio the player keeps time itself (simulated, no sound); without Timings they are estimated from the text and fitted to the length.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Audio` | `ISpeechAudio?` | `` | The playback to drive, or null for a timed simulation that plays no sound. |
| `Timings` | `IReadOnlyList<SpeechWordTiming>?` | `` | One start and end per whitespace-separated word of the text, from the provider's alignment data; or null. |
| `Duration` | `TimeSpan?` | `` | The length of the speech on the 1× timeline, when known (the estimated timings are fitted to it). |

### `SpeechPlayerLabels` (class)

Every word SpeechPlayer shows or says, in English by default. Replace the whole object to localize or reword; sentences that carry a value are format functions. Mirrors official `TKCode.Arc.SpeechPlayerLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ReadAloud` | `string` | `` | The Read aloud button in the action row. |
| `Player` | `string` | `` | The name of the player group. |
| `Play` | `string` | `` | The play button while paused or ready. |
| `Pause` | `string` | `` | The play button while playing. |
| `PlayAgain` | `string` | `` | The play button once the reply has been read. |
| `Retry` | `string` | `` | The play button after a failure. |
| `PreparingAudio` | `string` | `` | The play button while speech is being prepared. |
| `PreparingVoice` | `Func<string, string>` | `` | The shimmering label while a voice is prepared: "Preparing Ava's voice". |
| `SkipBack` | `string` | `` | The skip backward button accessible name. |
| `SkipForward` | `string` | `` | The skip forward button accessible name. |
| `Progress` | `string` | `` | The name of the progress bar. |
| `PositionOf` | `Func<string, string, string>` | `` | The progress bar's value text: "0:04 of 0:22". |
| `SpeedButton` | `Func<string, string>` | `` | The speed button's name: "Playback speed, 1×". |
| `VoiceButton` | `Func<string, string>` | `` | The voice button's name: "Voice: Ava". |
| `DefaultVoice` | `string` | `` | The name of the one voice offered when the player has no voices (your service's default voice). |
| `SimulatedNote` | `string` | `` | The note in the voice menu when no audio plays. |
| `StopReading` | `string` | `` | The Stop reading button. |
| `Timeout` | `Func<string, string>` | `` | The headline of a failure, shown with an alert icon and the reason. |
| `Failed` | `string` | `` | Message shown after a failed synthesis. |
| `Copy` | `string` | `` | The default action buttons: Copy, Good response, and Bad response. |
| `Copied` | `string` | `` | Announced when copy succeeds. |
| `GoodResponse` | `string` | `` | Text data supplied by the consuming application. |
| `BadResponse` | `string` | `` | Text data supplied by the consuming application. |
| `Reading` | `Func<string, string, bool, string>` | `` | Announced when reading starts: voice, speed, and whether audio really plays. |
| `PausedAt` | `Func<string, string>` | `` | Announced on pause: "Paused at 0:12". |
| `SwitchingTo` | `Func<string, string>` | `` | Announced when the voice changes while reading: "Switching to Leo". |
| `FinishedReading` | `string` | `` | Announced when the last word was read. |
| `SpeedIs` | `Func<string, string>` | `` | Announced when the speed changes: "Speed 1.5×". |
| `Stopped` | `string` | `` | Announced when the player closes. |
| `FeedbackGiven` | `Func<bool, string>` | `` | Announced when a default feedback button is pressed (local only, nothing is sent). |
| `FeedbackCleared` | `string` | `` | Announced when feedback is taken back. |
| `SpeedText` | `Func<SpeechSpeed, string>` | `` | The speed labels: "0.75×", "1×", "1.25×", "1.5×", "2×". |

### `SpeechPlayerState` (enum)

Where a SpeechPlayer is: the action row, or the player in one of its states.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | The action row with Read aloud shows; nothing is being read. |
| `Preparing` | `` | `1` | The player is open and waiting for speech: a shimmering "Preparing Ava's voice". |
| `Playing` | `` | `2` | The reply is being read; the highlight follows the spoken word. |
| `Paused` | `` | `3` | Reading is paused at a word. |
| `Finished` | `` | `4` | The last word was read; the play button reads Play again. |
| `Failed` | `` | `5` | Speech could not be generated; the play button reads Retry and the reason shows. |

### `SpeechPlayerVariant` (enum)

How a SpeechPlayer is drawn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Card` | `` | `0` | A bordered surface with padding. |
| `Plain` | `` | `1` | No border and no padding, to sit inside a chat column. |

### `SpeechRequest` (class)

What a SpeechPlayer asks your text-to-speech service for.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The text to speak, exactly as shown. |
| `Voice` | `SpeechVoice` | `` | The voice picked. |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the request is no longer wanted (a new voice, Stop reading, new text); abort the call. |

### `SpeechScrubberStyle` (enum)

Visual style of the interactive timeline scrubber inside SpeechPlayer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Waveform` | `` | `0` | Interactive speech-cadence audio waveform bars with hover timestamp preview. |
| `Track` | `` | `1` | Minimal official Arc progress bar (3→5 px track + 12 px thumb) with hover timestamp preview. |

### `SpeechSimulation` (class)

A self-playing reading for Simulation, for demos and prototypes: the reply to read, its author, and the voices to offer. A player that has no explicit Text reads it once mounted and, under Full, reads it again with the other of the first two voices after a short pause, until someone interacts. Also provides SynthesizeAsync, EstimateTimings, and FitTimings, matching official `TKCode.Arc.SpeechSimulation` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `` | The reply the simulation reads. Blank lines start new paragraphs. |
| `AuthorName` | `string?` | `` | Who wrote the reply, shown above it while the simulation plays (unless the player has its own AuthorName). |
| `Voices` | `IReadOnlyList<SpeechVoice>` | `` | The voices the picker offers while the simulation plays (unless the player has its own Voices); the loop alternates the first two. |
| `FailNextRequest` | `bool` | `` | Fail the next uncached simulated voice request. A retry will then succeed. |

### `SpeechSpeed` (enum)

Playback rate presets for SpeechPlayer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Normal` | `` | `0` | 1×. |
| `OneAndHalf` | `` | `1` | 1.5×. |
| `Twice` | `` | `2` | 2×. |
| `ThreeQuarter` | `` | `3` | 0.75×. |
| `OneAndQuarter` | `` | `4` | 1.25×. |

### `SpeechVoice` (record)

Voice option selectable inside SpeechPlayer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Description` | `string?` | `` | Human-readable descriptive text. |

### `SpeechWordEventArgs` (class)

Arguments of WordChanged: the playback event plus the word now spoken.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Word` | `string` | `` | The word now spoken, as written in the text. |

## Implementation notes

Read-aloud speech player for an AI reply, ported 1:1 from official `TKCode.Arc.SpeechPlayer` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds: Multi-paragraph synchronized word-by-word transcript (SpeechPlayerParagraph, SpeechPlayerText) with cached word TextLayouts, 150 ms / rate same-line gliding `AccentSubtle` highlight pill, dimmed upcoming words (58% opacity), hover feedback, and click-any-word-to-seek. 32 px dock (36 px on touch) swapping between the Action Row (`Read aloud`, `Copy`, `Good response`, `Bad response` or custom Actions) and the Compact Player (`Play/Pause/Replay/Retry/Spinner`, skip ±5s, interactive waveform or minimal track scrubber with live hover timestamp preview and elapsed/total/remaining readout, `0.75×/1×/1.25×/1.5×/2×` speed cycle, popover voice picker with descriptions &amp; simulated note, and `Stop reading`). Cancellable Synthesize requests with per-voice audio cache, ISpeechAudio clock integration, and SpeechSimulation timed playback with alternating-voice auto-play loop. Full keyboard support on scrubber (`ArrowLeft/Right/Up/Down` ±2 s, `PageUp/PageDown` ±10 s, `Home/End`, `Space/K`), Light/Dark OKLCH palette, responsive narrow layout (&lt;440 px), and Full/Reduced/Off compliance.

Use SpeechPlayer to give AI replies synchronized read-aloud playback with zero per-frame DOM churn. Wire Synthesize to your TTS engine (returning ISpeechAudio and optional word alignments), or supply a SpeechSimulation for instant offline prototyping.

## Accessibility and interaction

- Full keyboard support on scrubber (`ArrowLeft/Right/Up/Down` ±2 s, `PageUp/PageDown` ±10 s, `Home/End`, `Space/K`), Light/Dark OKLCH palette, responsive narrow layout (&lt;440 px), and Full/Reduced/Off compliance.

## Motion

- Read-aloud speech player for an AI reply, ported 1:1 from official `TKCode.Arc.SpeechPlayer` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds: Multi-paragraph synchronized word-by-word transcript (SpeechPlayerParagraph, SpeechPlayerText) with cached word TextLayouts, 150 ms / rate same-line gliding `AccentSubtle` highlight pill, dimmed upcoming words (58% opacity), hover feedback, and click-any-word-to-seek.

## Responsive and platform behavior

- Read-aloud speech player for an AI reply, ported 1:1 from official `TKCode.Arc.SpeechPlayer` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds: Multi-paragraph synchronized word-by-word transcript (SpeechPlayerParagraph, SpeechPlayerText) with cached word TextLayouts, 150 ms / rate same-line gliding `AccentSubtle` highlight pill, dimmed upcoming words (58% opacity), hover feedback, and click-any-word-to-seek.
- 32 px dock (36 px on touch) swapping between the Action Row (`Read aloud`, `Copy`, `Good response`, `Bad response` or custom Actions) and the Compact Player (`Play/Pause/Replay/Retry/Spinner`, skip ±5s, interactive waveform or minimal track scrubber with live hover timestamp preview and elapsed/total/remaining readout, `0.75×/1×/1.25×/1.5×/2×` speed cycle, popover voice picker with descriptions &amp; simulated note, and `Stop reading`).
- Full keyboard support on scrubber (`ArrowLeft/Right/Up/Down` ±2 s, `PageUp/PageDown` ±10 s, `Home/End`, `Space/K`), Light/Dark OKLCH palette, responsive narrow layout (&lt;440 px), and Full/Reduced/Off compliance.

## Performance

- Read-aloud speech player for an AI reply, ported 1:1 from official `TKCode.Arc.SpeechPlayer` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds: Multi-paragraph synchronized word-by-word transcript (SpeechPlayerParagraph, SpeechPlayerText) with cached word TextLayouts, 150 ms / rate same-line gliding `AccentSubtle` highlight pill, dimmed upcoming words (58% opacity), hover feedback, and click-any-word-to-seek.
- Cancellable Synthesize requests with per-voice audio cache, ISpeechAudio clock integration, and SpeechSimulation timed playback with alternating-voice auto-play loop.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Read aloud with synchronized word highlight & waveform scrubber

Click a word or the track to seek, change the playback speed, or switch voices. The offline simulation highlights each word without playing audio.

````csharp
new SpeechPlayer
{
    Simulation = SpeechSimulation.CreateFlight(),
    Variant = SpeechPlayerVariant.Plain,
    ScrubberStyle = SpeechScrubberStyle.Track,
    ShowsSkipControls = false,
    DurationSeconds = 10,
    Class = "w-full px-4 pt-4 pb-3",
};
````

### Plain chat-column variant with minimal track scrubber

Use Variant = SpeechPlayerVariant.Plain and ScrubberStyle = SpeechScrubberStyle.Track to embed directly inside an AI conversation stream without double borders, keeping the 3→5 px hover-thickening track and 12 px thumb.

````csharp
new SpeechPlayer
{
    AuthorName = "Atlas 3 Pro",
    Text = "Two-stage speculative decoding...",
    Voices = SpeechSimulation.DefaultVoices,
    Variant = SpeechPlayerVariant.Plain,
    ScrubberStyle = SpeechScrubberStyle.Track,
    ShowsSkipControls = false,
    SpeedPresets = SpeechPlayer.OfficialSpeedPresets,
};
````

### Failure & one-click retry recovery

When a custom Synthesize provider rejects, the timeline shows the alert glyph and error message while the circular play disc morphs into Retry. Pressing Retry re-invokes the provider cleanly.

````csharp
Node BuildExample()
{
    int attempts = 0;
    return new SpeechPlayer
    {
        Text = "Retry recovers seamlessly when the voice backend comes back.",
        Voices = SpeechSimulation.DefaultVoices,
        Synthesize = req => SpeechSimulation.SynthesizeAsync(req, new SpeechSimulationOptions
        {
            Fail = ++attempts == 1,
        }),
    };
}
````

### Motion compliance (Reduced & Off)

Reduced motion disables same-line highlight gliding and alternating-voice simulation loops while keeping word-opacity fades. Motion Off snaps highlights, reading dims, and button icons instantaneously.

````csharp
new SpeechPlayer
{
    Text = "Reduced motion cuts highlights directly from word to word...",
    Voices = SpeechSimulation.DefaultVoices,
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

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SpeechPlayer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
