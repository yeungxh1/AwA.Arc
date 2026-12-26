# Data Matrix

> ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.QrCode.DataMatrix`
- Install package: `AwAUI.Arc.QrCode`
- Gallery: https://awaui.com/arc/core/data-matrix
- Canonical markdown: https://awaui.com/arc/components/data-matrix.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.QrCode
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.QrCode.ArcQrCodeControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.QrCode;

ArcQrCodeControls.Register();
new DataMatrix
{
    Value = "LOT-2026-12-A09",
    Size = 136f,
    Caption = "LOT-2026-12-A09",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | `set` | `configuration` | Text used for the accessible label. |
| `BackgroundColor` | `Color?` | `null` | `set` | `configuration` | Controls the background color setting. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Optional human-readable label beneath the symbol. |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | `set` | `configuration` | Selects the caption alignment mode or option. |
| `CaptionScale` | `float` | `1` | `set` | `configuration` | Controls the caption scale setting. |
| `ColorScheme` | `QrColorScheme` | `Scannable` | `set` | `configuration` | High-contrast Scannable or theme-reactive Adaptive palette. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's error message content. |
| `ForegroundColor` | `Color?` | `null` | `set` | `configuration` | Controls the foreground color setting. |
| `QuietZoneModules` | `int` | `2` | `set` | `configuration` | Quiet zone border thickness measured in modules. |
| `Size` | `float` | `160` | `set` | `configuration` | Square symbol dimension in logical pixels. |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | `set` | `configuration` | Selects the status mode or option. |
| `Value` | `string?` | `null` | `set` | `configuration` | Text payload encoded into the ECC 200 symbol. |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | `set` | `configuration` | Selects the visual or behavioral variant exposed by the component. |
| `OnRefresh` | `Action?` | `null` | `set` | `callback` | Invoked when the refresh event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BarcodeTextAlignment` (enum)

Horizontal alignment for human-readable text/caption below barcodes and 2D codes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Center` | `` | `1` |  |
| `Right` | `` | `2` |  |

### `QrCodeStatus` (enum)

Operational lifecycle status of a QrCode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Active` | `` | `0` |  |
| `Loading` | `` | `1` |  |
| `Expired` | `` | `2` |  |
| `Scanned` | `` | `3` |  |
| `Error` | `` | `4` |  |

### `QrCodeVariant` (enum)

Container framing appearance of a QrCode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bordered` | `` | `0` |  |
| `Borderless` | `` | `1` |  |

### `QrColorScheme` (enum)

Default color behavior across light and dark themes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scannable` | `` | `0` | High-contrast dark modules on a white surface in both light and dark themes. |
| `Adaptive` | `` | `1` | Follows active theme Foreground and Surface tokens. |

## Implementation notes

Generates and renders a scannable ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode using AwAUI's retained vector DrawingSurface, supporting sizing, quiet zone, optional caption, error state overlays, SVG export, and pure-.NET zero-dependency PNG export.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export.
- Generates and renders a scannable ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode using AwAUI's retained vector DrawingSurface, supporting sizing, quiet zone, optional caption, error state overlays, SVG export, and pure-.NET zero-dependency PNG export.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ECC 200 Data Matrix

Compact ISO/IEC 16022 2D barcode ideal for electronics labels, pharmaceuticals, and logistics tags.

````csharp
using AwA.Arc.QrCode;

ArcQrCodeControls.Register();
new DataMatrix
{
    Value = "LOT-2026-12-A09",
    Size = 136f,
    Caption = "LOT-2026-12-A09",
};
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Source and validation

- `src/AwA.Arc.QrCode/DataMatrix.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
