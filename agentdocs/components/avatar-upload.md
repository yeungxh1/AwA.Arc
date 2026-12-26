# Avatar upload

> Circular profile photo uploader with upload progress ring and interactive 256px drag-pan & zoom crop editor.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.Pro.AvatarUpload`
- Install package: `AwAUI.Arc.Pro`
- Gallery: https://awaui.com/arc/core/avatar-upload
- Canonical markdown: https://awaui.com/arc/components/avatar-upload.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/avatar-upload (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need circular profile photo uploader with upload progress ring and interactive 256px drag-pan & zoom crop editor.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Pro;

new AvatarUpload
{
    Name = "Profile photo",
    DisplayName = "Jasmine Brooks",
    ShowDemoControls = true,
    OnSave = crop => SaveAvatar(crop),
    OnRemove = () => ClearAvatar(),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.Pro

<AvatarUpload Name="Profile photo"
              DisplayName="Jasmine Brooks"
              ShowDemoControls="true"
              OnSave="crop => SaveAvatar(crop)" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accept` | `string?` | `null` | `set` | `configuration` | Comma-separated accepted MIME types / extensions (e.g. `image/png,.jpg`); null uses default image types. |
| `AllowRemove` | `bool` | `true` | `set` | `configuration` | Controls visibility of the Remove action while a photo is set. |
| `DefaultHasPhoto` | `bool` | `true` | `set` | `configuration` | Whether the component starts with a default sample portrait photo (true by default for backward compatibility). |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional `TKCode.Arc` description override; takes precedence over HelperText when set. |
| `DisplayName` | `string?` | `null` | `set` | `configuration` | Person's display name; computes 1–2 uppercase initials automatically when set. |
| `FailNextUpload` | `bool` | `false` | `set` | `configuration` | Forces the next simulated upload attempt to fail (backward-compatible test/demo hook). |
| `HelperText` | `string` | `"PNG, JPG or WebP, up to 5 MB"` | `set` | `configuration` | Helper line shown below the title (default backward-compatible copy). |
| `Initials` | `string` | `"JB"` | `set` | `configuration` | Explicit fallback initials shown when no photo is present and DisplayName is unset. |
| `JpegQuality` | `int` | `92` | `set` | `configuration` | JPEG output quality 1..100 (92 by default). |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional `TKCode.Arc` alias for Name; takes precedence when non-null. |
| `Labels` | `AvatarUploadLabels?` | `English defaults` | `set` | `configuration` | Localizes every visible button, validation message, and polite live announcement. |
| `MaxFileSize` | `long?` | `10485760` | `set` | `configuration` | Maximum accepted file size in bytes (10 MB by default; null for unlimited). |
| `MaxZoom` | `double` | `4.0` | `set` | `configuration` | Maximum cropper zoom relative to covering zoom. |
| `MotionLevel` | `ArcMotionLevel?` | `null (theme)` | `set` | `configuration` | Optional per-instance Full / Reduced / Off motion override. |
| `Name` | `string` | `"Profile photo"` | `set` | `configuration` | Heading shown beside the avatar circle (alias of Label). |
| `OutputFormat` | `AvatarImageFormat` | `AvatarImageFormat.Auto` | `set` | `configuration` | Output format for saved payloads (Auto by default). |
| `OutputSize` | `int` | `512` | `set` | `configuration` | Square output pixel side recorded in saved AvatarUploadRequest (512 by default). |
| `ShowDemoControls` | `bool` | `false` | `set` | `configuration` | Displays the sample photo switcher and upload failure simulation controls below the main card. |
| `Size` | `double` | `96` | `set` | `configuration` | Diameter of the circular display stage in logical pixels (96 px by default). |
| `Source` | `Bitmap?` | `null` | `set` | `configuration` | Optional external Bitmap image to display in the circle. |
| `Presets` | `IReadOnlyList<AvatarUploadPreset>?` | `null` | `set` | `data` | Custom curated presets replacing the built-in 4 portraits when non-empty. |
| `ImageDecoder` | `Func<byte[], Bitmap>?` | `null` | `set` | `callback` | Optional decoder used by LoadBytesAsync to turn image bytes into a Bitmap. |
| `OnCropped` | `Action<AvatarUploadRequest>?` | `null` | `set` | `callback` | Raised with the full AvatarUploadRequest as soon as framing is confirmed (before upload). |
| `OnFileRejected` | `Action<string, AvatarUploadRejection>?` | `null` | `set` | `callback` | Raised when a file is refused due to type, size, or unreadable content. |
| `OnReady` | `Action<AvatarUpload>?` | `null` | `set` | `callback` | Raised once after initial mount with this component instance for imperative control or testing. |
| `OnRemove` | `Action?` | `null` | `set` | `callback` | Raised when the current photo is removed. |
| `OnSave` | `Action<AvatarUploadCrop>?` | `null` | `set` | `callback` | Raised with the committed crop transform after saving/uploading succeeds. |
| `OnStateChanged` | `Action<AvatarUploadState>?` | `null` | `set` | `callback` | Raised whenever State transitions. |
| `UploadHandler` | `Func<AvatarUploadRequest, IProgress<double>, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async upload handler reporting 0..1 progress with cancellation and Retry support. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Total number of times Build has executed (used to verify zero per-frame DOM rebuilds). |
| `CurrentDragGridAlpha` | `double` | `not extracted` | `get` | `read-only` | Read-only current drag grid alpha state exposed by the component. |
| `CurrentHoverScrim` | `double` | `not extracted` | `get` | `read-only` | Read-only current hover scrim state exposed by the component. |
| `CurrentInsetScale` | `double` | `not extracted` | `get` | `read-only` | Read-only current inset scale state exposed by the component. |
| `CurrentOffsetX` | `double` | `not extracted` | `get` | `read-only` | Read-only current offset x state exposed by the component. |
| `CurrentOffsetY` | `double` | `not extracted` | `get` | `read-only` | Read-only current offset y state exposed by the component. |
| `CurrentPresetIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current preset index state exposed by the component. |
| `CurrentSettlePulse` | `double` | `not extracted` | `get` | `read-only` | Read-only current settle pulse state exposed by the component. |
| `CurrentStretchX` | `double` | `not extracted` | `get` | `read-only` | Read-only current stretch x state exposed by the component. |
| `CurrentStretchY` | `double` | `not extracted` | `get` | `read-only` | Read-only current stretch y state exposed by the component. |
| `CurrentZoom` | `double` | `not extracted` | `get` | `read-only` | Read-only current zoom state exposed by the component. |
| `EffectiveInitials` | `string` | `not extracted` | `get` | `read-only` | Effective initials displayed in the empty disc (empty string renders the Lucide User glyph). |
| `ErrorMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only error message state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active animation timer state exposed by the component. |
| `HasPhoto` | `bool` | `not extracted` | `get` | `read-only` | Read-only has photo state exposed by the component. |
| `IsDragOver` | `bool` | `not extracted` | `get` | `read-only` | Read-only is drag over state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `Progress` | `double` | `not extracted` | `get` | `read-only` | Read-only progress state exposed by the component. |
| `State` | `AvatarUploadState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |
| `StatusText` | `string` | `not extracted` | `get` | `read-only` | Read-only status text state exposed by the component. |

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

