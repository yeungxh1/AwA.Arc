# Gradient mesh

> Interactive linear-light mesh gradient surface with draggable points, Lissajous drift, film grain and CSS/PNG export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media`
- Class: `AwA.Arc.GradientMesh.GradientMesh`
- Install package: `AwAUI.Arc.GradientMesh`
- Gallery: https://awaui.com/arc/core/gradient-mesh
- Canonical markdown: https://awaui.com/arc/components/gradient-mesh.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/gradient-mesh (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive linear-light mesh gradient surface with draggable points, Lissajous drift, film grain and CSS/PNG export.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.GradientMesh
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.GradientMesh.ArcGradientMeshControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.GradientMesh;

new GradientMesh
{
    Label = "Interactive gradient mesh",
    BaseColor = Color.Parse("#F8EFE4"),
    Grain = 0.3,
    IsAnimated = true,
    Speed = 1.0,
    MaxPoints = 8,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `Theme Accent` | `set` | `configuration` | Color used for the selection ring on active point handles and swatches. |
| `BaseColor` | `Color` | `#F8EFE4` | `set` | `configuration` | Base background color painted behind all radial lobes. |
| `Grain` | `double` | `0.3` | `set` | `configuration` | Deterministic triangular-PDF film grain intensity from 0 (none) to 1 (strongest). |
| `Height` | `float` | `0` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `Hint` | `string` | `"Drag a point to move it. Double click to add one."` | `set` | `configuration` | Text value controlling the component's hint content. |
| `IsAnimated` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the animated state. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Controls whether the component is in the paused state. |
| `Label` | `string` | `"Gradient mesh"` | `set` | `configuration` | Visible label text rendered by the control. |
| `MaxPoints` | `int` | `8` | `set` | `configuration` | Maximum number of points allowed in the mesh, clamped between 2 and 8. |
| `Mode` | `GradientMeshMode` | `Editor` | `set` | `configuration` | Interactive Editor with draggable handles & floating glass inspector, or edge-to-edge Background mode. |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | Controls the reduce transparency behavior or state. |
| `SelectedPointIndex` | `int?` | `0` | `set` | `configuration` | Selected point index (0..N-1) or -1 to target BaseColor. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Width` | `float` | `0` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `Palette` | `IReadOnlyList<GradientMeshSwatch>?` | `9 default swatches` | `set` | `data` | Named color swatches offered in the inspector bar (Vermillion through Cream). |
| `Points` | `IReadOnlyList<GradientMeshPoint>?` | `5 default points` | `set` | `data` | Ordered bottom-to-top color lobes (Ink, Iris, Vermillion, Apricot, Rose) blended in linear light. |
| `OnChanged` | `Action<GradientMeshValue>?` | `null` | `set` | `callback` | Invoked when the changed event occurs; inspect the delegate signature for its event payload. |
| `OnExported` | `Action<GradientMeshExportFormat, string, byte[]>?` | `null` | `set` | `callback` | Invoked when the exported event occurs; inspect the delegate signature for its event payload. |
| `SelectedPointIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked after selected point index changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentPhase` | `double` | `not extracted` | `get` | `read-only` | Read-only current phase state exposed by the component. |
| `CurrentSelectedIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current selected index state exposed by the component. |
| `HasEdited` | `bool` | `not extracted` | `get` | `read-only` | Read-only has edited state exposed by the component. |
| `HoveredPointIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered point index state exposed by the component. |
| `IsColorPickerOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is color picker open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Most recent screen-reader announcement string. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GradientMeshExportFormat` (enum)

Output format emitted by GradientMesh export actions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Css` | `` | `0` |  |
| `Png` | `` | `1` |  |

### `GradientMeshMode` (enum)

Display and interaction mode of a GradientMesh control.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Editor` | `` | `0` | Interactive editor with draggable point handles, floating frosted-glass inspector, canvas hint, and CSS/PNG export. |
| `Background` | `` | `1` | Pure live ambient mesh gradient filling its surface edge-to-edge without handles, inspector, or chrome. |

### `GradientMeshPoint` (class)

A single normalized color lobe on a GradientMesh canvas.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string?` | `` | Display or lookup name for the model instance. |
| `Color` | `Color` | `` | Structured data supplied by the consuming application. |
| `X` | `double` | `` | Numeric value supplied by the consuming application. |
| `Y` | `double` | `` | Numeric value supplied by the consuming application. |
| `Spread` | `double` | `` | Numeric value supplied by the consuming application. |
| `Hex` | `string` | `` | Text data supplied by the consuming application. |

