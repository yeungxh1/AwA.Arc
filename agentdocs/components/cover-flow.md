# Cover flow

> Projective 3D perspective album carousel with mirrored floor reflections.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Galleries`
- Class: `AwA.Arc.Special.CoverFlow`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/cover-flow
- Canonical markdown: https://awaui.com/arc/components/cover-flow.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need projective 3D perspective album carousel with mirrored floor reflections.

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

new CoverFlow();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CenterGap` | `float` | `0.62` | `set` | `configuration` | Distance from the centred cover to its first neighbour as a share of cover width (default 0.62). |
| `CoverAspectRatio` | `float` | `1` | `set` | `configuration` | A cover's width divided by its height (default 1 for square albums; 0.6667 for 2:3 books). |
| `CoverWidth` | `float` | `180` | `set` | `configuration` | The width of a cover in px (default 180, clamped to 40..800). |
| `DefaultSelectedIndex` | `int` | `4` | `set` | `configuration` | Initial centred cover index when uncontrolled (default 4, matching official Preview demo). |
| `ItemNameFormat` | `string` | `"{0} of {1}"` | `set` | `configuration` | Position announcement format; {0} is 1-based position and {1} is cover count. |
| `Label` | `string` | `"Covers"` | `set` | `configuration` | Accessible name for the cover stage (default "Covers"). |
| `Perspective` | `float` | `650` | `set` | `configuration` | Distance from the eye to the covers in px (default 650, matching `CoverFlowToken.Perspective`). |
| `ReflectionGap` | `float` | `3` | `set` | `configuration` | Vertical gap in px between a cover and its reflection (default 3). |
| `ReflectionHeight` | `float` | `0.32` | `set` | `configuration` | Height of the floor reflection as a share of the cover's height (default 0.32). |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Controlled index of the centred cover; when null, the control manages selection internally. |
| `ShowNavigationControls` | `bool` | `true` | `set` | `configuration` | Whether subtle previous/next chevron buttons flank the caption (default true). |
| `ShowsReflection` | `bool` | `true` | `set` | `configuration` | Whether the covers stand on a glossy floor with mirrored reflections under them (default true). |
| `SideScale` | `float` | `0.86` | `set` | `configuration` | Scale of a turned side cover relative to the centred cover (default 0.86). |
| `SideSpacing` | `float` | `52` | `set` | `configuration` | Horizontal spacing between consecutive side covers in px (default 52). |
| `TiltAngle` | `float` | `55` | `set` | `configuration` | How far the side covers turn in degrees (default 55, clamped to 0..80; 0 lays them flat). |
| `Items` | `IReadOnlyList<CoverFlowItem>?` | `null` | `set` | `data` | The covers to show; defaults to the twelve official ArcGallery albums when null or empty. |
| `OnItemInvoked` | `Action<int, CoverFlowItem>?` | `null` | `set` | `callback` | Raised when the centred cover is clicked/tapped or Enter/Space is pressed. |
| `OnSelectionChanged` | `Action<int, CoverFlowItem>?` | `null` | `set` | `callback` | Raised whenever the centred cover index changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CoverFlowItem` (class)

One cover entry inside CoverFlow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The first line under the centred cover, such as an album or book title. |
| `Subtitle` | `string?` | `` | The second line under the centred cover, such as the artist or author. |
| `Image` | `Bitmap?` | `` | Optional cover bitmap rendered with UniformToFill cropping and mirrored floor reflection. |
| `Painter` | `Action<DrawingContext, Rect, TextEngine>?` | `` | Optional custom vector/typography painter for procedural cover artwork. |
| `PaletteIndex` | `int?` | `` | Optional editorial palette/motif index when neither Image nor Painter is supplied. |
| `AccentColor` | `Color?` | `` | Optional accent color override for procedural cover artwork. |
| `Tag` | `object?` | `` | Arbitrary caller payload associated with this cover. |

## Implementation notes

A row of covers in true 3D perspective: the centred cover faces forward with its title underneath, and covers on either side turn toward it, stacked into the distance with mirrored gradient-faded reflections on the floor. Dragging follows the pointer with rubber-band resistance past the ends; flicking coasts with exponential momentum decay and settles via a critically damped spring. All per-frame motion paints directly on a DrawingSurface using PushPerspectiveLayer with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A row of covers in true 3D perspective: the centred cover faces forward with its title underneath, and covers on either side turn toward it, stacked into the distance with mirrored gradient-faded reflections on the floor.
- Dragging follows the pointer with rubber-band resistance past the ends; flicking coasts with exponential momentum decay and settles via a critically damped spring.
- All per-frame motion paints directly on a DrawingSurface using PushPerspectiveLayer with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Dragging follows the pointer with rubber-band resistance past the ends; flicking coasts with exponential momentum decay and settles via a critically damped spring.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### CoverFlow

Projective 3D perspective album carousel with mirrored floor reflections.

````csharp
using AwA.Arc.Special;

new CoverFlow();
````

## Related

- [Folder stack](https://awaui.com/arc/components/folder-stack.md): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](https://awaui.com/arc/components/infinite-moodboard.md): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](https://awaui.com/arc/components/lightbox-gallery.md): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](https://awaui.com/arc/components/photo-grid.md): Responsive masonry/bento photographic gallery layout.
- [Product gallery](https://awaui.com/arc/components/product-gallery.md): Multi-angle product showcase with thumbnail strip and zoom.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Galleries/CoverFlow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
