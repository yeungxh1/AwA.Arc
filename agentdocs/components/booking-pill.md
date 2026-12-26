# Booking pill

> Compact interactive reservation pill with slot confirmation.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Data`
- Class: `AwA.Arc.Special.BookingPill`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/booking-pill
- Canonical markdown: https://awaui.com/arc/components/booking-pill.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need compact interactive reservation pill with slot confirmation.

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

new BookingPill();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Adults` | `int?` | `null` | `set` | `configuration` | Optional controlled or initial adults count (default 0). |
| `AdultsDetail` | `string` | `"Ages 13 or above"` | `set` | `configuration` | Subtitle of the adults stepper row (default "Ages 13 or above"). |
| `AdultsText` | `string` | `"Adults"` | `set` | `configuration` | Title of the adults stepper row (default "Adults"). |
| `AllowPastDates` | `bool` | `false` | `set` | `configuration` | When true and MinDate is null, allows picking dates before today (default false). |
| `AnyDatesText` | `string` | `"Add dates"` | `set` | `configuration` | Value of the dates segment when no dates are picked (default "Add dates"). |
| `AnyGuestsText` | `string` | `"Add guests"` | `set` | `configuration` | Value of the guests segment when there are no guests (default "Add guests"). |
| `AnyPlaceText` | `string` | `"Anywhere"` | `set` | `configuration` | Value of the place segment when no place is picked (default "Anywhere"). |
| `CheckIn` | `DateOnly?` | `null` | `set` | `configuration` | Optional controlled or initial check-in date. |
| `CheckInText` | `string` | `"check-in"` | `set` | `configuration` | Accessible suffix for check-in day (default "check-in"). |
| `CheckOut` | `DateOnly?` | `null` | `set` | `configuration` | Optional controlled or initial check-out date. |
| `CheckOutText` | `string` | `"check-out"` | `set` | `configuration` | Accessible suffix for check-out day (default "check-out"). |
| `ChildrenDetail` | `string` | `"Ages 2 to 12"` | `set` | `configuration` | Subtitle of the children stepper row (default "Ages 2 to 12"). |
| `ChildrenText` | `string` | `"Children"` | `set` | `configuration` | Title of the children stepper row (default "Children"). |
| `ClearDatesText` | `string` | `"Clear"` | `set` | `configuration` | Text of the clear dates button (default "Clear"). |
| `CultureName` | `string` | `"en-US"` | `set` | `configuration` | Culture name for month names, weekday initials, and date summaries (default `en-US`). |
| `DatesLabel` | `string` | `"When"` | `set` | `configuration` | Label for the dates segment (default "When"). |
| `DayCellSize` | `double` | `40` | `set` | `configuration` | Height of one day row in the calendar grid in logical pixels (default 40). |
| `DecreaseText` | `string` | `"Decrease"` | `set` | `configuration` | Accessible prefix for minus buttons (default "Decrease"). |
| `GuestFormat` | `string` | `"{0} guest"` | `set` | `configuration` | Singular guest format (default "{0} guest"). |
| `GuestsFormat` | `string` | `"{0} guests"` | `set` | `configuration` | Plural guest format (default "{0} guests"). |
| `GuestsLabel` | `string` | `"Who"` | `set` | `configuration` | Label for the guests segment (default "Who"). |
| `IncreaseText` | `string` | `"Increase"` | `set` | `configuration` | Accessible prefix for plus buttons (default "Increase"). |
| `InfantFormat` | `string` | `"{0} infant"` | `set` | `configuration` | Singular infant format (default "{0} infant"). |
| `Infants` | `int?` | `null` | `set` | `configuration` | Optional controlled or initial infants count (default 0). |
| `InfantsDetail` | `string` | `"Under 2"` | `set` | `configuration` | Subtitle of the infants stepper row (default "Under 2"). |
| `InfantsFormat` | `string` | `"{0} infants"` | `set` | `configuration` | Plural infant format (default "{0} infants"). |
| `InfantsText` | `string` | `"Infants"` | `set` | `configuration` | Title of the infants stepper row (default "Infants"). |
| `MaxGuests` | `int` | `16` | `set` | `configuration` | Maximum combined adults and children (default 16). |
| `MaxInfants` | `int` | `5` | `set` | `configuration` | Maximum infants (default 5; infants do not count toward MaxGuests). |
| `MinDate` | `DateOnly?` | `null` | `set` | `configuration` | Earliest selectable date; defaults to today unless AllowPastDates is true. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (defaults to MotionLevel). |
| `NextMonthText` | `string` | `"Next month"` | `set` | `configuration` | Accessible name of the next month button (default "Next month"). |
| `NightFormat` | `string` | `"{0} night"` | `set` | `configuration` | Singular night format (default "{0} night"). |
| `NightsFormat` | `string` | `"{0} nights"` | `set` | `configuration` | Plural night format (default "{0} nights"). |
| `NoPlacesText` | `string` | `"No places match"` | `set` | `configuration` | Shown when no place matches the search query (default "No places match"). |
| `OpenGrow` | `double` | `0.3` | `set` | `configuration` | How much wider the open segment grows as a share of an even split (default 0.3). |
| `OpenPart` | `BookingPillPart?` | `null` | `set` | `configuration` | Optional controlled or initial open segment. |
| `PanelWidth` | `double` | `340` | `set` | `configuration` | Width of the floating picker panel in logical pixels (default 340). |
| `PickCheckInText` | `string` | `"Pick the first night"` | `set` | `configuration` | Stay guidance line while picking check-in (default "Pick the first night"). |
| `PickCheckOutText` | `string` | `"Pick the day you leave"` | `set` | `configuration` | Stay guidance line while picking check-out (default "Pick the day you leave"). |
| `Place` | `string?` | `null` | `set` | `configuration` | Optional controlled or initial destination name. |
| `PlaceLabel` | `string` | `"Where"` | `set` | `configuration` | Label for the place segment (default "Where"). |
| `PlaceSearchPlaceholder` | `string` | `"Search places"` | `set` | `configuration` | Placeholder of the search box in the place picker (default "Search places"). |
| `PreviousMonthText` | `string` | `"Previous month"` | `set` | `configuration` | Accessible name of the previous month button (default "Previous month"). |
| `SearchText` | `string` | `"Search"` | `set` | `configuration` | Label for the expanded search action button (default "Search"). |
| `Places` | `IReadOnlyList<BookingPlace>?` | `null` | `set` | `data` | Destinations offered in the Where picker; defaults to six official cities. |
| `OnDatesChanged` | `Action<DateOnly?, DateOnly?>?` | `null` | `set` | `callback` | Invoked when check-in or check-out dates change. |
| `OnGuestsChanged` | `Action<int, int, int>?` | `null` | `set` | `callback` | Invoked when guest counts change (`adults`, `children`, `infants`). |
| `OnOpenPartChanged` | `Action<BookingPillPart>?` | `null` | `set` | `callback` | Invoked when the active segment opens or closes. |
| `OnPlaceChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the selected place changes. |
| `OnReady` | `Action<BookingPill>?` | `null` | `set` | `callback` | Optional callback invoked on mount with this component instance for imperative control or testing. |
| `OnSearchRequested` | `Action<BookingPillQuery>?` | `null` | `set` | `callback` | Invoked when the user triggers Search. |
| `Children` | `int?` | `null` | `set` | `shared` | Optional controlled or initial children count (default 0). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `CurrentAdults` | `int` | `not extracted` | `get` | `read-only` | Read-only current adults state exposed by the component. |
| `CurrentCheckIn` | `DateOnly?` | `not extracted` | `get` | `read-only` | Read-only current check in state exposed by the component. |
| `CurrentCheckOut` | `DateOnly?` | `not extracted` | `get` | `read-only` | Read-only current check out state exposed by the component. |
| `CurrentChildren` | `int` | `not extracted` | `get` | `read-only` | Read-only current children state exposed by the component. |
| `CurrentInfants` | `int` | `not extracted` | `get` | `read-only` | Read-only current infants state exposed by the component. |
| `CurrentOpenPart` | `BookingPillPart` | `not extracted` | `get` | `read-only` | Read-only current open part state exposed by the component. |
| `CurrentPlace` | `string?` | `not extracted` | `get` | `read-only` | Read-only current place state exposed by the component. |
| `CursorDay` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only cursor day state exposed by the component. |
| `DatesSummary` | `string` | `not extracted` | `get` | `read-only` | Read-only dates summary state exposed by the component. |
| `DisplayedMonth` | `DateOnly` | `not extracted` | `get` | `read-only` | Read-only displayed month state exposed by the component. |
| `GuestsSummary` | `string` | `not extracted` | `get` | `read-only` | Read-only guests summary state exposed by the component. |
| `PlaceSummary` | `string` | `not extracted` | `get` | `read-only` | Read-only place summary state exposed by the component. |
| `StayLine` | `string` | `not extracted` | `get` | `read-only` | Read-only stay line state exposed by the component. |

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

### `BookingPillPart` (enum)

Which segment picker is open in a BookingPill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No segment is open. |
| `Place` | `` | `1` | Where: the place. |
| `Dates` | `` | `2` | When: the check-in and check-out dates. |
| `Guests` | `` | `3` | Who: the guests. |

### `BookingPillQuery` (record)

Submitted search criteria emitted by BookingPill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Place` | `string?` | `` | Where: the place. |
| `CheckIn` | `DateOnly?` | `` | Structured data supplied by the consuming application. |
| `CheckOut` | `DateOnly?` | `` | Structured data supplied by the consuming application. |
| `Adults` | `int` | `` | Numeric value supplied by the consuming application. |
| `Children` | `int` | `` | Numeric value supplied by the consuming application. |
| `Infants` | `int` | `` | Numeric value supplied by the consuming application. |

