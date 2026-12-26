# CRM contacts

> A full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `People and customers`
- Class: `AwA.Arc.Blocks.CrmContacts`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Commerce`
- Gallery: https://awaui.com/arc/blocks/crm-contacts
- Canonical markdown: https://awaui.com/arc/screens/crm-contacts.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages.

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
var block = new CrmContacts();
var byName = BlockRegistry.Create("CrmContacts");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Currency` | `string` | `"USD"` | `set` | `configuration` | ISO currency code for deal amounts and totals (default `"USD"`). |
| `CurrentUser` | `string` | `"Ryan Sullivan"` | `set` | `configuration` | Signed-in user (author of calls/notes, owner for My contacts, sidebar footer). |
| `CurrentUserEmail` | `string` | `"ryan@vela.so"` | `set` | `configuration` | Email address shown on the second line of the sidebar account footer. |
| `DefaultPage` | `string` | `"people"` | `set` | `configuration` | Initial page (`"people"`, `"companies"`, `"deals"`, or `"tasks"`). |
| `DefaultSelectedId` | `string?` | `null` | `set` | `configuration` | Initial selected contact ID when uncontrolled (defaults to the first contact). |
| `DefaultView` | `string` | `"all"` | `set` | `configuration` | Initial saved view (`"all"`, `"mine"`, `"starred"`, or `"cold"`). |
| `Locale` | `string` | `"en-US"` | `set` | `configuration` | Locale used for number formatting (default `"en-US"`). |
| `MonthlyTarget` | `decimal` | `250000` | `set` | `configuration` | Monthly closed-won target displayed on the Deals page. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional local motion level override (defaults to ArcThemeManager). |
| `SelectedId` | `string?` | `null` | `set` | `configuration` | Controlled ID of the selected contact displayed in the record panel. |
| `Title` | `string` | `"People"` | `set` | `configuration` | Title of the People page and its primary sidebar navigation item. |
| `Today` | `string` | `"2026-11-12"` | `set` | `configuration` | ISO day (`yyyy-MM-dd`) from which relative dates, Going cold, and overdue tasks are computed. |
| `Workspace` | `string` | `"Vela"` | `set` | `configuration` | Workspace name displayed in the sidebar and breadcrumbs. |
| `Contacts` | `IReadOnlyList<CrmContact>?` | `null` | `set` | `data` | Controlled contacts list. Pair with OnContactsChange. |
| `DefaultContacts` | `IReadOnlyList<CrmContact>?` | `null` | `set` | `data` | Initial contacts when uncontrolled (defaults to Vela sample contacts). |
| `DefaultTasks` | `IReadOnlyList<CrmTask>?` | `null` | `set` | `data` | Initial follow-up tasks shown on the Tasks page and sidebar Follow ups widget. |
| `Owners` | `IReadOnlyList<CrmOwner>?` | `null` | `set` | `data` | Available account owners for filters, menus, and avatars. |
| `Stages` | `IReadOnlyList<string>` | `4 items` | `set` | `data` | Deal pipeline stages in order. The last stage counts as closed won. |
| `OnContactsChange` | `Action<IReadOnlyList<CrmContact>>?` | `null` | `set` | `callback` | Called with the full updated list after any contact mutation. |
| `OnReady` | `Action<CrmContacts>?` | `null` | `set` | `callback` | Invoked once on mount for programmatic inspection or integration. |
| `OnSelectedChange` | `Action<string>?` | `null` | `set` | `callback` | Called when the selected person changes. |
| `OnTasksChange` | `Action<IReadOnlyList<CrmTask>>?` | `null` | `set` | `callback` | Called whenever a follow-up task is added or toggled done/undone. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `string` | `not extracted` | `get` | `read-only` | Read-only active page state exposed by the component. |
| `ActiveRecordTab` | `string` | `not extracted` | `get` | `read-only` | Read-only active record tab state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | `get` | `read-only` | Read-only active view state exposed by the component. |
| `CheckedIds` | `IReadOnlyCollection<string>` | `not extracted` | `get` | `read-only` | Read-only checked ids state exposed by the component. |
| `CurrentContacts` | `IReadOnlyList<CrmContact>` | `not extracted` | `get` | `read-only` | Read-only current contacts state exposed by the component. |
| `CurrentSelectedId` | `string?` | `not extracted` | `get` | `read-only` | Read-only current selected id state exposed by the component. |
| `CurrentTasks` | `IReadOnlyList<CrmTask>` | `not extracted` | `get` | `read-only` | Read-only current tasks state exposed by the component. |
| `LastCopiedCsv` | `string?` | `not extracted` | `get` | `read-only` | Read-only last copied csv state exposed by the component. |
| `LastCopiedEmail` | `string?` | `not extracted` | `get` | `read-only` | Read-only last copied email state exposed by the component. |
| `NarrowSidebarOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only narrow sidebar open state exposed by the component. |
| `NewPersonModalOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only new person modal open state exposed by the component. |
| `OwnerFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only owner filter state exposed by the component. |
| `RecordPanelWidth` | `int` | `not extracted` | `get` | `read-only` | Read-only record panel width state exposed by the component. |
| `RecordSheetOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only record sheet open state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `SortDir` | `int` | `not extracted` | `get` | `read-only` | Read-only sort dir state exposed by the component. |
| `SortKey` | `string` | `not extracted` | `get` | `read-only` | Read-only sort key state exposed by the component. |
| `StatusFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only status filter state exposed by the component. |
| `ToastText` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast text state exposed by the component. |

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

### `CrmActivity` (record)

Timeline interaction or note recorded on a CrmContact (ordered newest first).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `At` | `string` | `` | Text data supplied by the consuming application. |
| `Body` | `string?` | `` | Text data supplied by the consuming application. |
| `Author` | `string?` | `` | Text data supplied by the consuming application. |
| `Date` | `string?` | `` | Text data supplied by the consuming application. |
| `Via` | `string?` | `` | Text data supplied by the consuming application. |

### `CrmContact` (record)

Individual person record managed inside CrmContacts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |
| `Company` | `string` | `` | Text data supplied by the consuming application. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Phone` | `string` | `` | Text data supplied by the consuming application. |
| `Location` | `string` | `` | Text data supplied by the consuming application. |
| `Owner` | `string` | `` | Text data supplied by the consuming application. |
| `Tag` | `string` | `` | Text data supplied by the consuming application. |
| `LastContact` | `string` | `` | Text data supplied by the consuming application. |
| `Deals` | `IReadOnlyList<CrmDeal>` | `` | Collection data supplied by the consuming application. |
| `Activity` | `IReadOnlyList<CrmActivity>` | `` | Collection data supplied by the consuming application. |
| `Avatar` | `string?` | `` | Text data supplied by the consuming application. |
| `LastContactAt` | `string?` | `` | Text data supplied by the consuming application. |
| `Starred` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Brand` | `string?` | `` | Text data supplied by the consuming application. |
| `Domain` | `string?` | `` | Text data supplied by the consuming application. |
| `Source` | `string?` | `` | Text data supplied by the consuming application. |

### `CrmDeal` (record)

Pipeline deal attached to a CrmContact where Stage indexes Stages.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Amount` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `Stage` | `int` | `` | Numeric value supplied by the consuming application. |
| `CloseDate` | `string?` | `` | Text data supplied by the consuming application. |

