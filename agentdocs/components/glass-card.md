# Glass card

> Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Glass`
- Class: `AwA.Arc.Special.GlassCard`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/glass-card
- Canonical markdown: https://awaui.com/arc/components/glass-card.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.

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

new GlassCard();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BlurRadius` | `double` | `22` | `set` | `configuration` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `CornerRadius` | `double?` | `null` | `set` | `configuration` | Optional corner radius override in px; defaults to RadiusPanel. |
| `Eyebrow` | `string` | `"Optical Glass"` | `set` | `configuration` | Fallback eyebrow text rendered when no Children, Child, or Content is provided. |
| `Height` | `float?` | `null` | `set` | `configuration` | Optional fixed height in px. When omitted, sizes automatically to fit its content. |
| `MaxTilt` | `double` | `0` | `set` | `configuration` | Largest lean toward the pointer in degrees (0..20); 0 (the default) keeps the card flat and only moves the light. |
| `NoBackdrop` | `bool` | `false` | `set` | `configuration` | When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so whatever lies behind the card shows through sharp (matching `NoBackdrop` mode). |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | When true, renders an opaque raised surface with a plain 1px border, no blur, and no sheen (matching the ArcDesign `ReduceTransparency` accessibility token). |
| `SheenIntensity` | `double` | `1` | `set` | `configuration` | Strength of the pointer sheen and localized edge glow (0..1); 0 leaves the glass still. |
| `Subtitle` | `string` | `"Specular edge light and pointer-driven surface sheen."` | `set` | `configuration` | Fallback subtitle text rendered when no custom content is provided. |
| `Tilt` | `Point` | `Point` | `set` | `configuration` | External light &amp; lean direction while the pointer is not over the card (-1..1 on each axis; (0, 0) is at rest). |
| `TiltDepth` | `double` | `1200` | `set` | `configuration` | Distance of the viewer from the card for perspective tilt, in px (default 1200; larger is flatter). |
| `Title` | `string` | `"Frosted Glass Card"` | `set` | `configuration` | Fallback title text rendered when no custom content is provided. |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed width in px. When omitted with default content, defaults to 340px. |
| `Child` | `Node?` | `null` | `set` | `slot` | Single child node rendered inside the card when Children is empty. |
| `Content` | `Node?` | `null` | `set` | `slot` | Alias for Child matching Avalonia `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Arbitrary child nodes rendered inside the frosted glass card. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentLean` | `Point` | `not extracted` | `get` | `read-only` | Read-only current lean state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | `get` | `read-only` | Read-only is frosted state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | `get` | `read-only` | Read-only is solid state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

A card of frosted glass: arbitrary child content sits on a real blurred, neutrally tinted copy of what lies behind the card (DrawBackdrop), framed by a 1px directional edge light that is bright along the top left and fades to a faint shade at the bottom right. A spring-smoothed radial sheen follows the pointer and brightens the edge near it; with MaxTilt the card also leans toward the pointer in 3D perspective while preserving real backdrop blur. Tilt drives the same light and lean from an external signal (such as device orientation or sliders) while the pointer is elsewhere. Zero DOM rebuilds occur during pointer tracking, sheen springing, or 3D perspective tilt animation.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A card of frosted glass: arbitrary child content sits on a real blurred, neutrally tinted copy of what lies behind the card (DrawBackdrop), framed by a 1px directional edge light that is bright along the top left and fades to a faint shade at the bottom right.
- A spring-smoothed radial sheen follows the pointer and brightens the edge near it; with MaxTilt the card also leans toward the pointer in 3D perspective while preserving real backdrop blur.
- Zero DOM rebuilds occur during pointer tracking, sheen springing, or 3D perspective tilt animation.

## Responsive and platform behavior

- Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- A spring-smoothed radial sheen follows the pointer and brightens the edge near it; with MaxTilt the card also leans toward the pointer in 3D perspective while preserving real backdrop blur.
- Tilt drives the same light and lean from an external signal (such as device orientation or sliders) while the pointer is elsewhere.
- Zero DOM rebuilds occur during pointer tracking, sheen springing, or 3D perspective tilt animation.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### GlassCard

Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.

````csharp
using AwA.Arc.Special;

new GlassCard();
````

## Related

- [Glass menu](https://awaui.com/arc/components/glass-menu.md): Translucent floating glass menu with crisp active rows and optical refraction.
- [Glass segmented](https://awaui.com/arc/components/glass-segmented.md): Glassmorphic segmented switcher with frosted refractive sliding thumb.
- [Glass tab bar](https://awaui.com/arc/components/glass-tab-bar.md): Floating frosted-glass navigation tab bar with spring-sliding glass lens.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Glass/GlassCard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
