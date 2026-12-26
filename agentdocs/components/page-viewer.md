# Page viewer

> Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.PageViewer`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/page-viewer
- Canonical markdown: https://awaui.com/arc/components/page-viewer.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/page-viewer (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.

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
new PageViewer
{
    Pages = specPages,
    DefaultLayoutMode = PageLayoutMode.Continuous,
    ViewportHeight = 420f,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
<PageViewer Pages="@specPages" DefaultLayoutMode="PageLayoutMode.Continuous" ViewportHeight="420" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentPage` | `int?` | `null` | `set` | `configuration` | Controlled zero-based current page index. |
| `DefaultFitMode` | `PageFitMode` | `PageFitMode.None` | `set` | `configuration` | Initial uncontrolled fit mode (default None). |
| `DefaultInteractionMode` | `PageInteractionMode` | `PageInteractionMode.Select` | `set` | `configuration` | Initial uncontrolled interaction mode (default Select). |
| `DefaultLayoutMode` | `PageLayoutMode` | `PageLayoutMode.Single` | `set` | `configuration` | Initial uncontrolled layout mode (default Single). |
| `DefaultPage` | `int` | `0` | `set` | `configuration` | Initial uncontrolled zero-based page index. |
| `DefaultRotation` | `int` | `0` | `set` | `configuration` | Initial uncontrolled page rotation in degrees (default 0). |
| `DefaultZoom` | `double` | `1` | `set` | `configuration` | Initial uncontrolled zoom factor (default 1.0). |
| `EnableProgressiveThumbnails` | `bool` | `false` | `set` | `configuration` | Enables progressive downsampled thumbnail caching before full-resolution page renders. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Optional error message shown as an accessible error state with retry action. |
| `FitMode` | `PageFitMode?` | `null` | `set` | `configuration` | Controlled fit mode (None, Width, Height, or Page). |
| `InteractionMode` | `PageInteractionMode?` | `Select` | `set` | `configuration` | Select (dispatches to PageLayers) or Pan (hand drag scrolling). |
| `LayoutMode` | `PageLayoutMode?` | `null` | `set` | `configuration` | Controlled layout mode (Single, Continuous, or TwoPage). |
| `MaxZoom` | `double` | `4` | `set` | `configuration` | Largest allowed zoom factor (default 4.0 = 400%). |
| `MinZoom` | `double` | `0.25` | `set` | `configuration` | Smallest allowed zoom factor (default 0.25 = 25%). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides global motion level (Full, Reduced, Off). |
| `PageSource` | `IPageSource?` | `null` | `set` | `configuration` | On-demand asynchronous page renderer with LRU byte-budgeted caching (takes precedence over Pages). |
| `RenderCacheBytes` | `long` | `192 MB` | `set` | `configuration` | LRU rendered bitmap cache byte budget (never evicts visible pages). |
| `Rotation` | `int?` | `null` | `set` | `configuration` | Controlled page rotation in degrees (0, 90, 180, or 270). |
| `ShowRotationControls` | `bool` | `true` | `set` | `configuration` | Shows rotate CCW / CW buttons in the toolbar (default true). |
| `ShowToolbar` | `bool` | `true` | `set` | `configuration` | Shows the top viewer toolbar (default true). |
| `ThumbnailMaxDimension` | `int` | `256` | `set` | `configuration` | Maximum pixel dimension for progressive thumbnails (default 256). |
| `ViewportHeight` | `float` | `380` | `set` | `configuration` | Viewport height in logical pixels (default 380). |
| `Zoom` | `double?` | `null` | `set` | `configuration` | Controlled zoom factor (1.0 = 100%, clamped to [MinZoom, MaxZoom]). |
| `ItemsSource` | `IEnumerable?` | `null` | `set` | `data` | Collection of Bitmaps, PageImages, or PageViewerPages wrapped in ImagePageSource. |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | `set` | `data` | Declarative document pages with Width, Height, Title, Content, or Bitmap Image. |
| `ContentOverlay` | `Node?` | `null` | `set` | `slot` | Optional floating overlay placed above the viewport. |
| `LeadingPane` | `Node?` | `null` | `set` | `slot` | Optional side panel to the left of the page viewport. |
| `ToolbarEnd` | `Node?` | `null` | `set` | `slot` | Optional content at the right end of the toolbar. |
| `ToolbarStart` | `Node?` | `null` | `set` | `slot` | Optional content at the left end of the toolbar. |
| `CurrentPageChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked when the current page changes. |
| `FitModeChanged` | `Action<PageFitMode>?` | `null` | `set` | `callback` | Invoked when fit mode changes. |
| `InteractionModeChanged` | `Action<PageInteractionMode>?` | `null` | `set` | `callback` | Invoked when interaction mode changes. |
| `LayoutModeChanged` | `Action<PageLayoutMode>?` | `null` | `set` | `callback` | Invoked when layout mode changes. |
| `OnPageChanged` | `Action<PageChangedEventArgs>?` | `null` | `set` | `callback` | Optional rich page-change event with old and new page indices. |
| `OnReady` | `Action<PageViewer>?` | `null` | `set` | `callback` | Invoked once on mount with this PageViewer instance for imperative control. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Optional callback invoked when clicking Retry on the error banner. |
| `RotationChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked when rotation changes. |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `null` | `set` | `callback` | Optional custom thumbnail loader hook cached inside the scheduler's LRU budget. |
| `ZoomChanged` | `Action<double>?` | `null` | `set` | `callback` | Invoked when zoom changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `int` | `not extracted` | `get` | `read-only` | Read-only active page state exposed by the component. |
| `ActiveRotation` | `int` | `not extracted` | `get` | `read-only` | Read-only active rotation state exposed by the component. |
| `ActiveZoom` | `double` | `not extracted` | `get` | `read-only` | Read-only active zoom state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build has executed (verifies 0 per-frame DOM rebuilds). |
| `DisplayZoom` | `double` | `not extracted` | `get` | `read-only` | Read-only display zoom state exposed by the component. |
| `FailedPageCount` | `int` | `not extracted` | `get` | `read-only` | Read-only failed page count state exposed by the component. |
| `HasError` | `bool` | `not extracted` | `get` | `read-only` | Read-only has error state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsLoading` | `bool` | `not extracted` | `get` | `read-only` | Shows the component's loading state and suppresses normal activation while loading. |
| `IsPanning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is panning state exposed by the component. |
| `LastPaintedPageCount` | `int` | `not extracted` | `get` | `read-only` | Read-only last painted page count state exposed by the component. |
| `Layers` | `IReadOnlyList<PageLayer>` | `not extracted` | `get` | `read-only` | Read-only layers state exposed by the component. |
| `LayoutEngine` | `PageLayoutEngine` | `not extracted` | `get` | `read-only` | Read-only layout engine state exposed by the component. |
| `MaterializedOverlayCount` | `int` | `not extracted` | `get` | `read-only` | Number of materialized virtualized page overlay slots in the last build. |
| `PageCount` | `int` | `not extracted` | `get` | `read-only` | Read-only page count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface has painted. |
| `RenderScheduler` | `PageRenderScheduler` | `not extracted` | `get` | `read-only` | Read-only render scheduler state exposed by the component. |
| `ScrollOffset` | `Point` | `not extracted` | `get` | `read-only` | Read-only scroll offset state exposed by the component. |
| `VisibleRange` | `ValueTuple<int, int>` | `not extracted` | `get` | `read-only` | Read-only visible range state exposed by the component. |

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

