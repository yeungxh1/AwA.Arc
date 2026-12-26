# Ticket tear

> Perforated event ticket that tears cleanly along its seam.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Playful`
- Class: `AwA.Arc.Special.TicketTear`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/ticket-tear
- Canonical markdown: https://awaui.com/arc/components/ticket-tear.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need perforated event ticket that tears cleanly along its seam.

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

new TicketTear();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Background` | `Color?` | `null` | `set` | `configuration` | Paper fill of the body (defaults to theme `SurfaceRaised`). |
| `BodyPadding` | `string?` | `null` | `set` | `configuration` | CSS padding string for the body content (default `"24px 25px"`). |
| `BorderColor` | `Color?` | `null` | `set` | `configuration` | Optional paper edge stroke color (clipped inside the paper outline). |
| `BorderThickness` | `double` | `0` | `set` | `configuration` | Optional paper edge stroke thickness in px (default 0). |
| `CornerRadius` | `double` | `0` | `set` | `configuration` | Outer corner radius of the ticket paper in px (default 0). |
| `EventDate` | `string` | `"OCT 24 · 19:30"` | `set` | `configuration` | Text value controlling the component's event date content. |
| `EventTitle` | `string` | `"Arc Design Systems Summit"` | `set` | `configuration` | Text value controlling the component's event title content. |
| `Foreground` | `Color?` | `null` | `set` | `configuration` | Foreground color for body text (defaults to theme `Foreground`). |
| `HolePitch` | `double` | `10` | `set` | `configuration` | Target center-to-center spacing between perforation holes (default 10). |
| `HoleRadius` | `double` | `2` | `set` | `configuration` | Radius of each circular perforation hole (default 2). |
| `IsTorn` | `bool?` | `null` | `set` | `configuration` | Controlled torn state. Starting with `true` shows the body with no stub and raises no event; changing `false` to `true` rips the stub off; changing `true` to `false` restores a fresh stub. |
| `Label` | `string` | `"Tear off stub"` | `set` | `configuration` | Accessible name of the stub button (default `"Tear off stub"`). |
| `MinHeight` | `double` | `148` | `set` | `configuration` | Minimum height of the ticket in px (default 148) so the perforation fits a row of holes. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `NotchRadius` | `double` | `8` | `set` | `configuration` | Radius of the top and bottom semicircular notches at the perforation ends (default 8). |
| `PerforationInset` | `double` | `4.5` | `set` | `configuration` | Distance inside the stub's left edge where the perforation seam runs (default 4.5). |
| `Seat` | `string` | `"ROW 04 · SEAT 12"` | `set` | `configuration` | Text value controlling the component's seat content. |
| `ShowActionFooter` | `bool?` | `null` | `set` | `configuration` | Whether to display the legacy convenience footer row below the ticket. Defaults to `null` (auto: hidden when custom Children/Body/Stub are provided; shown only in legacy default mode). |
| `StubBackground` | `Color?` | `null` | `set` | `configuration` | Paper fill of the stub (defaults to Oklab 76% Foreground / 24% Background so it contrasts with the body). |
| `StubCode` | `string` | `"ADMIT ONE · #4092"` | `set` | `configuration` | Text value controlling the component's stub code content. |
| `StubForeground` | `Color?` | `null` | `set` | `configuration` | Foreground color for stub text (defaults to theme `Background`). |
| `StubPadding` | `string?` | `null` | `set` | `configuration` | CSS padding string for the stub content (default `"12px 10px 12px 14px"`). |
| `StubWidth` | `double` | `104` | `set` | `configuration` | Width of the stub in px (default 104). The body fills the rest of the ticket. |
| `Venue` | `string` | `"Nordic Hall, Stage A"` | `set` | `configuration` | Text value controlling the component's venue content. |
| `Body` | `Node?` | `null` | `set` | `slot` | Single-node alias for the ticket's body content when Children is not used. |
| `Stub` | `Node?` | `null` | `set` | `slot` | What is printed on the tear-off stub (keep it short: a seat, gate, deck, or voucher code). |
| `OnIsTornChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when the torn state changes (true on tear, false on reset). |
| `OnTorn` | `Action?` | `null` | `set` | `callback` | Raised once when the stub detaches from the ticket. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Arbitrary AwAUI content for the ticket's body (preferred over legacy string fields). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS style on the ticket root. |
| `EffectiveIsTorn` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective is torn state exposed by the component. |
| `FlapAngle` | `double` | `not extracted` | `get` | `read-only` | Read-only flap angle state exposed by the component. |
| `HolesTorn` | `int` | `not extracted` | `get` | `read-only` | Read-only holes torn state exposed by the component. |
| `Phase` | `TicketTearPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `ShowsFlap` | `bool` | `not extracted` | `get` | `read-only` | Read-only shows flap state exposed by the component. |
| `TearProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only tear progress state exposed by the component. |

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

### `TicketTearPhase` (enum)

Lifecycle phase of a TicketTear stub.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Attached` | `` | `0` | On the ticket, nobody holding it. It may already be partially torn. |
| `Held` | `` | `1` | A pointer is actively pulling it. |
| `Ripping` | `` | `2` | The rest of the perforation is ripping automatically. |
| `Falling` | `` | `3` | Detached from the ticket, popping, falling, spinning, and fading. |
| `Gone` | `` | `4` | Gone from the ticket. |

## Implementation notes

Event ticket with a perforated tear-off stub (1:1 port of official Arc `TicketTear`): pulling the stub down or away rips the perforation hole by hole with deterministic jagged edges and loose paper fibers; the torn part lifts and bends as a 10-band curved flap carrying the stub's captured print; releasing early springs the flap most of the way back without undoing the tear; flicking past 700 px/s, dragging through the seam, pressing Enter/Space, or setting IsTorn rips the rest off and drops, spins, and fades the stub away.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Event ticket with a perforated tear-off stub (1:1 port of official Arc `TicketTear`): pulling the stub down or away rips the perforation hole by hole with deterministic jagged edges and loose paper fibers; the torn part lifts and bends as a 10-band curved flap carrying the stub's captured print; releasing early springs the flap most of the way back without undoing the tear; flicking past 700 px/s, dragging through the seam, pressing Enter/Space, or setting IsTorn rips the rest off and drops, spins, and fades the stub away.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### TicketTear

Perforated event ticket that tears cleanly along its seam.

````csharp
using AwA.Arc.Special;

new TicketTear();
````

## Related

- [Orbit logos](https://awaui.com/arc/components/orbit-logos.md): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](https://awaui.com/arc/components/page-curl.md): Interactive corner-peeling page curl preview card.
- [Prize wheel](https://awaui.com/arc/components/prize-wheel.md): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](https://awaui.com/arc/components/spoiler-dust.md): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](https://awaui.com/arc/components/sticker-peel.md): Peelable glossy vinyl sticker with curl shadow.

## Source and validation

- `src/AwA.Arc.Special.Motion/Playful/TicketTear.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
