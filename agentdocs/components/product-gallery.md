# Product gallery

> Multi-angle product showcase with thumbnail strip and zoom.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Galleries`
- Class: `AwA.Arc.Special.ProductGallery`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/product-gallery
- Canonical markdown: https://awaui.com/arc/components/product-gallery.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need multi-angle product showcase with thumbnail strip and zoom.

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

new ProductGallery();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AspectRatio` | `double` | `1` | `set` | `configuration` | Stage width divided by height (default 1.0 square). |
| `DefaultSelectedIndex` | `int` | `0` | `set` | `configuration` | Initial selected index when uncontrolled (default 0). |
| `ImageNameFormat` | `string` | `"Image {0} of {1}"` | `set` | `configuration` | Accessible announcement format; {0} is 1-based position and {1} is total count. |
| `IsHoverZoomEnabled` | `bool` | `true` | `set` | `configuration` | Whether moving a mouse or pen over the stage zooms into the product (default true). |
| `Label` | `string` | `"Product images"` | `set` | `configuration` | Accessible name for the gallery, such as the product name (default "Product images"). |
| `MaxWidth` | `float?` | `null` | `set` | `configuration` | Optional maximum gallery width in px (defaults to 440 px when Bottom, 560 px when vertical strip). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override; null follows ArcThemeManager. |
| `NextLabel` | `string` | `"Next image"` | `set` | `configuration` | Accessible name of the next button (default "Next image"). |
| `PreviousLabel` | `string` | `"Previous image"` | `set` | `configuration` | Accessible name of the previous button (default "Previous image"). |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Controlled selected index; null lets the gallery manage selection internally. |
| `StageWidth` | `float?` | `null` | `set` | `configuration` | Optional explicit stage width in px; overrides width derived from MaxWidth. |
| `Stretch` | `ProductGalleryStretch` | `ProductGalleryStretch.Uniform` | `set` | `configuration` | How pictures fit the stage frame (default Uniform). |
| `ThumbnailPlacement` | `ProductGalleryThumbnailPlacement` | `ProductGalleryThumbnailPlacement.Bottom` | `set` | `configuration` | Where the thumbnail strip sits relative to the stage: Bottom (default), Left/Start, or End. |
| `ZoomScale` | `double` | `2` | `set` | `configuration` | Hover magnification factor (default 2.0, clamped to 1..6; 1 disables hover zoom). |
| `Images` | `IReadOnlyList<ProductGalleryImage>?` | `null` | `set` | `data` | Product angles to display; defaults to the official 5-view Oat speckled stoneware mug. |
| `OnReady` | `Action<ProductGallery>?` | `null` | `set` | `callback` | Optional callback invoked with this component instance on mount. |
| `OnSelectionChanged` | `Action<int, ProductGalleryImage>?` | `null` | `set` | `callback` | Raised whenever the active image index changes. |
| `OnZoomChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when hover zoom enters or exits. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Count` | `int` | `not extracted` | `get` | `read-only` | Read-only count state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is zoomed state exposed by the component. |
| `SelectedImage` | `ProductGalleryImage?` | `not extracted` | `get` | `read-only` | Read-only selected image state exposed by the component. |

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

### `ProductGalleryImage` (class)

One product angle or detail image in ProductGallery.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Optional stable identifier for this angle. |
| `Title` | `string` | `` | Optional short title for this product angle. |
| `Description` | `string?` | `` | Accessible description read by assistive technology (e.g. "Oat glaze. Front, handle on the right"). |
| `AccentColor` | `Color?` | `` | Optional accent color tint for procedural studio renders when Source is null. |
| `Source` | `Bitmap?` | `` | Optional full-resolution bitmap shown on the stage. |
| `Thumbnail` | `Bitmap?` | `` | Optional smaller thumbnail bitmap; null falls back to Source. |
| `Painter` | `Action<DrawingContext, Rect>?` | `` | Optional custom vector painter for the stage view. |
| `ThumbnailPainter` | `Action<DrawingContext, Rect>?` | `` | Optional custom vector painter for the thumbnail view. |
| `ViewIndex` | `int?` | `` | Optional procedural stoneware mug view index (0..4) when using built-in studio art. |
| `GlazeIndex` | `int?` | `` | Optional procedural stoneware mug glaze index (0 = Oat, 1 = Tide, 2 = Terracotta). |

### `ProductGalleryStretch` (enum)

How a product picture fits inside the ProductGallery stage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Uniform` | `` | `0` | Preserves aspect ratio and fits the entire picture inside the stage on its muted ground (default). |
| `UniformToFill` | `` | `1` | Preserves aspect ratio while filling the stage, cropping overflow evenly. |
| `Fill` | `` | `2` | Stretches the picture to fill the stage bounds exactly. |
| `None` | `` | `3` | Displays the picture at its native pixel dimensions centered inside the stage. |

### `ProductGalleryThumbnailPlacement` (enum)

Thumbnail strip placement for ProductGallery.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bottom` | `` | `0` | A horizontal row under the stage picture (default). |
| `Left` | `` | `1` | A vertical column down the left side of the stage picture. |
| `Start` | `` | `1` | Backwards-compatible alias for Left. |
| `End` | `` | `2` | A vertical column down the right side of the stage picture. |

## Implementation notes

E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling, pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum, previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip with animated accent selection ring, and Full/Reduced/Off motion compliance. All per-frame motion renders directly on DrawingSurface + imperative style overrides with zero per-frame DOM rebuilds.

## Accessibility and interaction

- E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling, pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum, previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip with animated accent selection ring, and Full/Reduced/Off motion compliance.

## Motion

- E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling, pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum, previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip with animated accent selection ring, and Full/Reduced/Off motion compliance.
- All per-frame motion renders directly on DrawingSurface + imperative style overrides with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling, pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum, previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip with animated accent selection ring, and Full/Reduced/Off motion compliance.

## Performance

- All per-frame motion renders directly on DrawingSurface + imperative style overrides with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ProductGallery

Multi-angle product showcase with thumbnail strip and zoom.

````csharp
using AwA.Arc.Special;

new ProductGallery();
````

## Related

- [Cover flow](https://awaui.com/arc/components/cover-flow.md): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](https://awaui.com/arc/components/folder-stack.md): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](https://awaui.com/arc/components/infinite-moodboard.md): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](https://awaui.com/arc/components/lightbox-gallery.md): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](https://awaui.com/arc/components/photo-grid.md): Responsive masonry/bento photographic gallery layout.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Galleries/ProductGallery.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
