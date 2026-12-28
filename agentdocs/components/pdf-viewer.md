# PDF viewer

> Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media & 3D`
- Class: `AwA.Arc.Pdf.PdfViewer`
- Install package: `AwAUI.Arc.Pdf`
- Gallery: https://awaui.com/arc/studio/pdf-viewer
- Canonical markdown: https://awaui.com/arc/components/pdf-viewer.md
- Generated from AwA.Arc `0.3.11`

## Agent selection contract

### Use this when
- Use when you need full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Pdf
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Pdf.ArcPdfControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
var doc = new SimulatedPdfDocument(pageCount: 6);
new PdfViewer
{
    Document = doc,
    ShowToolbar = true,
    ShowSidebar = true,
    Width = 760f,
    Height = 520f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowManualBoxAnnotation` | `bool` | `false` | `set` | `configuration` | Enables interactive manual rectangle annotation drawing and the toolbar draw-box toggle. |
| `DefaultBoxFillColor` | `Color?` | `null` | `set` | `configuration` | Default fill color for box annotations when FillColor is null. |
| `DefaultBoxStrokeColor` | `Color?` | `null` | `set` | `configuration` | Default stroke color for box annotations when StrokeColor is null. |
| `DefaultInteractionMode` | `PdfInteractionMode` | `PdfInteractionMode.SelectText` | `set` | `configuration` | Initial canvas interaction mode (SelectText or DrawBox). |
| `DefaultLayoutMode` | `PdfLayoutMode` | `PdfLayoutMode.Single` | `set` | `configuration` | Initial page layout mode (Single or Continuous). |
| `Document` | `PdfDocument?` | `null` | `set` | `configuration` | Opened PDF document instance (SimulatedPdfDocument or native PDFium backend). |
| `ErrorKind` | `PdfErrorKind?` | `null` | `set` | `configuration` | Controls the error kind setting. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's error message content. |
| `Height` | `float` | `640` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `SelectedAnnotationId` | `string?` | `null` | `set` | `configuration` | Optional controlled selected box annotation id. |
| `ShowSidebar` | `bool` | `true` | `set` | `configuration` | Displays collapsible Thumbnails / Outline navigation pane. |
| `ShowToolbar` | `bool` | `true` | `set` | `configuration` | Displays page navigation, zoom, rotation and search toolbar. |
| `Source` | `PdfSource?` | `null` | `set` | `configuration` | Controls the source setting. |
| `Width` | `float` | `920` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `BoxAnnotations` | `IReadOnlyList<PdfBoxAnnotation>?` | `null` | `set` | `data` | External/programmatic box annotations to display on pages (e.g., OCR bounding boxes). |
| `OnBoxAnnotationAdded` | `Action<PdfBoxAnnotation>?` | `null` | `set` | `callback` | Invoked when a user finishes drawing a new box annotation manually. |
| `OnBoxAnnotationRemoved` | `Action<PdfBoxAnnotation>?` | `null` | `set` | `callback` | Invoked when a manual box annotation is removed. |
| `OnBoxAnnotationSelected` | `Action<PdfBoxAnnotation>?` | `null` | `set` | `callback` | Invoked when the selected box annotation changes (or is cleared with `null`). |
| `OnExternalLinkClick` | `Action<Uri>?` | `null` | `set` | `callback` | Invoked when a safe-scheme external URI link is activated. |
| `OnPageChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked after page changes; inspect the delegate signature for the updated value or event payload. |
| `OnPasswordSubmit` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the password submit event occurs; inspect the delegate signature for its event payload. |
| `OnSelectionChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveAnnotationId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active annotation id state exposed by the component. |
| `ActiveMatchIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active match index state exposed by the component. |
| `AllBoxAnnotations` | `IReadOnlyList<PdfBoxAnnotation>` | `not extracted` | `get` | `read-only` | All box annotations currently shown (external BoxAnnotations followed by manual annotations). |
| `CurrentFitMode` | `PdfFitMode` | `not extracted` | `get` | `read-only` | Read-only current fit mode state exposed by the component. |
| `CurrentInteractionMode` | `PdfInteractionMode` | `not extracted` | `get` | `read-only` | Read-only current interaction mode state exposed by the component. |
| `CurrentLayoutMode` | `PdfLayoutMode` | `not extracted` | `get` | `read-only` | Read-only current layout mode state exposed by the component. |
| `CurrentPageIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current page index state exposed by the component. |
| `CurrentZoom` | `double` | `not extracted` | `get` | `read-only` | Read-only current zoom state exposed by the component. |
| `ManualBoxAnnotations` | `IReadOnlyList<PdfBoxAnnotation>` | `not extracted` | `get` | `read-only` | Read-only manual box annotations state exposed by the component. |
| `Outline` | `IReadOnlyList<PdfOutlineItem>` | `not extracted` | `get` | `read-only` | Read-only outline state exposed by the component. |
| `RotationDegrees` | `int` | `not extracted` | `get` | `read-only` | Read-only rotation degrees state exposed by the component. |
| `SearchMatches` | `IReadOnlyList<PdfSearchMatch>` | `not extracted` | `get` | `read-only` | Read-only search matches state exposed by the component. |
| `SelectedText` | `string` | `not extracted` | `get` | `read-only` | Read-only selected text state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `PdfBoxAnnotation` (record)

