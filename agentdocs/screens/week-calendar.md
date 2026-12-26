# Week calendar

> A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Calendars`
- Class: `AwA.Arc.Blocks.WeekCalendar`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Support`
- Gallery: https://awaui.com/arc/blocks/week-calendar
- Canonical markdown: https://awaui.com/arc/screens/week-calendar.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new WeekCalendar();
var byName = BlockRegistry.Create("WeekCalendar");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultDate` | `DateOnly?` | `null` | `set` | `configuration` | Controls the default date setting. |
| `DefaultView` | `string` | `"week"` | `set` | `configuration` | Text value controlling the component's default view content. |
| `EndHour` | `int` | `21` | `set` | `configuration` | Controls the end hour setting. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `NowMinutes` | `int` | `735` | `set` | `configuration` | Controls the now minutes setting. |
| `StartHour` | `int` | `8` | `set` | `configuration` | Controls the start hour setting. |
| `TimeZoneLabel` | `string` | `"PST"` | `set` | `configuration` | Text used for the time zone label. |
| `Title` | `string` | `"Week calendar"` | `set` | `configuration` | Primary title displayed by the component. |
| `TodayDate` | `DateOnly?` | `null` | `set` | `configuration` | Controls the today date setting. |
| `Calendars` | `IReadOnlyList<WeekCalendarSource>?` | `null` | `set` | `data` | Collection or structured calendars data consumed by the component. |
| `InitialEvents` | `IReadOnlyList<WeekCalendarEvent>?` | `null` | `set` | `data` | Collection or structured initial events data consumed by the component. |
| `OnEventCreate` | `Action<WeekCalendarEvent>?` | `null` | `set` | `callback` | Invoked when the event create event occurs; inspect the delegate signature for its event payload. |
| `OnEventDelete` | `Action<WeekCalendarEvent>?` | `null` | `set` | `callback` | Invoked when the event delete event occurs; inspect the delegate signature for its event payload. |
| `OnEventUpdate` | `Action<WeekCalendarEvent>?` | `null` | `set` | `callback` | Invoked when the event update event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<WeekCalendar>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnViewChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked after view changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDragLabel` | `string?` | `not extracted` | `get` | `read-only` | Read-only active drag label state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `AnchorDate` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only anchor date state exposed by the component. |
| `Events` | `IReadOnlyList<WeekCalendarEvent>` | `not extracted` | `get` | `read-only` | Read-only events state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | `get` | `read-only` | Read-only has undo toast state exposed by the component. |
| `HiddenCalendarIds` | `IReadOnlyCollection<string>` | `not extracted` | `get` | `read-only` | Read-only hidden calendar ids state exposed by the component. |
| `IsDragActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is drag active state exposed by the component. |
| `IsInspectorOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is inspector open state exposed by the component. |
| `MiniMonth` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only mini month state exposed by the component. |
| `SelectedEventId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected event id state exposed by the component. |
| `VisibleDays` | `IReadOnlyList<DateOnly>` | `not extracted` | `get` | `read-only` | Read-only visible days state exposed by the component. |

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

### `WeekCalendarAttendee` (record)

Attendee entry on a WeekCalendarEvent.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `string` | `` | Text data supplied by the consuming application. |
| `IsOrganizer` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `WeekCalendarConference` (record)

Video conference metadata attached to a WeekCalendarEvent.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `` | Text data supplied by the consuming application. |
| `Url` | `string` | `` | Text data supplied by the consuming application. |

### `WeekCalendarEvent` (record)

Full-fidelity scheduled event inside WeekCalendar matching official Arc UI.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `CalendarId` | `string` | `` | Text data supplied by the consuming application. |
| `Date` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `StartMinute` | `int` | `` | Numeric value supplied by the consuming application. |
| `EndMinute` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsAllDay` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SpanDays` | `int` | `` | Numeric value supplied by the consuming application. |
| `Location` | `string?` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Rsvp` | `string?` | `` | Text data supplied by the consuming application. |
| `Conference` | `WeekCalendarConference?` | `` | Structured data supplied by the consuming application. |
| `Attendees` | `IReadOnlyList<WeekCalendarAttendee>?` | `` | Collection data supplied by the consuming application. |

### `WeekCalendarSource` (record)

Calendar source / layer definition in WeekCalendar (e.g. Northwind, Personal, Marcus Johnson).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `ColorTone` | `string` | `` | Text data supplied by the consuming application. |
| `Account` | `string` | `` | Text data supplied by the consuming application. |
| `DefaultHidden` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Full-page Week Calendar screen (1:1 port of official `uiarc.dev/components/screens/week-calendar`): Features a responsive top toolbar (Today / Prev / Next stepper, live date range title, 5 view modes `Week` / `Work week` / `3 days` / `Day` / `Agenda`, `+ New event`), responsive left sidebar with interactive mini-month navigator, grouped My Calendars toggles, and Teammates read-only overlay toggles (hatched busy blocks), plus a single retained 60fps DrawingSurface rendering the sticky day header, collapsible multi-day all-day strip, hourly grid with current-time `now` indicator, automatic overlap column packing, direct pointer drag-to-create / drag-to-move / drag-to-resize with zero VDOM rebuilds, floating Event Popover with inline RSVP &amp; conference copy, Agenda view, and Undo toast.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.
- Full-page Week Calendar screen (1:1 port of official `uiarc.dev/components/screens/week-calendar`): Features a responsive top toolbar (Today / Prev / Next stepper, live date range title, 5 view modes `Week` / `Work week` / `3 days` / `Day` / `Agenda`, `+ New event`), responsive left sidebar with interactive mini-month navigator, grouped My Calendars toggles, and Teammates read-only overlay toggles (hatched busy blocks), plus a single retained 60fps DrawingSurface rendering the sticky day header, collapsible multi-day all-day strip, hourly grid with current-time `now` indicator, automatic overlap column packing, direct pointer drag-to-create / drag-to-move / drag-to-resize with zero VDOM rebuilds, floating Event Popover with inline RSVP &amp; conference copy, Agenda view, and Undo toast.

## Performance

- Full-page Week Calendar screen (1:1 port of official `uiarc.dev/components/screens/week-calendar`): Features a responsive top toolbar (Today / Prev / Next stepper, live date range title, 5 view modes `Week` / `Work week` / `3 days` / `Day` / `Agenda`, `+ New event`), responsive left sidebar with interactive mini-month navigator, grouped My Calendars toggles, and Teammates read-only overlay toggles (hatched busy blocks), plus a single retained 60fps DrawingSurface rendering the sticky day header, collapsible multi-day all-day strip, hourly grid with current-time `now` indicator, automatic overlap column packing, direct pointer drag-to-create / drag-to-move / drag-to-resize with zero VDOM rebuilds, floating Event Popover with inline RSVP &amp; conference copy, Agenda view, and Undo toast.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Week calendar

A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new WeekCalendar();
var byName = BlockRegistry.Create("WeekCalendar");
````

## Related

- [Month calendar](https://awaui.com/arc/screens/month-calendar.md): A calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/WeekCalendar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
