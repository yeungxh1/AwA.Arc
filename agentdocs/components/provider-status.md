# Provider status

> Live inference endpoint latency and uptime status list.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ProviderStatus`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/provider-status
- Canonical markdown: https://awaui.com/arc/components/provider-status.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need live inference endpoint latency and uptime status list.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new ProviderStatus
{
    ExpandedId = "northwind",
    OnExpandedChanged = id => Console.WriteLine(id ?? "Collapsed"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the automatic refresh countdown advances automatically (default true). |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | An explicit error message to show in the header (overrides transient refresh errors). |
| `ExpandedId` | `string?` | `null` | `set` | `configuration` | Provider id whose incident & region timeline drawer is currently expanded. |
| `Footnote` | `object?` | `null` | `set` | `configuration` | Quiet line under the list (string or Node). A playing simulation shows a sample data note. |
| `HistoryDays` | `int` | `30` | `set` | `configuration` | Number of daily ticks in the segmented uptime bar (supports 30 or 90 days). |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Shows pulsing skeleton rows with the exact same geometry, for initial load. |
| `Labels` | `ProviderStatusLabels` | `Default` | `set` | `configuration` | Complete localization table for statuses, column headers, countdowns, tooltips, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | `set` | `configuration` | One-off screen-reader announcement; announced each time it changes. |
| `RefreshInterval` | `TimeSpan?` | `30s` | `set` | `configuration` | Automatic check cadence (8 s during Simulation). Set null to hide the countdown while keeping manual Check now. |
| `Simulation` | `ProviderStatusSimulation?` | `CreateDefault()` | `set` | `configuration` | Built-in 11-step, 6-provider status story; set explicitly to null for an empty No providers card. |
| `Title` | `string` | `"AI providers"` | `set` | `configuration` | Card heading rendered beside the pulsing overall health beacon. |
| `Providers` | `IReadOnlyList<ProviderStatusItem>?` | `null (simulated)` | `set` | `data` | Explicit list of upstream AI providers. Leave null with no RefreshHandler to play Simulation. |
| `OnExpandedChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a provider incident drawer opens or closes. |
| `OnIncidentOpened` | `Action<ProviderStatusItem, ProviderStatusIncident>?` | `null` | `set` | `callback` | Invoked when the Status page link of an expanded incident is clicked. |
| `OnReady` | `Action<ProviderStatus>?` | `null` | `set` | `callback` | Optional callback fired once after mount with this mounted component instance. |
| `OnRefresh` | `Action?` | `null` | `set` | `callback` | Invoked when the user triggers a refresh (clicking Refresh or via CheckNow). |
| `RefreshHandler` | `Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>>>?` | `null` | `set` | `callback` | Async status fetcher triggered by countdown or the refresh button; supersedes in-flight checks and caps retries at 10 s. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsChecking` | `bool` | `not extracted` | `get` | `read-only` | Read-only is checking state exposed by the component. |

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

### `ProviderStatusDay` (record)

Single day entry in a provider's 30-day or 90-day uptime bar. Supports both legacy positional construction (`new ProviderStatusDay("Day 1", 99.6, ProviderStatusHealth.Degraded)`) and official TKCode.Arc object-initializer construction (`new ProviderStatusDay { Date = ..., Uptime = 99.82, Note = ... }`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `` | The day (UTC). When MinValue, falls back to sequential alignment using DateLabel. |
| `DateLabel` | `string?` | `` | Optional preformatted date label (e.g. "Day 1" or "Oct 28"). |
| `Uptime` | `double?` | `` | The day's uptime from 0 to 100, or null when there is no data for it. |
| `Health` | `ProviderStatusHealth?` | `` | The day's health; null derives it from Uptime (below 99.9 degraded, below 99 outage). |
| `Note` | `string?` | `` | A line for the day's tooltip, such as what happened. |
| `IncidentCount` | `int` | `` | Number of recorded incidents on this day (shown in the hover tooltip when greater than 0). |
| `IncidentDuration` | `string?` | `` | Optional human-readable incident duration for this day (e.g. "38 min", shown in the hover tooltip). |

### `ProviderStatusHealth` (enum)

Health state of an upstream AI provider or historical day.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Operational` | `` | `0` | Working normally: a check in the success color. |
| `Degraded` | `` | `1` | Working, but slower or with some errors: a triangle in the warning color. |
| `Outage` | `` | `2` | Failing: a cross in the danger color. |

