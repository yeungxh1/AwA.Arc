# Sticker peel

> Peelable glossy vinyl sticker with curl shadow.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Playful`
- Class: `AwA.Arc.Special.StickerPeel`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/sticker-peel
- Canonical markdown: https://awaui.com/arc/components/sticker-peel.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need peelable glossy vinyl sticker with curl shadow.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new StickerPeel();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Height` | `float?` | `null` | `set` | `configuration` | Optional fixed surface height in px (e.g. 340, 300, 260). |
| `Label` | `string` | `"Stickers"` | `set` | `configuration` | Accessible name (and headline when Content is omitted). |
| `MinHeight` | `float?` | `null` | `set` | `configuration` | Minimum surface height in px (default 280, matching `StickerPeelToken.SurfaceMinHeight`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override for demos/tests. |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>?` | `null` | `set` | `data` | The placement of every sticker, ready to save and pass back as Positions. |
| `Stickers` | `IReadOnlyList<StickerPeelItem>?` | `null` | `set` | `data` | The stickers on the surface. When omitted, renders the official four Arc Preview stickers. |
| `Child` | `Node?` | `null` | `set` | `slot` | Surface content drawn underneath the stickers (single child). |
| `Content` | `Node?` | `null` | `set` | `slot` | Arbitrary AwAUI node printed inside the white die-cut border. |
| `OnPositionsChanged` | `Action<IReadOnlyDictionary<string, StickerPlacement>>?` | `null` | `set` | `callback` | Raised once a sticker has settled somewhere new, with every placement. |
| `OnReady` | `Action<StickerPeel>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can retain a handle to call Reset. |
| `PositionsChanged` | `Action<StickerPeelPositionsChangedEventArgs>?` | `null` | `set` | `callback` | Raised once a sticker has settled somewhere new, with the placed sticker id and full placement map. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Surface content drawn underneath the stickers (multiple children). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the surface root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentPositions` | `IReadOnlyDictionary<string, StickerPlacement>` | `not extracted` | `get` | `read-only` | Read-only current positions state exposed by the component. |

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

### `StickerPeelItem` (record)

One peelable sticker on a StickerPeel surface. Supports arbitrary AwAUI Content nodes framed inside the white die-cut border, or quick text/accent badges via Label and Tagline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable id, used as the key in Positions. |
| `Label` | `string` | `` | Accessible name (and headline when Content is omitted). |
| `Tagline` | `string` | `` | Optional subtitle rendered when Content is omitted. |
| `Content` | `Node?` | `` | Arbitrary AwAUI node printed inside the white die-cut border. |
| `Shape` | `StickerPeelShape` | `` | Outline of the die cut. |
| `InitialX` | `double` | `` | Starting centre across the surface, from 0 to 1. |
| `InitialY` | `double` | `` | Starting centre down the surface, from 0 to 1. |
| `InitialAngle` | `double` | `` | Starting rotation in degrees. |
| `Accent` | `Color?` | `` | Optional background accent color when Content is omitted. |
| `X` | `double` | `` | Starting centre across the surface, from 0 to 1 (alias for InitialX). |
| `Y` | `double` | `` | Starting centre down the surface, from 0 to 1 (alias for InitialY). |
| `Rotate` | `double` | `` | Starting rotation in degrees (alias for InitialAngle). |

### `StickerPeelPositionsChangedEventArgs` (class)

Data reported when a sticker settles at a new location on StickerPeel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable id, used as the key in Positions. |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>` | `` | The placement of every sticker, ready to save and pass back as Positions. |

### `StickerPeelShape` (enum)

The outline of a sticker's die cut. The peel starts from the real edge of this shape.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rounded` | `` | `0` | A rectangle with rounded corners (14 px die-cut radius). Peels from a corner along its diagonal. |
| `Badge` | `` | `0` | Alias for Rounded preserved for backwards compatibility. |
| `Pill` | `` | `1` | A pill: a rectangle with fully rounded ends. Peels from a corner along its diagonal. |
| `Circle` | `` | `2` | A circle (the smaller side is its diameter). Peels from the rim point nearest the pointer. |

### `StickerPlacement` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `X` | `double` | `` | Numeric value supplied by the consuming application. |
| `Y` | `double` | `` | Numeric value supplied by the consuming application. |
| `AngleDeg` | `double` | `` | Numeric value supplied by the consuming application. |
| `Rotate` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

A tactile surface of peelable die-cut vinyl stickers (Arc Sticker peel, 1:1 fidelity). Hovering lifts the nearest corner (or nearest 8-way rim point on circles) by 10 px; dragging folds the sticker back along the real perpendicular-bisector fold line (clamped to ±35° lean) with a glossy vinyl sheen, soft screen-downward cast shadows, and a matte warm paper/adhesive backing; pulling past the peel-off threshold lifts the sticker by 3% with a 200 ms shadow fade and rubber-band edge resistance; releasing settles it onto the surface via critically damped springs with ZERO per-frame DOM rebuilds. Full keyboard support: Tab to a sticker (keyboard-only focus ring), Enter/Space picks up or sticks down, Arrow keys nudge by 10 px (Shift + Arrow by 40 px), and Escape returns it to where it was picked up. Under reduced motion there is no hover lift or fold: pressing picks up and follows the pointer 1:1.

## Accessibility and interaction

- Full keyboard support: Tab to a sticker (keyboard-only focus ring), Enter/Space picks up or sticks down, Arrow keys nudge by 10 px (Shift + Arrow by 40 px), and Escape returns it to where it was picked up.

## Motion

- Hovering lifts the nearest corner (or nearest 8-way rim point on circles) by 10 px; dragging folds the sticker back along the real perpendicular-bisector fold line (clamped to ±35° lean) with a glossy vinyl sheen, soft screen-downward cast shadows, and a matte warm paper/adhesive backing; pulling past the peel-off threshold lifts the sticker by 3% with a 200 ms shadow fade and rubber-band edge resistance; releasing settles it onto the surface via critically damped springs with ZERO per-frame DOM rebuilds.
- Under reduced motion there is no hover lift or fold: pressing picks up and follows the pointer 1:1.

## Responsive and platform behavior

- Hovering lifts the nearest corner (or nearest 8-way rim point on circles) by 10 px; dragging folds the sticker back along the real perpendicular-bisector fold line (clamped to ±35° lean) with a glossy vinyl sheen, soft screen-downward cast shadows, and a matte warm paper/adhesive backing; pulling past the peel-off threshold lifts the sticker by 3% with a 200 ms shadow fade and rubber-band edge resistance; releasing settles it onto the surface via critically damped springs with ZERO per-frame DOM rebuilds.
- Under reduced motion there is no hover lift or fold: pressing picks up and follows the pointer 1:1.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### StickerPeel

Peelable glossy vinyl sticker with curl shadow.

````csharp
using AwA.Arc.Special;

new StickerPeel();
````

## Related

- [Orbit logos](https://awaui.com/arc/components/orbit-logos.md): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](https://awaui.com/arc/components/page-curl.md): Interactive corner-peeling page curl preview card.
- [Prize wheel](https://awaui.com/arc/components/prize-wheel.md): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](https://awaui.com/arc/components/spoiler-dust.md): Particle-masked spoiler reveal clearing on click.
- [Ticket tear](https://awaui.com/arc/components/ticket-tear.md): Perforated event ticket that tears cleanly along its seam.

## Source and validation

- `src/AwA.Arc.Special.Motion/Playful/StickerPeel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
