# Holo card

> Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Surfaces`
- Class: `AwA.Arc.Special.HoloCard`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/holo-card
- Canonical markdown: https://awaui.com/arc/components/holo-card.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.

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

new HoloCard();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BackDetail` | `string` | `"Telescope bay 4, Fridays at dusk"` | `set` | `configuration` | Text value controlling the component's back detail content. |
| `BackTitle` | `string` | `"Clear skies"` | `set` | `configuration` | Text value controlling the component's back title content. |
| `BadgeText` | `string` | `"Patron"` | `set` | `configuration` | Text value controlling the component's badge text content. |
| `CornerRadius` | `double` | `22` | `set` | `configuration` | Corner radius in px. Default 22. |
| `FrontSubtitle` | `string` | `"Night observer"` | `set` | `configuration` | Text value controlling the component's front subtitle content. |
| `FrontTitle` | `string` | `"Mira Okafor"` | `set` | `configuration` | Text value controlling the component's front title content. |
| `Intensity` | `double` | `1` | `set` | `configuration` | Strength of the foil, glitter, and glare (0..1; 0 leaves the content plain). Default 1. |
| `IsFlipped` | `bool?` | `null` | `set` | `configuration` | Controlled flip state. Setting it smoothly turns the card (+180°) without raising flip callbacks. |
| `Label` | `string` | `"Holographic member card"` | `set` | `configuration` | Accessible name for the card. |
| `MaxTilt` | `double` | `14` | `set` | `configuration` | Maximum tilt angle in degrees at the card's edges (0..60; 0 disables tilt). Default 14. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (Full, Reduced, Off). |
| `ReducedMotion` | `bool?` | `null` | `set` | `configuration` | Optional per-instance reduced motion override. |
| `RoleDescription` | `string` | `"flip card"` | `set` | `configuration` | Accessible role description when flippable (default `"flip card"`). |
| `SerialNumber` | `string` | `"Pass LX-0417-MO"` | `set` | `configuration` | Text value controlling the component's serial number content. |
| `TiltOnly` | `bool` | `false` | `set` | `configuration` | When true, disables flipping even when using built-in default faces. |
| `TiltX` | `double?` | `null` | `set` | `configuration` | Optional controlled X tilt override in degrees. |
| `TiltY` | `double?` | `null` | `set` | `configuration` | Optional controlled Y tilt override in degrees. |
| `Width` | `double?` | `null` | `set` | `configuration` | Optional explicit card width in px (5:7 aspect ratio). Defaults to 300 px. |
| `Back` | `Node?` | `null` | `set` | `slot` | Custom back face content. When Front is set and Back is null, the card only tilts. |
| `Front` | `Node?` | `null` | `set` | `slot` | Custom front face content, stretched over the whole 5:7 card and clipped to its corners. |
| `FlippedChanged` | `Action<HoloCardFlippedEventArgs>?` | `null` | `set` | `callback` | Raised with full HoloCardFlippedEventArgs (including flip direction) on user or programmatic flip. |
| `OnFlippedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when a click, tap, keyboard press, or Flip(HoloCardFlipSide) turns the card over. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanFlip` | `bool` | `not extracted` | `get` | `read-only` | Read-only can flip state exposed by the component. |
| `CurrentFade` | `double` | `not extracted` | `get` | `read-only` | Read-only current fade state exposed by the component. |
| `CurrentFlipAngle` | `double` | `not extracted` | `get` | `read-only` | Read-only current flip angle state exposed by the component. |
| `CurrentFlipTarget` | `double` | `not extracted` | `get` | `read-only` | Read-only current flip target state exposed by the component. |
| `CurrentHover` | `double` | `not extracted` | `get` | `read-only` | Read-only current hover state exposed by the component. |
| `CurrentLightX` | `double` | `not extracted` | `get` | `read-only` | Read-only current light x state exposed by the component. |
| `CurrentLightY` | `double` | `not extracted` | `get` | `read-only` | Read-only current light y state exposed by the component. |
| `CurrentTiltX` | `double` | `not extracted` | `get` | `read-only` | Read-only current tilt x state exposed by the component. |
| `CurrentTiltY` | `double` | `not extracted` | `get` | `read-only` | Read-only current tilt y state exposed by the component. |
| `EffectiveIsFlipped` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective is flipped state exposed by the component. |
| `IsFlipping` | `bool` | `not extracted` | `get` | `read-only` | Read-only is flipping state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `HoloCardFlipSide` (enum)

What turned a HoloCard over, and so which way it spun.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Right` | `` | `0` | A click or tap on the right half: the card spins a further half turn to the right (+180°). |
| `Left` | `` | `1` | A click or tap on the left half: the card spins half a turn back to the left (−180°). |
| `Keyboard` | `` | `2` | Enter or Space: the card spins to the right (+180°). |
| `Programmatic` | `` | `3` | Flip(HoloCardFlipSide) or a controlled IsFlipped update. |

### `HoloCardFlippedEventArgs` (class)

Event arguments raised when a HoloCard flips.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsFlipped` | `bool` | `` | Whether the back now faces the viewer. |
| `Side` | `HoloCardFlipSide` | `` | What turned the card over: a click on the left or right half, the keyboard, or code. |

## Implementation notes

A holographic collectible 5:7 card (Arc Holo card, design reference) with spring-damped 3D perspective tilt, pointer-tracked rainbow diffraction foil (ColorDodge), parallax glitter constellation (Overlay), radial specular glare (Overlay), 1 px luminous edge rim, leaning floating shadow, and smooth 180° double-sided flip. Click left/right half (spins −180° / +180°) or press Enter/Space to turn it over; zero DOM rebuilds during animation.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A holographic collectible 5:7 card (Arc Holo card, design reference) with spring-damped 3D perspective tilt, pointer-tracked rainbow diffraction foil (ColorDodge), parallax glitter constellation (Overlay), radial specular glare (Overlay), 1 px luminous edge rim, leaning floating shadow, and smooth 180° double-sided flip.
- Click left/right half (spins −180° / +180°) or press Enter/Space to turn it over; zero DOM rebuilds during animation.

## Responsive and platform behavior

- Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- A holographic collectible 5:7 card (Arc Holo card, design reference) with spring-damped 3D perspective tilt, pointer-tracked rainbow diffraction foil (ColorDodge), parallax glitter constellation (Overlay), radial specular glare (Overlay), 1 px luminous edge rim, leaning floating shadow, and smooth 180° double-sided flip.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### HoloCard

Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.

````csharp
using AwA.Arc.Special;

new HoloCard();
````

## Related

- [Card mirror form](https://awaui.com/arc/components/card-mirror-form.md): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](https://awaui.com/arc/components/card-to-article.md): Summary card expanding smoothly into a full editorial article.
- [Control center](https://awaui.com/arc/components/control-center.md): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](https://awaui.com/arc/components/link-unfurl.md): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](https://awaui.com/arc/components/sheet-stack.md): Layered depth-scaled stacked modal sheets.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Surfaces/HoloCard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
