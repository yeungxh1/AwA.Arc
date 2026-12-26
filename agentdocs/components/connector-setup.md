# Connector setup

> OAuth/API data connector configuration card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ConnectorSetup`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/connector-setup
- Canonical markdown: https://awaui.com/arc/components/connector-setup.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need OAuth/API data connector configuration card.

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
new ConnectorSetup
{
    Simulation = ConnectorSetupSimulation.CreateDefault(),
    AutoPlay = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AssistantName` | `string?` | `null` | `set` | `configuration` | Assistant name interpolated into description, scopes heading, disconnect question, and privacy footer. |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Plays Simulation.Steps once mounted; halts on first pointer or keyboard interaction. |
| `Description` | `string?` | `null` | `set` | `configuration` | The line under the heading; built from EffectiveAssistantName when null. |
| `IsFooterVisible` | `bool` | `true` | `set` | `configuration` | Shows the footer with lock glyph. |
| `IsSearchable` | `bool` | `true` | `set` | `configuration` | Shows the search field. |
| `Labels` | `ConnectorSetupLabels` | `Default` | `set` | `configuration` | Full localization table for headings, buttons, phase text, count formatting, and polite announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `SearchPlaceholder` | `string?` | `null` | `set` | `configuration` | The search field's placeholder; "Search apps" when null. |
| `SearchText` | `string?` | `""` | `set` | `configuration` | Current search filter text (matches name, description, account, and keywords). |
| `Simulation` | `ConnectorSetupSimulation?` | `Atlas default` | `set` | `configuration` | Showcase apps, pre-connected ids, and scripted AutoPlay steps. Set explicitly to null for empty list. |
| `Title` | `string?` | `null` | `set` | `configuration` | The card's heading; Title ("Connect your tools") when null. |
| `ConnectedIds` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initially connected app ids; updated as connections complete or revoke. |
| `Connectors` | `IReadOnlyList<ConnectorApp>?` | `Simulation apps` | `set` | `data` | Apps to display in order; when null, falls back to Simulation.Apps. |
| `Footer` | `object?` | `null` | `set` | `slot` | Optional custom footer (string or Node); a short privacy note when null. |
| `ConnectHandler` | `ConnectorSetupConnectHandler?` | `null (simulated)` | `set` | `callback` | Custom async OAuth handler reporting Authorizing / Syncing steps via ConnectorConnectContext. |
| `DisconnectHandler` | `ConnectorSetupDisconnectHandler?` | `null (simulated)` | `set` | `callback` | Custom async revoke handler invoked after the inline confirmation. |
| `OnAppConnected` | `Action<ConnectorApp, ConnectorConnectResult>?` | `null` | `set` | `callback` | Invoked when an app finishes connecting with its full ConnectorConnectResult. |
| `OnConnected` | `Action<ConnectorApp>?` | `null` | `set` | `callback` | Invoked when an app finishes connecting (backward compatible callback). |
| `OnConnectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked with the updated list of connected ids after connect or disconnect finishes. |
| `OnDisconnected` | `Action<ConnectorApp>?` | `null` | `set` | `callback` | Invoked when an app is disconnected. |
| `OnReady` | `Action<ConnectorSetup>?` | `null` | `set` | `callback` | Invoked once mounted with this component instance (useful for imperative control &amp; tests). |
| `OnSearchTextChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user types in the search field. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `ConnectorMark`

Full type: `AwA.Arc.Special.Ai.ConnectorMark`

An app's mark as ConnectorSetup draws it: a neutral Lucide glyph for the kind of app (or a custom 24 × 24 stroked Glyph, or the first letter of Monogram) inside a quiet rounded tile (36 × 36 px at default 20 px glyph size, 10 px radius, 1 px hairline border). Rendered on a retained DrawingSurface with zero DOM churn.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Glyph` | `SvgDocument?` | `null` | `set` | `configuration` | Custom 24 × 24 stroked glyph that takes the place of the built-in Kind glyph. |
| `GlyphColor` | `Color?` | `null` | `set` | `configuration` | Optional explicit glyph color; uses `Foreground` design token by default. |
| `Kind` | `ConnectorMarkKind` | `ConnectorMarkKind.None` | `set` | `configuration` | The built-in glyph for the kind of app. |
| `Monogram` | `string?` | `null` | `set` | `configuration` | The name whose first letter is shown when neither Glyph nor Kind resolves. |
| `Size` | `float` | `20` | `set` | `configuration` | The glyph's size in pixels; the tile adds 7 px padding and 1 px border around it (36 px default). |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the outer element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

