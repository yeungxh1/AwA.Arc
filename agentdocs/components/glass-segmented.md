# Glass segmented

> Glassmorphic segmented switcher with frosted refractive sliding thumb.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Glass`
- Class: `AwA.Arc.Special.GlassSegmented`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/glass-segmented
- Canonical markdown: https://awaui.com/arc/components/glass-segmented.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need glassmorphic segmented switcher with frosted refractive sliding thumb.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new GlassSegmented();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BlurRadius` | `double` | `22` | `set` | `configuration` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `DefaultSelectedIndex` | `int` | `0` | `set` | `configuration` | Initial selected segment index when uncontrolled and SelectedIndex is null (default 0). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables the entire segmented control (renders at 0.5 opacity and blocks interaction). |
| `Label` | `string` | `"Glass segmented control"` | `set` | `configuration` | Accessible label for the segmented tab list. |
| `LensSwell` | `double` | `2` | `set` | `configuration` | How far the selection lens swells on every side while pressed or dragged, in px (default 2). |
| `NoBackdrop` | `bool` | `false` | `set` | `configuration` | When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so whatever lies behind the track shows through sharp. |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | When true, renders an opaque track (`SurfaceRaised` + `Border`) and opaque lens (`Surface` + `BorderStrong`) with no blur and no sheen. |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Controlled or initial selected segment index. Animates smoothly when updated externally. |
| `SheenIntensity` | `double` | `1` | `set` | `configuration` | Pointer sheen and localized rim glow intensity (0..1; default 1). |
| `Items` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Convenience string items list (mirrors `ItemsSource`); used when Segments is not provided. |
| `Segments` | `IReadOnlyList<GlassSegment>?` | `null` | `set` | `data` | Explicit segment definitions (label, optional icon, enabled state). |
| `OnSelect` | `Action<int, GlassSegment>?` | `null` | `set` | `callback` | Invoked when a usable segment is selected by click, drag release, or keyboard navigation. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root track element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSelectedIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active selected index state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dragging state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | `get` | `read-only` | Read-only is frosted state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | `get` | `read-only` | Read-only is solid state exposed by the component. |
| `UnderLensIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only under lens index state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GlassSegment` (class)

One selectable option inside GlassSegmented.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Accessible label for the segmented tab list. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

A segmented control on frosted glass: a row of options on a translucent pill track that blurs what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer sheen. The selection is a brighter glass lens whose leading and trailing edges spring independently (LeadSpring and TrailSpring) so it stretches toward its new segment and draws together as it lands. Pressing the selected segment swells the lens; dragging scrubs smoothly across variable-width segments and selects the nearest option on release. Supports Arrows/Home/End (wrapping, skipping disabled segments, roving TabIndex), NoBackdrop, ReduceTransparency, and Reduced/Off motion with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Pressing the selected segment swells the lens; dragging scrubs smoothly across variable-width segments and selects the nearest option on release.

## Motion

- Glassmorphic segmented switcher with frosted refractive sliding thumb.
- A segmented control on frosted glass: a row of options on a translucent pill track that blurs what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer sheen.
- The selection is a brighter glass lens whose leading and trailing edges spring independently (LeadSpring and TrailSpring) so it stretches toward its new segment and draws together as it lands.
- Supports Arrows/Home/End (wrapping, skipping disabled segments, roving TabIndex), NoBackdrop, ReduceTransparency, and Reduced/Off motion with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- A segmented control on frosted glass: a row of options on a translucent pill track that blurs what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer sheen.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### GlassSegmented

Glassmorphic segmented switcher with frosted refractive sliding thumb.

````csharp
using AwA.Arc.Special;

new GlassSegmented();
````

## Related

- [Glass card](https://awaui.com/arc/components/glass-card.md): Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- [Glass menu](https://awaui.com/arc/components/glass-menu.md): Translucent floating glass menu with crisp active rows and optical refraction.
- [Glass tab bar](https://awaui.com/arc/components/glass-tab-bar.md): Floating frosted-glass navigation tab bar with spring-sliding glass lens.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Glass/GlassSegmented.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