### `ProviderStatusIncident` (record)

Active or recently resolved provider incident: a title, its updates, optional external status page URL, and optional affected regions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A stable key for the incident. |
| `Title` | `string` | `` | What is wrong, in a few words ("Elevated error rates"). |
| `Updates` | `IReadOnlyList<ProviderStatusUpdate>` | `` | The updates in any order; the card shows them newest first. |
| `Url` | `Uri?` | `` | The incident on the provider's status page; the Status page link opens it when nothing handles IncidentOpened. |
| `AffectedRegions` | `IReadOnlyList<string>?` | `` | Optional list of affected inference regions (e.g. "us-east-1", "eu-west-1") shown in the expanded incident drawer. |

### `ProviderStatusItem` (record)

One upstream AI provider row in ProviderStatus: mark/monogram, name, detail, health, median latency, daily uptime history, optional region, and optional active/recent incident.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A stable key for the incident. |
| `Name` | `string` | `` | The provider's name. |
| `Mark` | `SvgDocument?` | `` | Optional 24 × 24 stroked SVG mark drawn at 16 px in the text or MarkColor color. Null shows the name's first letter in a tinted rounded square monogram. |
| `MarkColor` | `Color?` | `` | Optional color for the mark or the monogram's tint; null uses Foreground (mark) or SurfaceMuted (monogram). |
| `Detail` | `string?` | `` | A short line under the name, such as the models you call. |
| `Region` | `string?` | `` | Optional primary inference region (e.g. "us-east-1", "eu-central-1") shown in expanded details. |
| `Health` | `ProviderStatusHealth` | `` | The day's health; null derives it from Uptime (below 99.9 degraded, below 99 outage). |
| `LatencyMs` | `double?` | `` | The median latency in milliseconds (shown as "412 ms" or "1.92 s"); null shows a dash. |
| `Days` | `IReadOnlyList<ProviderStatusDay>` | `` | Daily history, oldest first. The bar shows the last 30 or 90 days and pads missing days as No data; the last day is Today. |
| `Incident` | `ProviderStatusIncident?` | `` | An open or just resolved incident. Its row becomes a button that opens the updates. |

### `ProviderStatusLabels` (class)

