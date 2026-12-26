# Inbox triage

> An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Inbox and support`
- Class: `AwA.Arc.Blocks.InboxTriage`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Support`
- Gallery: https://awaui.com/arc/blocks/inbox-triage
- Canonical markdown: https://awaui.com/arc/screens/inbox-triage.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need an inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.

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
var block = new InboxTriage();
var byName = BlockRegistry.Create("InboxTriage");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentAgentId` | `string` | `"hannah"` | `set` | `configuration` | Signed-in agent ID (defaults to `"hannah"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Fieldnote"` | `set` | `configuration` | Workspace display name (defaults to `"Fieldnote"`). |
| `Workspace` | `string` | `"Fieldnote"` | `set` | `configuration` | Alias for Title matching official `workspace` prop. |
| `Agents` | `IReadOnlyList<InboxAgent>` | `4 items` | `set` | `data` | Support agents available for assignment and team load bars. |
| `Customers` | `IReadOnlyList<InboxCustomer>` | `12 items` | `set` | `data` | Customer directory displayed in the right context panel. |
| `DefaultConversations` | `IReadOnlyList<InboxConversation>?` | `null` | `set` | `data` | Optional initial conversations; when null, loads the official 16-thread Fieldnote dataset. |
| `Tags` | `IReadOnlyList<InboxTag>` | `5 items` | `set` | `data` | Tag taxonomy available on conversations. |
| `OnConversationsChange` | `Action<IReadOnlyList<InboxConversation>>?` | `null` | `set` | `callback` | Invoked whenever the conversation collection mutates. |
| `OnReady` | `Action<InboxTriage>?` | `null` | `set` | `callback` | Invoked once on mount for programmatic control or test inspection. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer screen container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveConversationId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active conversation id state exposed by the component. |
| `ActiveFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only active filter state exposed by the component. |
| `ActiveQueue` | `string` | `not extracted` | `get` | `read-only` | Read-only active queue state exposed by the component. |
| `ComposerMode` | `string` | `not extracted` | `get` | `read-only` | Read-only composer mode state exposed by the component. |
| `Conversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | `get` | `read-only` | Read-only conversations state exposed by the component. |
| `HasToast` | `bool` | `not extracted` | `get` | `read-only` | Read-only has toast state exposed by the component. |
| `IsAvailable` | `bool` | `not extracted` | `get` | `read-only` | Read-only is available state exposed by the component. |
| `IsEmailCopied` | `bool` | `not extracted` | `get` | `read-only` | Read-only is email copied state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is shortcuts open state exposed by the component. |
| `IsSignedOut` | `bool` | `not extracted` | `get` | `read-only` | Read-only is signed out state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SelectedConversationIds` | `IReadOnlyCollection<string>` | `not extracted` | `get` | `read-only` | Read-only selected conversation ids state exposed by the component. |
| `SortBy` | `string` | `not extracted` | `get` | `read-only` | Read-only sort by state exposed by the component. |
| `ToastText` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast text state exposed by the component. |
| `VisibleConversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | `get` | `read-only` | Read-only visible conversations state exposed by the component. |
| `WorkspaceId` | `string` | `not extracted` | `get` | `read-only` | Read-only workspace id state exposed by the component. |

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

### `InboxAgent` (record)

Support agent participating in InboxTriage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |
| `Away` | `string?` | `` | Text data supplied by the consuming application. |

### `InboxConversation` (record)

Support conversation thread managed in InboxTriage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `CustomerId` | `string` | `` | Text data supplied by the consuming application. |
| `Subject` | `string` | `` | Text data supplied by the consuming application. |
| `Channel` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `string` | `` | Text data supplied by the consuming application. |
| `Priority` | `string` | `` | Text data supplied by the consuming application. |
| `Tags` | `IReadOnlyList<string>` | `` | Tag taxonomy available on conversations. |
| `AssigneeId` | `string?` | `` | Text data supplied by the consuming application. |
| `Unread` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Age` | `int` | `` | Numeric value supplied by the consuming application. |
| `Time` | `string` | `` | Text data supplied by the consuming application. |
| `Messages` | `IReadOnlyList<InboxThreadMessage>` | `` | Collection data supplied by the consuming application. |
| `SlaMinutes` | `int?` | `` | Structured data supplied by the consuming application. |
| `SnoozedUntil` | `string?` | `` | Text data supplied by the consuming application. |
| `ResolvedAt` | `string?` | `` | Text data supplied by the consuming application. |
| `Issue` | `InboxLinkedIssue?` | `` | Structured data supplied by the consuming application. |
| `Refunded` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `InboxCustomer` (record)

Customer account record displayed in the InboxTriage context sidebar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Company` | `string` | `` | Text data supplied by the consuming application. |
| `Plan` | `string` | `` | Text data supplied by the consuming application. |
| `Seats` | `int` | `` | Numeric value supplied by the consuming application. |
| `Mrr` | `int` | `` | Numeric value supplied by the consuming application. |
| `Since` | `string` | `` | Text data supplied by the consuming application. |
| `Location` | `string` | `` | Text data supplied by the consuming application. |
| `LocalTime` | `string` | `` | Text data supplied by the consuming application. |
| `LastInvoice` | `string` | `` | Text data supplied by the consuming application. |
| `NextInvoice` | `string` | `` | Text data supplied by the consuming application. |
| `DuplicateCharge` | `int?` | `` | Structured data supplied by the consuming application. |
| `History` | `IReadOnlyList<InboxCustomerHistory>?` | `` | Collection data supplied by the consuming application. |