Multi-page document and image viewer (1:1 port of official `TKCode.Arc/Media/PageViewer`). Supports Single-page, Continuous-scroll, and Two-page spread layouts; Fit-Width / Fit-Height / Fit-Page / Actual-Size / custom Zoom (25%–400% default, configurable) with wheel-zoom about the pointer; page jump input and Prev/Next buttons; 0°/90°/180°/270° page rotation; crisp white paper sheets with realistic elevation shadows on a neutral canvas backdrop in both Light and Dark OKLCH themes; IPageSource / ImagePageSource and PageLayer overlays; and a retained DrawingSurface presenter with O(log n) viewport virtualization and byte-budgeted LRU render cache causing zero per-frame DOM rebuilds during continuous scroll &amp; zoom.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- Supports Single-page, Continuous-scroll, and Two-page spread layouts; Fit-Width / Fit-Height / Fit-Page / Actual-Size / custom Zoom (25%–400% default, configurable) with wheel-zoom about the pointer; page jump input and Prev/Next buttons; 0°/90°/180°/270° page rotation; crisp white paper sheets with realistic elevation shadows on a neutral canvas backdrop in both Light and Dark OKLCH themes; IPageSource / ImagePageSource and PageLayer overlays; and a retained DrawingSurface presenter with O(log n) viewport virtualization and byte-budgeted LRU render cache causing zero per-frame DOM rebuilds during continuous scroll &amp; zoom.

