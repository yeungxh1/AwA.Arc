# Now playing

> Animated album bar & live audio visualizer pill.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Audio and video`
- Class: `AwA.Arc.Special.NowPlaying`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/now-playing
- Canonical markdown: https://awaui.com/arc/components/now-playing.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need animated album bar & live audio visualizer pill.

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

new NowPlaying();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentTime` | `TimeSpan?` | `null` | `set` | `configuration` | Host-reported playback position (for wiring real audio). Each new value corrects the built-in clock, which continues smoothly between updates; ignored while the user is dragging the waveform. |
| `DefaultIndex` | `int` | `0` | `set` | `configuration` | Initial active track index when Index is uncontrolled (default 0). |
| `DefaultIsExpanded` | `bool` | `false` | `set` | `configuration` | Initial expanded state when IsExpanded is uncontrolled (default false). |
| `DefaultIsPlaying` | `bool` | `false` | `set` | `configuration` | Initial playing state when IsPlaying is uncontrolled (default false). |
| `Index` | `int?` | `null` | `set` | `configuration` | Optional controlled active track index. |
| `IsCompact` | `bool?` | `null` | `set` | `configuration` | Optional compact-mode override (drops mini next button); null follows the 360 px viewport breakpoint. |
| `IsExpanded` | `bool?` | `null` | `set` | `configuration` | Optional controlled expanded state (false shows the 336×64 mini bar; true shows the full player). |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Optional controlled playing state. |
| `Label` | `string` | `"Now playing"` | `set` | `configuration` | Accessible label for the player region ("Now playing"). |
| `Labels` | `NowPlayingLabels` | `NowPlayingLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (e.g., for Reduced Motion demos and tests). |
| `PeakCount` | `int` | `54` | `set` | `configuration` | Number of waveform bars rendered across the scrubber (default 54, clamped 8..240). |
| `RestartThreshold` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Elapsed time beyond which Previous restarts the current track instead of skipping back (default 3 s). |
| `SeekPageStep` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Page Up / Page Down seek step on the waveform slider (default 30 s). |
| `SeekStep` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Arrow-key seek step on the waveform slider (default 5 s). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional explicit shell width (clamped to max 336 px); null fills up to 336 px. |
| `Tracks` | `IReadOnlyList<NowPlayingTrack>?` | `null` | `set` | `data` | Queue of tracks; defaults to CreateTracks. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when expanded/mini mode toggles. |
| `OnExpandedChangedDetail` | `Action<NowPlayingExpandedChangedEventArgs>?` | `null` | `set` | `callback` | Detailed expand/collapse callback. |
| `OnIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked when the active track index changes. |
| `OnIndexChangedDetail` | `Action<NowPlayingIndexChangedEventArgs>?` | `null` | `set` | `callback` | Detailed track index change callback carrying direction and reason. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when playback starts or pauses. |
| `OnPlayingChangedDetail` | `Action<NowPlayingPlayingChangedEventArgs>?` | `null` | `set` | `callback` | Detailed play/pause callback. |
| `OnReady` | `Action<NowPlaying>?` | `null` | `set` | `callback` | Invoked once when the player mounts so hosts can call Play, Next, etc. |
| `OnSeek` | `Action<TimeSpan>?` | `null` | `set` | `callback` | Invoked when the user scrubs, keyboard-seeks, restarts, or calls SeekTo. |
| `OnSeekRequested` | `Action<NowPlayingSeekEventArgs>?` | `null` | `set` | `callback` | Detailed seek callback carrying the seek reason. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentTrack` | `NowPlayingTrack?` | `not extracted` | `get` | `read-only` | Read-only current track state exposed by the component. |
| `Position` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only position state exposed by the component. |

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

### `NowPlayingArtworkKind` (enum)

Abstract vector cover artwork presets for NowPlayingTrack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LowOrbit` | `` | `0` |  |
| `Saltwind` | `` | `1` |  |
| `Lanterns` | `` | `2` |  |
| `Facets` | `` | `3` |  |
| `Riverglass` | `` | `4` |  |

### `NowPlayingExpandedChangedEventArgs` (class)

Arguments describing an expand/collapse state change in NowPlaying.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsExpanded` | `bool` | `` | True when the full player opens, false when it folds back into the mini bar. |

### `NowPlayingIndexChangeReason` (enum)

Why the current track changed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Skip` | `` | `0` | Next or Previous (a button, a key, or a method call). |
| `Ended` | `` | `1` | The track played to its end and the next one started. |

### `NowPlayingIndexChangedEventArgs` (class)

Arguments describing a track index change in NowPlaying.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `` | The index before the change. |
| `NewIndex` | `int` | `` | The index of the track that is now current. |
| `Direction` | `NowPlayingSkipDirection` | `` | Which way the queue moved (wrapping at both ends). |
| `Reason` | `NowPlayingIndexChangeReason` | `` | Whether a skip or the end of a track caused the change. |

### `NowPlayingLabels` (class)

