# Image annotator

> Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.ImageAnnotator`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/image-annotator
- Canonical markdown: https://awaui.com/arc/components/image-annotator.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new ImageAnnotator
{
    Pages = [new PageViewerPage("inv-1", "Invoice Page 1", 400f, 520f)],
    DefaultAnnotations = annotations,
    ComparisonBuilder = sel => new Text(sel?.OcrText ?? "Select a region"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ComparisonTitle` | `string` | `"Recognition Result"` | `set` | `configuration` | Heading text for the optional OCR / comparison pane. |
| `ListTitle` | `string` | `"Annotations"` | `set` | `configuration` | Heading text for the annotation list panel. |
| `PageSource` | `IPageSource?` | `null` | `set` | `configuration` | Optional on-demand IPageSource for the embedded PageViewer. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | When true, disables creating, editing, or dragging annotations. |
| `SelectedAnnotationId` | `string?` | `null` | `set` | `configuration` | Controlled selected annotation ID. |
| `ShowAnnotationList` | `bool` | `true` | `set` | `configuration` | Shows the annotation/result list sidebar (default true). |
| `ShowNumbers` | `bool` | `true` | `set` | `configuration` | Shows auto-numbering circular badges next to each annotation (default true). |
| `ViewportHeight` | `float` | `420` | `set` | `configuration` | Height of the image viewport in logical pixels (default 420). |
| `Annotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | `set` | `data` | Controlled annotations list. Leave null for uncontrolled internal state. |
| `DefaultAnnotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | `set` | `data` | Initial annotation shapes. |
| `ExtraLayers` | `IReadOnlyList<PageLayer>?` | `null` | `set` | `data` | Additional overlay layers such as StampWatermarkLayer. |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | `set` | `data` | Page descriptors shown in the viewer canvas. |
| `ComparisonSlot` | `Node?` | `null` | `set` | `slot` | Optional static side-by-side OCR / recognition comparison slot. |
| `AnnotationsChanged` | `Action<IReadOnlyList<ImageAnnotation>>?` | `null` | `set` | `callback` | Invoked whenever annotations change. |
| `ComparisonBuilder` | `Func<ImageAnnotation, Node>?` | `null` | `set` | `callback` | Custom OCR or field-comparison panel synchronized with selection. |
| `OnReady` | `Action<ImageAnnotator>?` | `null` | `set` | `callback` | Invoked once when mounted for programmatic control or testing. |
| `SelectedAnnotationIdChanged` | `Action<string>?` | `null` | `set` | `callback` | Fired whenever canvas or list selection changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveTool` | `AnnotationTool` | `not extracted` | `get` | `read-only` | Read-only active tool state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `Layer` | `ImageAnnotationLayer` | `not extracted` | `get` | `read-only` | Read-only layer state exposed by the component. |
| `Viewer` | `PageViewer?` | `not extracted` | `get` | `read-only` | Read-only viewer state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AnnotationPoint` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `X` | `float` | `` | Numeric value supplied by the consuming application. |
| `Y` | `float` | `` | Numeric value supplied by the consuming application. |

### `AnnotationShapeKind` (enum)

Geometric primitive kind for an ImageAnnotation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rectangle` | `` | `0` |  |
| `Polygon` | `` | `1` |  |
| `Point` | `` | `2` |  |

### `AnnotationTool` (enum)

Active drawing tool inside ImageAnnotator and ImageAnnotationLayer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Select` | `` | `0` |  |
| `Rectangle` | `` | `1` |  |
| `Polygon` | `` | `2` |  |
| `Point` | `` | `3` |  |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `ImageAnnotation` (record)

