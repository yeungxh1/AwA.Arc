# Team directory

> A company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `People and customers`
- Class: `AwA.Arc.Blocks.TeamDirectory`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Commerce`
- Gallery: https://awaui.com/arc/blocks/team-directory
- Canonical markdown: https://awaui.com/arc/screens/team-directory.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new TeamDirectory();
var byName = BlockRegistry.Create("TeamDirectory");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultPage` | `string` | `"people"` | `set` | `configuration` | Initial active page (`"people"`, `"org"`, or `"timeoff"`). |
| `DefaultProfileOpen` | `bool` | `false` | `set` | `configuration` | Whether the right member profile drawer starts open (defaults to `false`). |
| `DefaultSelectedId` | `string` | `"marcus-johnson"` | `set` | `configuration` | Initial selected person ID (defaults to `"marcus-johnson"`). |
| `DefaultView` | `string` | `"grid"` | `set` | `configuration` | Initial people layout (`"grid"` or `"list"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Team directory"` | `set` | `configuration` | Accessible title preserved for backwards compatibility. |
| `ViewerId` | `string` | `"diane-foster"` | `set` | `configuration` | Current signed-in viewer ID (defaults to `"diane-foster"`). |
| `WorkspaceName` | `string` | `"Saltmarsh"` | `set` | `configuration` | Workspace name displayed in sidebar and header breadcrumb (defaults to `"Saltmarsh"`). |
| `OnInvite` | `Action<string, string>?` | `null` | `set` | `callback` | Invoked when a new workspace invite is sent (`(email, team)`). |
| `OnManagerChange` | `Action<string, string>?` | `null` | `set` | `callback` | Invoked when a person's manager changes (`(personId, newManagerId)`). |
| `OnPersonSelect` | `Action<string, string, string>?` | `null` | `set` | `callback` | Invoked when a person is selected (`(id, name, team)`). |
| `OnReady` | `Action<TeamDirectory>?` | `null` | `set` | `callback` | Invoked once when mounted for programmatic control or test inspection. |
| `OnTimeOffDecision` | `Action<string, string>?` | `null` | `set` | `callback` | Invoked when a time-off request is approved or declined (`(requestId, decision)`). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `string` | `not extracted` | `get` | `read-only` | Read-only active page state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `Favorites` | `IReadOnlyCollection<string>` | `not extracted` | `get` | `read-only` | Read-only favorites state exposed by the component. |
| `HasNoticeUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only has notice undo state exposed by the component. |
| `InviteOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only invite open state exposed by the component. |
| `NoticeText` | `string?` | `not extracted` | `get` | `read-only` | Read-only notice text state exposed by the component. |
| `OfficeFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only office filter state exposed by the component. |
| `PendingInvites` | `IReadOnlyList<TeamDirectoryInvite>` | `not extracted` | `get` | `read-only` | Read-only pending invites state exposed by the component. |
| `People` | `IReadOnlyList<TeamDirectoryPerson>` | `not extracted` | `get` | `read-only` | Read-only people state exposed by the component. |
| `ProfileOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only profile open state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SelectedPersonId` | `string` | `not extracted` | `get` | `read-only` | Read-only selected person id state exposed by the component. |
| `SortDir` | `int` | `not extracted` | `get` | `read-only` | Read-only sort dir state exposed by the component. |
| `SortKey` | `string` | `not extracted` | `get` | `read-only` | Read-only sort key state exposed by the component. |
| `StatusFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only status filter state exposed by the component. |
| `TeamFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only team filter state exposed by the component. |
| `TimeOffRequests` | `IReadOnlyList<TeamDirectoryTimeOff>` | `not extracted` | `get` | `read-only` | Read-only time off requests state exposed by the component. |
| `ViewerAway` | `bool` | `not extracted` | `get` | `read-only` | Read-only viewer away state exposed by the component. |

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

### `TeamDirectoryInvite` (record)

Pending workspace invite displayed beneath the People view in TeamDirectory.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Team` | `string` | `` | Text data supplied by the consuming application. |

### `TeamDirectoryPerson` (record)

Full team member profile in TeamDirectory matching official Saltmarsh dataset.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |
| `Team` | `string` | `` | Text data supplied by the consuming application. |
| `Office` | `string` | `` | Text data supplied by the consuming application. |
| `City` | `string?` | `` | Text data supplied by the consuming application. |
| `UtcOffset` | `int` | `` | Numeric value supplied by the consuming application. |
| `HoursStart` | `int` | `` | Numeric value supplied by the consuming application. |
| `HoursEnd` | `int` | `` | Numeric value supplied by the consuming application. |
| `ManagerId` | `string?` | `` | Text data supplied by the consuming application. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Phone` | `string?` | `` | Text data supplied by the consuming application. |
| `Pronouns` | `string?` | `` | Text data supplied by the consuming application. |
| `Started` | `string` | `` | Text data supplied by the consuming application. |
| `About` | `string?` | `` | Text data supplied by the consuming application. |
| `Skills` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `GitHub` | `string?` | `` | Text data supplied by the consuming application. |
| `LinkedIn` | `string?` | `` | Text data supplied by the consuming application. |
| `StatusKind` | `string?` | `` | Text data supplied by the consuming application. |
| `StatusDetail` | `string?` | `` | Text data supplied by the consuming application. |

### `TeamDirectoryTimeOff` (record)

Time-off entry displayed in the Time off page and member profile of TeamDirectory.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `PersonId` | `string` | `` | Text data supplied by the consuming application. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `From` | `string` | `` | Text data supplied by the consuming application. |
| `To` | `string` | `` | Text data supplied by the consuming application. |
| `Days` | `int` | `` | Numeric value supplied by the consuming application. |
| `Status` | `string` | `` | Text data supplied by the consuming application. |
| `Note` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Full-page Team Directory workspace screen (1:1 port of official `uiarc.dev/components/screens/team-directory`): Features the Saltmarsh workspace sidebar with office local-time clocks, favorites, and viewer away-mode toggle; top header with live search (`/` shortcut), Team &amp; Status filters, Grid/List segmented switch, Undo notices, and Invite popover; a single retained 60fps DrawingSurface rendering grouped People cards, sortable People table, interactive orthogonal Org Chart tree with pointer drag-and-drop re-parenting, and 4-week Time Off approval queue &amp; calendar timeline; plus an isolated slide-over Member Profile panel with working-hours overlap chart, direct Slack message composer, manager reassignment picker, direct reports navigation, and email copy button.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-page Team Directory workspace screen (1:1 port of official `uiarc.dev/components/screens/team-directory`): Features the Saltmarsh workspace sidebar with office local-time clocks, favorites, and viewer away-mode toggle; top header with live search (`/` shortcut), Team &amp; Status filters, Grid/List segmented switch, Undo notices, and Invite popover; a single retained 60fps DrawingSurface rendering grouped People cards, sortable People table, interactive orthogonal Org Chart tree with pointer drag-and-drop re-parenting, and 4-week Time Off approval queue &amp; calendar timeline; plus an isolated slide-over Member Profile panel with working-hours overlap chart, direct Slack message composer, manager reassignment picker, direct reports navigation, and email copy button.

## Performance

- Full-page Team Directory workspace screen (1:1 port of official `uiarc.dev/components/screens/team-directory`): Features the Saltmarsh workspace sidebar with office local-time clocks, favorites, and viewer away-mode toggle; top header with live search (`/` shortcut), Team &amp; Status filters, Grid/List segmented switch, Undo notices, and Invite popover; a single retained 60fps DrawingSurface rendering grouped People cards, sortable People table, interactive orthogonal Org Chart tree with pointer drag-and-drop re-parenting, and 4-week Time Off approval queue &amp; calendar timeline; plus an isolated slide-over Member Profile panel with working-hours overlap chart, direct Slack message composer, manager reassignment picker, direct reports navigation, and email copy button.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Team directory

A company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new TeamDirectory();
var byName = BlockRegistry.Create("TeamDirectory");
````

## Related

- [CRM contacts](https://awaui.com/arc/screens/crm-contacts.md): A full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/TeamDirectory.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