### `GradientMeshSwatch` (record)

Named color swatch offered in the GradientMesh floating glass inspector.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Color` | `Color` | `` | Structured data supplied by the consuming application. |
| `Hex` | `string` | `` | Text data supplied by the consuming application. |

### `GradientMeshValue` (class)

Immutable snapshot of a GradientMesh configuration.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `BaseColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `BaseHex` | `string` | `` | Text data supplied by the consuming application. |
| `Grain` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsAnimated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Points` | `IReadOnlyList<GradientMeshPoint>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Interactive linear-light mesh gradient editor and live background renderer matching `TKCode.Arc.GradientMesh` 1:1. Renders smoothstep elliptical radial lobes in linear light over BaseColor with deterministic 1:1 film grain, critically-damped springs, OKLab color chases, seamless 20-second Lissajous drift, draggable 44px handles, dashed reach ellipse, canvas onboarding hint, floating frosted-glass inspector with HSV/Hex custom picker, and CSS/PNG export.

Use GradientMesh for creative theme studios, hero banners, and state-reactive ambient surfaces. Keep Points between 3 and 6 well-separated lobes so linear-light blends stay luminous, and adapt Background palettes to light and dark modes for legible foreground copy.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Renders smoothstep elliptical radial lobes in linear light over BaseColor with deterministic 1:1 film grain, critically-damped springs, OKLab color chases, seamless 20-second Lissajous drift, draggable 44px handles, dashed reach ellipse, canvas onboarding hint, floating frosted-glass inspector with HSV/Hex custom picker, and CSS/PNG export.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Interactive linear-light mesh gradient editor and live background renderer matching `TKCode.Arc.GradientMesh` 1:1.
- Renders smoothstep elliptical radial lobes in linear light over BaseColor with deterministic 1:1 film grain, critically-damped springs, OKLab color chases, seamless 20-second Lissajous drift, draggable 44px handles, dashed reach ellipse, canvas onboarding hint, floating frosted-glass inspector with HSV/Hex custom picker, and CSS/PNG export.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Preview

Drag color points directly on the canvas to sculpt the linear-light blend, double-click empty space to add a point, scroll over a handle to adjust its spread, or use the floating frosted-glass inspector to pick swatches, tune film grain, toggle 20-second Lissajous drift, randomize schemes, or export CSS and a 2400px PNG.

````csharp
using AwA.Arc.GradientMesh;

new GradientMesh
{
    Label = "Interactive gradient mesh",
    BaseColor = Color.Parse("#F8EFE4"),
    Grain = 0.3,
    IsAnimated = true,
    Speed = 1.0,
    MaxPoints = 8,
};
````

### Background mode

Mode="Background" fills its container edge-to-edge with no handles, border, or inspector, ignores pointer input, hides from assistive technology, and morphs points smoothly in OKLab when you switch palettes.

````csharp
using AwA.Arc.GradientMesh;

new Div
{
    Class = "relative w-full max-w-[780px] min-h-[360px] overflow-hidden rounded-panel border border-border shadow-resting",
    Children =
    [
        new GradientMesh
        {
            Mode = GradientMeshMode.Background,
            BaseColor = baseColor,
            Points = points,
            Grain = 0.26,
            IsAnimated = true,
            Speed = 0.7,
            Class = "absolute inset-0 w-full h-full",
        },
        heroOverlay,
    ],
};
````

### Curated presets & live export

Explore all eight official curated color schemes (Warm Editorial, Aurora, Sunset, Ocean, Velvet, Botanical Silk, Kyoto Dawn, Cobalt Atelier) with OKLab slot morphing, interactive handle sculpting, and live CSS & 24-bit RGB PNG export inspection.

````csharp
var aurora = GradientMeshDefaults.FindPreset("aurora")!;
mesh.ApplyPreset(aurora);

string css = mesh.ExportCss();
byte[] png = mesh.ExportPngBytes(width: 2400, height: 1600);
````

## Related

- [Carousel](https://awaui.com/arc/components/carousel.md): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](https://awaui.com/arc/components/image-compare.md): Interactive draggable before/after split comparison frame.
- [Page viewer](https://awaui.com/arc/components/page-viewer.md): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](https://awaui.com/arc/components/image-annotator.md): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](https://awaui.com/arc/components/qr-code.md): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Source and validation

- `src/AwA.Arc.GradientMesh/GradientMesh.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
