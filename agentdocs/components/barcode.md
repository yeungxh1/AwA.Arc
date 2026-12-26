# Barcode

> Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.QrCode.Barcode`
- Install package: `AwAUI.Arc.QrCode`
- Gallery: https://awaui.com/arc/core/barcode
- Canonical markdown: https://awaui.com/arc/components/barcode.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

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
using AwA.Arc.Barcode;
using AwA.Arc.QrCode;

ArcQrCodeControls.Register();
new Barcode { Value = "AWA-ARC-2026", Symbology = BarcodeSymbology.Code128, Width = 240f, Height = 82f };
new Barcode { Value = "400638133393", Symbology = BarcodeSymbology.Ean13, Width = 220f, Height = 82f };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | `set` | `configuration` | Text used for the accessible label. |
| `BackgroundColor` | `Color?` | `null` | `set` | `configuration` | Controls the background color setting. |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | `set` | `configuration` | Selects the color scheme mode or option. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's error message content. |
| `ForegroundColor` | `Color?` | `null` | `set` | `configuration` | Controls the foreground color setting. |
| `Height` | `float` | `84` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `QuietZoneModules` | `int` | `10` | `set` | `configuration` | Controls the quiet zone modules setting. |
| `ShowText` | `bool` | `true` | `set` | `configuration` | Displays human-readable text beneath the bars. |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | `set` | `configuration` | Selects the status mode or option. |
| `Symbology` | `BarcodeSymbology` | `Code128` | `set` | `configuration` | Code128, Code128B, Code128C, Code39, Ean13, Ean8, UpcA, Itf, or Codabar. |
| `Text` | `string?` | `null` | `set` | `configuration` | Optional text override beneath the bars. Defaults to DisplayText. |
| `TextAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | `set` | `configuration` | Horizontal alignment of human-readable text beneath the bars. |
| `TextScale` | `float` | `1` | `set` | `configuration` | Font scale multiplier for the human-readable text (clamped 0.6..2.0). |
| `Value` | `string?` | `null` | `set` | `configuration` | Payload encoded into bars (auto-computes check digits for EAN/UPC when omitted). |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | `set` | `configuration` | Selects the visual or behavioral variant exposed by the component. |
| `Width` | `float` | `260` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `OnRefresh` | `Action?` | `null` | `set` | `callback` | Invoked when the refresh event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BarcodeSymbology` (enum)

Supported 1D linear barcode symbologies.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Code128` | `` | `0` | Code 128 automatic switching between Code Set B and Code Set C (ISO/IEC 15417). |
| `Code128B` | `` | `1` | Code 128 Code Set B (ASCII 32..127). |
| `Code128C` | `` | `2` | Code 128 Code Set C (even-length numeric digit pairs). |
| `Code39` | `` | `3` | Code 39 alphanumeric (ISO/IEC 16388). |
| `Ean13` | `` | `4` | EAN-13 retail barcode (12 digits auto-check or 13 digits validated). |
| `Ean8` | `` | `5` | EAN-8 compact retail barcode (7 digits auto-check or 8 digits validated). |
| `UpcA` | `` | `6` | UPC-A North American retail barcode (11 digits auto-check or 12 digits validated). |
| `Itf` | `` | `7` | Interleaved 2 of 5 (even-length numeric digits, ISO/IEC 16390). |
| `Codabar` | `` | `8` | Codabar (digits and `- $ : / . +`, optional A–D start/stop delimiters). |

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

Renders a scannable 1D linear barcode (Code 128 Auto/B/C, Code 39, EAN-13, EAN-8, UPC-A, ITF, Codabar) using AwAUI's retained vector DrawingSurface, with configurable human-readable text, font scaling, alignment, error state overlay, SVG export, and pure-.NET zero-dependency PNG export.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.
- Renders a scannable 1D linear barcode (Code 128 Auto/B/C, Code 39, EAN-13, EAN-8, UPC-A, ITF, Codabar) using AwAUI's retained vector DrawingSurface, with configurable human-readable text, font scaling, alignment, error state overlay, SVG export, and pure-.NET zero-dependency PNG export.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Linear barcode symbologies

Zero-dependency retained-vector barcodes supporting Code 128, Code 39, EAN-13/8, UPC-A, ITF, and Codabar with SVG/PNG export.

````csharp
using AwA.Arc.Barcode;
using AwA.Arc.QrCode;

ArcQrCodeControls.Register();
new Barcode { Value = "AWA-ARC-2026", Symbology = BarcodeSymbology.Code128, Width = 240f, Height = 82f };
new Barcode { Value = "400638133393", Symbology = BarcodeSymbology.Ean13, Width = 220f, Height = 82f };
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Source and validation

- `src/AwA.Arc.QrCode/Barcode.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