### `AvatarImageFormat` (enum)

Encoded output format for a framed picture saved by AvatarUpload.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | PNG inputs (and unknown inputs) stay PNG; other inputs save as JPEG. |
| `Png` | `` | `1` | Always PNG, preserving alpha transparency. |
| `Jpeg` | `` | `2` | Always JPEG at JpegQuality. |

### `AvatarUploadCrop` (record)

Result committed by AvatarUpload after framing and zooming.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Zoom` | `double` | `` | Accessible name of the zoom slider. |
| `OffsetX` | `double` | `` | Numeric value supplied by the consuming application. |
| `OffsetY` | `double` | `` | Numeric value supplied by the consuming application. |
| `PresetIndex` | `int` | `` | Numeric value supplied by the consuming application. |

### `AvatarUploadLabels` (class)

Every word an AvatarUpload displays or announces politely to assistive technologies. Replace this object to localize or customize copy, matching official `TKCode.Arc.AvatarUploadLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Upload` | `string` | `` | Pick button label when no picture is set. |
| `Change` | `string` | `` | Pick button label when a picture is already set. |
| `Remove` | `string` | `` | Button that removes the current picture. |
| `Save` | `string` | `` | Crop editor confirm button label. |
| `Cancel` | `string` | `` | Crop editor cancel button label, and discard button on failed upload. |
| `Retry` | `string` | `` | Button that retries a failed upload. |
| `CancelUpload` | `string` | `` | Button that aborts an in-flight upload. |
| `DropHint` | `string` | `` | Status line shown while a file is dragged over the field. |
| `Uploading` | `Func<int, string>` | `` | Status line during upload from integer percentage: "Uploading 42%". |
| `UploadFailed` | `string` | `` | Fallback error when an upload fails without a specific message. |
| `Uploaded` | `string` | `` | Polite announcement after a successful upload. |
| `Removed` | `string` | `` | Polite announcement after removing the picture. |
| `WrongType` | `Func<string, string>` | `` | Refused file message when default types apply. |
| `WrongTypeOf` | `Func<string, string, string>` | `` | Refused file message when a custom Accept list is active. |
| `TooLarge` | `Func<string, string, string>` | `` | Refused oversized file message from file name and formatted limit. |
| `Unreadable` | `Func<string, string>` | `` | Refused unreadable file message. |
| `Picture` | `string` | `` | Accessible name of the circular avatar stage. |
| `CropArea` | `string` | `` | Accessible name of the circular crop stage. |
| `CropHelp` | `string` | `` | Accessible keyboard instructions for the crop stage. |
| `Zoom` | `string` | `` | Accessible name of the zoom slider. |
| `ZoomIn` | `string` | `` | Accessible name of the zoom-in button. |
| `ZoomOut` | `string` | `` | Accessible name of the zoom-out button. |
| `DragHint` | `string` | `` | Subtle pill hint displayed at the bottom of the cropper stage. |

### `AvatarUploadPreset` (record)

Curated vector portrait preset for sample switching and zero-asset demos.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Initials` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Bg` | `Color` | `` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `` | Structured data supplied by the consuming application. |
| `Highlight` | `Color` | `` | Structured data supplied by the consuming application. |

### `AvatarUploadRejection` (enum)

Reason an AvatarUpload refused a file.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Type` | `` | `0` | The file is not an accepted image format (checked by magic bytes before extension). |
| `Size` | `` | `1` | The file exceeds MaxFileSize. |
| `Unreadable` | `` | `2` | Refused unreadable file message. |

