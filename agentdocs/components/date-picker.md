# Date picker

> Formatted date trigger paired with a floating Calendar popover.

## Identity

- Kind: `component`
- Section / category: `Components` / `Pickers`
- Class: `AwA.Arc.DatePicker`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/date-picker
- Canonical markdown: https://awaui.com/arc/components/date-picker.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/date-picker (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need formatted date trigger paired with a floating Calendar popover.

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
new DatePicker
{
    Placeholder = "Select release date",
    Format = "yyyy-MM-dd",
    SelectedDateChanged = date => toasts.Show("Date selected", date.ToString("D")),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<DatePicker Placeholder="Select release date"
            Format="yyyy-MM-dd"
            SelectedDate="@_date.Value"
            SelectedDateChanged="@(d => _date.Value = d)" />

@code {
    readonly State<DateOnly?> _date = new(DateOnly.FromDateTime(DateTime.Today));
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultDate` | `DateOnly?` | `null` | `set` | `configuration` | Initial date when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables the trigger and prevents opening the popover. |
| `Format` | `string` | `"yyyy-MM-dd"` | `set` | `configuration` | DateOnly format pattern rendered inside the trigger. |
| `Placeholder` | `string` | `"Pick a date"` | `set` | `configuration` | Placeholder label shown when no date is selected. |
| `SelectedDate` | `DateOnly?` | `null` | `set` | `configuration` | Controlled selected date value. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height preset: Small, Medium, or Large. |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | `set` | `callback` | Callback raised when a date is chosen from the popover. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the trigger button. |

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

## Implementation notes

Arc date field trigger paired with a PopoverPrimitive hosting an interactive Calendar.

Use DatePicker inside forms for start dates, invoice dates, and deadlines so surrounding fields stay compact while the calendar opens in a popover.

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
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Date field

Formatted date trigger paired with an anchored Calendar popover and instant selection feedback.

````csharp
new DatePicker
{
    Placeholder = "Select release date",
    Format = "yyyy-MM-dd",
    SelectedDateChanged = date => toasts.Show("Date selected", date.ToString("D")),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<DatePicker Placeholder="Select release date"
            Format="yyyy-MM-dd"
            SelectedDate="@_date.Value"
            SelectedDateChanged="@(d => _date.Value = d)" />

@code {
    readonly State<DateOnly?> _date = new(DateOnly.FromDateTime(DateTime.Today));
}
````

### Sizes & disabled state

Match form field density with Small, Medium, and Large triggers plus disabled state.

````csharp
new DatePicker { Size = ControlSize.Small, Format = "MMM dd, yyyy" };
new DatePicker { Size = ControlSize.Medium, Placeholder = "Pick a deadline", Format = "yyyy/MM/dd" };
new DatePicker { Size = ControlSize.Large, Disabled = true };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex max-w-[320px] flex-col gap-3">
    <DatePicker Size="ControlSize.Small" Format="MMM dd, yyyy" />
    <DatePicker Size="ControlSize.Medium" Placeholder="Pick a deadline" Format="yyyy/MM/dd" />
    <DatePicker Size="ControlSize.Large" Disabled="true" />
</div>
````

### Display formats

Switch between ISO 8601, month-name, and slash-separated display formats while storing a strongly typed DateOnly.

````csharp
var issueDate = new DateOnly(2026, 10, 21);
new DatePicker { DefaultDate = issueDate, Format = "yyyy-MM-dd" };
new DatePicker { DefaultDate = issueDate, Format = "MMM dd, yyyy" };
new DatePicker { DefaultDate = issueDate, Format = "dd/MM/yyyy" };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
    <DatePicker DefaultDate="@(new DateOnly(2026, 10, 21))" Format="yyyy-MM-dd" />
    <DatePicker DefaultDate="@(new DateOnly(2026, 10, 21))" Format="MMM dd, yyyy" />
    <DatePicker DefaultDate="@(new DateOnly(2026, 10, 21))" Format="dd/MM/yyyy" />
</div>
````

## Related

- [Calendar](https://awaui.com/arc/components/calendar.md): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date range picker](https://awaui.com/arc/components/date-range-picker.md): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](https://awaui.com/arc/components/date-period-picker.md): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](https://awaui.com/arc/components/time-picker.md): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](https://awaui.com/arc/components/color-picker.md): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source and validation

- `src/AwA.Arc.Primitives/Pickers/DatePicker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