Portable, NativeAOT-serializable annotation record representing a rectangle, polygon, or point region.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Number` | `int` | `` | Numeric value supplied by the consuming application. |
| `Kind` | `AnnotationShapeKind` | `` | Structured data supplied by the consuming application. |
| `Points` | `IReadOnlyList<AnnotationPoint>` | `` | Collection data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `ColorHex` | `string` | `` | Text data supplied by the consuming application. |
| `PageIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Notes` | `string?` | `` | Text data supplied by the consuming application. |
| `Confidence` | `double?` | `` | Structured data supplied by the consuming application. |
| `OcrText` | `string?` | `` | Text data supplied by the consuming application. |

### `ImageAnnotationLayer` (class)

Interactive PageLayer supporting rectangle, polygon, and point annotations with vertex editing, auto-numbering badges, ReadOnly vs Edit mode, undo/redo stacks, and bidirectional selection sync.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Annotations` | `IReadOnlyList<ImageAnnotation>` | `` | Controlled annotations list. Leave null for uncontrolled internal state. |
| `Tool` | `AnnotationTool` | `` | Active drawing or selection tool. |
| `ReadOnly` | `bool` | `` | When true, disables creating, editing, or dragging annotations. |
| `SelectedId` | `string?` | `` | Currently selected annotation ID, if any. |
| `ShowNumbers` | `bool` | `` | Shows auto-numbering circular badges next to each annotation (default true). |
| `DefaultColorHex` | `string` | `` | Default hex color assigned to newly drawn annotations. |
| `DefaultCategory` | `string` | `` | Default category assigned to newly drawn annotations. |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DraftPolygonPointCount` | `int` | `` | Numeric value supplied by the consuming application. |

### `PageChangedEventArgs` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `NewIndex` | `int` | `` | Numeric value supplied by the consuming application. |

### `PageFitMode` (enum)

Zoom fit strategy for PageViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | The zoom stays where it is set. |
| `Width` | `` | `1` | Pages fill the viewport width (widest page/spread in continuous/two-page, current page in single). |
| `Height` | `` | `2` | Pages fill the viewport height (tallest page in continuous/two-page, current page in single). |
| `Page` | `` | `3` | A whole page (or two-page spread) fits inside the viewport. |

### `PageImage` (class)

A rendered page bitmap returned by RenderAsync.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bitmap` | `Bitmap` | `` | The rendered pixels. |
| `OwnsBitmap` | `bool` | `` | True when the viewer disposes Bitmap after evicting it. |

### `PageInteractionMode` (enum)

Pointer drag behavior for PageViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Select` | `` | `0` | Dragging goes to the page layers (such as text selection). |
| `Pan` | `` | `1` | Dragging pans the view. |

### `PageLayer` (class)

Draws over pages and takes pointer input on them (Layers): highlights, selections, links, annotations. Layers draw in list order over the page bitmap clipped to the page; pointer events go from the last layer to the first until one sets Handled.

### `PageLayoutMode` (enum)

Page arrangement mode for PageViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Single` | `` | `0` | Only the current page; moving between pages swaps it. |
| `Continuous` | `` | `1` | All pages in one vertical scrolling column. |
| `TwoPage` | `` | `2` | Two pages side by side per spread row in a scrolling column. |

### `PageRenderScheduler` (class)

