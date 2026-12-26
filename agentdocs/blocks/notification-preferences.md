# Notification preferences

> A notification routing matrix of events by channel with column ripple toggles, per-row mute, autosave ticks with undo, a project overrides drawer, and a live preview of every enabled channel.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Settings`
- Class: `AwA.Arc.Blocks.NotificationPreferences`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/notification-preferences
- Canonical markdown: https://awaui.com/arc/blocks/notification-preferences.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a notification routing matrix of events by channel with column ripple toggles, per-row mute, autosave ticks with undo, a project overrides drawer, and a live preview of every enabled channel.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new NotificationPreferences();
var byName = BlockRegistry.Create("NotificationPreferences");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultEvent` | `string?` | `null` | `set` | `configuration` | Event shown in the preview on first render. Defaults to the first event. |
| `Description` | `string` | `"Choose where each event reaches you. Changes save as you go."` | `set` | `configuration` | Line under the heading. Pass an empty string to hide it. |
| `Recipient` | `NotificationRecipient` | `NotificationRecipient` | `set` | `configuration` | Who the preview is addressed to (default Emma Collins at Northwind). |
| `Title` | `string` | `"Notifications"` | `set` | `configuration` | Block heading. Default `"Notifications"`. |
| `Categories` | `IReadOnlyList<NotificationCategoryDef>?` | `null` | `set` | `data` | Event groups in display order. Defaults to the built-in sample categories. |
| `Channels` | `IReadOnlyList<NotificationChannelDef>?` | `null` | `set` | `data` | Channel columns (email, push, slack, in-app by default). |
| `Muted` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Event ids that start muted (default `["status"]`). A muted event keeps its channel choices but sends nothing. |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>?` | `null` | `set` | `data` | Initial per-project cells, keyed by project then event. Only cells that differ from the default count as overrides. |
| `Projects` | `IReadOnlyList<NotificationProjectDef>?` | `null` | `set` | `data` | Projects that can override the default, each with an id, name and lead. |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>?` | `null` | `set` | `data` | Initial workspace default: which channels each event goes to. |
| `OnChange` | `Func<NotificationPreferencesState, Task>?` | `null` | `set` | `callback` | Called once changes settle (debounced about 380 ms) with the full routing, muted list and overrides. Return a task: while it runs the status reads Saving, when it completes the changed cells show a saved tick, and a fault shows Couldn't save with a retry. Returning `null` counts as an immediate success. Without it, saving is simulated. |
| `Class` | `string?` | `null` | `set` | `shared` | Class on the root section. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `NotificationCategoryDef` (record)

Category grouping notification events in NotificationPreferences.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Block heading. Default `"Notifications"`. |
| `Events` | `IReadOnlyList<NotificationEventDef>` | `` | Collection data supplied by the consuming application. |

### `NotificationChannelDef` (record)

Column definition for a delivery channel: id, full label and a short label for narrow layouts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `NotificationChannelId` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `ShortLabel` | `string` | `` | Text data supplied by the consuming application. |

### `NotificationChannelId` (enum)

Delivery channel identifier in NotificationPreferences.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Email` | `` | `0` |  |
| `Push` | `` | `1` |  |
| `Slack` | `` | `2` |  |
| `InApp` | `` | `3` |  |

### `NotificationEventDef` (record)

One routable notification event row. ActorName/ActorPhoto identify the person who triggers it (system events leave them null and show the app mark); LockedChannels are always on for the LockReason; a non-null UnmutableReason prevents muting.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Preview` | `NotificationPreviewCopy` | `` | Structured data supplied by the consuming application. |
| `ActorName` | `string?` | `` | Text data supplied by the consuming application. |
| `ActorInitials` | `string?` | `` | Text data supplied by the consuming application. |
| `LockedChannels` | `IReadOnlySet<NotificationChannelId>?` | `` | Collection data supplied by the consuming application. |
| `LockReason` | `string?` | `` | Text data supplied by the consuming application. |
| `UnmutableReason` | `string?` | `` | Text data supplied by the consuming application. |
| `ActorPhoto` | `string?` | `` | Text data supplied by the consuming application. |

### `NotificationPreferencesState` (record)

Full routing state passed to OnChange.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>` | `` | Initial workspace default: which channels each event goes to. |
| `Muted` | `IReadOnlyList<string>` | `` | Event ids that start muted (default `["status"]`). A muted event keeps its channel choices but sends nothing. |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>` | `` | Initial per-project cells, keyed by project then event. Only cells that differ from the default count as overrides. |

### `NotificationProjectDef` (record)

Project that can override the workspace default notification routing.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Lead` | `string` | `` | Text data supplied by the consuming application. |

### `NotificationRecipient` (record)

Who the preview is addressed to: the email destination and the sender name on every channel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Workspace` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

A notification routing matrix. Events grouped by category are rows, channels are columns of compact checkboxes, and a live preview shows exactly what the selected event looks like in every enabled channel. Every change autosaves with a tick on the changed cell and an undo toast; project overrides open in a drawer that marks and resets each cell that differs from the default.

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
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Notification preferences

A notification routing matrix of events by channel with column ripple toggles, per-row mute, autosave ticks with undo, a project overrides drawer, and a live preview of every enabled channel.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new NotificationPreferences();
var byName = BlockRegistry.Create("NotificationPreferences");
````

## Related

- [Settings page](https://awaui.com/arc/blocks/settings-page.md): A full settings page: section navigation with an account card, the chosen section beside it, and a save bar for unsaved changes.
- [Settings command](https://awaui.com/arc/blocks/settings-command.md): Find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard.
- [Security settings](https://awaui.com/arc/blocks/security-settings.md): A security checkup, password change, two-step verification and signed-in sessions, each handled in place.
- [Billing overview](https://awaui.com/arc/blocks/billing-overview.md): The current plan, next charge, payment method and invoice history on one page, with the actions next to each.
- [Usage billing](https://awaui.com/arc/blocks/usage-billing.md): A metered billing period: spend so far, a projected total, daily spend, overage per meter and a spending limit.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/Settings/NotificationPreferences.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
