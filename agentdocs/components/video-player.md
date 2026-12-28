# Video player

> Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media & 3D`
- Class: `AwA.Arc.Video.VideoPlayer`
- Install package: `AwAUI.Arc.Video`
- Gallery: https://awaui.com/arc/studio/video-player
- Canonical markdown: https://awaui.com/arc/components/video-player.md
- Generated from AwA.Arc `0.3.11`

## Agent selection contract

### Use this when
- Use when you need zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Video
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Video.ArcVideoControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new VideoPlayer
{
    Title = "Aurora",
    Source = MediaDemoAssets.Aurora,
    Poster = MediaDemoAssets.AuroraPoster,
    TextTracks = [captionEn, captionZhCn, captionZhTw, chapterTrack],
    Width = 700f,
    Height = 394f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CaptionBackgroundOpacity` | `double` | `0.78` | `set` | `configuration` | Opacity of the dark backdrop box behind rendered captions (0–1). |
| `CaptionFontScale` | `double` | `1.0` | `set` | `configuration` | Multiplier for caption text size (0.7–2.0). |
| `Height` | `float` | `382` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `IsLooping` | `bool` | `false` | `set` | `configuration` | Controls whether the component is in the looping state. |
| `Player` | `IVideoPlayer?` | `null` | `set` | `configuration` | Controls the player setting. |
| `Poster` | `Bitmap?` | `null` | `set` | `configuration` | Still frame shown before the first decoded video frame arrives. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Source` | `VideoSource?` | `null` | `set` | `configuration` | Video media source (file, URI or bytes) loaded automatically when set. |
| `Stretch` | `VideoStretchMode` | `Contain` | `set` | `configuration` | Aspect ratio fitting mode: Contain, Cover or Fill. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional title badge overlaid in the top-left corner of the video stage. |
| `Width` | `float` | `680` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `TextTracks` | `IReadOnlyList<VideoTextTrack>?` | `null` | `set` | `data` | WebVTT/SRT captions, subtitles and chapter tracks. |
| `OnStateChanged` | `Action<VideoPlaybackState>?` | `null` | `set` | `callback` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCaptionTrack` | `VideoTextTrack?` | `not extracted` | `get` | `read-only` | Read-only active caption track state exposed by the component. |
| `ActivePlayer` | `IVideoPlayer` | `not extracted` | `get` | `read-only` | Read-only active player state exposed by the component. |
| `Chapters` | `IReadOnlyList<VideoCue>` | `not extracted` | `get` | `read-only` | Read-only chapters state exposed by the component. |
| `CurrentChapter` | `VideoCue?` | `not extracted` | `get` | `read-only` | Read-only current chapter state exposed by the component. |
| `IsSimulated` | `bool` | `not extracted` | `get` | `read-only` | Read-only is simulated state exposed by the component. |
| `State` | `VideoPlaybackState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `VideoSurface`

Full type: `AwA.Arc.Video.VideoSurface`

Video presentation surface powered by AwAUI GpuViewport. Imports zero-copy hardware GPU frames (such as macOS `IOSurface` from MacAvVideoBackend) directly into AwAUI's Metal compositor without native airspace, and gracefully falls back to CPU Bitmap presentation for software/simulated backends and poster frames.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Background` | `Color` | `Color` | `set` | `configuration` | Controls the background setting. |
| `Height` | `float` | `360` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `Player` | `IVideoPlayer?` | `null` | `set` | `configuration` | Controls the player setting. |
| `Poster` | `Bitmap?` | `null` | `set` | `configuration` | Controls the poster setting. |
| `Stretch` | `VideoStretchMode` | `VideoStretchMode.Contain` | `set` | `configuration` | Selects the stretch mode or option. |
| `Width` | `float` | `640` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `RenderPath` | `VideoRenderPath` | `not extracted` | `get` | `read-only` | Read-only render path state exposed by the component. |

#### `VideoRenderPath` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `GpuZeroCopy` | `` | `1` |  |
| `CpuBitmap` | `` | `2` |  |
| `Simulated` | `` | `3` |  |

#### `VideoStretchMode` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Contain` | `` | `0` |  |
| `Cover` | `` | `1` |  |
| `Fill` | `` | `2` |  |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `VideoCue` (record)

Public record used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `` | Stable identifier for the model instance. |
| `Start` | `TimeSpan` | `` | Structured data supplied by the consuming application. |
| `End` | `TimeSpan` | `` | Structured data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Runs` | `IReadOnlyList<VideoCueRun>` | `` | Collection data supplied by the consuming application. |
| `Line` | `double?` | `` | Structured data supplied by the consuming application. |
| `LineIsPercent` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Position` | `double?` | `` | Structured data supplied by the consuming application. |
| `Size` | `double` | `` | Numeric value supplied by the consuming application. |
| `Align` | `VideoCueAlign` | `` | Structured data supplied by the consuming application. |