Viewport-virtualized LRU render scheduler for PageViewer (1:1 port of `TKCode.Arc/Media/PageViewer/PageRenderScheduler.cs`): Requests only visible pages ± 1, prioritized nearest to the viewport center. Caps whole-page base bitmaps at MaxBasePixels (16 MP) and requests a viewport detail region at high zoom. Defers high-resolution re-renders during active zoom/scroll for SettleDelay (120 ms) while stretching cached bitmaps. Maintains a strict byte-budgeted LRU cache that never evicts bitmaps currently drawn on visible pages. Zero idle timers: settle timers run strictly as one-shots during active zoom/detail-scroll and auto-cancel on Reset.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SettleDelay` | `TimeSpan` | `` | Settle delay before requesting sharper bitmaps after zoom/detail-scroll stops (default 120 ms). |
| `EnableProgressiveThumbnails` | `bool` | `` | When true (or when ThumbnailLoader is set), fetches low-res progressive thumbnails before full-res pages. |
| `ThumbnailMaxDimension` | `int` | `` | Maximum pixel dimension for progressive downsampled thumbnails (default 256). |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `` | Optional custom progressive thumbnail loader hook invoked before full page renders. |
| `HasError` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `FailedPageCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `LastErrorMessage` | `string?` | `` | Text data supplied by the consuming application. |
| `IsLoading` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CachedBytes` | `long` | `` | Numeric value supplied by the consuming application. |
| `CachedCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RunningCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `QueuedCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `CompletedRenderCount` | `int` | `` | Total completed renders for diagnostics/testing. |
| `Budget` | `long` | `` | Byte budget for owned bitmaps in the LRU cache. |

### `PageViewer` (class)

Multi-page document and image viewer (1:1 port of official `TKCode.Arc/Media/PageViewer`). Supports Single-page, Continuous-scroll, and Two-page spread layouts; Fit-Width / Fit-Height / Fit-Page / Actual-Size / custom Zoom (25%–400% default, configurable) with wheel-zoom about the pointer; page jump input and Prev/Next buttons; 0°/90°/180°/270° page rotation; crisp white paper sheets with realistic elevation shadows on a neutral canvas backdrop in both Light and Dark OKLCH themes; IPageSource / ImagePageSource and PageLayer overlays; and a retained DrawingSurface presenter with O(log n) viewport virtualization and byte-budgeted LRU render cache causing zero per-frame DOM rebuilds during continuous scroll &amp; zoom.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `` | Ordered collection of document pages. |
| `PageSource` | `IPageSource?` | `` | Optional on-demand page source (wins over ItemsSource and Pages). |
| `ItemsSource` | `IEnumerable?` | `` | Optional collection of pictures (Bitmap, PageImage, or PageViewerPage). |
| `CurrentPage` | `int?` | `` | Controlled zero-based current page index. |
| `DefaultPage` | `int` | `` | Initial uncontrolled zero-based page index. |
| `CurrentPageChanged` | `Action<int>?` | `` | Invoked when the current page changes. |
| `OnPageChanged` | `Action<PageChangedEventArgs>?` | `` | Optional rich page-change event with old and new page indices. |
| `Zoom` | `double?` | `` | Controlled zoom factor (1.0 = 100%, clamped to [MinZoom, MaxZoom]). |
| `DefaultZoom` | `double` | `` | Initial uncontrolled zoom factor (default 1.0). |
| `MinZoom` | `double` | `` | Smallest allowed zoom factor (default 0.25 = 25%). |
| `MaxZoom` | `double` | `` | Largest allowed zoom factor (default 4.0 = 400%). |
| `ZoomChanged` | `Action<double>?` | `` | Invoked when zoom changes. |
| `LayoutMode` | `PageLayoutMode?` | `` | Controlled layout mode (Single, Continuous, or TwoPage). |
| `DefaultLayoutMode` | `PageLayoutMode` | `` | Initial uncontrolled layout mode (default Single). |
| `LayoutModeChanged` | `Action<PageLayoutMode>?` | `` | Invoked when layout mode changes. |
| `FitMode` | `PageFitMode?` | `` | Controlled fit mode (None, Width, Height, or Page). |
| `DefaultFitMode` | `PageFitMode` | `` | Initial uncontrolled fit mode (default None). |
| `FitModeChanged` | `Action<PageFitMode>?` | `` | Invoked when fit mode changes. |
| `InteractionMode` | `PageInteractionMode?` | `` | Controlled pointer interaction mode (Select or Pan). |
| `DefaultInteractionMode` | `PageInteractionMode` | `` | Initial uncontrolled interaction mode (default Select). |
| `InteractionModeChanged` | `Action<PageInteractionMode>?` | `` | Invoked when interaction mode changes. |
| `Rotation` | `int?` | `` | Controlled page rotation in degrees (0, 90, 180, or 270). |
| `DefaultRotation` | `int` | `` | Initial uncontrolled page rotation in degrees (default 0). |
| `RotationChanged` | `Action<int>?` | `` | Invoked when rotation changes. |
| `ShowToolbar` | `bool` | `` | Shows the top viewer toolbar (default true). |
| `ShowRotationControls` | `bool` | `` | Shows rotate CCW / CW buttons in the toolbar (default true). |
| `ViewportHeight` | `float` | `` | Viewport height in logical pixels (default 380). |
| `RenderCacheBytes` | `long` | `` | Byte budget for the LRU rendered page bitmap cache (default 192 MB). |
| `ToolbarStart` | `Node?` | `` | Optional content at the left end of the toolbar. |
| `ToolbarEnd` | `Node?` | `` | Optional content at the right end of the toolbar. |
| `LeadingPane` | `Node?` | `` | Optional side panel to the left of the page viewport. |
| `ContentOverlay` | `Node?` | `` | Optional floating overlay placed above the viewport. |
| `ErrorMessage` | `string?` | `` | Optional error message shown as an accessible error state with retry action. |
| `OnRetry` | `Action?` | `` | Optional callback invoked when clicking Retry on the error banner. |
| `EnableProgressiveThumbnails` | `bool` | `` | Enables progressive downsampled thumbnail caching before full-resolution page renders. |
| `ThumbnailMaxDimension` | `int` | `` | Maximum pixel dimension for progressive thumbnails (default 256). |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `` | Optional custom thumbnail loader hook cached inside the scheduler's LRU budget. |
| `MotionLevel` | `ArcMotionLevel?` | `` | Optional motion preference override (defaults to theme ArcMotionLevel). |
| `OnReady` | `Action<PageViewer>?` | `` | Invoked once on mount with this PageViewer instance for imperative control. |
| `Class` | `string?` | `` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `` | Collection data supplied by the consuming application. |
| `PageCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `ActivePage` | `int` | `` | Numeric value supplied by the consuming application. |
| `ActiveZoom` | `double` | `` | Numeric value supplied by the consuming application. |
| `DisplayZoom` | `double` | `` | Numeric value supplied by the consuming application. |
| `ActiveRotation` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsLoading` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `HasError` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `FailedPageCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsPanning` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ScrollOffset` | `Point` | `` | Structured data supplied by the consuming application. |
| `VisibleRange` | `ValueTuple<int, int>` | `` | Structured data supplied by the consuming application. |
| `Layers` | `IReadOnlyList<PageLayer>` | `` | Collection data supplied by the consuming application. |
| `LayoutEngine` | `PageLayoutEngine` | `` | Structured data supplied by the consuming application. |
| `RenderScheduler` | `PageRenderScheduler` | `` | Structured data supplied by the consuming application. |
| `BuildCount` | `int` | `` | Number of times Build has executed (verifies 0 per-frame DOM rebuilds). |
| `PaintCount` | `int` | `` | Number of times the retained DrawingSurface has painted. |
| `LastPaintedPageCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `MaterializedOverlayCount` | `int` | `` | Number of materialized virtualized page overlay slots in the last build. |
| `IsAnimating` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `PageViewerPage` (record)

One document page displayed inside PageViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string?` | `` | Display title shown in the UI. |
| `Width` | `float` | `` | Pages fill the viewport width (widest page/spread in continuous/two-page, current page in single). |
| `Height` | `float` | `` | Pages fill the viewport height (tallest page in continuous/two-page, current page in single). |
| `Content` | `Node?` | `` | Structured data supplied by the consuming application. |
| `Image` | `Bitmap?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Standalone image annotation workbench reusing PageViewer and ImageAnnotationLayer. Supports image zoom/pan, rectangle / polygon / point drawing &amp; vertex editing, auto-numbering badges, bidirectional selection sync with the annotation/result list, read-only vs edit mode, undo/redo, AOT-safe JSON serialization, and an extensible side-by-side OCR / recognition comparison slot.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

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

### Annotator with OCR sync

Draw rectangles, polygons, and points with undo/redo, JSON export, and bidirectional selection sync to a side comparison panel.

````csharp
new ImageAnnotator
{
    Pages = [new PageViewerPage("inv-1", "Invoice Page 1", 400f, 520f)],
    DefaultAnnotations = annotations,
    ComparisonBuilder = sel => new Text(sel?.OcrText ?? "Select a region"),
};
````

### StampWatermarkLayer overlay

Compose preset text/seal stamps on top of PageViewer or ImageAnnotator via ExtraLayers.

````csharp
var stamps = new StampWatermarkLayer();
stamps.AddItem(StampPresets.Confidential(x: 90f, y: 120f, StampPageRule.AllPages));
stamps.AddItem(StampPresets.Approved(x: 200f, y: 310f, StampPageRule.SinglePage, pageIndex: 0));

new ImageAnnotator
{
    Pages = pages,
    ExtraLayers = [stamps],
};
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](https://awaui.com/arc/components/barcode.md): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source and validation

- `src/AwA.Arc.Extras/Media/ImageAnnotator.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
