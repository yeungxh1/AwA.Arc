# Time picker

> 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Pickers`
- Class: `AwA.Arc.TimePicker`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/time-picker
- Canonical markdown: https://awaui.com/arc/components/time-picker.md
- Generated from AwA.Arc `0.3.11`
- React Arc design counterpart: https://uiarc.dev/components/time-picker (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new TimePicker
{
    DefaultTime = new TimeOnly(9, 30),
    MinuteStep = 15,
    ClockFormat = TimePickerClockFormat.TwelveHour,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ClockFormat` | `TimePickerClockFormat` | `TwelveHour` | `set` | `configuration` | Auto, TwelveHour, or TwentyFourHour. |
| `DefaultTime` | `TimeOnly?` | `null` | `set` | `configuration` | Initial selected time when uncontrolled (defaults to `null` so empty inputs display Placeholder). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `DropDownLayout` | `TimePickerDropDownLayout` | `Auto` | `set` | `configuration` | Auto, List, or multi-column Columns layout. |
| `MinuteStep` | `int` | `15` | `set` | `configuration` | Minutes between options in list mode or minute column (default 15). |
| `Placeholder` | `string` | `"Select a time"` | `set` | `configuration` | Placeholder displayed when no time is chosen. |
| `Precision` | `TimePickerPrecision` | `Minute` | `set` | `configuration` | Minute or Second precision. |
| `SecondStep` | `int` | `1` | `set` | `configuration` | Seconds between options in the second column when Precision is Second (default 1). |
| `SelectedTime` | `TimeOnly?` | `null` | `set` | `configuration` | Controlled selected time. Leave unset for uncontrolled mode; assign `null` explicitly to stay controlled with no selection. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Trigger height preset. |
| `SelectedTimeChanged` | `Action<TimeOnly>?` | `null` | `set` | `callback` | Raised when the user picks a new time. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `TimePickerClockFormat` (enum)

Clock display format for TimePicker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Uses the active culture's short time pattern. |
| `TwelveHour` | `` | `1` | 12-hour clock with AM/PM designators (e.g. "9:15 AM"). |
| `TwentyFourHour` | `` | `2` | 24-hour clock (e.g. "09:15"). |

### `TimePickerDropDownLayout` (enum)

Popup presentation style for TimePicker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Uses the active culture's short time pattern. |
| `List` | `` | `1` | Single scrolling list of times spaced by MinuteStep. |
| `Columns` | `` | `2` | Side-by-side columns for Hour, Minute, (Second), and (AM/PM). |

### `TimePickerPrecision` (enum)

Smallest time unit editable in TimePicker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Minute` | `` | `0` |  |
| `Second` | `` | `1` |  |

## Implementation notes

Arc time picker: formatted time trigger paired with a floating step-list or multi-column time selector popover. Always emits 24-hour TimeOnly values while displaying 12-hour or 24-hour clock formatting.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

A time-of-day field picking from an evenly spaced step list or multi-column Hour / Minute / Second selector.

````csharp
new TimePicker
{
    DefaultTime = new TimeOnly(9, 30),
    MinuteStep = 15,
    ClockFormat = TimePickerClockFormat.TwelveHour,
};
````

### Steps, clock formats & seconds columns

Compare 12-hour 15-minute slots, 24-hour 5-minute intervals, and multi-column Second precision.

````csharp
new TimePicker
{
    DefaultTime = new TimeOnly(14, 45, 30),
    Precision = TimePickerPrecision.Second,
    ClockFormat = TimePickerClockFormat.TwentyFourHour,
};
````

### Sizes & disabled state

Available in Small, Medium, and Large heights to align with sibling date and text inputs.

````csharp
new TimePicker { DefaultTime = new TimeOnly(8, 0), Size = ControlSize.Small };
new TimePicker { DefaultTime = new TimeOnly(9, 0), Disabled = true };
````

## Related

- [Calendar](https://awaui.com/arc/components/calendar.md): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](https://awaui.com/arc/components/date-picker.md): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](https://awaui.com/arc/components/date-range-picker.md): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](https://awaui.com/arc/components/date-period-picker.md): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Color picker](https://awaui.com/arc/components/color-picker.md): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source and validation

- `src/AwA.Arc.Primitives/Pickers/TimePicker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