### `AvatarUploadRequest` (class)

Framed avatar payload delivered to OnCropped and UploadHandler.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Crop` | `AvatarUploadCrop` | `` | Committed crop transform parameters (zoom, pan, preset index, label). |
| `SourceRect` | `Rect` | `` | Source pixel square cut from the working image. |
| `FileName` | `string?` | `` | Original file name when loaded from a file or byte payload. |
| `ContentType` | `string` | `` | `image/png` or `image/jpeg` output MIME type. |
| `Bytes` | `byte[]` | `` | Optional encoded image bytes when available. |
| `Image` | `Bitmap?` | `` | Optional cropped Bitmap when framing a bitmap image. |
| `SuggestedFileName` | `string` | `` | Text data supplied by the consuming application. |

### `AvatarUploadState` (enum)

Lifecycle state of an AvatarUpload control, matching official `TKCode.Arc`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Empty` | `` | `0` | No picture: the field invites a pick, drop, or sample selection. |
| `Editing` | `` | `1` | A picture is currently being framed inside the circular cropper. |
| `Uploading` | `` | `2` | Status line during upload from integer percentage: "Uploading 42%". |
| `Done` | `` | `3` | The field displays its committed avatar picture. |
| `Failed` | `` | `4` | The upload failed; the previous picture is preserved on cancel and retry is offered. |