#### `ConnectorMarkKind` (enum)

Built-in neutral marks of ConnectorMark (Lucide glyphs for common kinds of apps, no brand logos). Preserves all legacy `AwA.Arc.Special.Ai` values (Cloud) alongside all official `TKCode.Arc` values.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No built-in glyph: the mark shows Glyph, or the first letter of the name. |
| `Chat` | `` | `1` | Team chat (a speech bubble). |
| `Code` | `` | `2` | A code host (a branch). |
| `Docs` | `` | `3` | Documents and wikis (a page). |
| `Drive` | `` | `4` | A file drive (a folder). |
| `Issues` | `` | `5` | An issue tracker (a dotted circle). |
| `Calendar` | `` | `6` | A calendar. |
| `Mail` | `` | `7` | Email (an envelope). |
| `Crm` | `` | `8` | A CRM (people). |
| `Database` | `` | `9` | A database. |
| `Analytics` | `` | `10` | Analytics (a bar chart). |
| `Cloud` | `` | `11` | Cloud infrastructure / deployments (a cloud). |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `ConnectorApp` (record)

One external app or tool integration listed inside ConnectorSetup. Write Scopes as plain-language capabilities ("Post replies as your assistant"), not raw OAuth scope strings.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Kind` | `ConnectorMarkKind` | `` | Structured data supplied by the consuming application. |
| `Account` | `string?` | `` | The account or workspace that granted access. |
| `Scopes` | `IReadOnlyList<string>?` | `` | The granted scopes in plain language; the app's own list when null. |
| `Glyph` | `SvgDocument?` | `` | Custom 24 × 24 stroked glyph that takes the place of the built-in Kind glyph. |
| `Host` | `string?` | `` | The host the sign-in opens on ("Opening chat.example.com…"); Name when not set. |
| `SyncCount` | `long?` | `` | How many items the first sync reads, when known (reserves the count's width while rolling). |
| `SyncNoun` | `string?` | `` | What the sync counts, plural ("messages", "files", "repositories"). |
| `Keywords` | `IReadOnlyList<string>?` | `` | Extra search keywords matched by the filter field. |

### `ConnectorConnectResult` (record)

What a finished connect reports back: the account, granted scopes, and how many items the first sync read.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Account` | `string?` | `` | The account or workspace that granted access. |
| `Scopes` | `IReadOnlyList<string>?` | `` | The granted scopes in plain language; the app's own list when null. |
| `Synced` | `long?` | `` | How many items the first sync read. |

### `ConnectorMarkKind` (enum)

Built-in neutral marks of ConnectorMark (Lucide glyphs for common kinds of apps, no brand logos). Preserves all legacy `AwA.Arc.Special.Ai` values (Cloud) alongside all official `TKCode.Arc` values.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No built-in glyph: the mark shows Glyph, or the first letter of the name. |
| `Chat` | `` | `1` | Team chat (a speech bubble). |
| `Code` | `` | `2` | A code host (a branch). |
| `Docs` | `` | `3` | Documents and wikis (a page). |
| `Drive` | `` | `4` | A file drive (a folder). |
| `Issues` | `` | `5` | An issue tracker (a dotted circle). |
| `Calendar` | `` | `6` | A calendar. |
| `Mail` | `` | `7` | Email (an envelope). |
| `Crm` | `` | `8` | A CRM (people). |
| `Database` | `` | `9` | A database. |
| `Analytics` | `` | `10` | Analytics (a bar chart). |
| `Cloud` | `` | `11` | Cloud infrastructure / deployments (a cloud). |

### `ConnectorSetupLabels` (class)

