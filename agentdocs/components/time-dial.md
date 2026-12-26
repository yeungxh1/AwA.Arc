# Time dial

> Rotary circular time dial with radial hand selection.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Data`
- Class: `AwA.Arc.Special.TimeDial`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/time-dial
- Canonical markdown: https://awaui.com/arc/components/time-dial.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need rotary circular time dial with radial hand selection.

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

new TimeDial();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AmText` | `string` | `"AM"` | `set` | `configuration` | Text for times before noon (default "AM"). |
| `DefaultValue` | `TimeSpan?` | `null` | `set` | `configuration` | Initial value when uncontrolled (Value is null). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | When true, dims the dial to 50% opacity and disables all interaction. |
| `HoursText` | `string` | `"hr"` | `set` | `configuration` | Unit shown under a duration of an hour or more (default "hr"). |
| `Is24Hour` | `bool` | `false` | `set` | `configuration` | Shows a time of day as 19:05 instead of 7:05 PM (time mode only). |
| `Label` | `string` | `"Time"` | `set` | `configuration` | Accessible name of the dial, such as "Wake-up time" or "Focus length". |
| `LargeStep` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | What PageUp and PageDown move by. Default 1 hour. |
| `Maximum` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | The longest duration (duration mode only). Default 2 hours. |
| `Minimum` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | The shortest duration (duration mode only). Default zero. |
| `MinutesText` | `string` | `"min"` | `set` | `configuration` | Unit shown under a duration of less than an hour (default "min"). |
| `Mode` | `TimeDialMode` | `TimeDialMode.Time` | `set` | `configuration` | Whether the dial picks a time of day or a length of time. |
| `PmText` | `string` | `"PM"` | `set` | `configuration` | Text for times from noon on (default "PM"). |
| `Size` | `float` | `240` | `set` | `configuration` | Dial diameter in logical pixels. Default 240 px (official `TimeDialToken.DialSize`). |
| `Step` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | The value snaps to multiples of this while dragging, and arrow keys move by it. Default 5 minutes. |
| `TurnLength` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How much one full turn of the handle adds (duration mode only). Default 1 hour. |
| `Value` | `TimeSpan?` | `null` | `set` | `configuration` | Controlled time of day (0:00 to 23:59) or duration, depending on Mode. Omit for uncontrolled mode. |
| `OnReady` | `Action<TimeDial>?` | `null` | `set` | `callback` | Optional callback delivering the mounted component instance for imperative control or testing. |
| `OnValueChanged` | `Action<TimeSpan>?` | `null` | `set` | `callback` | Invoked continuously as the value changes during dragging, wheel scrolling, stepping, or AM/PM toggling. |
| `OnValueCommitted` | `Action<TimeSpan>?` | `null` | `set` | `callback` | Invoked when a drag ends, a key/wheel step moves the value, or AM and PM are switched. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentValue` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only current value state exposed by the component. |
| `IsPressed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is pressed state exposed by the component. |
| `MaxMinutes` | `double` | `not extracted` | `get` | `read-only` | Read-only max minutes state exposed by the component. |
| `MinMinutes` | `double` | `not extracted` | `get` | `read-only` | Read-only min minutes state exposed by the component. |
| `PressProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only press progress state exposed by the component. |
| `ReadoutText` | `string` | `not extracted` | `get` | `read-only` | The readout as drawn in the center of the dial: "7:30 AM", "18:45", "25 min", or "1:25 hr". |
| `ShownMinutes` | `double` | `not extracted` | `get` | `read-only` | Read-only shown minutes state exposed by the component. |
| `StepMinutes` | `double` | `not extracted` | `get` | `read-only` | Read-only step minutes state exposed by the component. |
| `Track` | `ValueTuple<Point, double>` | `not extracted` | `get` | `read-only` | Read-only track state exposed by the component. |
| `TurnMinutes` | `double` | `not extracted` | `get` | `read-only` | Read-only turn minutes state exposed by the component. |
| `ValueText` | `string` | `not extracted` | `get` | `read-only` | Read-only value text state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TimeDialMode` (enum)

What kind of value a TimeDial picks.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Time` | `` | `0` | A time of day. One turn is twelve hours; going past 12 o'clock switches between AM and PM. |
| `Duration` | `` | `1` | A length of time from Minimum to Maximum; one turn is TurnLength. |

## Implementation notes

A round dial for picking a time of day or a length of time, matching official `TKCode.Arc`'s `TimeDial` 1:1: drag the orbital handle around the face, press anywhere on the track to jump there, scroll the wheel, click the center readout (or press A / P) to switch AM and PM, or step with the arrow, PageUp/PageDown, and Home/End keys. The value snaps to Step, the handle and press elevation follow on damped springs, and all frames render directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- The value snaps to Step, the handle and press elevation follow on damped springs, and all frames render directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- The value snaps to Step, the handle and press elevation follow on damped springs, and all frames render directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### TimeDial

Rotary circular time dial with radial hand selection.

````csharp
using AwA.Arc.Special;

new TimeDial();
````

## Related

- [Activity rings](https://awaui.com/arc/components/activity-rings.md): Concentric fitness-style multi-ring completion gauges.
- [Booking pill](https://awaui.com/arc/components/booking-pill.md): Compact interactive reservation pill with slot confirmation.
- [Date reel](https://awaui.com/arc/components/date-reel.md): Tactile horizontal scrolling date picker reel.
- [Server rack](https://awaui.com/arc/components/server-rack.md): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Data/TimeDial.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