## Performance

- Supports Single-page, Continuous-scroll, and Two-page spread layouts; Fit-Width / Fit-Height / Fit-Page / Actual-Size / custom Zoom (25%–400% default, configurable) with wheel-zoom about the pointer; page jump input and Prev/Next buttons; 0°/90°/180°/270° page rotation; crisp white paper sheets with realistic elevation shadows on a neutral canvas backdrop in both Light and Dark OKLCH themes; IPageSource / ImagePageSource and PageLayer overlays; and a retained DrawingSurface presenter with O(log n) viewport virtualization and byte-budgeted LRU render cache causing zero per-frame DOM rebuilds during continuous scroll &amp; zoom.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive PageViewer

Multi-page document viewer with Single, Continuous, and Two-page spread layouts, Fit-Width/Fit-Page/Actual-Size/25%–400% zoom with wheel-zoom, page jump input, 0°/90°/180°/270° rotation, keyboard shortcuts (PageUp/PageDown/Home/End/+/-/0/R), and crisp white paper sheets on a retained DrawingSurface.

````csharp
new PageViewer
{
    Pages = specPages,
    DefaultLayoutMode = PageLayoutMode.Continuous,
    ViewportHeight = 420f,
};
````

`.awaui` form:

````xml
<PageViewer Pages="@specPages" DefaultLayoutMode="PageLayoutMode.Continuous" ViewportHeight="420" />
````

### 120-page virtualized continuous document

O(log n) cumulative-height layout and retained DrawingSurface virtualization materialize only the visible pages regardless of document length, keeping per-frame DOM rebuilds strictly at 0 during continuous scroll and zoom.

````csharp
new PageViewer
{
    Pages = hundredPages,
    DefaultLayoutMode = PageLayoutMode.Continuous,
    ViewportHeight = 360f,
};
````

`.awaui` form:

````xml
<PageViewer Pages="@hundredPages" DefaultLayoutMode="PageLayoutMode.Continuous" ViewportHeight="360" />
````

### Two-page spread & on-demand IPageSource

Side-by-side book spread layout backed by an LRU-cached IPageSource bitmap renderer with zero PaintSurface overhead.

````csharp
new PageViewer
{
    PageSource = bitmapSource,
    DefaultLayoutMode = PageLayoutMode.TwoPage,
    DefaultFitMode = PageFitMode.Width,
    ViewportHeight = 360f,
};
````

`.awaui` form:

````xml
<PageViewer PageSource="@bitmapSource" DefaultLayoutMode="PageLayoutMode.TwoPage" DefaultFitMode="PageFitMode.Width" ViewportHeight="360" />
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](https://awaui.com/arc/components/barcode.md): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source and validation

- `src/AwA.Arc.Extras/Media/PageViewer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