A rectangular box annotation anchored in PDF page coordinates (matching Bounds and PdfPageText character rectangles), suitable for displaying OCR bounding boxes or manually drawn user regions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `PageIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Bounds` | `Rect` | `` | Structured data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `StrokeColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `FillColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `StrokeWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `Tag` | `object?` | `` | Structured data supplied by the consuming application. |

### `PdfDestination` (record)

Public record used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `PointInPage` | `Point?` | `` | Structured data supplied by the consuming application. |

### `PdfDocument` (class)

An open PDF document providing page sizes, raster rendering, labels, outline, text extraction, and links.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PageCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Info` | `PdfDocumentInfo` | `` | Structured data supplied by the consuming application. |

### `PdfDocumentInfo` (record)

Public record used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `` | Display title shown in the UI. |
| `Author` | `string?` | `` | Text data supplied by the consuming application. |
| `Subject` | `string?` | `` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `` | Text data supplied by the consuming application. |
| `Creator` | `string?` | `` | Text data supplied by the consuming application. |
| `Producer` | `string?` | `` | Text data supplied by the consuming application. |
| `Created` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |
| `Modified` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |

### `PdfErrorKind` (enum)

Why a PDF could not be opened.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `BackendUnavailable` | `` | `0` |  |
| `NotFound` | `` | `1` |  |
| `Network` | `` | `2` |  |
| `Corrupt` | `` | `3` |  |
| `Unsupported` | `` | `4` |  |
| `PasswordRequired` | `` | `5` |  |
| `Aborted` | `` | `6` |  |

### `PdfFitMode` (enum)

Automatic viewport fit mode for PdfViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Custom` | `` | `0` | Uses the caller's explicit zoom factor. |
| `FitWidth` | `` | `1` | Scales pages so page width fits the stage width. |
| `FitPage` | `` | `2` | Scales pages so an entire page fits within the stage viewport. |

### `PdfInteractionMode` (enum)

Pointer interaction mode on the PdfViewer page canvas.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SelectText` | `` | `0` | Pointer drags select page text; clicking an existing box annotation selects it. |
| `DrawBox` | `` | `1` | Pointer drags draw a new rectangular PdfBoxAnnotation on the active page. |

### `PdfLayoutMode` (enum)

Page layout mode for PdfViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Single` | `` | `0` | Displays one page centered in the viewport. |
| `Continuous` | `` | `1` | Stacks pages vertically inside a scrollable continuous viewport. |

### `PdfOutlineItem` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Destination` | `PdfDestination?` | `` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<PdfOutlineItem>` | `` | Collection data supplied by the consuming application. |

### `PdfSearchMatch` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `` | Numeric value supplied by the consuming application. |
| `Rects` | `Rect[]` | `` | Collection data supplied by the consuming application. |
| `Bounds` | `Rect` | `` | Structured data supplied by the consuming application. |

### `PdfSource` (class)

A PDF input source: file path, in-memory bytes, stream factory, or absolute URI.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `PdfSourceKind` | `` | Structured data supplied by the consuming application. |
| `FilePath` | `string?` | `` | Text data supplied by the consuming application. |
| `Bytes` | `ReadOnlyMemory<byte>` | `` | Structured data supplied by the consuming application. |
| `OpenStream` | `Func<Stream>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Uri` | `Uri?` | `` | Structured data supplied by the consuming application. |
| `DisplayName` | `string?` | `` | Text data supplied by the consuming application. |

### `PdfSourceKind` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `File` | `` | `0` |  |
| `Bytes` | `` | `1` |  |
| `Stream` | `` | `2` |  |
| `Uri` | `` | `3` |  |

## Implementation notes

Full-featured PDF viewer component for AwAUI supporting page rendering, thumbnails sidebar, outline/TOC navigation, NFKC/whole-word full-document search with highlights, text selection, internal &amp; safe-scheme external links (PdfLinkPolicy), zoom/rotation, and password prompt state.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Full-featured PDF viewer component for AwAUI supporting page rendering, thumbnails sidebar, outline/TOC navigation, NFKC/whole-word full-document search with highlights, text selection, internal &amp; safe-scheme external links (PdfLinkPolicy), zoom/rotation, and password prompt state.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive PDF Document Viewer

Multi-page PDF viewer with thumbnails & outline sidebar, full-document search highlights, quick page jumps, zoom/rotation controls and safe external link policy.

````csharp
var doc = new SimulatedPdfDocument(pageCount: 6);
new PdfViewer
{
    Document = doc,
    ShowToolbar = true,
    ShowSidebar = true,
    Width = 760f,
    Height = 520f,
};
````

## Related

- [Terminal](https://awaui.com/arc/components/terminal-view.md): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [Audio player](https://awaui.com/arc/components/audio-player.md): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Video player](https://awaui.com/arc/components/video-player.md): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- [Graphics 3D](https://awaui.com/arc/components/graphics-3d.md): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source and validation

- `src/AwA.Arc.Pdf/Viewer/PdfViewer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
