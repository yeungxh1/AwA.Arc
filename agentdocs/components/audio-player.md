# Audio player

> Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media & 3D`
- Class: `AwA.Arc.Audio.AudioPlayer`
- Install package: `AwAUI.Arc.Audio`
- Gallery: https://awaui.com/arc/studio/audio-player
- Canonical markdown: https://awaui.com/arc/components/audio-player.md
- Generated from AwA.Arc `0.3.11`

## Agent selection contract

### Use this when
- Use when you need native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Audio
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Audio.ArcAudioControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new AudioPlayer
{
    Source = AudioSource.FromBytes(track.WavBytes),
    Title = "Harbor lights",
    Subtitle = "Low Static · Night ferry",
    DrawCover = track.DrawCover,
    OnPrevious = PrevTrack,
    OnNext = NextTrack,
    Width = 580f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Cover` | `Bitmap?` | `null` | `set` | `configuration` | Controls the cover setting. |
| `DefaultLoop` | `bool` | `false` | `set` | `configuration` | Controls the default loop behavior or state. |
| `Player` | `IAudioPlayer?` | `null` | `set` | `configuration` | Controls the player setting. |
| `ShowWaveform` | `bool` | `true` | `set` | `configuration` | Renders real PCM WAV amplitude peak bars with drag-to-scrub support. |
| `Source` | `AudioSource?` | `null` | `set` | `configuration` | Audio source loaded from memory bytes, local file or URI. |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Width` | `float` | `460` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `DrawCover` | `Action<DrawingContext, Rect>?` | `null` | `set` | `callback` | Invoked when the draw cover event occurs; inspect the delegate signature for its event payload. |
| `OnNext` | `Action?` | `null` | `set` | `callback` | Invoked when the next event occurs; inspect the delegate signature for its event payload. |
| `OnPrevious` | `Action?` | `null` | `set` | `callback` | Invoked when the previous event occurs; inspect the delegate signature for its event payload. |
| `OnStateChanged` | `Action<AudioPlaybackState>?` | `null` | `set` | `callback` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePlayer` | `IAudioPlayer` | `—` | `get` | `read-only` | Underlying playback engine (AVFoundation on macOS, SimulatedAudioBackend in CI). |
| `IsSimulated` | `bool` | `not extracted` | `get` | `read-only` | Read-only is simulated state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AudioPlaybackState` (enum)

Where a player is in its life: nothing loaded, loading, loaded and paused or playing, at the end, or failed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Loading` | `` | `1` |  |
| `Paused` | `` | `2` |  |
| `Playing` | `` | `3` |  |
| `Ended` | `` | `4` |  |
| `Failed` | `` | `5` |  |

### `AudioSource` (class)

Audio to load: an address, a local file, or encoded bytes in memory (WAV, MP3, FLAC; what plays depends on the backend).

## Implementation notes

Full-featured AwAUI audio player component bridged to any IAudioPlayer (defaulting to CreatePlayer). Renders optional cover art, track title/subtitle, prev/next playlist navigation, play/pause, authentic PCM WAV peak waveform drag-scrubber, elapsed/duration readout, interactive volume bar, mute toggle, loop toggle, and keyboard shortcuts.

## Accessibility and interaction

- Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- Renders optional cover art, track title/subtitle, prev/next playlist navigation, play/pause, authentic PCM WAV peak waveform drag-scrubber, elapsed/duration readout, interactive volume bar, mute toggle, loop toggle, and keyboard shortcuts.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Renders optional cover art, track title/subtitle, prev/next playlist navigation, play/pause, authentic PCM WAV peak waveform drag-scrubber, elapsed/duration readout, interactive volume bar, mute toggle, loop toggle, and keyboard shortcuts.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Night Ferry Playlist — Audible AudioPlayer

Three 24-second synthesized loops from TKCode Arc ('Harbor lights', 'Paper kites', 'Slow orbit') with custom vector album covers, real PCM WAV waveform peak scrubbing, prev/next navigation, volume bar, mute, loop and native AVFoundation audio playback.

````csharp
new AudioPlayer
{
    Source = AudioSource.FromBytes(track.WavBytes),
    Title = "Harbor lights",
    Subtitle = "Low Static · Night ferry",
    DrawCover = track.DrawCover,
    OnPrevious = PrevTrack,
    OnNext = NextTrack,
    Width = 580f,
};
````

### Compact Scrubber Bar

Minimal audio player with ShowWaveform = false and DefaultLoop = true for compact inline playback rows.

````csharp
new AudioPlayer
{
    Source = AudioSource.FromBytes(wavBytes),
    Title = "Slow orbit",
    Subtitle = "Low Static · Compact bar",
    ShowWaveform = false,
    DefaultLoop = true,
    Width = 520f,
};
````

## Related

- [Terminal](https://awaui.com/arc/components/terminal-view.md): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [PDF viewer](https://awaui.com/arc/components/pdf-viewer.md): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Video player](https://awaui.com/arc/components/video-player.md): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- [Graphics 3D](https://awaui.com/arc/components/graphics-3d.md): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source and validation

- `src/AwA.Arc.Audio/AudioPlayer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
