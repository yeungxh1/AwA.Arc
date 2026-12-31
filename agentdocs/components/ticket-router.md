# Ticket router

> AI support ticket triage and confidence routing card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.TicketRouter`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/ticket-router
- Canonical markdown: https://awaui.com/arc/components/ticket-router.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need AI support ticket triage and confidence routing card.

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
new TicketRouter { Simulation = TicketRouterSimulation.CreateInbox() };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the router starts running automatically on mount (default ). |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Whether the routing flow is currently paused. |
| `Labels` | `TicketRouterLabels` | `TicketRouterLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `LayoutModeOverride` | `TicketRouterLayoutMode?` | `null` | `set` | `configuration` | Overrides responsive layout breakpoint (Wide, Narrow, Compact). |
| `Loop` | `bool?` | `null` | `set` | `configuration` | Null loops Simulation and stops on CaughtUp for custom Tickets. |
| `MaxVisible` | `int` | `3` | `set` | `configuration` | Rows shown per lane (narrow/compact caps at 2). |
| `Model` | `string?` | `null` | `set` | `configuration` | Classifier model name; null uses the simulation's model while it plays. |
| `ModelMark` | `SvgDocument?` | `null` | `set` | `configuration` | Optional 24×24 stroked SVG mark before the title; defaults to Sparkles. |
| `ModelName` | `string` | `"Claude Haiku 4.5"` | `set` | `configuration` | Classifier model name in the header and classifying strip (alias for Model). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides motion level (Full, Reduced, Off). |
| `ReviewThreshold` | `double` | `0.70` | `set` | `configuration` | Confidence below this routes tickets to the review lane with a suggested destination. |
| `Simulation` | `TicketRouterSimulation?` | `CreateDefault()` | `set` | `configuration` | Built-in inbox played when Tickets is null; set explicitly to null for empty state. |
| `Speed` | `double` | `1.0` | `set` | `configuration` | Playback speed multiplier (~2 s per ticket at 1.0). |
| `Title` | `string` | `"Ticket routing"` | `set` | `configuration` | Card title in the header. |
| `InitialRouted` | `IReadOnlyList<RoutedTicket>?` | `null` | `set` | `data` | Tickets already in lanes on first render, newest first. |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `null` | `set` | `data` | Team lanes left to right (and optional review lane); null uses Simulation or 4 defaults. |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `null` | `set` | `data` | Incoming support messages processed in order; null plays Simulation. |
| `Classifier` | `Func<TicketMessage, CancellationToken, Task<TicketClassification>>?` | `null` | `set` | `callback` | Async classifier delegate; throwing enters Failed state with Retry & Send to review. |
| `OnClassificationFailed` | `Action<TicketMessage, Exception>?` | `null` | `set` | `callback` | Fired when Classifier throws. |
| `OnPausedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when IsPaused changes. |
| `OnReady` | `Action<TicketRouter>?` | `null` | `set` | `callback` | Invoked once on initial mount with the live TicketRouter instance. |
| `OnReviewApproved` | `Action<RoutedTicket>?` | `null` | `set` | `callback` | Invoked when a review ticket is approved/confirmed (backward-compatible callback). |
| `OnReviewConfirmed` | `Action<RoutedTicket, string>?` | `null` | `set` | `callback` | Invoked when a review ticket is confirmed with the destination lane id. |
| `OnTicketRouted` | `Action<RoutedTicket>?` | `null` | `set` | `callback` | Fired whenever a ticket lands in a lane. |
| `Route` | `Func<TicketMessage, TicketClassification, string>?` | `DefaultRoute` | `set` | `callback` | Maps a classified ticket to a team lane id. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `RoutedTickets` | `IReadOnlyList<RoutedTicket>` | `not extracted` | `get` | `read-only` | Read-only routed tickets state exposed by the component. |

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

### `RoutedTicket` (record)

A ticket that has landed in a lane of TicketRouter. 100% backward compatible with `(Ticket, LaneId, NeedsReview)` while carrying Classification, Assignee, and SuggestedLaneId.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ticket` | `TicketMessage` | `` | Structured data supplied by the consuming application. |
| `LaneId` | `string` | `` | Text data supplied by the consuming application. |
| `NeedsReview` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Message` | `TicketMessage` | `` | Structured data supplied by the consuming application. |
| `Classification` | `TicketClassification?` | `` | What the classifier read, or when classification failed and was sent to review. |
| `Assignee` | `string?` | `` | Assignee selected round-robin in the destination lane, or in the review lane. |
| `SuggestedLaneId` | `string?` | `` | In the review lane: the lane the classifier picked, which one click confirms. |

### `TicketChannel` (enum)

Origin channel of a support ticket in TicketRouter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Email` | `` | `0` | An email to the support address. |
| `Chat` | `` | `1` | A live chat on the website or in the app. |
| `Messages` | `` | `2` | A message in a team messaging workspace. |
| `HelpDesk` | `` | `3` | A ticket filed in the help desk. |

