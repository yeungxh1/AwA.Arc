# Date period picker

> Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.

## Identity

- Kind: `component`
- Section / category: `Components` / `Pickers`
- Class: `AwA.Arc.DatePeriodPicker`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/date-period-picker
- Canonical markdown: https://awaui.com/arc/components/date-period-picker.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.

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
new DatePeriodPicker
{
    DefaultPeriod = DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4),
    FiscalYearStartMonth = 4,
    ClosedPeriods =
    [
        new(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
    ],
    AllowClosedPeriods = false,
    SelectedPeriodChanged = p => Console.WriteLine(p?.Label),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowClosedPeriods` | `bool` | `false` | `set` | `configuration` | When true, closed periods remain selectable. |
| `DefaultGranularity` | `DatePeriodGranularity` | `DatePeriodGranularity.Month` | `set` | `configuration` | Initial granularity when uncontrolled (default Month). |
| `DefaultPeriod` | `DatePeriod?` | `null` | `set` | `configuration` | Initial period when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `FiscalYearStartMonth` | `int` | `1` | `set` | `configuration` | First month of the fiscal year (1..12). |
| `Granularity` | `DatePeriodGranularity?` | `null` | `set` | `configuration` | Controlled active granularity. |
| `MaxYear` | `int?` | `null` | `set` | `configuration` | Optional upper year bound. |
| `MinYear` | `int?` | `null` | `set` | `configuration` | Optional lower year bound. |
| `Placeholder` | `string` | `"Select period"` | `set` | `configuration` | Trigger placeholder when no period is selected. |
| `SelectedPeriod` | `DatePeriod?` | `null` | `set` | `configuration` | Controlled selected period. |
| `ShowDateRangePreview` | `bool` | `true` | `set` | `configuration` | Shows the resolved inclusive date range below/beside the selected period label. |
| `ShowPresets` | `bool` | `true` | `set` | `configuration` | Shows the preset rail beside the period grid (default true). |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Trigger height preset. |
| `AllowedGranularities` | `IReadOnlyList<DatePeriodGranularity>?` | `null` | `set` | `data` | Granularity tabs exposed in the popover switcher. |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | `set` | `data` | Accounting periods overlaid with a closed badge. |
| `DisabledPeriods` | `IReadOnlySet<DatePeriod>?` | `null` | `set` | `data` | Explicit disabled period set. |
| `Presets` | `IReadOnlyList<DatePeriodPreset>?` | `Default` | `set` | `data` | Shortcut presets displayed in the side rail. |
| `GranularityChanged` | `Action<DatePeriodGranularity>?` | `null` | `set` | `callback` | Callback invoked when granularity changes. |
| `IsPeriodDisabled` | `Func<DatePeriod, bool>?` | `null` | `set` | `callback` | Predicate marking periods as disabled. |
| `SelectedPeriodChanged` | `Action<DatePeriod?>?` | `null` | `set` | `callback` | Callback invoked when the user selects a period. |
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

### `DatePeriod` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Granularity` | `DatePeriodGranularity` | `` | Structured data supplied by the consuming application. |
| `Year` | `int` | `` | Numeric value supplied by the consuming application. |
| `Index` | `int` | `` | Numeric value supplied by the consuming application. |
| `Start` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `End` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |

### `DatePeriodGranularity` (enum)

Granularity selected by DatePeriodPicker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Month` | `` | `0` |  |
| `Quarter` | `` | `1` |  |
| `FiscalYear` | `` | `2` |  |

### `DatePeriodPreset` (record)

Preset shortcut rendered in the DatePeriodPicker preset rail.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Granularity` | `DatePeriodGranularity` | `` | Controlled active granularity. |
| `Resolve` | `Func<DateOnly, int, DatePeriod>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

## Implementation notes

Month, Quarter, and Fiscal Year period selector with presets, disabled/closed period indicators, blocking of closed periods, and configurable fiscal year start month.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Month, quarter & fiscal year picker

Switch granularities, configure fiscal year start month (e.g. April), and visually block closed accounting periods.

````csharp
new DatePeriodPicker
{
    DefaultPeriod = DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4),
    FiscalYearStartMonth = 4,
    ClosedPeriods =
    [
        new(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
    ],
    AllowClosedPeriods = false,
    SelectedPeriodChanged = p => Console.WriteLine(p?.Label),
};
````

## Related

- [Calendar](https://awaui.com/arc/components/calendar.md): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](https://awaui.com/arc/components/date-picker.md): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](https://awaui.com/arc/components/date-range-picker.md): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Time picker](https://awaui.com/arc/components/time-picker.md): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](https://awaui.com/arc/components/color-picker.md): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source and validation

- `src/AwA.Arc.Primitives/Pickers/DatePeriodPicker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
