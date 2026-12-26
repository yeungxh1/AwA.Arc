# Lightbox gallery

> Thumbnail grid opening into a focused lightbox preview.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Galleries`
- Class: `AwA.Arc.Special.LightboxGallery`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/lightbox-gallery
- Canonical markdown: https://awaui.com/arc/components/lightbox-gallery.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need thumbnail grid opening into a focused lightbox preview.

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

new LightboxGallery();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Backdrop` | `Color?` | `null` | `set` | `configuration` | Optional custom lightbox backdrop color; null uses official `#F00B0B0D` near-black. |
| `CloseLabel` | `string` | `"Close"` | `set` | `configuration` | Accessible label of the close button (default "Close"). |
| `Columns` | `int` | `0` | `set` | `configuration` | Fixed column count; 0 (default) fits as many columns as MinTileWidth allows. |
| `DefaultOpenIndex` | `int` | `-1` | `set` | `configuration` | Initial open picture index when uncontrolled (default -1, closed). |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | `set` | `configuration` | Format announcing a photo; {0} is 1-based position and {1} is count. |
| `Label` | `string` | `"Photos"` | `set` | `configuration` | Accessible name of the gallery and lightbox dialog (default "Photos"). |
| `MaxWidth` | `double?` | `null` | `set` | `configuration` | Optional maximum width of the tile grid container in px. |
| `MaxZoom` | `double` | `4` | `set` | `configuration` | Maximum zoom multiple of the fitted photo size (default 4.0, clamped to 1..16). |
| `MinTileWidth` | `double` | `160` | `set` | `configuration` | Minimum tile width in px before the responsive grid drops a column (default 160). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing/demos; null reads ArcThemeManager. |
| `NextLabel` | `string` | `"Next photo"` | `set` | `configuration` | Accessible label of the next button (default "Next photo"). |
| `OpenIndex` | `int?` | `null` | `set` | `configuration` | Controlled index of the open picture (-1 when closed); null uses internal state. |
| `PreviousLabel` | `string` | `"Previous photo"` | `set` | `configuration` | Accessible label of the previous button (default "Previous photo"). |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | When true, disables backdrop blur behind the dark lightbox scrim. |
| `RotateLeftLabel` | `string` | `"Rotate counter-clockwise"` | `set` | `configuration` | Accessible label of the rotate counter-clockwise button (default "Rotate counter-clockwise"). |
| `RotateRightLabel` | `string` | `"Rotate clockwise"` | `set` | `configuration` | Accessible label of the rotate clockwise button (default "Rotate clockwise"). |
| `ShowFilmstrip` | `bool` | `false` | `set` | `configuration` | Whether to show a subtle thumbnail filmstrip in the lightbox bottom bar (default false). |
| `Spacing` | `double` | `8` | `set` | `configuration` | Gap between grid tiles in px (default 8, matching `LightboxGalleryToken.TileSpacing`). |
| `TileAspectRatio` | `double` | `1` | `set` | `configuration` | Tile width divided by height (default 1.0 for square tiles; 1.5 for 3:2 wide tiles). |
| `ZoomInLabel` | `string` | `"Zoom in"` | `set` | `configuration` | Accessible label of the zoom in button (default "Zoom in"). |
| `ZoomOutLabel` | `string` | `"Zoom out"` | `set` | `configuration` | Accessible label of the zoom out button (default "Zoom out"). |
| `Images` | `IReadOnlyList<LightboxGalleryImage>?` | `null` | `set` | `data` | The pictures to display; defaults to the twelve official ArcGallery landscapes. |
| `OnOpenIndexChanged` | `Action<int, LightboxGalleryImage>?` | `null` | `set` | `callback` | Invoked whenever the open photo index changes (-1 and null when closed). |
| `OnReady` | `Action<LightboxGallery>?` | `null` | `set` | `callback` | Invoked with this gallery instance when mounted, for code-driven Open calls. |
| `OnZoomChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever the zoomed state flips between 1x and zoomed in. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Count` | `int` | `not extracted` | `get` | `read-only` | Read-only count state exposed by the component. |
| `CurrentOpenIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current open index state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is zoomed state exposed by the component. |
| `RotationDegrees` | `int` | `not extracted` | `get` | `read-only` | Read-only rotation degrees state exposed by the component. |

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

### `LightboxGalleryImage` (class)

One photograph entry inside LightboxGallery.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the photo entry. |
| `Title` | `string` | `` | Short title of the photograph. |
| `Caption` | `string?` | `` | Caption line shown under the picture in the lightbox. |
| `Description` | `string?` | `` | Accessible description read by assistive technology; falls back to Caption or Title. |
| `Source` | `Bitmap?` | `` | Optional full-resolution bitmap shown in the lightbox. |
| `Thumbnail` | `Bitmap?` | `` | Optional smaller bitmap for the grid tile; null uses Source. |
| `Painter` | `Action<DrawingContext, Rect>?` | `` | Optional custom vector painter invoked when no Source bitmap is provided. |
| `SceneIndex` | `int?` | `` | Optional offline ArcGallery landscape scene index (0..11) for procedural artwork. |
| `AccentColor` | `Color?` | `` | Optional sky/accent tint override for procedural artwork. |
| `AspectRatio` | `double` | `` | Natural width divided by height; shapes the lightbox photo frame. |
| `Tag` | `object?` | `` | Arbitrary caller payload associated with this image. |

## Implementation notes

A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan &amp; coast, vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance. All per-frame motion paints directly on DrawingSurface and imperative style overrides with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Thumbnail grid opening into a focused lightbox preview.
- A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan &amp; coast, vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance.

## Motion

- A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan &amp; coast, vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance.
- All per-frame motion paints directly on DrawingSurface and imperative style overrides with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan &amp; coast, vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### LightboxGallery

Thumbnail grid opening into a focused lightbox preview.

````csharp
using AwA.Arc.Special;

new LightboxGallery();
````

## Related

- [Cover flow](https://awaui.com/arc/components/cover-flow.md): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](https://awaui.com/arc/components/folder-stack.md): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](https://awaui.com/arc/components/infinite-moodboard.md): Pannable spatial moodboard canvas of curated visual tiles.
- [Photo grid](https://awaui.com/arc/components/photo-grid.md): Responsive masonry/bento photographic gallery layout.
- [Product gallery](https://awaui.com/arc/components/product-gallery.md): Multi-angle product showcase with thumbnail strip and zoom.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Galleries/LightboxGallery.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
