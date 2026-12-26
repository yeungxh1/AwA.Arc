# Infinite moodboard

> Pannable spatial moodboard canvas of curated visual tiles.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Galleries`
- Class: `AwA.Arc.Special.InfiniteMoodboard`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/infinite-moodboard
- Canonical markdown: https://awaui.com/arc/components/infinite-moodboard.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need pannable spatial moodboard canvas of curated visual tiles.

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

new InfiniteMoodboard();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CellHeight` | `float` | `220` | `set` | `configuration` | Height of one cell slot in the infinite tiling grid, in pixels (default 220, clamped 48..800). |
| `CellWidth` | `float` | `200` | `set` | `configuration` | Width of one cell slot in the infinite tiling grid, in pixels (default 200, clamped 48..800). |
| `Friction` | `double` | `0.94` | `set` | `configuration` | Per-60Hz-frame momentum retention factor while coasting (default 0.94, clamped 0.5..0.995). |
| `Gap` | `float` | `18` | `set` | `configuration` | Minimum spacing between adjacent cells in pixels (default 18, clamped 0..160). |
| `Height` | `float` | `420` | `set` | `configuration` | Viewport height in pixels (default 420, clamped to at least 240). |
| `IsZoomEnabled` | `bool` | `true` | `set` | `configuration` | Whether clicking/activating a photo expands it full frame and wheel zoom is enabled (default true). |
| `Label` | `string` | `"Moodboard"` | `set` | `configuration` | Accessible name of the moodboard region (default "Moodboard"). |
| `SelectedItem` | `MoodboardItem?` | `null` | `set` | `configuration` | Optional controlled/initial expanded item. |
| `ShowCaptions` | `bool` | `true` | `set` | `configuration` | Whether the floating caption pill is displayed beneath the expanded photo (default true). |
| `ShowZoomControls` | `bool` | `true` | `set` | `configuration` | Whether the floating top-right zoom and reset HUD pill is displayed on the canvas (default true). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional explicit viewport width in pixels; when null, fills container width (`w-full`). |
| `Items` | `IReadOnlyList<MoodboardItem>?` | `null` | `set` | `data` | The items tiled infinitely across the canvas; defaults to the 12 official ArcGallery editorial studies. |
| `OnItemInvoked` | `Action<MoodboardItem, int>?` | `null` | `set` | `callback` | Invoked when a tile is clicked/tapped or activated with Enter/Space. |
| `OnReady` | `Action<InfiniteMoodboard>?` | `null` | `set` | `callback` | Optional callback receiving the mounted InfiniteMoodboard instance for imperative control (e.g. ResetView, Close). |
| `OnSelectionChanged` | `Action<MoodboardItem, MoodboardItem>?` | `null` | `set` | `callback` | Invoked whenever the expanded photo selection changes (opened, switched, or closed). |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS/Tailwind classes for the outer moodboard frame. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsExpanded` | `bool` | `not extracted` | `get` | `read-only` | Read-only is expanded state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `MoodboardItem` (class)

One visual card or photograph placed on an InfiniteMoodboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | An optional stable identifier for deterministic procedural art and aspect ratio seeding. |
| `Title` | `string` | `` | The item's title, displayed in the expanded caption bar and exposed for accessibility. |
| `Caption` | `string?` | `` | An optional secondary caption or description shown in the expanded lightbox view. |
| `Image` | `Bitmap?` | `` | Optional bitmap image rendered with UniformToFill cropping. When null, the moodboard renders an OKLCH editorial gradient and geometric motif composition derived from AccentColor. |
| `Painter` | `Action<DrawingContext, Rect>?` | `` | Optional custom procedural painter invoked inside the clipped card bounds when Image is null. |
| `AspectRatio` | `double` | `` | The item's width divided by its height. 0 (default) uses Image's natural aspect ratio or a deterministic editorial ratio from `TKCode.Arc`. |
| `AccentColor` | `Color?` | `` | Optional accent seed color used for the built-in OKLCH procedural artwork. |
| `IsEnabled` | `bool` | `` | Whether the item can be focused, invoked and expanded (default true). |
| `IsVisible` | `bool` | `` | Whether the item is tiled onto the board and included in navigation (default true). |

## Implementation notes

Endless 2D editorial moodboard canvas (1:1 fidelity port of `TKCode.Arc.InfiniteMoodboard`): deterministic toroidal tiling with zero overlap and non-repeating neighbors, world-locked spatial dot grid, smooth pointer drag with frame-rate-independent exponential momentum coasting, depth-driven parallax trailing and velocity tilt, cursor-centered wheel zoom + floating zoom/reset HUD, and a shared-element spring morph that expands any tile to fill the frame with pull-down-to-dismiss and reverse return flight.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Endless 2D editorial moodboard canvas (1:1 fidelity port of `TKCode.Arc.InfiniteMoodboard`): deterministic toroidal tiling with zero overlap and non-repeating neighbors, world-locked spatial dot grid, smooth pointer drag with frame-rate-independent exponential momentum coasting, depth-driven parallax trailing and velocity tilt, cursor-centered wheel zoom + floating zoom/reset HUD, and a shared-element spring morph that expands any tile to fill the frame with pull-down-to-dismiss and reverse return flight.

## Responsive and platform behavior

- Endless 2D editorial moodboard canvas (1:1 fidelity port of `TKCode.Arc.InfiniteMoodboard`): deterministic toroidal tiling with zero overlap and non-repeating neighbors, world-locked spatial dot grid, smooth pointer drag with frame-rate-independent exponential momentum coasting, depth-driven parallax trailing and velocity tilt, cursor-centered wheel zoom + floating zoom/reset HUD, and a shared-element spring morph that expands any tile to fill the frame with pull-down-to-dismiss and reverse return flight.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### InfiniteMoodboard

Pannable spatial moodboard canvas of curated visual tiles.

````csharp
using AwA.Arc.Special;

new InfiniteMoodboard();
````

## Related

- [Cover flow](https://awaui.com/arc/components/cover-flow.md): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](https://awaui.com/arc/components/folder-stack.md): Interactive layered folder preview fanning cards on hover/click.
- [Lightbox gallery](https://awaui.com/arc/components/lightbox-gallery.md): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](https://awaui.com/arc/components/photo-grid.md): Responsive masonry/bento photographic gallery layout.
- [Product gallery](https://awaui.com/arc/components/product-gallery.md): Multi-angle product showcase with thumbnail strip and zoom.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Galleries/InfiniteMoodboard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
