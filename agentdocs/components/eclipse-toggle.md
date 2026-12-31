# Eclipse toggle

> Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.

## Identity

- Kind: `component`
- Section / category: `Components` / `Toggles`
- Class: `AwA.Arc.EclipseToggle.EclipseToggle`
- Install package: `AwAUI.Arc.EclipseToggle`
- Gallery: https://awaui.com/arc/core/eclipse-toggle
- Canonical markdown: https://awaui.com/arc/components/eclipse-toggle.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/eclipse-toggle (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.EclipseToggle
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.EclipseToggle.ArcEclipseToggleControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.EclipseToggle;

new EclipseToggle
{
    Mode = EclipseToggleMode.Stage,
    Width = 640,
    Height = 480,
    IsDark = false,
    IsDarkChanged = isDark => Console.WriteLine(isDark ? "Dark" : "Light"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables pointer drag, click, and keyboard interaction. |
| `Height` | `float` | `0` | `set` | `configuration` | Optional explicit outer component height in logical pixels. |
| `IsDark` | `bool` | `false` | `set` | `configuration` | Whether the toggle is in Dark (total solar eclipse) mode. |
| `Label` | `string` | `"Dark / light solar eclipse toggle"` | `set` | `configuration` | Accessible switch label announced by assistive technologies. |
| `Mode` | `EclipseToggleMode` | `Stage` | `set` | `configuration` | Stage renders the full dynamic sky, starfield, and full-viewport vortex; Compact sizes around the pill track. |
| `SyncArcTheme` | `bool` | `false` | `set` | `configuration` | When true, committing a toggle also switches ArcThemeManager between Light and Dark. |
| `TrackHeight` | `float` | `0` | `set` | `configuration` | Optional explicit recessed pill track height in logical pixels (defaults proportionally to viewport). |
| `TrackWidth` | `float` | `0` | `set` | `configuration` | Optional explicit recessed pill track width in logical pixels (defaults proportionally to viewport). |
| `Width` | `float` | `0` | `set` | `configuration` | Optional explicit outer component width in logical pixels. |
| `IsDarkChanged` | `Action<bool>?` | `null` | `set` | `callback` | Fired when the user commits a toggle between Light and Dark. |
| `OnChanged` | `Action<EclipseToggleState>?` | `null` | `set` | `callback` | Fired on toggle commit with the full live eclipse state snapshot. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveParticleCount` | `int` | `not extracted` | `get` | `read-only` | Read-only active particle count state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCoronaIntensity` | `double` | `not extracted` | `get` | `read-only` | Read-only current corona intensity state exposed by the component. |
| `CurrentIsDark` | `bool` | `not extracted` | `get` | `read-only` | Read-only current is dark state exposed by the component. |
| `CurrentProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only current progress state exposed by the component. |
| `CurrentSkyDarkness` | `double` | `not extracted` | `get` | `read-only` | Read-only current sky darkness state exposed by the component. |
| `CurrentSunriseWarmth` | `double` | `not extracted` | `get` | `read-only` | Read-only current sunrise warmth state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `EclipseToggleMode` (enum)

Display presentation mode for EclipseToggle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Stage` | `` | `0` | Full cinematic stage matching the reference showcase: dynamic atmospheric sky backdrop, wide radial solar wash, full-stage twinkling starfield, and full-viewport swirling spiral vortex. |
| `Compact` | `` | `1` | Standalone toggle control sized around the recessed pill track with transparent exterior (optional overflowing corona and vortex particles around the pill). |

### `EclipseToggleState` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Progress` | `double` | `` | Numeric value supplied by the consuming application. |
| `SkyDarkness` | `double` | `` | Numeric value supplied by the consuming application. |
| `SunriseWarmth` | `double` | `` | Numeric value supplied by the consuming application. |
| `CoronaIntensity` | `double` | `` | Numeric value supplied by the consuming application. |
| `ActiveParticleCount` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Interactive solar-eclipse dark/light theme toggle featuring a real-time 3D normal-mapped rolling cratered Moon, soft-neumorphic recessed pill track, dynamic solar bloom, burnt-orange sunrise crescent, volumetric eclipse corona, colour-batched bidirectional swirling spiral particle comets, and a 266-star field. Supports click/tap, real-time pointer drag scrubbing with snap-back or flick commit, and keyboard control with zero per-frame DOM rebuilds (InvalidatePaint only).

## Accessibility and interaction

- Supports click/tap, real-time pointer drag scrubbing with snap-back or flick commit, and keyboard control with zero per-frame DOM rebuilds (InvalidatePaint only).

## Motion

- Interactive solar-eclipse dark/light theme toggle featuring a real-time 3D normal-mapped rolling cratered Moon, soft-neumorphic recessed pill track, dynamic solar bloom, burnt-orange sunrise crescent, volumetric eclipse corona, colour-batched bidirectional swirling spiral particle comets, and a 266-star field.

## Responsive and platform behavior

- Supports click/tap, real-time pointer drag scrubbing with snap-back or flick commit, and keyboard control with zero per-frame DOM rebuilds (InvalidatePaint only).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Preview

Click, press Space/Enter, or drag the 3D cratered Moon across the recessed pill track to eclipse the glowing Sun. Crossing into totality triggers a diamond-ring flare, volumetric corona, and a counter-clockwise swirling spiral burst settling into twinkling stars; pulling away reveals a burnt-orange sunrise crescent as the stars vortex clockwise back into the sun.

````csharp
using AwA.Arc.EclipseToggle;

new EclipseToggle
{
    Mode = EclipseToggleMode.Stage,
    Width = 640,
    Height = 480,
    IsDark = false,
    IsDarkChanged = isDark => Console.WriteLine(isDark ? "Dark" : "Light"),
};
````

### Compact standalone toggle

Set Mode="EclipseToggleMode.Compact" to embed the solar-eclipse toggle cleanly inside headers, toolbars, or settings rows with optional SyncArcTheme integration.

````csharp
using AwA.Arc.EclipseToggle;

new EclipseToggle
{
    Mode = EclipseToggleMode.Compact,
    TrackWidth = 148,
    TrackHeight = 72,
    SyncArcTheme = true,
};
````

## Related

- [Switch](https://awaui.com/arc/components/switch.md): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](https://awaui.com/arc/components/checkbox.md): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](https://awaui.com/arc/components/radio-group.md): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](https://awaui.com/arc/components/radio-cards.md): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](https://awaui.com/arc/components/segmented-control.md): Compact pill/rounded mode selector with an elevated active thumb.

## Source and validation

- `src/AwA.Arc.EclipseToggle/EclipseToggle.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
