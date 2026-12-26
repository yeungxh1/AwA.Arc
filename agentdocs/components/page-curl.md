# Page curl

> Interactive corner-peeling page curl preview card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Playful`
- Class: `AwA.Arc.Special.PageCurl`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/page-curl
- Canonical markdown: https://awaui.com/arc/components/page-curl.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need interactive corner-peeling page curl preview card.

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

new PageCurl();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Hint` | `string?` | `"Drag the corner"` | `set` | `configuration` | Hint text shown under the lower outer corner until first interaction. Set to `null` to hide and collapse its area. |
| `Label` | `string` | `"Book"` | `set` | `configuration` | Accessible name of the book. |
| `MaxWidth` | `float?` | `null` | `set` | `configuration` | Optional maximum book width in px when Width is not set (default `520`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to MotionLevel). |
| `PageAspect` | `double` | `0.72` | `set` | `configuration` | A single page's width divided by its height (official default `0.72`). |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Whether the page count readout with previous and next buttons shows beneath the book. |
| `Spread` | `int?` | `null` | `set` | `configuration` | Controlled spread index (0 is the closed cover, spread `n` shows pages `2n` and `2n + 1`). |
| `Tease` | `bool` | `true` | `set` | `configuration` | Whether the cover corner curls once on mount and subtly on hover until the first interaction. |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional explicit book width in px (holds two pages side by side). |
| `Items` | `IReadOnlyList<object>?` | `null` | `set` | `data` | Plain data items rendered into pages via PageTemplate. |
| `Pages` | `IReadOnlyList<PageCurlPage>?` | `null` | `set` | `data` | Structured booklet pages (backwards-compatible with existing `AwA.Arc.Special.PageCurl` callers). |
| `Back` | `Node?` | `null` | `set` | `slot` | Optional two-page back face (convenience for single-sheet Front/Back usage). |
| `Front` | `Node?` | `null` | `set` | `slot` | Optional two-page front face (convenience for single-sheet Front/Back usage). |
| `HintNode` | `Node?` | `null` | `set` | `slot` | Optional custom hint node replacing the default text + arrow hint. |
| `PageNodes` | `IReadOnlyList<Node>?` | `null` | `set` | `slot` | Alternative list of arbitrary AwAUI page nodes in reading order. |
| `OnReady` | `Action<PageCurl>?` | `null` | `set` | `callback` | Invoked after mount so callers can hold a reference for imperative navigation (NextSpread, PreviousSpread, PlayTease). |
| `OnSpreadChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked when a page turns to a new spread (by button, key, tap, or completed drag). |
| `PageTemplate` | `Func<object, Node>?` | `null` | `set` | `callback` | Template that builds a page node from each item in Items. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Arbitrary AwAUI child nodes in reading order. Page 1 is the cover (sits alone on the right). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Chevron` | `ValueTuple<double, int>` | `not extracted` | `get` | `read-only` | Read-only chevron state exposed by the component. |
| `CurrentSpread` | `int` | `not extracted` | `get` | `read-only` | Read-only current spread state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dragging state exposed by the component. |
| `IsHintDismissed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is hint dismissed state exposed by the component. |
| `IsTurning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is turning state exposed by the component. |
| `PageCount` | `int` | `not extracted` | `get` | `read-only` | Read-only page count state exposed by the component. |
| `PageSize` | `Size` | `not extracted` | `get` | `read-only` | Read-only page size state exposed by the component. |
| `PeekAmount` | `double` | `not extracted` | `get` | `read-only` | Read-only peek amount state exposed by the component. |
| `PeekDirection` | `int` | `not extracted` | `get` | `read-only` | Read-only peek direction state exposed by the component. |
| `ShownSpread` | `int` | `not extracted` | `get` | `read-only` | Read-only shown spread state exposed by the component. |
| `SpreadCount` | `int` | `not extracted` | `get` | `read-only` | Read-only spread count state exposed by the component. |
| `TeaseCount` | `int` | `not extracted` | `get` | `read-only` | Number of tease animations started so far. |
| `TurnProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only turn progress state exposed by the component. |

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

### `PageCurlPage` (record)

One page inside a PageCurl booklet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string` | `` | Text data supplied by the consuming application. |
| `Body` | `string` | `` | Text data supplied by the consuming application. |
| `Folio` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

A small book or magazine that opens on its cover (official Arc `PageCurl` 1:1). Tap the right page to turn forward and the left page to turn back, or drag any corner/edge: the sheet folds along the perpendicular bisector between corner and pointer, showing its unmirrored back face via live CaptureSubtreeSnapshot bitmaps, a cylindrical lit curl, an uncovered-page fold shadow, and a 7-pass downward cast shadow. A page count with previous and next buttons sits underneath, and keyboard arrows / PageUp / PageDown navigate spreads.

## Accessibility and interaction

- A page count with previous and next buttons sits underneath, and keyboard arrows / PageUp / PageDown navigate spreads.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Tap the right page to turn forward and the left page to turn back, or drag any corner/edge: the sheet folds along the perpendicular bisector between corner and pointer, showing its unmirrored back face via live CaptureSubtreeSnapshot bitmaps, a cylindrical lit curl, an uncovered-page fold shadow, and a 7-pass downward cast shadow.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### PageCurl

Interactive corner-peeling page curl preview card.

````csharp
using AwA.Arc.Special;

new PageCurl();
````

## Related

- [Orbit logos](https://awaui.com/arc/components/orbit-logos.md): Concentric rotating brand emblem rings with interactive detail card.
- [Prize wheel](https://awaui.com/arc/components/prize-wheel.md): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](https://awaui.com/arc/components/spoiler-dust.md): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](https://awaui.com/arc/components/sticker-peel.md): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](https://awaui.com/arc/components/ticket-tear.md): Perforated event ticket that tears cleanly along its seam.

## Source and validation

- `src/AwA.Arc.Special.Motion/Playful/PageCurl.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