## Implementation notes

Official 1:1 Arc Pro circular avatar uploader and in-place cropper matching `TKCode.Arc/Editors/AvatarUpload`. Features a retained DrawingSurface circular display stage (initials or Lucide user glyph fallback, hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid, iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0, and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).

Use AvatarUpload in account profiles, team member forms, and workspace settings. Pair DisplayName for automatic initials fallback, supply UploadHandler to drive the radial progress ring from real network progress with built-in Cancel and Retry recovery, and rely on magic-byte validation to reject misnamed files before decoding.

## Accessibility and interaction

- Features a retained DrawingSurface circular display stage (initials or Lucide user glyph fallback, hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid, iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0, and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).

## Motion

- Features a retained DrawingSurface circular display stage (initials or Lucide user glyph fallback, hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid, iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0, and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).

## Responsive and platform behavior

- Features a retained DrawingSurface circular display stage (initials or Lucide user glyph fallback, hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid, iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0, and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

Hover the avatar to reveal the camera scrim and click to open the 256 px circular cropper. Drag past an edge to feel rubber-band resistance and damped-spring snap-back, scroll or use +/- to zoom, use arrow keys (+ Shift) to nudge, and test real size/PDF magic-byte rejections or upload failure retry.

````csharp
using AwA.Arc.Pro;

new AvatarUpload
{
    Name = "Profile photo",
    DisplayName = "Jasmine Brooks",
    ShowDemoControls = true,
    OnSave = crop => SaveAvatar(crop),
    OnRemove = () => ClearAvatar(),
};
````

`.awaui` form:

````xml
@using AwA.Arc.Pro

<AvatarUpload Name="Profile photo"
              DisplayName="Jasmine Brooks"
              ShowDemoControls="true"
              OnSave="crop => SaveAvatar(crop)" />
````

### Empty states, initials & sizing

With no photo set, the circular stage renders a dashed drop ring with automatic two-letter initials derived from DisplayName, or a crisp Lucide user glyph when no name is provided. Set AllowRemove to false for required avatars and customize Size for compact settings rows.

````csharp
// Initials computed automatically from DisplayName
new AvatarUpload
{
    Name = "Team lead",
    DisplayName = "Ada Lovelace",
    DefaultHasPhoto = false,
};

// Person glyph fallback when neither DisplayName nor Initials is set
new AvatarUpload
{
    Name = "Guest avatar",
    Initials = "",
    DefaultHasPhoto = false,
    Size = 72,
    AllowRemove = false,
};
````

### Localization & motion levels

Supply AvatarUploadLabels to translate every button, validation error, cropper instruction, and polite screen-reader announcement. Switch between Full, Reduced, and Off motion to verify reduced crossfades and zero-timer instant snaps.

````csharp
new AvatarUpload
{
    Label = "Photo de profil",
    DisplayName = "Camille Laurent",
    MotionLevel = ArcMotionLevel.Reduced,
    Labels = new AvatarUploadLabels
    {
        Upload = "Importer une photo",
        Change = "Modifier",
        Remove = "Supprimer",
        Save = "Enregistrer",
        Cancel = "Annuler",
        Retry = "Réessayer",
        CancelUpload = "Annuler l’envoi",
        Uploading = pct => $"Envoi {pct}%",
        Uploaded = "Photo mise à jour",
        Removed = "Photo supprimée",
        DragHint = "Glisser pour recadrer",
    },
};
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source and validation

- `src/AwA.Arc.Pro/Editors/AvatarUpload.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