Every word ProviderStatus shows or says, in English by default (1:1 port of official `TKCode.Arc.ProviderStatusLabels`). Replace the whole object to localize or reword; numbers, dates and sentences that carry values are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Operational` | `string` | `` | The health label of a working provider. |
| `Degraded` | `string` | `` | The health label of a slow or partly failing provider. |
| `Outage` | `string` | `` | The health label of a failing provider. |
| `NoData` | `string` | `` | A day without data. |
| `Today` | `string` | `` | The last day of the bar. |
| `Investigating` | `string` | `` | The incident stage "Investigating". |
| `Identified` | `string` | `` | The incident stage "Identified". |
| `Monitoring` | `string` | `` | The incident stage "Monitoring". |
| `Resolved` | `string` | `` | The incident stage "Resolved". |
| `ProviderColumn` | `string` | `` | The column over the names (wide cards). |
| `StatusColumn` | `string` | `` | The column over the health labels. |
| `LatencyColumn` | `string` | `` | The column over the median latency. |
| `HistoryColumn` | `string` | `` | The column over the uptime bars (default 30 days). |
| `HistoryColumnForDays` | `Func<int, string>?` | `` | Formats the history column header for custom window lengths (e.g. 30 or 90 days). |
| `UptimeColumn` | `string` | `` | The column over the uptime percentage. |
| `Summary` | `Func<int, int, int, string>` | `` | The header's summary from the counts of operational, degraded and failing providers. |
| `NextCheck` | `Func<int, string>` | `` | The countdown beside the ring, from the seconds left ("Next check in 6s"). |
| `NextCheckShort` | `Func<int, string>` | `` | The countdown on narrow cards ("6s"). |
| `RetryIn` | `Func<int, string>` | `` | The countdown after a failed check ("Retry in 6s"). |
| `Checking` | `string` | `` | The label while a check runs. |
| `CheckNow` | `string` | `` | The refresh button's name. |
| `Retry` | `string` | `` | The refresh button's name after a failed check. |
| `Checked` | `Func<string, string>` | `` | Said after a successful check, from the new summary. |
| `RefreshFailed` | `string` | `` | Shown when a check fails with an exception that has no message. |
| `StatusPage` | `string` | `` | The link at the end of an open incident. |
| `Simulated` | `string` | `` | Said when a simulation stands in for a real action, such as opening a status page. |
| `SampleFootnote` | `string` | `` | The footnote while a simulation plays and no Footnote is set. |
| `NoProviders` | `string` | `` | The header's summary while the card has no providers. |
| `Loading` | `string` | `` | The name of the skeleton shown while loading. |
| `Latency` | `Func<double, string>` | `` | The median latency: "412 ms" under a second, "1.92 s" from a second. |
| `LatencyNarrow` | `Func<string, string>` | `` | The latency on narrow cards, where it sits under the name ("p50 412 ms"). |
| `Missing` | `string` | `` | Shown for a missing latency or uptime. |
| `Percent` | `Func<double, string>` | `` | An uptime percentage: "99.61%", "100%". |
| `DayUptime` | `Func<string, string>` | `` | A day's uptime in its tooltip ("99.94% uptime"). |
| `DayIncidents` | `Func<int, string, string>` | `` | Optional day tooltip incident summary ("1 incident · 38 min"). |
| `Date` | `Func<DateOnly, string>` | `` | A day's date: "Oct 28". |
| `Time` | `Func<DateTimeOffset, string>` | `` | An update's time from At: "14:32 UTC". |
| `BarName` | `Func<string, string, int, int, string>` | `` | The uptime bar's name, from the provider, its uptime (already formatted, or Missing) and the counts of degraded and failing days. |
| `Day` | `Func<string, string, string, string, string>` | `` | What a day says to a screen reader, from its date, health and uptime (and note, or null). |
| `IncidentRow` | `Func<string, string, string, string>` | `` | The name of an incident row's button, from the provider, its health and the incident's title. |
| `Updates` | `string` | `` | The name of the list of updates. |

### `ProviderStatusSimulation` (class)

A simulated status feed for a ProviderStatus that has no Providers and no RefreshHandler (1:1 port of official `TKCode.Arc.ProviderStatusSimulation`). The card shows the first step's providers, then runs a simulated check every Interval on its countdown (or when the refresh button is pressed): each check takes CheckDelay and moves to the next step, looping, so incidents can open, post updates, fail on step 9, and resolve.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<ProviderStatusSimulationStep>` | `` | The story, one step per check; the first step is what the card shows before any check. |
| `Interval` | `TimeSpan` | `` | How often the simulation checks again (8 seconds by default). |
| `CheckDelay` | `TimeSpan` | `` | How long a simulated check takes (900ms by default). |
| `Check` | `int` | `` | How many checks have run since the start. |
| `Current` | `IReadOnlyList<ProviderStatusItem>` | `` | The providers of the last successful step (the first step's before any check). |

### `ProviderStatusSimulationStep` (class)

One simulated check of a ProviderStatusSimulation: what it returns, or that it fails.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Providers` | `IReadOnlyList<ProviderStatusItem>` | `` | The providers the check returns. |
| `Fails` | `bool` | `` | The check fails instead: the card shows its error state, keeps the last results and retries. |

## Implementation notes

Upstream AI provider status card (1:1 port of official `TKCode.Arc.ProviderStatus`) built on retained DrawingSurface layers driven by a single UIClock loop with zero per-frame DOM rebuilds: Overall operational/degraded/outage pulsing beacon, title, crossfading summary/error header, draining countdown ring, ghost refresh button, and checking spinner + shimmer. Responsive wide (single-line 7-column layout) and narrow (&lt; 560 px, two-line layout) provider rows with mark/monogram, health icon + label, tabular median latency, 30/90-day segmented vector uptime bar with 240 ms OKLab recoloring, uptime %, and animated chevron. Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation. Expandable incident &amp; region timeline drawer with bounce-free spring height animation, stage-colored rail dots, newest-first updates, and Status page link. Built-in 11-step ProviderStatusSimulation, custom RefreshHandler with cancellation and 10 s max retry cap, loading skeleton rows, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

Use ProviderStatus to surface upstream model availability, p50 latency, 30/90-day uptime history, and active incident updates. Wire RefreshHandler to your backend health aggregator and leave Simulation as the built-in preview story during prototyping.

## Accessibility and interaction

- Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation.

## Motion

- Responsive wide (single-line 7-column layout) and narrow (&lt; 560 px, two-line layout) provider rows with mark/monogram, health icon + label, tabular median latency, 30/90-day segmented vector uptime bar with 240 ms OKLab recoloring, uptime %, and animated chevron.
- Expandable incident &amp; region timeline drawer with bounce-free spring height animation, stage-colored rail dots, newest-first updates, and Status page link.
- Built-in 11-step ProviderStatusSimulation, custom RefreshHandler with cancellation and 10 s max retry cap, loading skeleton rows, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Responsive wide (single-line 7-column layout) and narrow (&lt; 560 px, two-line layout) provider rows with mark/monogram, health icon + label, tabular median latency, 30/90-day segmented vector uptime bar with 240 ms OKLab recoloring, uptime %, and animated chevron.
- Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation.

## Performance

- Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live upstream AI provider status

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: pulsing overall health beacon, crossfading summary/error header, draining countdown ring with manual check & checking shimmer, tabular p50 latency, 30/90-day segmented uptime bars with 240 ms OKLab tick recoloring and a shared floating day tooltip, and bounce-free spring incident timelines. Click any incident row or hover/arrow across any uptime bar.

````csharp
new ProviderStatus
{
    ExpandedId = "northwind",
    OnExpandedChanged = id => Console.WriteLine(id ?? "Collapsed"),
};
````

### 90-day uptime history & interactive refresh

Switch HistoryDays to 90 to inspect a full quarter of daily availability in a single retained DrawingSurface. Use Check now or trigger an error step to observe preserved results, error summary crossfade, and 10 s retry cap.

````csharp
new ProviderStatus
{
    HistoryDays = 90,
    RefreshInterval = TimeSpan.FromSeconds(30),
    RefreshHandler = ct => FetchProviderStatusAsync(ct),
};
````

### Narrow responsive card (< 560 px)

Below 560 px card width, rows automatically fold into a crisp two-line layout: mark, name with p50 latency underneath, right-aligned status and chevron on line 1; full-width uptime bar and percentage on line 2.

````csharp
new Div
{
    Class = "max-w-[420px]",
    Children = [new ProviderStatus()],
};
````

### Loading skeleton, error & empty states

Loading displays pulsing skeleton rows matching exact row geometry; errors preserve the last known provider rows under a Danger header with retry countdown; Simulation = null renders a clean empty summary.

````csharp
new ProviderStatus { IsLoading = true, Providers = [] };
new ProviderStatus { Simulation = null };
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderStatus.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