Every word NowPlaying shows or announces, with English defaults matching official Arc `NowPlayingLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ExpandButton` | `string` | `` | The mini bar's main button, which opens the full player: `{0}` title, `{1}` artist. |
| `CollapseButton` | `string` | `` | The round button on the artwork that folds the player back. |
| `PlayButton` | `string` | `` | The play button while paused: `{0}` title. |
| `PauseButton` | `string` | `` | The play button while playing: `{0}` title. |
| `NextButton` | `string` | `` | The next button. |
| `PreviousButton` | `string` | `` | The previous button. |
| `Position` | `string` | `` | The requested playback position from the start of the track. |
| `PositionValue` | `string` | `` | The waveform slider's spoken value: `{0}` elapsed, `{1}` length, both m:ss. |
| `Announcement` | `string` | `` | What the live region announces on track change, play and pause: `{0}` title, `{1}` artist, `{2}` state. |
| `Playing` | `string` | `` | The state word while playing. |
| `Paused` | `string` | `` | The state word while paused. |
| `RemainingSign` | `string` | `` | The sign before the remaining time at the right of the time row (U+2212 minus). |

### `NowPlayingPlayingChangedEventArgs` (class)

Arguments describing a play/pause state change in NowPlaying.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `` | True when playback started, false when it paused. |

### `NowPlayingSeekEventArgs` (class)

Arguments describing a seek request in NowPlaying.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Position` | `TimeSpan` | `` | The requested playback position from the start of the track. |
| `Reason` | `NowPlayingSeekReason` | `` | Whether a skip or the end of a track caused the change. |

### `NowPlayingSeekReason` (enum)

What asked for a new playback position.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Drag` | `` | `0` | A press or drag on the waveform ended (the position where it was released). |
| `Keyboard` | `` | `1` | An arrow, Page Up / Page Down, Home or End key on the waveform. |
| `Restart` | `` | `2` | Previous restarted the track because more than the restart threshold had played (always zero). |
| `Method` | `` | `3` | A call to SeekTo. |

### `NowPlayingSkipDirection` (enum)

Which way the queue moved: decides the side the new artwork slides in from.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Forward` | `` | `0` | To the next track: the old cover leaves to the left and the new one comes in from the right. |
| `Backward` | `` | `1` | To the previous track: the old cover leaves to the right and the new one comes in from the left. |

### `NowPlayingTrack` (record)

One track in a NowPlaying queue: id, title, artist, length, artwork preset (or optional bitmap), accessible artwork description, and optional custom waveform peaks.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Artist` | `string` | `` | Text data supplied by the consuming application. |
| `Duration` | `TimeSpan` | `` | Structured data supplied by the consuming application. |
| `Artwork` | `NowPlayingArtworkKind` | `` | Structured data supplied by the consuming application. |
| `Peaks` | `IReadOnlyList<double>?` | `` | Collection data supplied by the consuming application. |
| `ArtworkAlt` | `string?` | `` | Optional description of the cover for assistive tech; null makes the cover decorative. |
| `ArtworkBitmap` | `Bitmap?` | `` | Optional custom cover bitmap (square center-cropped); when null, renders Artwork. |

## Implementation notes

Persistent "now playing" media player matching official Arc `NowPlaying` 1:1: a 336 × 64 px mini bar (cover thumbnail, title/artist, 3-bar dancing levels, play and next) that grows in place in one continuous spring morph (`Expand` ω=11.34 ζ=0.9 / `Collapse` ω=11.3 ζ=1) into the 410.8 px full player with a 192 px cover banner, 54-bar scrubbable waveform with continuous playhead cut and 1.18× firm-spring stretch, tabular elapsed/remaining timestamps, and previous/play/next controls. Shared artwork, play, and next elements fly between layouts while secondary parts stagger in and out with vertical rise and 2 px blur. Pull the full cover down (> 70 px or ≥ 600 px/s flick) or press Escape to fold back. All continuous animations (shell spring, shared-element flight, artwork slide/blur/crossfade, play/pause glyph morph, waveform cut/stretch, level bars, restart glide, pull-to-collapse) run via DrawingSurface + InvalidatePaint and imperative SetStyleOverride with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated album bar & live audio visualizer pill.
- Persistent "now playing" media player matching official Arc `NowPlaying` 1:1: a 336 × 64 px mini bar (cover thumbnail, title/artist, 3-bar dancing levels, play and next) that grows in place in one continuous spring morph (`Expand` ω=11.34 ζ=0.9 / `Collapse` ω=11.3 ζ=1) into the 410.8 px full player with a 192 px cover banner, 54-bar scrubbable waveform with continuous playhead cut and 1.18× firm-spring stretch, tabular elapsed/remaining timestamps, and previous/play/next controls.
- Shared artwork, play, and next elements fly between layouts while secondary parts stagger in and out with vertical rise and 2 px blur.
- All continuous animations (shell spring, shared-element flight, artwork slide/blur/crossfade, play/pause glyph morph, waveform cut/stretch, level bars, restart glide, pull-to-collapse) run via DrawingSurface + InvalidatePaint and imperative SetStyleOverride with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Shared artwork, play, and next elements fly between layouts while secondary parts stagger in and out with vertical rise and 2 px blur.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### NowPlaying

Animated album bar & live audio visualizer pill.

````csharp
using AwA.Arc.Special;

new NowPlaying();
````

## Related

- [Voice orb](https://awaui.com/arc/components/voice-orb.md): Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.
- [Voice recorder](https://awaui.com/arc/components/voice-recorder.md): Interactive audio capture pill with live waveform, review playback, and send.

## Source and validation

- `src/AwA.Arc.Special.Visuals/AudioVideo/NowPlaying.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