### `TicketClassification` (record)

Classifier output for a ticket: intent, sentiment, and confidence (0..1).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Intent` | `TicketIntent` | `` | Structured data supplied by the consuming application. |
| `Sentiment` | `TicketSentiment` | `` | Structured data supplied by the consuming application. |
| `Confidence` | `double` | `` | Numeric value supplied by the consuming application. |

### `TicketIntent` (enum)

Classified intent of a TicketMessage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Billing` | `` | `0` | A question about an invoice, a plan or a charge. |
| `Refund` | `` | `1` | A request for money back. |
| `Bug` | `` | `2` | Something is broken. |
| `Feature` | `` | `3` | Something the product does not do yet. |
| `Question` | `` | `4` | A how-to question or anything else. |

### `TicketLane` (record)

Destination team lane inside TicketRouter, or the review lane collecting low-confidence tickets. 100% backward compatible with `(Id, Label, Assignee, IsReview = false)` while supporting round-robin Assignees and baseline Count.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Assignee` | `string` | `` | Assignee selected round-robin in the destination lane, or in the review lane. |
| `IsReview` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Assignees` | `IReadOnlyList<string>?` | `` | Round-robin assignees for this lane; empty for the review lane. |
| `Count` | `int` | `` | Baseline count of earlier tickets not kept in history; added to the lane's displayed count. |

### `TicketMessage` (record)

Incoming support message queued for triage inside TicketRouter. 100% backward compatible with `(Id, Channel, Customer, Company, Subject, Preview, Classification)` while supporting official `TKCode.Arc.TicketMessage` ReceivedAt and Sample.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Channel` | `TicketChannel` | `` | Structured data supplied by the consuming application. |
| `Customer` | `string` | `` | Text data supplied by the consuming application. |
| `Company` | `string` | `` | Text data supplied by the consuming application. |
| `Subject` | `string` | `` | Text data supplied by the consuming application. |
| `Preview` | `string` | `` | Text data supplied by the consuming application. |
| `Classification` | `TicketClassification?` | `` | What the classifier read, or when classification failed and was sent to review. |
| `ReceivedAt` | `string?` | `` | Optional arrival timestamp label (e.g. `"2m ago"`), displayed as given. |
| `Sample` | `TicketClassification?` | `` | Simulated classifier result used when no Classifier is configured. Falls back to Classification when unset. |

### `TicketRouterLabels` (class)

Every user-facing string and announcement produced by TicketRouter, matching official `TKCode.Arc.TicketRouterLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Routing` | `string` | `` | The pulse draws along the connector to the target lane (240 ms). |
| `Paused` | `string` | `` | Text data supplied by the consuming application. |
| `CaughtUp` | `string` | `` | The queue ran out and does not loop. |
| `CaughtUpHint` | `string` | `` | Text data supplied by the consuming application. |
| `Empty` | `string` | `` | No tickets were given and the queue does not loop. |
| `EmptyHint` | `string` | `` | Text data supplied by the consuming application. |
| `RoutedToday` | `string` | `` | Text data supplied by the consuming application. |
| `Pause` | `string` | `` | Text data supplied by the consuming application. |
| `Resume` | `string` | `` | Text data supplied by the consuming application. |
| `RouteNext` | `string` | `` | Text data supplied by the consuming application. |
| `ClassifyingWith` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `BillingLane` | `string` | `` | Text data supplied by the consuming application. |
| `EngineeringLane` | `string` | `` | Text data supplied by the consuming application. |
| `SuccessLane` | `string` | `` | Text data supplied by the consuming application. |
| `ReadingTicket` | `string` | `` | Text data supplied by the consuming application. |
| `Frustrated` | `string` | `` | Text data supplied by the consuming application. |
| `Bug` | `string` | `` | Something is broken. |
| `NoTickets` | `string` | `` | Text data supplied by the consuming application. |
| `Now` | `string` | `` | Text data supplied by the consuming application. |
| `Classifying` | `string` | `` | The classifier is reading the ticket. |
| `Failed` | `string` | `` | The classifier threw: Retry or Send to review. |
| `Retry` | `string` | `` | Text data supplied by the consuming application. |
| `SendToReview` | `string` | `` | Text data supplied by the consuming application. |
| `NeedsReview` | `string` | `` | Text data supplied by the consuming application. |
| `Suggested` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Unclassified` | `string` | `` | Text data supplied by the consuming application. |
| `Intent` | `Func<TicketIntent, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Sentiment` | `Func<TicketSentiment, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Channel` | `Func<TicketChannel, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Percent` | `Func<double, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Confident` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LaneName` | `Func<string, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ReviewButton` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceRouted` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceReview` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceFailed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceConfirmed` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnouncePaused` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceResumed` | `string` | `` | Text data supplied by the consuming application. |
| `Simulated` | `string` | `` | Text data supplied by the consuming application. |