### `CrmOwner` (record)

Account owner participating in CrmContacts filters, menus, and avatars.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Avatar` | `string?` | `` | Text data supplied by the consuming application. |

### `CrmTask` (record)

Follow-up task linked to a CrmContact shown in the Tasks page and sidebar Follow ups widget.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `ContactId` | `string` | `` | Text data supplied by the consuming application. |
| `Due` | `string` | `` | Text data supplied by the consuming application. |
| `Done` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Full-page Vela CRM Contacts screen (1:1 port of official `uiarc.dev/components/screens/crm-contacts`): Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline, Status &amp; Owner filters, column visibility menu, sortable &amp; resizable columns, row checkboxes with same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo), right-side edge-resizable person record panel (docked at &gt;= 1080px, slide-over sheet below 1080px) with quick actions, editable Status &amp; Owner, day-grouped timeline, interactive deal stage tracks, and note composer; plus live Companies, Deals (with monthly target progress &amp; rolling counters), and Tasks pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes, and reduced/off motion support.

## Accessibility and interaction

- Full-page Vela CRM Contacts screen (1:1 port of official `uiarc.dev/components/screens/crm-contacts`): Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline, Status &amp; Owner filters, column visibility menu, sortable &amp; resizable columns, row checkboxes with same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo), right-side edge-resizable person record panel (docked at &gt;= 1080px, slide-over sheet below 1080px) with quick actions, editable Status &amp; Owner, day-grouped timeline, interactive deal stage tracks, and note composer; plus live Companies, Deals (with monthly target progress &amp; rolling counters), and Tasks pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes, and reduced/off motion support.

## Motion

- Full-page Vela CRM Contacts screen (1:1 port of official `uiarc.dev/components/screens/crm-contacts`): Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline, Status &amp; Owner filters, column visibility menu, sortable &amp; resizable columns, row checkboxes with same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo), right-side edge-resizable person record panel (docked at &gt;= 1080px, slide-over sheet below 1080px) with quick actions, editable Status &amp; Owner, day-grouped timeline, interactive deal stage tracks, and note composer; plus live Companies, Deals (with monthly target progress &amp; rolling counters), and Tasks pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes, and reduced/off motion support.

## Responsive and platform behavior

- Full-page Vela CRM Contacts screen (1:1 port of official `uiarc.dev/components/screens/crm-contacts`): Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline, Status &amp; Owner filters, column visibility menu, sortable &amp; resizable columns, row checkboxes with same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo), right-side edge-resizable person record panel (docked at &gt;= 1080px, slide-over sheet below 1080px) with quick actions, editable Status &amp; Owner, day-grouped timeline, interactive deal stage tracks, and note composer; plus live Companies, Deals (with monthly target progress &amp; rolling counters), and Tasks pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes, and reduced/off motion support.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### CRM contacts

A full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new CrmContacts();
var byName = BlockRegistry.Create("CrmContacts");
````

## Related

- [Team directory](https://awaui.com/arc/screens/team-directory.md): A company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/CrmContacts.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
