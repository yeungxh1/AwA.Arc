# Support conversation

> A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Inbox and support`
- Class: `AwA.Arc.Blocks.SupportConversation`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Support`
- Gallery: https://awaui.com/arc/blocks/support-conversation
- Canonical markdown: https://awaui.com/arc/screens/support-conversation.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.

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
var block = new SupportConversation();
var byName = BlockRegistry.Create("SupportConversation");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentAgentId` | `string` | `"jordan"` | `set` | `configuration` | Signed-in support agent ID (defaults to `"jordan"` — Jordan Reyes). |
| `DefaultConversationId` | `string` | `"c4821"` | `set` | `configuration` | Initial selected conversation ID (defaults to `"c4821"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `Subject` | `string` | `"Appointments show up twice in Google Calendar"` | `set` | `configuration` | Optional initial subject override (defaults to official conversation subject). |
| `TicketId` | `string` | `"#4821"` | `set` | `configuration` | Optional display ticket ID override (defaults to official `#4821`). |
| `Workspace` | `string` | `"Kitewing"` | `set` | `configuration` | Workspace name displayed in the sidebar switcher (defaults to `"Kitewing"`). |
| `OnReady` | `Action<SupportConversation>?` | `null` | `set` | `callback` | Invoked once when mounted for programmatic control or test inspection. |
| `OnResolve` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when a conversation is closed (`true`) or reopened (`false`). |
| `OnSend` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a customer reply is sent. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveConversation` | `SupportTicket?` | `not extracted` | `get` | `read-only` | Read-only active conversation state exposed by the component. |
| `ActiveConversationId` | `string` | `not extracted` | `get` | `read-only` | Read-only active conversation id state exposed by the component. |
| `ActiveCustomer` | `SupportCustomer?` | `not extracted` | `get` | `read-only` | Read-only active customer state exposed by the component. |
| `ActiveNavId` | `string` | `not extracted` | `get` | `read-only` | Read-only active nav id state exposed by the component. |
| `ActivityFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only activity filter state exposed by the component. |
| `AttachedArticleId` | `string?` | `not extracted` | `get` | `read-only` | Read-only attached article id state exposed by the component. |
| `AttachedFiles` | `IReadOnlyList<SupportAttachment>` | `not extracted` | `get` | `read-only` | Read-only attached files state exposed by the component. |
| `ComposerMode` | `string` | `not extracted` | `get` | `read-only` | Read-only composer mode state exposed by the component. |
| `Conversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | `get` | `read-only` | Read-only conversations state exposed by the component. |
| `CustomerTab` | `string` | `not extracted` | `get` | `read-only` | Read-only customer tab state exposed by the component. |
| `Customers` | `IReadOnlyList<SupportCustomer>` | `not extracted` | `get` | `read-only` | Read-only customers state exposed by the component. |
| `DraftText` | `string` | `not extracted` | `get` | `read-only` | Read-only draft text state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | `get` | `read-only` | Read-only has undo toast state exposed by the component. |
| `IsActiveCustomerIssueLinked` | `bool` | `not extracted` | `get` | `read-only` | Read-only is active customer issue linked state exposed by the component. |
| `IsAgentAway` | `bool` | `not extracted` | `get` | `read-only` | Read-only is agent away state exposed by the component. |
| `IsLightboxOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is lightbox open state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is shortcuts open state exposed by the component. |
| `OpenPopover` | `string?` | `not extracted` | `get` | `read-only` | Read-only open popover state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast message state exposed by the component. |
| `VisibleConversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | `get` | `read-only` | Read-only visible conversations state exposed by the component. |
| `WaitingQueue` | `IReadOnlyList<SupportTicket>` | `not extracted` | `get` | `read-only` | Read-only waiting queue state exposed by the component. |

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

### `SupportActivityItem` (record)

Customer product/billing activity entry displayed in the Activity tab.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `When` | `string` | `` | Text data supplied by the consuming application. |
| `Group` | `string` | `` | Text data supplied by the consuming application. |

### `SupportAttachment` (record)

File attachment on a support message or composer draft.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Size` | `string` | `` | Text data supplied by the consuming application. |

### `SupportCalendarApp` (record)

Connected Google Calendar app summary on a customer profile.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Synced` | `string` | `` | Text data supplied by the consuming application. |

### `SupportConversationItem` (record)

Item inside a support conversation timeline (`divider`, `event`, `message`, or `note`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Time` | `string?` | `` | Text data supplied by the consuming application. |
| `From` | `string?` | `` | Text data supplied by the consuming application. |
| `Author` | `string?` | `` | Text data supplied by the consuming application. |
| `Status` | `string?` | `` | Text data supplied by the consuming application. |
| `ImageName` | `string?` | `` | Text data supplied by the consuming application. |
| `ImageSize` | `string?` | `` | Text data supplied by the consuming application. |
| `ArticleId` | `string?` | `` | Text data supplied by the consuming application. |
| `Attachments` | `IReadOnlyList<SupportAttachment>?` | `` | Collection data supplied by the consuming application. |