Every word ConnectorSetup shows or announces, in English by default. Replace the whole object to localize or reword; texts that hold a name, assistant, or count are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The card's heading when Title is not set. |
| `Description` | `Func<string, string>` | `` | The line under the heading when Description is not set, from the assistant's name. |
| `SearchPlaceholder` | `string` | `` | The search field's placeholder when SearchPlaceholder is not set. |
| `NoMatches` | `Func<string, string>` | `` | The line shown when the search matches nothing, from the query. |
| `Footer` | `Func<string, string>` | `` | The footer note when Footer is not set, from the assistant's name. |
| `Connect` | `string` | `` | The Connect button. |
| `Cancel` | `string` | `` | The Cancel button while an app connects, and in the disconnect confirmation. |
| `Retry` | `string` | `` | The Retry button of a failed connect. |
| `Connected` | `string` | `` | The button of a connected app (it opens the access details). |
| `Redirecting` | `Func<string, string>` | `` | The first step's status, from the host or the app's name: "Opening chat.example.com…". |
| `Authorizing` | `Func<string, string>` | `` | The second step's status, from the app's name. |
| `Syncing` | `string` | `` | The word before the rolling count while the first sync runs ("Syncing 1,240 messages"). |
| `DefaultNoun` | `string` | `` | What the sync counts when the app names nothing. |
| `Synced` | `Func<string, string, string>` | `` | The status of a connected app with a sync count, from the formatted count and its noun: "2,480 messages synced". |
| `ConnectedStatus` | `string` | `` | The status of a connected app with neither an account nor a count. |
| `ConnectFailed` | `string` | `` | The reason shown when a connect fails without a message. |
| `ScopesHeading` | `Func<string, string>` | `` | The heading over the scopes, from the assistant's name ("Your assistant can" without one). |
| `NoScopes` | `string` | `` | The line shown when an app granted no scopes. |
| `Disconnect` | `string` | `` | The Disconnect button in the details. |
| `ConfirmDisconnect` | `Func<string, string, string>` | `` | The confirmation's question, from the app's name and the assistant's: "Disconnect Chat? Your assistant loses access.". |
| `ConfirmDisconnectButton` | `string` | `` | The destructive button of the confirmation. |
| `Disconnecting` | `string` | `` | The status while access is revoked. |
| `ShowAccess` | `Func<string, string>` | `` | The name of a connected app's button, from the app's name, when the details are closed. |
| `HideAccess` | `Func<string, string>` | `` | The name of a connected app's button, from the app's name, when the details are open. |
| `ConnectApp` | `Func<string, string>` | `` | The name of the Connect button, from the app's name. |
| `CancelApp` | `Func<string, string>` | `` | The name of the Cancel button, from the app's name. |
| `RetryApp` | `Func<string, string>` | `` | The name of the Retry button, from the app's name. |
| `AnnounceConnecting` | `Func<string, string>` | `` | Announced when a connect starts. |
| `AnnounceConnected` | `Func<string, string, string>` | `` | Announced when a connect finishes, from the name and the status line ("2,480 messages synced"). |
| `AnnounceFailed` | `Func<string, string, string>` | `` | Announced when a connect fails, from the name and the reason. |
| `AnnounceCancelled` | `Func<string, string>` | `` | Announced when the person cancels a connect. |
| `AnnounceDisconnected` | `Func<string, string>` | `` | Announced when access was revoked. |
| `AnnounceSimulated` | `string` | `` | Added to each announcement while the built-in simulation runs. |
| `Count` | `Func<long, string>` | `` | Formats a count with group separators ("2,480"). |

### `ConnectorSetupSimulation` (class)

