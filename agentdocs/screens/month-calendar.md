# Month calendar

> A calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Calendars`
- Class: `AwA.Arc.Blocks.MonthCalendar`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Support`
- Gallery: https://awaui.com/arc/blocks/month-calendar
- Canonical markdown: https://awaui.com/arc/screens/month-calendar.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views.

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
var block = new MonthCalendar();
var byName = BlockRegistry.Create("MonthCalendar");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Calendar"` | `set` | `configuration` | Optional heading override. |
| `Today` | `DateOnly?` | `null` | `set` | `configuration` | Optional initial today date override. |
| `OnReady` | `Action<MonthCalendar>?` | `null` | `set` | `callback` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the screen root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `Events` | `IReadOnlyList<MonthCalendarEvent>` | `not extracted` | `get` | `read-only` | Read-only events state exposed by the component. |
| `FocusedDate` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only focused date state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is shortcuts open state exposed by the component. |
| `PendingInvitationCount` | `int` | `not extracted` | `get` | `read-only` | Read-only pending invitation count state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SelectedDate` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only selected date state exposed by the component. |
| `SelectedEventId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected event id state exposed by the component. |
| `SoloCalendarId` | `string?` | `not extracted` | `get` | `read-only` | Read-only solo calendar id state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast message state exposed by the component. |
| `VisibleMonth` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only visible month state exposed by the component. |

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

### `MonthCalendarAttendee` (record)

Event attendee entry with RSVP status.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PersonId` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `MonthCalendarRsvp` | `` | Structured data supplied by the consuming application. |

### `MonthCalendarEvent` (record)

Event entry rendered inside MonthCalendar (single-day, timed, or multi-day span).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Optional heading override. |
| `CalendarId` | `string` | `` | Text data supplied by the consuming application. |
| `StartDate` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `EndDate` | `DateOnly?` | `` | Structured data supplied by the consuming application. |
| `StartMinute` | `int?` | `` | Structured data supplied by the consuming application. |
| `EndMinute` | `int?` | `` | Structured data supplied by the consuming application. |
| `Location` | `string?` | `` | Text data supplied by the consuming application. |
| `OrganizerId` | `string?` | `` | Text data supplied by the consuming application. |
| `Rsvp` | `MonthCalendarRsvp` | `` | Structured data supplied by the consuming application. |
| `Attendees` | `IReadOnlyList<MonthCalendarAttendee>?` | `` | Collection data supplied by the consuming application. |
| `Video` | `MonthCalendarVideo?` | `` | Structured data supplied by the consuming application. |
| `Notes` | `string?` | `` | Text data supplied by the consuming application. |
| `EffectiveEndDate` | `DateOnly` | `` | Structured data supplied by the consuming application. |
| `IsTimed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsMultiDay` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `EffectiveEndMinute` | `int` | `` | Numeric value supplied by the consuming application. |
| `DurationMinutes` | `int` | `` | Numeric value supplied by the consuming application. |

### `MonthCalendarRsvp` (enum)

RSVP response state for a calendar invitation or attendee.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Yes` | `` | `1` |  |
| `Maybe` | `` | `2` |  |
| `No` | `` | `3` |  |
| `Pending` | `` | `4` |  |

### `MonthCalendarVideo` (record)

Video conferencing link attached to a calendar event.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `` | Text data supplied by the consuming application. |
| `Url` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Full-page monthly calendar screen (1:1 port of official `uiarc.dev/components/screens/month-calendar`): Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation, My Calendars toggle + `Only` solo filter, Teammates calendars, live search, keyboard shortcuts modal, Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block, video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps DrawingSurface month grid supporting multi-day spanning event lanes, `+N more` overflow, real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.

## Accessibility and interaction

- Full-page monthly calendar screen (1:1 port of official `uiarc.dev/components/screens/month-calendar`): Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation, My Calendars toggle + `Only` solo filter, Teammates calendars, live search, keyboard shortcuts modal, Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block, video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps DrawingSurface month grid supporting multi-day spanning event lanes, `+N more` overflow, real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-page monthly calendar screen (1:1 port of official `uiarc.dev/components/screens/month-calendar`): Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation, My Calendars toggle + `Only` solo filter, Teammates calendars, live search, keyboard shortcuts modal, Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block, video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps DrawingSurface month grid supporting multi-day spanning event lanes, `+N more` overflow, real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.

## Performance

- Full-page monthly calendar screen (1:1 port of official `uiarc.dev/components/screens/month-calendar`): Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation, My Calendars toggle + `Only` solo filter, Teammates calendars, live search, keyboard shortcuts modal, Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block, video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps DrawingSurface month grid supporting multi-day spanning event lanes, `+N more` overflow, real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Month calendar

A calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new MonthCalendar();
var byName = BlockRegistry.Create("MonthCalendar");
````

## Related

- [Week calendar](https://awaui.com/arc/screens/week-calendar.md): A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/MonthCalendar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