### `VideoPlaybackState` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Loading` | `` | `1` |  |
| `Paused` | `` | `2` |  |
| `Playing` | `` | `3` |  |
| `Buffering` | `` | `4` |  |
| `Ended` | `` | `5` |  |
| `Failed` | `` | `6` |  |

### `VideoSource` (class)

Video source to load: URI, local file path, or encoded bytes in memory.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DisplayName` | `string?` | `` | Text data supplied by the consuming application. |

### `VideoStretchMode` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Contain` | `` | `0` |  |
| `Cover` | `` | `1` |  |
| `Fill` | `` | `2` |  |

### `VideoTextTrack` (class)

A captions, subtitles, chapters, or descriptions track for VideoPlayer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsEmbedded` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Kind` | `VideoTextTrackKind` | `` | Structured data supplied by the consuming application. |
| `Language` | `string?` | `` | Text data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Source` | `Uri?` | `` | Structured data supplied by the consuming application. |
| `IsDefault` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Text` | `string?` | `` | Text data supplied by the consuming application. |
| `Cues` | `IReadOnlyList<VideoCue>` | `` | Collection data supplied by the consuming application. |
| `Warnings` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `DisplayLabel` | `string` | `` | Text data supplied by the consuming application. |

### `VideoTextTrackKind` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Captions` | `` | `0` |  |
| `Subtitles` | `` | `1` |  |
| `Chapters` | `` | `2` |  |
| `Descriptions` | `` | `3` |  |

## Implementation notes

Full video player component combining VideoSurface, poster image, VideoCaptionLayer, chapter markers and navigation (VideoChapters), drag-scrubbable timeline, volume bar, speed/mute/loop/caption controls, click-to-toggle stage, and keyboard shortcuts (Space/K, J/L, ←/→, M, C).

## Accessibility and interaction

- Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- Full video player component combining VideoSurface, poster image, VideoCaptionLayer, chapter markers and navigation (VideoChapters), drag-scrubbable timeline, volume bar, speed/mute/loop/caption controls, click-to-toggle stage, and keyboard shortcuts (Space/K, J/L, ←/→, M, C).

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Aurora — VideoPlayer with Captions & Chapters

Real 1280×720 H.264 clip (aurora.mp4) with WebP poster, three-language WebVTT captions (English / 简体中文 / 繁體中文), chapter markers (Dawn, Ember, Tide), drag-scrubbable timeline, zero-copy macOS IOSurface video compositing, and keyboard shortcuts (Space/K, J/L, ←/→, M, C).

````csharp
new VideoPlayer
{
    Title = "Aurora",
    Source = MediaDemoAssets.Aurora,
    Poster = MediaDemoAssets.AuroraPoster,
    TextTracks = [captionEn, captionZhCn, captionZhTw, chapterTrack],
    Width = 700f,
    Height = 394f,
};
````

### Real Animated Films — Sintel & Big Buck Bunny

Switch between two Blender Foundation open movie trailers (CC BY 3.0) with real sound, posters, and seamless source switching.

````csharp
new VideoPlayer
{
    Title = "Sintel",
    Source = MediaDemoAssets.Sintel,
    Poster = MediaDemoAssets.SintelPoster,
    Width = 700f,
    Height = 394f,
};
````

### Caption Styling — Text Size & Box Opacity

English captions enabled by default with live sliders controlling CaptionFontScale (0.75x–2.0x) and CaptionBackgroundOpacity (0–1).

````csharp
new VideoPlayer
{
    Title = "Aurora",
    Source = MediaDemoAssets.Aurora,
    Poster = MediaDemoAssets.AuroraPoster,
    TextTracks = [captionEnDefault, captionZhCn, captionZhTw],
    CaptionFontScale = 1.15,
    CaptionBackgroundOpacity = 0.8,
};
````

### Direct VideoSurface & Custom Chrome

Bare VideoSurface driven directly by IVideoPlayer with custom transport buttons and live playback backend / render-path diagnostics.

````csharp
new VideoSurface
{
    Player = player,
    Poster = MediaDemoAssets.AuroraPoster,
    Width = 600f,
    Height = 338f,
};
````

## Related

- [Terminal](https://awaui.com/arc/components/terminal-view.md): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [PDF viewer](https://awaui.com/arc/components/pdf-viewer.md): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Audio player](https://awaui.com/arc/components/audio-player.md): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Graphics 3D](https://awaui.com/arc/components/graphics-3d.md): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source and validation

- `src/AwA.Arc.Video/Controls/VideoPlayer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