### `InboxCustomerHistory` (record)

Static historical ticket entry shown on a customer profile in InboxTriage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Subject` | `string` | `` | Text data supplied by the consuming application. |
| `Date` | `string` | `` | Text data supplied by the consuming application. |

### `InboxLinkedIssue` (record)

External engineering issue linked to a conversation in InboxTriage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Repo` | `string` | `` | Text data supplied by the consuming application. |
| `Number` | `int` | `` | Numeric value supplied by the consuming application. |
| `Title` | `string` | `` | Workspace display name (defaults to `"Fieldnote"`). |
| `State` | `string` | `` | Text data supplied by the consuming application. |

### `InboxTag` (record)

Conversation tag taxonomy entry for InboxTriage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |

### `InboxThreadMessage` (record)

Individual customer message, agent reply, internal note, or system event in an InboxConversation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Body` | `string` | `` | Text data supplied by the consuming application. |
| `Time` | `string` | `` | Text data supplied by the consuming application. |
| `AuthorId` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Full-page support inbox triage screen (1:1 port of official `uiarc.dev/components/screens/inbox-triage`): Features a responsive workspace &amp; queue sidebar with live team load bars and availability switch, a single retained 60fps DrawingSurface rendering the scrollable triage thread list with cached TextLayouts, priority/channel/SLA badges, bulk selection checkboxes, hover/active states, and keyboard navigation (`J`/`K`/Arrows/`E`/`H`/`A`/`X`/`R`/`N`/`?`), undoable triage toast, full thread timeline with inline reply &amp; internal note composer and saved replies, and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.

## Accessibility and interaction

- Full-page support inbox triage screen (1:1 port of official `uiarc.dev/components/screens/inbox-triage`): Features a responsive workspace &amp; queue sidebar with live team load bars and availability switch, a single retained 60fps DrawingSurface rendering the scrollable triage thread list with cached TextLayouts, priority/channel/SLA badges, bulk selection checkboxes, hover/active states, and keyboard navigation (`J`/`K`/Arrows/`E`/`H`/`A`/`X`/`R`/`N`/`?`), undoable triage toast, full thread timeline with inline reply &amp; internal note composer and saved replies, and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-page support inbox triage screen (1:1 port of official `uiarc.dev/components/screens/inbox-triage`): Features a responsive workspace &amp; queue sidebar with live team load bars and availability switch, a single retained 60fps DrawingSurface rendering the scrollable triage thread list with cached TextLayouts, priority/channel/SLA badges, bulk selection checkboxes, hover/active states, and keyboard navigation (`J`/`K`/Arrows/`E`/`H`/`A`/`X`/`R`/`N`/`?`), undoable triage toast, full thread timeline with inline reply &amp; internal note composer and saved replies, and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.

## Performance

- Full-page support inbox triage screen (1:1 port of official `uiarc.dev/components/screens/inbox-triage`): Features a responsive workspace &amp; queue sidebar with live team load bars and availability switch, a single retained 60fps DrawingSurface rendering the scrollable triage thread list with cached TextLayouts, priority/channel/SLA badges, bulk selection checkboxes, hover/active states, and keyboard navigation (`J`/`K`/Arrows/`E`/`H`/`A`/`X`/`R`/`N`/`?`), undoable triage toast, full thread timeline with inline reply &amp; internal note composer and saved replies, and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Inbox triage

An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new InboxTriage();
var byName = BlockRegistry.Create("InboxTriage");
````

## Related

- [Support conversation](https://awaui.com/arc/screens/support-conversation.md): A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.
- [Help center](https://awaui.com/arc/screens/help-center.md): A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.
- [Docs site](https://awaui.com/arc/screens/docs-site.md): A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/InboxTriage.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
