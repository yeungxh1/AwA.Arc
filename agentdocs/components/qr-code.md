# QR code

> Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.QrCode.QrCode`
- Install package: `AwAUI.Arc.QrCode`
- Gallery: https://awaui.com/arc/core/qr-code
- Canonical markdown: https://awaui.com/arc/components/qr-code.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/qr-code (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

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
using AwA.Arc.Qr;
using AwA.Arc.QrCode;

new QrCode
{
    Value = "https://awaui.com/docs",
    ModuleShape = QrModuleShape.Rounded,
    FinderShape = QrFinderShape.Rounded,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | `set` | `configuration` | Text used for the accessible label. |
| `BackgroundColor` | `Color?` | `null` | `set` | `configuration` | Controls the background color setting. |
| `BoostErrorCorrection` | `bool` | `true` | `set` | `configuration` | Controls the boost error correction behavior or state. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Optional human-readable caption rendered beneath the QR code. |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | `set` | `configuration` | Horizontal alignment of Caption. |
| `CaptionScale` | `float` | `1` | `set` | `configuration` | Font scale multiplier for Caption (clamped 0.6..2.0). |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | `set` | `configuration` | Selects the color scheme mode or option. |
| `ErrorCorrectionLevel` | `QrErrorCorrectionLevel` | `Medium` | `set` | `configuration` | ISO/IEC 18004 ECC level (Low, Medium, Quartile, High). |
| `FinderColor` | `Color?` | `null` | `set` | `configuration` | Controls the finder color setting. |
| `FinderShape` | `QrFinderShape` | `QrFinderShape.Auto` | `set` | `configuration` | Selects the finder shape mode or option. |
| `ForegroundColor` | `Color?` | `null` | `set` | `configuration` | Controls the foreground color setting. |
| `IconScale` | `double` | `0.22` | `set` | `configuration` | Controls the icon scale setting. |
| `MaxVersion` | `int` | `40` | `set` | `configuration` | Controls the max version setting. |
| `MinVersion` | `int` | `1` | `set` | `configuration` | Controls the min version setting. |
| `ModuleShape` | `QrModuleShape` | `QrModuleShape.Square` | `set` | `configuration` | Selects the module shape mode or option. |
| `QuietZoneModules` | `int` | `4` | `set` | `configuration` | Controls the quiet zone modules setting. |
| `Size` | `float` | `180` | `set` | `configuration` | Selects the component size and spacing scale. |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | `set` | `configuration` | Selects the status mode or option. |
| `Value` | `string?` | `null` | `set` | `configuration` | Text, URI, or structured QrPayload string to encode. |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | `set` | `configuration` | Selects the visual or behavioral variant exposed by the component. |
| `CenterContent` | `Node?` | `null` | `set` | `slot` | Content slot for center content. |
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

### `QrErrorCorrectionLevel` (enum)

Error correction level of a QR Code symbol (ISO/IEC 18004).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Low` | `` | `0` | Recovers approximately 7% of codewords. |
| `Medium` | `` | `1` | Recovers approximately 15% of codewords (default). |
| `Quartile` | `` | `2` | Recovers approximately 25% of codewords. |
| `High` | `` | `3` | Recovers approximately 30% of codewords; recommended with centered icons. |

### `QrFinderShape` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` |  |
| `Square` | `` | `1` |  |
| `Rounded` | `` | `2` |  |
| `Circle` | `` | `3` |  |

### `QrModuleShape` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Square` | `` | `0` |  |
| `Rounded` | `` | `1` |  |
| `Dots` | `` | `2` |  |

## Implementation notes

Generates and renders a scannable ISO/IEC 18004 QR Code using AwAUI's retained vector DrawingSurface, supporting Square/Rounded/Dots modules, custom finder eye geometry, centered logo excavation, lifecycle status overlays (Loading/Expired/Scanned/Error), and vector SVG export.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Generates and renders a scannable ISO/IEC 18004 QR Code using AwAUI's retained vector DrawingSurface, supporting Square/Rounded/Dots modules, custom finder eye geometry, centered logo excavation, lifecycle status overlays (Loading/Expired/Scanned/Error), and vector SVG export.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

Zero-dependency ISO/IEC 18004 QR Code (Versions 1–40) with Square, Rounded, and Dots modules, finder geometry, and status overlays.

````csharp
using AwA.Arc.Qr;
using AwA.Arc.QrCode;

new QrCode
{
    Value = "https://awaui.com/docs",
    ModuleShape = QrModuleShape.Rounded,
    FinderShape = QrFinderShape.Rounded,
};
````

### Interactive Payload Builder, Center Icon & SVG Export

Switch between URL, Wi-Fi, TOTP 2FA, vCard, and Geo payloads, toggle a branded center icon (ECC High), and generate pure SVG markup.

````csharp
string wifi = QrPayload.WiFi("AwA-Studio", "arc-design-2026");
var matrix = QrEncoder.Encode(wifi, QrErrorCorrectionLevel.High);
string svg = matrix.ToSvg(new QrSvgOptions { ModuleShape = QrModuleShape.Rounded });
````

### Shapes, custom finder tint & lifecycle status overlays

Brand corner finder patterns with FinderColor or display Expired / Scanned overlays during sign-in flows.

````csharp
new QrCode { Value = url, ModuleShape = QrModuleShape.Dots, FinderShape = QrFinderShape.Circle, FinderColor = Color.Parse("#3B5DC9") };
new QrCode { Value = url, Status = QrCodeStatus.Expired, OnRefresh = () => RefreshToken() };
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [Barcode](https://awaui.com/arc/components/barcode.md): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source and validation

- `src/AwA.Arc.QrCode/QrCode.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
