# Date range picker

> Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.

## Identity

- Kind: `component`
- Section / category: `Components` / `Pickers`
- Class: `AwA.Arc.DateRangePicker`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/date-range-picker
- Canonical markdown: https://awaui.com/arc/components/date-range-picker.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/date-range-picker (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.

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
new DateRangePicker
{
    DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)),
    SelectedRangeChanged = range => HandleRange(range),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowClosedPeriods` | `bool` | `false` | `set` | `configuration` | When true, closed periods remain visually indicated but can still be selected. |
| `DefaultRange` | `DateRange?` | `null` | `set` | `configuration` | Initial range when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `Format` | `string` | `"MMM d, yyyy"` | `set` | `configuration` | DateOnly display format string. |
| `MaxDate` | `DateOnly?` | `null` | `set` | `configuration` | Maximum selectable date. |
| `MaxRangeDays` | `int?` | `null` | `set` | `configuration` | Optional maximum inclusive span in calendar days (e.g. 7 allows a 7-day range). |
| `MinDate` | `DateOnly?` | `null` | `set` | `configuration` | Minimum selectable date. |
| `MonthCount` | `DateRangePickerMonths` | `Auto` | `set` | `configuration` | Auto, One, or Two visible calendar months. |
| `Placeholder` | `string` | `"Select dates"` | `set` | `configuration` | Placeholder displayed when no range is selected. |
| `SelectedRange` | `DateRange?` | `null` | `set` | `configuration` | Controlled applied range. Leave null for uncontrolled mode. |
| `ShowPresets` | `bool` | `true` | `set` | `configuration` | When false, hides the preset rail. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Trigger height preset. |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | `set` | `data` | Closed accounting/fiscal periods rendered with closed indicators (and blocked unless AllowClosedPeriods is true). |
| `DisabledDates` | `IReadOnlySet<DateOnly>?` | `null` | `set` | `data` | Optional explicit set of individually disabled dates. |
| `Presets` | `IReadOnlyList<DateRangePreset>?` | `null` | `set` | `data` | Preset shortcuts displayed beside the calendar; null uses Default. |
| `IsDateDisabled` | `Func<DateOnly, bool>?` | `null` | `set` | `callback` | Optional predicate returning true for dates that cannot be selected. |
| `SelectedRangeChanged` | `Action<DateRange?>?` | `null` | `set` | `callback` | Raised when the user applies or clears a range. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ClosedDatePeriod` (record)

A closed accounting/fiscal period that can be highlighted or blocked in date and period pickers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `End` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `DateRange` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `End` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `Days` | `int` | `` | Numeric value supplied by the consuming application. |

### `DateRangePickerMonths` (enum)

How many calendar months DateRangePicker displays side by side.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` |  |
| `One` | `` | `1` |  |
| `Two` | `` | `2` |  |

### `DateRangePreset` (record)

A preset shortcut rendered in the DateRangePicker preset rail.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `ResolveRange` | `Func<DateOnly, DateRange>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

## Implementation notes

Arc date range picker: formatted range trigger paired with a floating dual-month calendar + preset rail popover. Selections inside the popover are drafted with live hover preview and committed only on Apply; Cancel or Escape discards.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- Selections inside the popover are drafted with live hover preview and committed only on Apply; Cancel or Escape discards.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

A range picker that opens into a dual-month calendar with quick presets, live hover preview, and Apply/Cancel draft controls.

````csharp
new DateRangePicker
{
    DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)),
    SelectedRangeChanged = range => HandleRange(range),
};
````

### Booking window with Min/Max bounds

Constrain selectable dates with MinDate and MaxDate and hide the preset rail for hotel stays or sprint scheduling.

````csharp
new DateRangePicker
{
    ShowPresets = false,
    MinDate = new DateOnly(2026, 12, 1),
    MaxDate = new DateOnly(2027, 1, 31),
    Placeholder = "Check-in → Check-out",
};
````

### Single-month compact & custom format

Switch to MonthCount = One for narrow sidebars and format dates using any standard .NET DateOnly format string.

````csharp
new DateRangePicker
{
    MonthCount = DateRangePickerMonths.One,
    Format = "yyyy-MM-dd",
    Size = ControlSize.Small,
};
````

## Related

- [Calendar](https://awaui.com/arc/components/calendar.md): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](https://awaui.com/arc/components/date-picker.md): Formatted date trigger paired with a floating Calendar popover.
- [Date period picker](https://awaui.com/arc/components/date-period-picker.md): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](https://awaui.com/arc/components/time-picker.md): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](https://awaui.com/arc/components/color-picker.md): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source and validation

- `src/AwA.Arc.Primitives/Pickers/DateRangePicker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
