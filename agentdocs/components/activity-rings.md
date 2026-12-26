# Activity rings

> Concentric fitness-style multi-ring completion gauges.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Data`
- Class: `AwA.Arc.Special.ActivityRings`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/activity-rings
- Canonical markdown: https://awaui.com/arc/components/activity-rings.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need concentric fitness-style multi-ring completion gauges.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new ActivityRings();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Diameter` | `float` | `168` | `set` | `configuration` | Outer diameter of the rings in logical pixels (default 168; shrinks to fit tighter containers). |
| `FillBounce` | `double` | `0.18` | `set` | `configuration` | Spring bounce factor in `[0, 0.9]` (default 0.18, matching official `ActivityRingsToken.FillBounce`). |
| `FillDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Spring visual fill duration (default 900 ms, matching official `ActivityRingsToken.FillDuration`). |
| `GoalReachedText` | `string` | `"goal reached"` | `set` | `configuration` | Text read after a goal's name when its ring closes, such as "goal reached". |
| `IsLegendVisible` | `bool` | `true` | `set` | `configuration` | Whether the legend with each goal's name and rolling value is shown next to the rings. |
| `Label` | `string` | `"Activity"` | `set` | `configuration` | Accessible name of the activity rings group. |
| `LegendSpacing` | `float` | `24` | `set` | `configuration` | Spacing between the rings canvas and legend in logical pixels (default 24). |
| `ReplayToken` | `int` | `0` | `set` | `configuration` | Incrementing this token declaratively invokes Replay without needing an imperative ref. |
| `RingGap` | `float` | `3` | `set` | `configuration` | Radial spacing between adjacent rings in logical pixels (default 3). |
| `RingStagger` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Stagger delay between rings on first view or Replay (default 90 ms). |
| `RingThickness` | `float` | `15` | `set` | `configuration` | Stroke thickness of each ring in logical pixels (default 15). |
| `ShowStartArrows` | `bool` | `true` | `set` | `configuration` | Whether to render directional arrow glyphs inside the 12 o'clock start caps when ring thickness >= 10 px. |
| `Rings` | `IReadOnlyList<ActivityRing>?` | `null` | `set` | `data` | Concentric rings ordered outer-to-inner; defaults to Move, Exercise, and Stand. |
| `OnGoalReached` | `Action<ActivityRing>?` | `null` | `set` | `callback` | Invoked when a ring transitions from below its goal to at or above 100% after first view. |
| `OnHoveredIndexChanged` | `Action<int?>?` | `null` | `set` | `callback` | Invoked whenever the hovered/focused ring index changes (`null` when cleared). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `FocusedIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only focused index state exposed by the component. |
| `HoveredIndex` | `int?` | `not extracted` | `get` | `read-only` | Read-only hovered index state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ActivityRing` (record)

One daily goal ring displayed inside ActivityRings: what has been done (Value) against what was planned (Goal). The ring is full at the goal and keeps going round past it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Accessible name of the activity rings group. |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Goal` | `double` | `` | Numeric value supplied by the consuming application. |
| `Unit` | `string?` | `` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `EndColor` | `Color?` | `` | Optional sweep-gradient endpoint color for the leading edge of the arc. When null, a luminous OKLCH highlight is derived automatically from Color or the theme series color. |
| `Progress` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Concentric progress rings for daily goals, outer ring first. Each ring fills clockwise from 12 o'clock on a spring with 90 ms stagger on first view, renders with luminous OKLCH sweep gradients and start-cap directional arrow glyphs, and continues wrapping past 100% up to 4 laps with a crisp curved drop shadow under its leading cap. Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live centered metric readout — animated entirely via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live centered metric readout — animated entirely via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Motion

- Each ring fills clockwise from 12 o'clock on a spring with 90 ms stagger on first view, renders with luminous OKLCH sweep gradients and start-cap directional arrow glyphs, and continues wrapping past 100% up to 4 laps with a crisp curved drop shadow under its leading cap.
- Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live centered metric readout — animated entirely via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live centered metric readout — animated entirely via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## Performance

- Each ring fills clockwise from 12 o'clock on a spring with 90 ms stagger on first view, renders with luminous OKLCH sweep gradients and start-cap directional arrow glyphs, and continues wrapping past 100% up to 4 laps with a crisp curved drop shadow under its leading cap.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ActivityRings

Concentric fitness-style multi-ring completion gauges.

````csharp
using AwA.Arc.Special;

new ActivityRings();
````

## Related

- [Booking pill](https://awaui.com/arc/components/booking-pill.md): Compact interactive reservation pill with slot confirmation.
- [Date reel](https://awaui.com/arc/components/date-reel.md): Tactile horizontal scrolling date picker reel.
- [Server rack](https://awaui.com/arc/components/server-rack.md): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.
- [Time dial](https://awaui.com/arc/components/time-dial.md): Rotary circular time dial with radial hand selection.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Data/ActivityRings.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
