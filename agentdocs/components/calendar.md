# Calendar

> Interactive month grid with month navigation, today highlight and accent selection pill.

## Identity

- Kind: `component`
- Section / category: `Components` / `Pickers`
- Class: `AwA.Arc.Calendar`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/calendar
- Canonical markdown: https://awaui.com/arc/components/calendar.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/calendar (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive month grid with month navigation, today highlight and accent selection pill.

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
var selected = DateOnly.FromDateTime(DateTime.Today);

new Calendar
{
    SelectedDate = selected,
    SelectedDateChanged = date => selected = date,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Calendar SelectedDate="@_selected.Value"
          SelectedDateChanged="@(date => _selected.Value = date)" />

@code {
    readonly State<DateOnly> _selected = new(DateOnly.FromDateTime(DateTime.Today));
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultDate` | `DateOnly?` | `null` | `set` | `configuration` | Initial selected date when uncontrolled. |
| `DisplayMonth` | `DateOnly?` | `null` | `set` | `configuration` | Programmatically jumps the visible month grid. |
| `SelectedDate` | `DateOnly?` | `null` | `set` | `configuration` | Controlled selected date. Leave null for uncontrolled mode. |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | `set` | `callback` | Invoked whenever the user picks a day. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Interactive Arc month calendar grid built on DateOnly and CalendarMath.

Use Calendar when the month grid is the primary surface on screen (booking pages, scheduling panels). For a compact form field that opens a calendar popup, use DatePicker.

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

### Single date

Browse dates in a clear, compact month grid with controlled selection, quick jump buttons, and today highlight.

````csharp
var selected = DateOnly.FromDateTime(DateTime.Today);

new Calendar
{
    SelectedDate = selected,
    SelectedDateChanged = date => selected = date,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Calendar SelectedDate="@_selected.Value"
          SelectedDateChanged="@(date => _selected.Value = date)" />

@code {
    readonly State<DateOnly> _selected = new(DateOnly.FromDateTime(DateTime.Today));
}
````

### Uncontrolled default date

Provide DefaultDate for self-managed selection without wiring external state.

````csharp
new Calendar
{
    DefaultDate = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Calendar DefaultDate="@DateOnly.FromDateTime(DateTime.Today.AddDays(3))" />
````

## Related

- [Date picker](https://awaui.com/arc/components/date-picker.md): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](https://awaui.com/arc/components/date-range-picker.md): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](https://awaui.com/arc/components/date-period-picker.md): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](https://awaui.com/arc/components/time-picker.md): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](https://awaui.com/arc/components/color-picker.md): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source and validation

- `src/AwA.Arc.Primitives/Pickers/Calendar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
