# Barcode scanner input

> HID wedge burst scanner input with prefix/suffix stripping, symbology validation, duplicate cooldown, camera provider hook and scan history.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.QrCode.BarcodeScannerInput`
- Install package: `AwAUI.Arc.QrCode`
- Gallery: https://awaui.com/arc/core/barcode-scanner-input
- Canonical markdown: https://awaui.com/arc/components/barcode-scanner-input.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need HID wedge burst scanner input with prefix/suffix stripping, symbology validation, duplicate cooldown, camera provider hook and scan history.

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
new BarcodeScannerInput
{
    ExpectedSymbology = BarcodeSymbology.Code128,
    ShowCameraButton = true,
    ShowHistory = true,
    OnScan = record => HandleScan(record.Value),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | `set` | `configuration` | Accessible label for the scanner input. |
| `BurstThresholdMs` | `double` | `50` | `set` | `configuration` | Maximum inter-keystroke delay classified as HID wedge burst. |
| `CameraProvider` | `IBarcodeCameraProvider?` | `null` | `set` | `configuration` | Optional platform camera scanner integration. |
| `CameraTimeout` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Timeout for camera scanning sessions (default: 15 seconds). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables input and action buttons. |
| `DuplicateCooldown` | `TimeSpan` | `2s` | `set` | `configuration` | Suppression window for duplicate accepted values. |
| `ExpectedSymbology` | `BarcodeSymbology?` | `null` | `set` | `configuration` | Optional symbology validation via BarcodeEncoder.TryEncode. |
| `MaxHistoryItems` | `int` | `20` | `set` | `configuration` | Maximum number of history records retained (default: 20). |
| `MinScanLength` | `int` | `4` | `set` | `configuration` | Minimum barcode character count required to classify a rapid burst as Scanner. |
| `Placeholder` | `string` | `"Scan or type barcode..."` | `set` | `configuration` | Placeholder text inside the scanner input field. |
| `Prefix` | `string?` | `null` | `set` | `configuration` | Optional prefix stripped from raw scanned values (e.g. `"]C1"`). |
| `ShowCameraButton` | `bool` | `true` | `set` | `configuration` | Shows the camera scan trigger button (default: true). |
| `ShowHistory` | `bool` | `true` | `set` | `configuration` | Shows the interactive scan history panel beneath the input (default: true). |
| `Suffix` | `string?` | `null` | `set` | `configuration` | Optional suffix stripped from raw scanned values (e.g. `"\r\n"`). |
| `TrimWhitespace` | `bool` | `true` | `set` | `configuration` | Trims leading/trailing whitespace before validation and duplicate detection (default: true). |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled input text value. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | `set` | `callback` | Optional clock delegate used for burst detection, duplicate cooldowns, and history timestamps. |
| `OnDuplicateScan` | `Action<BarcodeScanRecord>?` | `null` | `set` | `callback` | Invoked when an identical accepted value is scanned within DuplicateCooldown. |
| `OnHistorySelect` | `Action<BarcodeScanRecord>?` | `null` | `set` | `callback` | Invoked when the user selects a record from scan history. |
| `OnInvalidScan` | `Action<BarcodeScanRecord>?` | `null` | `set` | `callback` | Invoked when a scan fails validation. |
| `OnReady` | `Action<BarcodeScannerInput>?` | `null` | `set` | `callback` | Invoked once mounted for programmatic access or testing. |
| `OnScan` | `Action<BarcodeScanRecord>?` | `null` | `set` | `callback` | Invoked when a valid non-duplicate scan is accepted. |
| `Validator` | `Func<string, string>?` | `null` | `set` | `callback` | Optional custom validator returning `null`/empty when valid, or an error message when invalid. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked whenever the input value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CameraState` | `BarcodeCameraState` | `not extracted` | `get` | `read-only` | Read-only camera state state exposed by the component. |
| `History` | `IReadOnlyList<BarcodeScanRecord>` | `not extracted` | `get` | `read-only` | Read-only history state exposed by the component. |
| `SelectedHistoryId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected history id state exposed by the component. |
| `StatusMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only status message state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BarcodeCameraState` (enum)

Lifecycle state of the pluggable camera barcode scanner.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `CheckingPermission` | `` | `1` |  |
| `PermissionDenied` | `` | `2` |  |
| `Scanning` | `` | `3` |  |
| `Timeout` | `` | `4` |  |
| `Unsupported` | `` | `5` |  |
| `Error` | `` | `6` |  |

### `BarcodeScanRecord` (record)

Recorded entry in BarcodeScannerInput scan history.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Timestamp` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `Source` | `BarcodeScanSource` | `` | Structured data supplied by the consuming application. |
| `Status` | `BarcodeScanStatus` | `` | Structured data supplied by the consuming application. |
| `ErrorMessage` | `string?` | `` | Text data supplied by the consuming application. |
| `Symbology` | `BarcodeSymbology?` | `` | Structured data supplied by the consuming application. |

### `BarcodeScanSource` (enum)

Input source classification for a barcode scan event.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Keyboard` | `` | `0` |  |
| `Scanner` | `` | `1` | Detected via rapid HID wedge scanner keystroke burst. |
| `Camera` | `` | `2` | Captured through IBarcodeCameraProvider. |
| `Manual` | `` | `3` | Submitted programmatically or via explicit submit button. |

### `BarcodeScanStatus` (enum)

Validation and deduplication outcome of a scan event.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accepted` | `` | `0` |  |
| `Invalid` | `` | `1` |  |
| `Duplicate` | `` | `2` |  |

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

## Implementation notes

Reusable barcode scanner input supporting HID wedge rapid-burst detection, configurable prefix/suffix stripping, symbology check-digit and custom validation, duplicate suppression cooldown, pluggable IBarcodeCameraProvider camera capture with graceful fallback, and interactive scan history (select/delete/clear).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### HID wedge & validated scanner input

Detects rapid scanner keystroke bursts, strips prefixes/suffixes, validates symbology check digits, suppresses duplicates, and keeps scan history.

````csharp
using AwA.Arc.Barcode;
using AwA.Arc.QrCode;

ArcQrCodeControls.Register();
new BarcodeScannerInput
{
    ExpectedSymbology = BarcodeSymbology.Code128,
    ShowCameraButton = true,
    ShowHistory = true,
    OnScan = record => HandleScan(record.Value),
};
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Source and validation

- `src/AwA.Arc.QrCode/BarcodeScannerInput.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