The apps a ConnectorSetup lists and optionally plays on its own while the caller sets no Connectors: the assistant's name, the apps, the ones already connected, and a scripted run of connects (one of them can fail first, then succeed on retry).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `AssistantName` | `string?` | `` | The assistant's name in the texts (the card's own AssistantName wins). |
| `Apps` | `IReadOnlyList<ConnectorApp>?` | `` | The apps, in order. |
| `Connected` | `IReadOnlyList<string>?` | `` | The ids connected when the card first shows (the card's own ConnectedIds wins). |
| `Steps` | `IList<ConnectorSetupSimulationStep>?` | `` | The scripted run, in order: each step waits its pause, then connects its app if it is idle or failed. |

### `ConnectorSetupSimulationStep` (class)

One step of the scripted run of a ConnectorSetupSimulation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `AppId` | `string` | `` | The Id it connects; a step whose app is connecting or connected is skipped. |
| `Pause` | `TimeSpan` | `` | The wait before the step. |
| `Failure` | `string?` | `` | The reason this attempt fails after approval ("Needs admin approval"), or null to succeed. |

## Implementation notes

A "Connect your tools" card for an AI assistant (1:1 fidelity rebuild of official `TKCode.Arc.ConnectorSetup`) engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: 60 px fixed-height rows with 36 px ConnectorMark tiles, single-line retained status surfaces (crossfade 100 ms out / 160 ms in + 2 px rise, inline spinner, right-aligned tabular rolling sync counter in reserved width, or Danger `CircleAlert` error), and 2 px bottom progress hairlines. Multi-step OAuth connect flow (`Redirecting → Authorizing → Syncing → Connected`) via custom ConnectHandler or deterministic UIClock-driven simulation, with Cancel, Retry on failure, spring-expanding scope details drawer, and two-step inline Disconnect confirmation (focusing Cancel first; Escape cancels). Zero-DOM-rebuild search filtering across name, description, account, and keywords, optional scripted Simulation auto-play that halts on first interaction, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

Use ConnectorSetup when letting users authorize external workspace tools for an AI assistant. Write scopes as plain-language capabilities rather than raw OAuth strings, and pair with ConnectorMark in adjacent settings views.

## Accessibility and interaction

- Multi-step OAuth connect flow (`Redirecting → Authorizing → Syncing → Connected`) via custom ConnectHandler or deterministic UIClock-driven simulation, with Cancel, Retry on failure, spring-expanding scope details drawer, and two-step inline Disconnect confirmation (focusing Cancel first; Escape cancels).

## Motion

- A "Connect your tools" card for an AI assistant (1:1 fidelity rebuild of official `TKCode.Arc.ConnectorSetup`) engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: 60 px fixed-height rows with 36 px ConnectorMark tiles, single-line retained status surfaces (crossfade 100 ms out / 160 ms in + 2 px rise, inline spinner, right-aligned tabular rolling sync counter in reserved width, or Danger `CircleAlert` error), and 2 px bottom progress hairlines.
- Multi-step OAuth connect flow (`Redirecting → Authorizing → Syncing → Connected`) via custom ConnectHandler or deterministic UIClock-driven simulation, with Cancel, Retry on failure, spring-expanding scope details drawer, and two-step inline Disconnect confirmation (focusing Cancel first; Escape cancels).
- Zero-DOM-rebuild search filtering across name, description, account, and keywords, optional scripted Simulation auto-play that halts on first interaction, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- A "Connect your tools" card for an AI assistant (1:1 fidelity rebuild of official `TKCode.Arc.ConnectorSetup`) engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: 60 px fixed-height rows with 36 px ConnectorMark tiles, single-line retained status surfaces (crossfade 100 ms out / 160 ms in + 2 px rise, inline spinner, right-aligned tabular rolling sync counter in reserved width, or Danger `CircleAlert` error), and 2 px bottom progress hairlines.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Connect, cancel, inspect granted scopes, confirm disconnect, or filter apps — every phase transition and animation runs with 0 per-frame DOM rebuilds.

````csharp
new ConnectorSetup
{
    Simulation = ConnectorSetupSimulation.CreateDefault(),
    AutoPlay = false,
};
````

### Scripted AutoPlay Simulation

Watches Atlas connect Chat, hit "Needs admin approval" on CRM, and automatically retry CRM to completion. Any pointer or keyboard interaction stops AutoPlay immediately.

````csharp
new ConnectorSetup
{
    Simulation = ConnectorSetupSimulation.CreateDefault(),
    AutoPlay = true,
};
````

### ConnectorMark Tiles

Neutral Lucide glyphs inside quiet 36 px rounded tiles (10 px radius, 1 px hairline border) — plus custom SVG glyphs and uppercase monogram fallback.

````csharp
new ConnectorMark { Kind = ConnectorMarkKind.Chat };
new ConnectorMark { Kind = ConnectorMarkKind.Code };
new ConnectorMark { Kind = ConnectorMarkKind.None, Monogram = "Stripe" };
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/ConnectorSetup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