### `BookingPlace` (record)

One destination entry offered inside BookingPill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

A compact booking bar ported 1:1 from official `TKCode.Arc`'s `BookingPill`: Where, When, and Who in one 64px pill with a round search button at the end. Opening a segment widens it by OpenGrow (30%) on coupled Morph springs, glides a raised chip beneath it, fades adjacent dividers, springs the search button wide to reveal its label, and opens a 340px floating picker below (filterable places, custom-rendered DrawingSurface calendar with live stay preview band, or guest steppers with rolling odometer counters). All spring, hover, glide, crossfade, and odometer animations run on DrawingSurface + imperative SetStyleOverride with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Opening a segment widens it by OpenGrow (30%) on coupled Morph springs, glides a raised chip beneath it, fades adjacent dividers, springs the search button wide to reveal its label, and opens a 340px floating picker below (filterable places, custom-rendered DrawingSurface calendar with live stay preview band, or guest steppers with rolling odometer counters).
- All spring, hover, glide, crossfade, and odometer animations run on DrawingSurface + imperative SetStyleOverride with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- All spring, hover, glide, crossfade, and odometer animations run on DrawingSurface + imperative SetStyleOverride with zero per-frame DOM rebuilds.

## Performance

- Opening a segment widens it by OpenGrow (30%) on coupled Morph springs, glides a raised chip beneath it, fades adjacent dividers, springs the search button wide to reveal its label, and opens a 340px floating picker below (filterable places, custom-rendered DrawingSurface calendar with live stay preview band, or guest steppers with rolling odometer counters).

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### BookingPill

Compact interactive reservation pill with slot confirmation.

````csharp
using AwA.Arc.Special;

new BookingPill();
````

## Related

- [Activity rings](https://awaui.com/arc/components/activity-rings.md): Concentric fitness-style multi-ring completion gauges.
- [Date reel](https://awaui.com/arc/components/date-reel.md): Tactile horizontal scrolling date picker reel.
- [Server rack](https://awaui.com/arc/components/server-rack.md): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.
- [Time dial](https://awaui.com/arc/components/time-dial.md): Rotary circular time dial with radial hand selection.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Data/BookingPill.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
