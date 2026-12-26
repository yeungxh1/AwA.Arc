# Live visitors

> Real-time active users presence counter badge.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.LiveVisitors`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Growth`
- Gallery: https://awaui.com/arc/ai/live-visitors
- Canonical markdown: https://awaui.com/arc/components/live-visitors.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need real-time active users presence counter badge.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new LiveVisitors
{
    OnPausedChanged = paused => Console.WriteLine(paused ? "Paused" : "Resumed"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Automatically plays the simulation/loop when mounted (default true). |
| `Connection` | `LiveVisitorsConnection` | `Live` | `set` | `configuration` | Stream health: Live/Connected, Connecting (placeholders), Reconnecting (warning), or Offline (danger). |
| `Count` | `int?` | `null (simulated)` | `set` | `configuration` | Explicit live visitor count. Leave null to play Simulation; once set, app data wins over simulation. |
| `IsPauseVisible` | `bool` | `true` | `set` | `configuration` | Shows the Pause/Resume toggle button. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Whether updates are paused. While paused the card holds its last snapshot and stops its clock. |
| `Labels` | `LiveVisitorsLabels` | `Default` | `set` | `configuration` | Complete localization table for headings, statuses, relative times, country names, and screen-reader sentences. |
| `MaxEvents` | `int` | `4` | `set` | `configuration` | How many conversions to list (1..12, default 4). |
| `MaxPages` | `int` | `4` | `set` | `configuration` | How many pages to list (1..12, default 4). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Simulation` | `LiveVisitorsSimulation?` | `CreateDefault()` | `set` | `configuration` | Deterministic seeded traffic simulation; set explicitly to null for an empty No data card. |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>?` | `null` | `set` | `data` | Explicit conversion ticker events (newest first). |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>?` | `null` | `set` | `data` | Explicit top active pages (sorted busiest first, ties by path). |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>?` | `null` | `set` | `data` | Rolling window of geographic arrival pings plotted on the pre-baked Natural Earth dot matrix. |
| `OnPausedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the user toggles pause via the Pause/Resume button. |
| `OnReady` | `Action<LiveVisitors>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can inspect or drive it programmatically. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only announcement history state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `DisplayedCount` | `int` | `not extracted` | `get` | `read-only` | Read-only displayed count state exposed by the component. |
| `DisplayedStatus` | `string` | `not extracted` | `get` | `read-only` | Read-only displayed status state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow state exposed by the component. |
| `IsSimulated` | `bool` | `not extracted` | `get` | `read-only` | Read-only is simulated state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |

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

### `LiveVisitorsConnection` (enum)

The state of the realtime stream behind a LiveVisitors card.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Live` | `` | `0` | Connected: the status reads Live and its dot pulses. |
| `Connected` | `` | `0` | Backward-compatible alias for Live. |
| `Reconnecting` | `` | `1` | The connection dropped: the last data stays and the status shows a warning dot with Reconnecting. |
| `Offline` | `` | `2` | The stream is offline: the last data stays and the status shows a danger dot with Offline. |
| `Connecting` | `` | `3` | Not connected yet: placeholders hold the space of the count and the lists. |

### `LiveVisitorsEvent` (record)

A recent conversion in the LiveVisitors ticker: what happened (past tense, "Signed up"), where and when. Never put personal data such as an email address in it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Identifies the arrival across updates. |
| `Label` | `string` | `` | What happened, short and in the past tense ("Signed up", "Upgraded to Pro"). |
| `City` | `string` | `` | Optional city name displayed on hover. |
| `Country` | `string` | `` | The ISO 3166 alpha-2 country code ("DE"). It shows as a small code chip and is spelled out for screen readers. |
| `Ago` | `string` | `` | Static relative time label used when At is not set. |
| `At` | `DateTimeOffset` | `` | When it happened; the ticker computes and ages how long ago every second. |
| `Latitude` | `double?` | `` | Alias for Lat (1:1 TKCode.Arc property name). |
| `Longitude` | `double?` | `` | Alias for Lon (1:1 TKCode.Arc property name). |
| `Kind` | `LiveVisitorsPingKind` | `` | A visit, or a conversion (Event/Signup/Upgrade) with a stronger ring. |
| `Flag` | `Bitmap?` | `` | Optional decorative flag image drawn in place of the country code chip. |

### `LiveVisitorsLabels` (class)

Every word LiveVisitors shows or says, in English by default (1:1 port of official `TKCode.Arc.LiveVisitorsLabels`). Replace the whole object to localize or reword; counts, times and sentences are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The accessible name of the card. |
| `Live` | `string` | `` | The status while connected. |
| `Paused` | `string` | `` | The status while paused. |
| `Connecting` | `string` | `` | The status before the stream connects. |
| `Reconnecting` | `string` | `` | The status after the connection dropped. |
| `Offline` | `string` | `` | The status while offline. |
| `NoData` | `string` | `` | The status word when the card has no data and no simulation. |
| `People` | `Func<int, string>` | `` | The words after the number, pluralized from the count ("people on the site now"). |
| `PagesHeading` | `string` | `` | The heading of the pages list. |
| `EventsHeading` | `string` | `` | The heading of the conversions ticker. |
| `NoPages` | `string` | `` | The pages list when no page has anyone on it. |
| `NoEvents` | `string` | `` | The ticker before the first conversion. |
| `Pause` | `string` | `` | The pause button's name and tooltip while live (it names the action). |
| `Resume` | `string` | `` | The pause button's name and tooltip while paused. |
| `PausedAnnouncement` | `string` | `` | Said politely when the person pauses. |
| `ResumedAnnouncement` | `string` | `` | Said politely when the person resumes. |
| `SimulatedAnnouncement` | `string` | `` | Said politely when the card plays a simulated stream. |
| `PageSentence` | `Func<string, int, string>` | `` | A page row as read by screen readers ("/pricing, 24 people"). |
| `Ago` | `Func<TimeSpan, string>` | `` | The short time in the ticker's right column ("now", "12s", "3m", "2h", "4d"). |
| `AgoSpoken` | `Func<TimeSpan, string>` | `` | The time in words for screen readers ("just now", "12 seconds ago", "3 minutes ago"). |
| `CountryName` | `Func<string, string>` | `` | A country spelled out from its ISO alpha-2 code ("DE" → "Germany"); unknown codes are read as given. |
| `EventSentence` | `Func<string, string, string, string, string>` | `` | An event row as one sentence, from its label, city, spelled-out country and spoken time ("Signed up, Berlin, Germany, 12 seconds ago"). |

### `LiveVisitorsPage` (record)

A page with people on it, listed by LiveVisitors with a bar scaled to the busiest page. Supports both positional construction (`new LiveVisitorsPage("/pricing", 30)`), `with`-expressions, and object initializers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Path` | `string` | `` | The page's path ("/pricing"). It identifies the row, so a row keeps its place while its count changes. |
| `Visitors` | `int` | `` | The people on the page right now. |

### `LiveVisitorsPing` (record)

A recent arrival drawn on the LiveVisitors dotted world map. A new Id pings in; an id that is no longer passed fades out. Send arrivals as a rolling window of the last few seconds.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Identifies the arrival across updates. |
| `City` | `string` | `` | Optional city name displayed on hover. |
| `Lat` | `double` | `` | Latitude in degrees, north positive. The map covers 80°N to 56°S; latitudes beyond sit on its edge. |
| `Lon` | `double` | `` | Longitude in degrees, east positive. |
| `Latitude` | `double` | `` | Alias for Lat (1:1 TKCode.Arc property name). |
| `Longitude` | `double` | `` | Alias for Lon (1:1 TKCode.Arc property name). |
| `Kind` | `LiveVisitorsPingKind` | `` | A visit, or a conversion (Event/Signup/Upgrade) with a stronger ring. |
| `Age` | `float` | `` | Optional initial normalized age (0–1) for legacy callers. |

### `LiveVisitorsPingKind` (enum)

Category of a realtime visitor arrival or conversion ping on LiveVisitors.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Visit` | `` | `0` | A visitor arriving: a dot with one soft ring. |
| `Signup` | `` | `1` | A signup conversion arrival (stronger conversion dot and ring). |
| `Upgrade` | `` | `2` | An upgrade conversion arrival (stronger conversion dot and ring). |
| `Event` | `` | `3` | A conversion arrival (1:1 TKCode.Arc event kind; stronger dot and ring). |

### `LiveVisitorsSimulation` (class)

A simulated visitors stream for a LiveVisitors card that has no Count (1:1 port of official `TKCode.Arc.LiveVisitorsSimulation`): plays about TypicalCount people spread over SitePages, a new arrival from one of Cities every 600ms, page counts that drift every 1.2s, and one of Conversions every 2.4s. Has no timer of its own: call Advance with the elapsed time. Deterministic from Seed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Cities` | `IReadOnlyList<LiveVisitorsSimulationCity>` | `` | The cities people come from. |
| `SitePages` | `IReadOnlyList<LiveVisitorsSimulationPage>` | `` | The pages of the site, with their share of the people on it. |
| `Conversions` | `IReadOnlyList<LiveVisitorsSimulationConversion>` | `` | The conversions the ticker shows (signups, upgrades), with how often each happens. |
| `TypicalCount` | `int` | `` | About how many people are on the site: the count starts there and wanders within about 15% of it. |
| `Seed` | `int` | `` | Seeds the traffic: the same seed and data play the same stream. |
| `Time` | `double` | `` | Numeric value supplied by the consuming application. |
| `Count` | `int` | `` | People on the site right now. |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>` | `` | The pages with people on them, busiest first. |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>` | `` | The arrivals of the last six seconds, newest first. |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>` | `` | The recent conversions, newest first. |

### `LiveVisitorsSimulationCity` (class)

A city a LiveVisitorsSimulation sends people from.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The city's name, shown in the ticker. |
| `Country` | `string` | `` | The ISO 3166 alpha-2 country code ("DE"). |
| `Latitude` | `double` | `` | Latitude in degrees, north positive. |
| `Longitude` | `double` | `` | Longitude in degrees, east positive. |
| `Weight` | `int` | `` | How much of the traffic comes from here, relative to the other cities. |

### `LiveVisitorsSimulationConversion` (class)

A kind of conversion the simulated site records, with how often it happens.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | What happened, short and in the past tense ("Signed up"). |
| `Weight` | `int` | `` | How much of the traffic comes from here, relative to the other cities. |

### `LiveVisitorsSimulationPage` (class)

A page of the simulated site, with how much of the traffic it gets.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Path` | `string` | `` | The page's path ("/pricing"). |
| `Weight` | `int` | `` | How much of the traffic comes from here, relative to the other cities. |

## Implementation notes

Realtime visitors analytics card (1:1 port of official `TKCode.Arc.LiveVisitors`) built on retained DrawingSurface layers and a pre-baked static world-map DisplayList driven by a single UIClock loop with zero per-frame DOM rebuilds: Pulsing live status dot (1.6 s ring up to 2.6×) with 160 ms reserved-width crossfading status word and accessible pause toggle (`aria-pressed`). Place-value-keyed rolling odometer visitor counter (36 px display medium, 280 ms CSS `ease-out`) with pluralized trailing label or connecting placeholder. Pre-baked 90×34 Natural Earth dotted world map (DisplayList cached across frames; rebuilt only on resize/theme change) with arrival pings, 900 ms expanding rings, 2 s conversion city pill label, and hover highlight. Responsive side-by-side / stacked (below 520 px) `Top pages` (280 ms eased width bars + 0.28 s bounce-free slide spring + hover highlight) and `Signups and upgrades` (country code chip, city, live-aging relative times).

Use LiveVisitors for realtime telemetry dashboards and launch-day presence monitors. Pass live snapshots via Count/Pages/Visitors/Events or push single arrivals via PushVisitor/PushEvent; never put personally identifiable data like emails in the conversion ticker.

## Accessibility and interaction

- Realtime visitors analytics card (1:1 port of official `TKCode.Arc.LiveVisitors`) built on retained DrawingSurface layers and a pre-baked static world-map DisplayList driven by a single UIClock loop with zero per-frame DOM rebuilds: Pulsing live status dot (1.6 s ring up to 2.6×) with 160 ms reserved-width crossfading status word and accessible pause toggle (`aria-pressed`).

## Motion

- Responsive side-by-side / stacked (below 520 px) `Top pages` (280 ms eased width bars + 0.28 s bounce-free slide spring + hover highlight) and `Signups and upgrades` (country code chip, city, live-aging relative times).

## Responsive and platform behavior

- Pre-baked 90×34 Natural Earth dotted world map (DisplayList cached across frames; rebuilt only on resize/theme change) with arrival pings, 900 ms expanding rings, 2 s conversion city pill label, and hover highlight.
- Responsive side-by-side / stacked (below 520 px) `Top pages` (280 ms eased width bars + 0.28 s bounce-free slide spring + hover highlight) and `Signups and upgrades` (country code chip, city, live-aging relative times).

## Performance

- Pre-baked 90×34 Natural Earth dotted world map (DisplayList cached across frames; rebuilt only on resize/theme change) with arrival pings, 900 ms expanding rings, 2 s conversion city pill label, and hover highlight.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Realtime visitors card

Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with a pre-baked Natural Earth DisplayList and 0 per-frame DOM rebuilds: pulsing live status dot, 280 ms CSS ease-out rolling odometer count, dotted world map with expanding arrival rings and 2 s conversion city pills, spring-reordering top pages bars, and live-aging conversion ticker. Hover any map dot, page bar, or conversion row to inspect.

````csharp
new LiveVisitors
{
    OnPausedChanged = paused => Console.WriteLine(paused ? "Paused" : "Resumed"),
};
````

### Interactive push arrivals & conversions

Wire your own WebSocket or Server-Sent Events stream with PushVisitor and PushEvent. Pushed arrivals ripple onto the map and expire cleanly after 6 seconds; conversions with coordinates ping with a stronger ring and show a 2-second city pill.

````csharp
card.PushVisitor(35.68, 139.69);
card.PushEvent(new LiveVisitorsEvent("e9", "Upgraded to Pro", "Tokyo", "JP", DateTimeOffset.UtcNow)
{
    Latitude = 35.68,
    Longitude = 139.69,
});
````

### Connection & empty states

Connecting and empty cards (Simulation = null) hold the exact geometry with rounded placeholder bars so nothing jumps when data arrives. Reconnecting retains the last snapshot under a warning dot.

````csharp
new LiveVisitors { Connection = LiveVisitorsConnection.Connecting };
new LiveVisitors { Connection = LiveVisitorsConnection.Reconnecting };
new LiveVisitors { Simulation = null };
````

### Compact narrow layout (< 520 px)

Below 520 px card width, padding tightens to 16 px and the Top pages and Signups and upgrades lists stack vertically.

````csharp
new Div
{
    Class = "w-full max-w-[440px]",
    Children = [new LiveVisitors()],
};
````

### Motion compliance (Reduced & Off)

Reduced motion keeps fades, bar eases, and 2 s city labels while suppressing arrival rings, pulsing halo, and row slides. Off switches everything instantaneously.

````csharp
new LiveVisitors
{
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Growth/Ai/LiveVisitors.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
