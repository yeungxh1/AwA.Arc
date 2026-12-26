# Carousel

> Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.Carousel`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/carousel
- Canonical markdown: https://awaui.com/arc/components/carousel.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/carousel (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.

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
new Carousel
{
    ShowArrows = true,
    ShowDots = true,
    Slides =
    [
        SlideCard("OKLCH Color Engine", "Perceptually uniform accent ramps."),
        SlideCard("Harmonic Springs", "Physical motion curves that settle naturally."),
        SlideCard("Corner System", "Switch between Default, Half, and Square radii."),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Carousel ShowArrows="true"
          ShowDots="true"
          CurrentIndex="@_index.Value"
          CurrentIndexChanged="@(i => _index.Value = i)"
          Slides="@_slides" />

@code {
    readonly State<int> _index = new(0);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentIndex` | `int?` | `null` | `set` | `configuration` | Controlled active slide index. Leave null for uncontrolled mode. |
| `DefaultIndex` | `int` | `0` | `set` | `configuration` | Initial slide index when uncontrolled. |
| `ShowArrows` | `bool` | `true` | `set` | `configuration` | Displays floating previous/next circular chevron controls. |
| `ShowDots` | `bool` | `true` | `set` | `configuration` | Displays pill progress indicators beneath the viewport. |
| `Slides` | `NodeList?` | `null` | `set` | `slot` | Collection of slide Nodes displayed one at a time. |
| `CurrentIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Callback fired whenever the slide changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Interactive Arc slide carousel with a continuous horizontal spring track (Smooth), zero-rebuild imperative `translate3d` glides, pointer drag-to-swipe with RubberBand edge overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.

Keep Carousel slides self-contained and focusable so Left/Right arrow navigation works smoothly without stealing scroll.

## Accessibility and interaction

- Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- Interactive Arc slide carousel with a continuous horizontal spring track (Smooth), zero-rebuild imperative `translate3d` glides, pointer drag-to-swipe with RubberBand edge overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.
- Keep Carousel slides self-contained and focusable so Left/Right arrow navigation works smoothly without stealing scroll.

## Motion

- Interactive Arc slide carousel with a continuous horizontal spring track (Smooth), zero-rebuild imperative `translate3d` glides, pointer drag-to-swipe with RubberBand edge overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.

## Responsive and platform behavior

- Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- Interactive Arc slide carousel with a continuous horizontal spring track (Smooth), zero-rebuild imperative `translate3d` glides, pointer drag-to-swipe with RubberBand edge overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Slides

Slide viewport supporting prev/next circular buttons, pill dot indicators, and Left/Right arrow keyboard navigation.

````csharp
new Carousel
{
    ShowArrows = true,
    ShowDots = true,
    Slides =
    [
        SlideCard("OKLCH Color Engine", "Perceptually uniform accent ramps."),
        SlideCard("Harmonic Springs", "Physical motion curves that settle naturally."),
        SlideCard("Corner System", "Switch between Default, Half, and Square radii."),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Carousel ShowArrows="true"
          ShowDots="true"
          CurrentIndex="@_index.Value"
          CurrentIndexChanged="@(i => _index.Value = i)"
          Slides="@_slides" />

@code {
    readonly State<int> _index = new(0);
}
````

### Dot-only slide switcher

Set ShowArrows = false for a cleaner card deck navigated via dots or keyboard arrows.

````csharp
new Carousel
{
    ShowArrows = false,
    ShowDots = true,
    Slides = [slide1, slide2, slide3],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Carousel ShowArrows="false" ShowDots="true" Slides="@_slides" />
````

## Related

- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](https://awaui.com/arc/components/barcode.md): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source and validation

- `src/AwA.Arc.Extras/Media/Carousel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
