# Image compare

> Interactive draggable before/after split comparison frame.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.ImageCompare`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/image-compare
- Canonical markdown: https://awaui.com/arc/components/image-compare.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/image-compare (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive draggable before/after split comparison frame.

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
new ImageCompare
{
    BeforeLabel = "Wireframe",
    AfterLabel = "Arc Surface",
    InitialPosition = 0.52,
    Height = 260f,
    Before = wireframeNode,
    After = styledNode,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ImageCompare BeforeLabel="Wireframe"
              AfterLabel="Arc Surface"
              InitialPosition="0.52"
              Height="260"
              Before="@_wireframeNode"
              After="@_styledNode" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AfterLabel` | `string` | `"After"` | `set` | `configuration` | Corner pill badge text for the After layer. |
| `BeforeLabel` | `string` | `"Before"` | `set` | `configuration` | Corner pill badge text for the Before layer. |
| `Height` | `float` | `240` | `set` | `configuration` | Fixed frame height in logical pixels. |
| `InitialPosition` | `double` | `0.5` | `set` | `configuration` | Starting split ratio between 0.0 and 1.0. |
| `After` | `Node?` | `null` | `set` | `slot` | Full-frame underlying right-side content node. |
| `Before` | `Node?` | `null` | `set` | `slot` | Left-side clipped content node. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Interactive split-view comparator for two visual panels with percentage clipping, zero-rebuild pointer-captured drag divider, tactile handle grip, and keyboard arrow adjustments.

Give both Before and After identical framing and dimensions so dragging the divider reveals pixel-aligned differences.

## Accessibility and interaction

- Interactive split-view comparator for two visual panels with percentage clipping, zero-rebuild pointer-captured drag divider, tactile handle grip, and keyboard arrow adjustments.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Interactive split-view comparator for two visual panels with percentage clipping, zero-rebuild pointer-captured drag divider, tactile handle grip, and keyboard arrow adjustments.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Before and after

Drag the handle or focus and press Left/Right arrow keys to compare two layered UI panels seamlessly.

````csharp
new ImageCompare
{
    BeforeLabel = "Wireframe",
    AfterLabel = "Arc Surface",
    InitialPosition = 0.52,
    Height = 260f,
    Before = wireframeNode,
    After = styledNode,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ImageCompare BeforeLabel="Wireframe"
              AfterLabel="Arc Surface"
              InitialPosition="0.52"
              Height="260"
              Before="@_wireframeNode"
              After="@_styledNode" />
````

### Light vs Dark contrast check

Compare fixed light and dark theme planes side-by-side in one split frame.

````csharp
new ImageCompare
{
    BeforeLabel = "Light Mode",
    AfterLabel = "Dark Mode",
    InitialPosition = 0.42,
    Height = 190f,
    Before = lightPanel,
    After = darkPanel,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ImageCompare BeforeLabel="Light Mode"
              AfterLabel="Dark Mode"
              InitialPosition="0.42"
              Height="190"
              Before="@_lightPanel"
              After="@_darkPanel" />
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](https://awaui.com/arc/components/barcode.md): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source and validation

- `src/AwA.Arc.Extras/Media/ImageCompare.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
