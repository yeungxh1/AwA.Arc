# Photo grid

> Responsive masonry/bento photographic gallery layout.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Galleries`
- Class: `AwA.Arc.Special.PhotoGrid`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/photo-grid
- Canonical markdown: https://awaui.com/arc/components/photo-grid.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need responsive masonry/bento photographic gallery layout.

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

new PhotoGrid();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ColumnWidth` | `float` | `220` | `set` | `configuration` | The narrowest a masonry column gets before dropping a column (default 220). |
| `DefaultSelectedIndex` | `int` | `-1` | `set` | `configuration` | Initial selected photo index when uncontrolled (default -1). |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | `set` | `configuration` | How a photo is announced; {0} is its 1-based position and {1} is count (default "Photo {0} of {1}"). |
| `IsSelectionEnabled` | `bool` | `true` | `set` | `configuration` | Whether clicking or pressing Enter/Space selects a photo (default true). |
| `Label` | `string` | `"Photos"` | `set` | `configuration` | The grid's accessible name (default "Photos"). |
| `Layout` | `PhotoGridLayout` | `PhotoGridLayout.Justified` | `set` | `configuration` | Justified rows (default) or masonry columns. |
| `RowHeight` | `float` | `200` | `set` | `configuration` | The height a justified row aims for (default 200). |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Optional controlled selected photo index (-1 for none). When null, managed internally. |
| `SelectedMaxHeight` | `float` | `520` | `set` | `configuration` | The tallest the selected photo is drawn on its own row (default 520). |
| `ShowCaptionOnHover` | `bool` | `true` | `set` | `configuration` | Whether hovered and selected tiles reveal a subtle bottom editorial caption scrim (default true). |
| `Spacing` | `float` | `6` | `set` | `configuration` | Space between photos, both ways (default 6). |
| `Photos` | `IReadOnlyList<PhotoGridPhoto>?` | `null` | `set` | `data` | The photos to show. Accepts any IReadOnlyList{T}, including ObservableCollection{T} (changes are tracked live and animated with FLIP reflow). Defaults to GridPhotos when null. |
| `OnSelectionChanged` | `Action<int, PhotoGridPhoto>?` | `null` | `set` | `callback` | Raised when the selected photo changes, passing the new index (-1 for none) and photo. |
| `OnSelectionIndicesChanged` | `Action<int, int, PhotoGridPhoto>?` | `null` | `set` | `callback` | Raised when the selected photo changes, passing (oldIndex, newIndex, photo). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Count` | `int` | `not extracted` | `get` | `read-only` | Read-only count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `PhotoGridLayout` (enum)

The two arrangements of a PhotoGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Justified` | `` | `0` | Rows of even height that fill the width exactly: each row takes photos until they would be wider than the grid at the target height, then all of them are scaled together to fit. Every photo keeps its proportions; the last row keeps the target height. |
| `Masonry` | `` | `1` | Columns of equal width; each photo goes to the shortest column at its own height. |

### `PhotoGridPhoto` (class)

One photo entry in PhotoGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Optional stable identifier for this photo. |
| `Title` | `string` | `` | Short editorial title shown in hover/selected captions. |
| `Description` | `string?` | `` | What the photo shows, read by assistive technology and shown in captions. |
| `AspectRatio` | `double` | `` | The picture's width divided by its height. Giving it lets the grid lay the photo out before it has loaded; 0 (the default) uses Image's intrinsic proportions when supplied, and 3:2 (1.5) until then. |
| `AccentColor` | `Color?` | `` | Optional accent tint override for procedural editorial artwork. |
| `Image` | `Bitmap?` | `` | Optional real photograph Bitmap rendered with UniformToFill cropping. |
| `SceneIndex` | `int?` | `` | Optional landscape scene index (0..11) from PhotoGridArt. |
| `Painter` | `Action<DrawingContext, Rect>?` | `` | Optional custom vector painter for procedural artwork. |
| `Tag` | `object?` | `` | Arbitrary caller payload associated with this photo. |

## Implementation notes

Photos laid out edge to edge, either in justified rows that share one height and fill the width exactly, or in masonry columns. Every photo keeps its own proportions. Selecting a photo (via click, Enter, or Space) opens it wide on a row of its own while sibling photos spring-glide around it via FLIP reflow. When the grid is resized, photos are added/removed/reordered (including live INotifyCollectionChanged collections), or the layout switches between Justified and Masonry, every photo glides smoothly on a single DrawingSurface with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Selecting a photo (via click, Enter, or Space) opens it wide on a row of its own while sibling photos spring-glide around it via FLIP reflow.
- When the grid is resized, photos are added/removed/reordered (including live INotifyCollectionChanged collections), or the layout switches between Justified and Masonry, every photo glides smoothly on a single DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Responsive masonry/bento photographic gallery layout.
- When the grid is resized, photos are added/removed/reordered (including live INotifyCollectionChanged collections), or the layout switches between Justified and Masonry, every photo glides smoothly on a single DrawingSurface with zero per-frame DOM rebuilds.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### PhotoGrid

Responsive masonry/bento photographic gallery layout.

````csharp
using AwA.Arc.Special;

new PhotoGrid();
````

## Related

- [Cover flow](https://awaui.com/arc/components/cover-flow.md): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](https://awaui.com/arc/components/folder-stack.md): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](https://awaui.com/arc/components/infinite-moodboard.md): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](https://awaui.com/arc/components/lightbox-gallery.md): Thumbnail grid opening into a focused lightbox preview.
- [Product gallery](https://awaui.com/arc/components/product-gallery.md): Multi-angle product showcase with thumbnail strip and zoom.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Galleries/PhotoGrid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