### `SupportCustomer` (record)

Customer profile and account context shown in the right sidebar of SupportConversation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Company` | `string` | `` | Text data supplied by the consuming application. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |
| `City` | `string` | `` | Text data supplied by the consuming application. |
| `LocalTime` | `string` | `` | Text data supplied by the consuming application. |
| `Online` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Phone` | `string` | `` | Text data supplied by the consuming application. |
| `Plan` | `string` | `` | Text data supplied by the consuming application. |
| `Price` | `string` | `` | Text data supplied by the consuming application. |
| `Seats` | `string` | `` | Text data supplied by the consuming application. |
| `Since` | `string` | `` | Text data supplied by the consuming application. |
| `Browser` | `string` | `` | Text data supplied by the consuming application. |
| `LastPage` | `string` | `` | Text data supplied by the consuming application. |
| `Tags` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Note` | `string` | `` | Text data supplied by the consuming application. |
| `Calendar` | `SupportCalendarApp?` | `` | Structured data supplied by the consuming application. |
| `Stripe` | `SupportStripeApp?` | `` | Structured data supplied by the consuming application. |
| `Issue` | `SupportLinkedIssue?` | `` | Structured data supplied by the consuming application. |
| `Past` | `IReadOnlyList<SupportPastConversation>` | `` | Collection data supplied by the consuming application. |
| `Activity` | `IReadOnlyList<SupportActivityItem>` | `` | Collection data supplied by the consuming application. |

### `SupportLinkedIssue` (record)

Linked engineering issue displayed on a customer profile.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `State` | `string` | `` | Text data supplied by the consuming application. |
| `Owner` | `string` | `` | Text data supplied by the consuming application. |

### `SupportPastConversation` (record)

Previous resolved conversation summary displayed on a customer profile.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Subject` | `string` | `` | Optional initial subject override (defaults to official conversation subject). |
| `Date` | `string` | `` | Text data supplied by the consuming application. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

### `SupportStripeApp` (record)

Connected Stripe customer summary on a customer profile.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `LastPayment` | `string` | `` | Text data supplied by the consuming application. |

### `SupportTicket` (record)

Support conversation ticket displayed in the Kitewing workspace.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Number` | `int` | `` | Numeric value supplied by the consuming application. |
| `CustomerId` | `string` | `` | Text data supplied by the consuming application. |
| `Subject` | `string` | `` | Optional initial subject override (defaults to official conversation subject). |
| `Channel` | `string` | `` | Text data supplied by the consuming application. |
| `Team` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `string` | `` | Text data supplied by the consuming application. |
| `Assignee` | `string?` | `` | Text data supplied by the consuming application. |
| `Priority` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Unread` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Mention` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Waiting` | `string` | `` | Text data supplied by the consuming application. |
| `SnoozedUntil` | `string?` | `` | Text data supplied by the consuming application. |
| `Items` | `IReadOnlyList<SupportConversationItem>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Full-page Support Conversation workspace screen (1:1 port of official `uiarc.dev/components/screens/support-conversation`): Features the Kitewing support workspace sidebar with queue folders (`Your inbox`, `Mentions`, `Unassigned`, `All open`, `Snoozed`, `Closed`), SLA-sorted `Waiting on you` list, team queues (`Scheduling`, `Billing`, `Messaging`), top stepper &amp; assignee/snooze/close actions, a single retained 60fps DrawingSurface rendering the full conversation thread (bubbles, vector calendar screenshot card, amber internal notes with `@mention` highlights, linked help center articles, attachments, and interactive priority flag), Reply vs Internal Note composer with `/` saved-reply macros &amp; article picker, right Customer Profile / Activity panel with Google Calendar resync, linked issue toggle, collapsible history, and editable note, plus an accessible Undo toast.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Full-page Support Conversation workspace screen (1:1 port of official `uiarc.dev/components/screens/support-conversation`): Features the Kitewing support workspace sidebar with queue folders (`Your inbox`, `Mentions`, `Unassigned`, `All open`, `Snoozed`, `Closed`), SLA-sorted `Waiting on you` list, team queues (`Scheduling`, `Billing`, `Messaging`), top stepper &amp; assignee/snooze/close actions, a single retained 60fps DrawingSurface rendering the full conversation thread (bubbles, vector calendar screenshot card, amber internal notes with `@mention` highlights, linked help center articles, attachments, and interactive priority flag), Reply vs Internal Note composer with `/` saved-reply macros &amp; article picker, right Customer Profile / Activity panel with Google Calendar resync, linked issue toggle, collapsible history, and editable note, plus an accessible Undo toast.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Support conversation

A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new SupportConversation();
var byName = BlockRegistry.Create("SupportConversation");
````

## Related

- [Inbox triage](https://awaui.com/arc/screens/inbox-triage.md): An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.
- [Help center](https://awaui.com/arc/screens/help-center.md): A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.
- [Docs site](https://awaui.com/arc/screens/docs-site.md): A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/SupportConversation.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