### `TicketRouterLayoutMode` (enum)

Responsive layout breakpoints matching official `TKCode.Arc.TicketRouter`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Wide` | `` | `0` | 600 px and wider: 4-column lanes, visible connector tree, single-row classifier strip. |
| `Narrow` | `` | `1` | Below 600 px: 2×2 lanes grid, hidden connector, stacked 2-row classifier strip, max 2 rows per lane. |
| `Compact` | `` | `2` | Below 400 px: inherits Narrow layout and hides the confidence meter bar and model name. |

### `TicketRouterSimulation` (class)

Built-in inbox simulation played by TicketRouter when no custom Tickets are supplied, matching official `TKCode.Arc.TicketRouterSimulation`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Model` | `string?` | `` | Classifier model name displayed in the header and classifying strip. |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `` | Lanes left to right; null or empty uses the default 4 lanes. |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `` | Incoming messages in arrival order. |
| `Routed` | `IReadOnlyList<RoutedTicket>?` | `` | Tickets already in the lanes when the inbox opens, newest first. |

### `TicketSentiment` (enum)

Classified customer sentiment of a TicketMessage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Positive` | `` | `0` | Happy or thankful. |
| `Neutral` | `` | `1` | Matter of fact. |
| `Negative` | `` | `2` | Upset or frustrated. |

## Implementation notes

1:1 fidelity rebuild of official `TKCode.Arc.TicketRouter` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when paused/settled/unmounted, NativeAOT-safe): Header with tinted 28×28 sparkle mark tile, title, classifier model name, animated live status dot + text, Pause/Resume toggle, and Route next step control. Stage with fixed 88 px incoming ticket card (24×24 channel tile, customer, company, channel label, timestamp, subject, preview) or centered Empty/CaughtUp notice with smooth 100 ms/160 ms + 4 px rise crossfade. Classifier strip with 1.6 s shimmering reading state, 4 staggered 50 ms chips/meter (Intent, Sentiment, Confidence bar + tabular %, Route target), and Failed state with Retry &amp; Send to review actions. Retained 24 px connector tree with 240 ms cubic-standard Accent pulse tracing stem → bus → target lane (Full motion only, hidden in Narrow/Compact). Team &amp; review lanes with rolling tabular counts, bounce-free entering rows, 240 ms hold + 900 ms fade landing highlight, assignee initials avatars, clickable review confirmation, and manual lane override.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- 1:1 fidelity rebuild of official `TKCode.Arc.TicketRouter` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when paused/settled/unmounted, NativeAOT-safe): Header with tinted 28×28 sparkle mark tile, title, classifier model name, animated live status dot + text, Pause/Resume toggle, and Route next step control.
- Stage with fixed 88 px incoming ticket card (24×24 channel tile, customer, company, channel label, timestamp, subject, preview) or centered Empty/CaughtUp notice with smooth 100 ms/160 ms + 4 px rise crossfade.
- Retained 24 px connector tree with 240 ms cubic-standard Accent pulse tracing stem → bus → target lane (Full motion only, hidden in Narrow/Compact).
- Team &amp; review lanes with rolling tabular counts, bounce-free entering rows, 240 ms hold + 900 ms fade landing highlight, assignee initials avatars, clickable review confirmation, and manual lane override.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- 1:1 fidelity rebuild of official `TKCode.Arc.TicketRouter` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when paused/settled/unmounted, NativeAOT-safe): Header with tinted 28×28 sparkle mark tile, title, classifier model name, animated live status dot + text, Pause/Resume toggle, and Route next step control.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### AI support ticket triage & routing

Follow each ticket from classification to assignment. Pause the inbox or confirm a suggested team in Needs review.

````csharp
new TicketRouter { Simulation = TicketRouterSimulation.CreateInbox() };
````

### Enterprise support queue (manual stepping & review)

Paused enterprise inbox with Billing, Engineering, Enterprise, and Needs review lanes. Click any ticket in Needs review to confirm its suggested lane and assign it round-robin, or click Route next to step manually.

````csharp
new TicketRouter
{
    Simulation = TicketRouterSimulation.CreateEnterpriseQueue(),
    AutoPlay = false,
    ReviewThreshold = 0.75,
};
````

### Narrow 2×2 layout & Reduced motion

Below 600 px of content width, the 4 lanes fold into a 2×2 grid (max 2 visible rows per lane), the connector tree hides, and the Route target chip stacks onto a second row. Under Reduced motion, connector pulses and upward rises are dropped while clean opacity fades remain.

````csharp
new TicketRouter
{
    Simulation = TicketRouterSimulation.CreateDefault(),
    AutoPlay = false,
    LayoutModeOverride = TicketRouterLayoutMode.Narrow,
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

- `src/AwA.Arc.Special.Ai.Ops/Ai/TicketRouter.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
