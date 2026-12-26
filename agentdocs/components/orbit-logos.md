# Orbit logos

> Concentric rotating brand emblem rings with interactive detail card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Playful`
- Class: `AwA.Arc.Special.OrbitLogos`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/orbit-logos
- Canonical markdown: https://awaui.com/arc/components/orbit-logos.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need concentric rotating brand emblem rings with interactive detail card.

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

new OrbitLogos();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllLabel` | `string` | `"All"` | `set` | `configuration` | Label of the first category chip that shows every logo. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the orbit rotates automatically when mounted and not paused/held. |
| `CenterLabel` | `string` | `"Arc"` | `set` | `configuration` | Optional center hub text label. When left untouched (default), renders the official 4-point accent sparkle mark; setting this explicitly renders the label inside the center disc unless Center is supplied. |
| `ConnectorColor` | `Color?` | `null` | `set` | `configuration` | Optional color override for the connector line (defaults to `Accent`). |
| `DefaultSelected` | `string?` | `null` | `set` | `configuration` | Id (or name) of the logo open on first display when SelectedId is not set. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Holds the orbit still without selecting a target, for page-level motion controls. |
| `Label` | `string` | `"Integrations"` | `set` | `configuration` | Accessible name of the logo list and title of the idle detail panel. |
| `MaxStageSize` | `double` | `460` | `set` | `configuration` | Maximum square size of the orbit stage in logical pixels (official default 460 px). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to MotionLevel). |
| `RingColor` | `Color?` | `null` | `set` | `configuration` | Optional color override for the concentric ring lines (defaults to `BorderSubtle`). |
| `SelectedId` | `string?` | `null` | `set` | `configuration` | Controlled id (or name) of the open logo. Changing this prop selects or closes the card. |
| `SideBySideOverride` | `bool?` | `null` | `set` | `configuration` | Optional layout override: true forces side-by-side, false forces stacked column, null auto-detects at 760 px. |
| `Speed` | `double` | `1` | `set` | `configuration` | Multiplies the free rotation speed (1 = 64 s inner CW, 88 s outer CCW; 0 holds still). |
| `Logos` | `IReadOnlyList<OrbitLogo>?` | `null` | `set` | `data` | The integrations to display across the two rings. Defaults to the 14 official preview integrations. |
| `Center` | `Node?` | `null` | `set` | `slot` | Custom content placed inside the center hub disc (overrides the default sparkle mark). |
| `ConnectHandler` | `Func<OrbitLogo, Task>?` | `null` | `set` | `callback` | Optional async connection handler. While the returned task runs, the card shows "Connecting…"; if it faults, the card shows "Could not connect" and "Try again". When null, simulates a 900 ms connection. |
| `OnConnect` | `Action<OrbitLogo, bool>?` | `null` | `set` | `callback` | Raised when an integration's connected state changes. |
| `OnOpenDocs` | `Action<OrbitLogo, string>?` | `null` | `set` | `callback` | Raised when the user clicks the Docs button on an integration with Href. |
| `OnSelect` | `Action<OrbitLogo>?` | `null` | `set` | `callback` | Raised when a logo is selected. |
| `OnSelectionChanged` | `Action<OrbitLogo, int>?` | `null` | `set` | `callback` | Raised when selection changes: passes the open logo and its index, or `(null, -1)` on close. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `SelectedIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only selected index state exposed by the component. |
| `SelectedLogo` | `OrbitLogo?` | `not extracted` | `get` | `read-only` | Read-only selected logo state exposed by the component. |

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

### `OrbitLogo` (record)

An integration item orbiting inside OrbitLogos.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Monogram` | `string` | `` | Text data supplied by the consuming application. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Connected` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Ring` | `int` | `` | Numeric value supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `IconPath` | `string?` | `` | Text data supplied by the consuming application. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `IconSvg` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `IsConnected` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Dual-ring integrations orbit matching official `TKCode.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Dual-ring integrations orbit matching official `TKCode.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Motion

- Dual-ring integrations orbit matching official `TKCode.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Dual-ring integrations orbit matching official `TKCode.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Performance

- Dual-ring integrations orbit matching official `TKCode.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### OrbitLogos

Concentric rotating brand emblem rings with interactive detail card.

````csharp
using AwA.Arc.Special;

new OrbitLogos();
````

## Related

- [Page curl](https://awaui.com/arc/components/page-curl.md): Interactive corner-peeling page curl preview card.
- [Prize wheel](https://awaui.com/arc/components/prize-wheel.md): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](https://awaui.com/arc/components/spoiler-dust.md): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](https://awaui.com/arc/components/sticker-peel.md): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](https://awaui.com/arc/components/ticket-tear.md): Perforated event ticket that tears cleanly along its seam.

## Source and validation

- `src/AwA.Arc.Special.Motion/Playful/OrbitLogos.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
