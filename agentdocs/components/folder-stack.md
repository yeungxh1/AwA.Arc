# Folder stack

> Interactive layered folder preview fanning cards on hover/click.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Galleries`
- Class: `AwA.Arc.Special.FolderStack`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/folder-stack
- Canonical markdown: https://awaui.com/arc/components/folder-stack.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need interactive layered folder preview fanning cards on hover/click.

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

new FolderStack();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseLabel` | `string` | `"Close preview"` | `set` | `configuration` | Accessible label for the preview close button (default "Close preview"). |
| `CountFormat` | `string` | `"{0} files"` | `set` | `configuration` | Format string for the total file count shown under the folder (default "{0} files"). |
| `DefaultIsOpen` | `bool` | `false` | `set` | `configuration` | Initial open state when uncontrolled (default false). |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Controlled open state; when null, the folder manages open/close internally starting from DefaultIsOpen. |
| `Label` | `string` | `"Folder"` | `set` | `configuration` | Folder name displayed under the folder and used for its accessible name (default "Folder"). |
| `MaxVisible` | `int` | `5` | `set` | `configuration` | Maximum number of visible files fanned at once (default 5; clamped to 1–12). The label counts all visible files. |
| `OpenOnHover` | `bool` | `true` | `set` | `configuration` | Whether hovering a mouse pointer over the folder opens it and leaving the stage closes it, unless pinned open by a click (default true). Touch and keyboard always toggle via click/activation. |
| `PreviewLabelFormat` | `string` | `"Preview {0}"` | `set` | `configuration` | Accessible name format for each file card; {0} is the file title (default "Preview {0}"). |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | When true, disables backdrop blur on the front flap and preview scrim and renders opaque surfaces. |
| `SelectedItem` | `FolderStackItem?` | `null` | `set` | `configuration` | Controlled file currently open in the fly-out preview, or null when unmanaged/closed. |
| `StageBackground` | `Color?` | `null` | `set` | `configuration` | Optional solid background for the stage. The default leaves the surrounding surface visible. |
| `StageHeight` | `float` | `400` | `set` | `configuration` | Fixed height of the folder stack stage in px (default 400). |
| `Items` | `IReadOnlyList<FolderStackItem>?` | `null` | `set` | `data` | Files inside the folder; defaults to the seven official ArcGallery Moodboard files when null or empty. |
| `OnItemInvoked` | `Action<FolderStackItem, int>?` | `null` | `set` | `callback` | Raised when the user activates an enabled file card via click, tap, Enter or Space. |
| `OnOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Raised whenever the open state changes (by hover, click, keyboard or code). |
| `OnSelectionChanged` | `Action<FolderStackItem, FolderStackItem>?` | `null` | `set` | `callback` | Raised whenever the previewed file changes (old item, new item). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentIsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only current is open state exposed by the component. |
| `CurrentSelectedItem` | `FolderStackItem?` | `not extracted` | `get` | `read-only` | Read-only current selected item state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `FolderStackItem` (class)

One file card inside a FolderStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Optional stable identifier for the file. |
| `Title` | `string` | `` | Short file name or title shown under the fly-out preview and announced by assistive technology. |
| `Caption` | `string?` | `` | Optional secondary caption or metadata (preserved for backwards compatibility). |
| `Alt` | `string?` | `` | Accessible description of the image, also used as fallback caption when Title is empty. |
| `Image` | `Bitmap?` | `` | Optional bitmap displayed on the card with UniformToFill cropping. |
| `Painter` | `Action<DrawingContext, Rect>?` | `` | Optional custom vector painter for procedural card artwork. |
| `SceneIndex` | `int?` | `` | Optional built-in ArcGallery landscape scene index (0–11) rendered natively in vector space. |
| `AccentColor` | `Color?` | `` | Optional accent tint for the built-in OKLab placeholder artwork when no image/scene is supplied. |
| `IsEnabled` | `bool` | `` | Whether the file card can be focused, hovered for lift, and opened in preview (default true). |
| `IsVisible` | `bool` | `` | Whether the file is counted and eligible to be fanned from the folder (default true). |

## Implementation notes

A tactile folder with photos peeking over its frosted glass rim. Hovering or clicking swings the front flap open in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining cards tuck back into the folder. All per-frame spring physics and 3D flap perspective paint directly on a DrawingSurface with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Hovering or clicking swings the front flap open in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining cards tuck back into the folder.

## Motion

- Hovering or clicking swings the front flap open in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining cards tuck back into the folder.
- All per-frame spring physics and 3D flap perspective paint directly on a DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Interactive layered folder preview fanning cards on hover/click.
- Hovering or clicking swings the front flap open in 3D perspective while files fan out into an arc like a hand of cards; hovering or focusing a card lifts it and nudges its neighbours apart; clicking a card flies it to the centre into a blurred preview while the remaining cards tuck back into the folder.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### FolderStack

Interactive layered folder preview fanning cards on hover/click.

````csharp
using AwA.Arc.Special;

new FolderStack();
````

## Related

- [Cover flow](https://awaui.com/arc/components/cover-flow.md): Projective 3D perspective album carousel with mirrored floor reflections.
- [Infinite moodboard](https://awaui.com/arc/components/infinite-moodboard.md): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](https://awaui.com/arc/components/lightbox-gallery.md): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](https://awaui.com/arc/components/photo-grid.md): Responsive masonry/bento photographic gallery layout.
- [Product gallery](https://awaui.com/arc/components/product-gallery.md): Multi-angle product showcase with thumbnail strip and zoom.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Galleries/FolderStack.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
