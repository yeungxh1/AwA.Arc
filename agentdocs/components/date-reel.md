# Date reel

> Tactile horizontal scrolling date picker reel.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Data`
- Class: `AwA.Arc.Special.DateReel`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/date-reel
- Canonical markdown: https://awaui.com/arc/components/date-reel.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need tactile horizontal scrolling date picker reel.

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

new DateReel();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ColumnPadding` | `double` | `10` | `set` | `configuration` | Horizontal padding inside each column in logical pixels (default 10). |
| `ColumnSpacing` | `double` | `4` | `set` | `configuration` | Horizontal spacing between columns in logical pixels (default 4). |
| `CultureName` | `string` | `"en-US"` | `set` | `configuration` | Culture used to format month names and day digits (default `en-US`). |
| `DayLabel` | `string` | `"Day"` | `set` | `configuration` | Accessible name of the day wheel (default "Day"). |
| `DefaultSelectedDate` | `DateTime?` | `null` | `set` | `configuration` | Optional initial selected date when SelectedDate is omitted. |
| `EdgeFade` | `double` | `0.85` | `set` | `configuration` | Strength of cylindrical edge opacity falloff (0 = none, 1 = full; default 0.85). |
| `FlickDecay` | `double` | `0.995` | `set` | `configuration` | Per-millisecond exponential flick decay (default 0.995). |
| `ItemHeight` | `double` | `36` | `set` | `configuration` | Height of one row and the center selection band in logical pixels (default 36). |
| `MaxDate` | `DateTime` | `DateTime` | `set` | `configuration` | Latest selectable date (default 2100-12-31). Its year is the last row of the year wheel. |
| `MinDate` | `DateTime` | `DateTime` | `set` | `configuration` | Earliest selectable date (default 1900-01-01). Its year is the first row of the year wheel. |
| `MonthLabel` | `string` | `"Month"` | `set` | `configuration` | Accessible name of the month wheel (default "Month"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (defaults to MotionLevel). |
| `Order` | `DateReelOrder` | `DateReelOrder.MonthDayYear` | `set` | `configuration` | Order of the wheels from left to right (MonthDayYear, DayMonthYear, or YearMonthDay). |
| `PageRows` | `int` | `5` | `set` | `configuration` | Rows stepped by PageUp and PageDown (default 5). |
| `SelectedDate` | `DateTime?` | `null` | `set` | `configuration` | Selected date (time of day is dropped; kept between MinDate and MaxDate). Defaults to today when omitted. |
| `UsesFullMonthNames` | `bool` | `true` | `set` | `configuration` | Whether the month wheel shows full names (March) instead of abbreviated ones (Mar). Default true. |
| `VisibleItemCount` | `int` | `5` | `set` | `configuration` | Odd number of visible rows per wheel (3, 5, 7, or 9; default 5). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional explicit width in logical pixels (e.g. 300 or 260). |
| `YearLabel` | `string` | `"Year"` | `set` | `configuration` | Accessible name of the year wheel (default "Year"). |
| `OnReady` | `Action<DateReel>?` | `null` | `set` | `callback` | Optional callback invoked on mount with this component instance for imperative control or testing. |
| `OnSelectedDateChanged` | `Action<DateTime, DateTime>?` | `null` | `set` | `callback` | Invoked when the selected date changes (`oldDate`, `newDate`). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentDate` | `DateTime` | `not extracted` | `get` | `read-only` | Read-only current date state exposed by the component. |
| `DayCount` | `int` | `not extracted` | `get` | `read-only` | Read-only day count state exposed by the component. |
| `DayPosition` | `double` | `not extracted` | `get` | `read-only` | Read-only day position state exposed by the component. |
| `IsTurning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is turning state exposed by the component. |
| `MonthPosition` | `double` | `not extracted` | `get` | `read-only` | Read-only month position state exposed by the component. |
| `YearPosition` | `double` | `not extracted` | `get` | `read-only` | Read-only year position state exposed by the component. |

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

### `DateReelOrder` (enum)

Column ordering of a DateReel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `MonthDayYear` | `` | `0` | Month, day, year (March 14 2026). |
| `DayMonthYear` | `` | `1` | Day, month, year (14 March 2026). |
| `YearMonthDay` | `` | `2` | Year, month, day (2026 March 14). |

## Implementation notes

A cylindrical three-wheel date picker (Day · Month · Year) ported 1:1 from official `TKCode.Arc`'s `DateReel`: drag or flick a wheel and it coasts with exponential momentum before settling onto a row on a velocity-preserving `ArcSpring.Smooth` spring; mouse wheel, trackpad, tapping rows above or below center, and arrow / PageUp / PageDown / Home / End keys turn it too. Day and Month wheels loop seamlessly; the Year wheel stops at MinDate / MaxDate with iOS rubber-band resistance. All three drum columns render directly on DrawingSurface via InvalidatePaint with cylindrical `cos(angle)` foreshortening and zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A cylindrical three-wheel date picker (Day · Month · Year) ported 1:1 from official `TKCode.Arc`'s `DateReel`: drag or flick a wheel and it coasts with exponential momentum before settling onto a row on a velocity-preserving `ArcSpring.Smooth` spring; mouse wheel, trackpad, tapping rows above or below center, and arrow / PageUp / PageDown / Home / End keys turn it too.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- All three drum columns render directly on DrawingSurface via InvalidatePaint with cylindrical `cos(angle)` foreshortening and zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### DateReel

Tactile horizontal scrolling date picker reel.

````csharp
using AwA.Arc.Special;

new DateReel();
````

## Related

- [Activity rings](https://awaui.com/arc/components/activity-rings.md): Concentric fitness-style multi-ring completion gauges.
- [Booking pill](https://awaui.com/arc/components/booking-pill.md): Compact interactive reservation pill with slot confirmation.
- [Server rack](https://awaui.com/arc/components/server-rack.md): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.
- [Time dial](https://awaui.com/arc/components/time-dial.md): Rotary circular time dial with radial hand selection.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Data/DateReel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
