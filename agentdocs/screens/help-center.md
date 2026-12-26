# Help center

> A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Inbox and support`
- Class: `AwA.Arc.Blocks.HelpCenter`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Support`
- Gallery: https://awaui.com/arc/blocks/help-center
- Canonical markdown: https://awaui.com/arc/screens/help-center.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.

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
var block = new HelpCenter();
var byName = BlockRegistry.Create("HelpCenter");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Brand` | `string` | `"Fernway"` | `set` | `configuration` | Text value controlling the component's brand content. |
| `DefaultArticleId` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's default article id content. |
| `DefaultPage` | `string` | `"articles"` | `set` | `configuration` | Text value controlling the component's default page content. |
| `Heading` | `string` | `"How can we help?"` | `set` | `configuration` | Primary heading displayed by the component. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `SiteUrl` | `string` | `"https://help.fernway.app/articles"` | `set` | `configuration` | Text value controlling the component's site url content. |
| `Title` | `string` | `"Help center"` | `set` | `configuration` | Primary title displayed by the component. |
| `OnArticleChange` | `Action<HelpCenterArticle>?` | `null` | `set` | `callback` | Invoked after article changes; inspect the delegate signature for the updated value or event payload. |
| `OnArticleOpen` | `Action<HelpCenterArticle>?` | `null` | `set` | `callback` | Invoked when the article open event occurs; inspect the delegate signature for its event payload. |
| `OnContact` | `Action?` | `null` | `set` | `callback` | Invoked when the contact event occurs; inspect the delegate signature for its event payload. |
| `OnFeedback` | `Action<string, bool, string>?` | `null` | `set` | `callback` | Invoked when the feedback event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<HelpCenter>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnReorder` | `Action<string, IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked when the reorder event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCollectionId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active collection id state exposed by the component. |
| `ActivePage` | `string` | `not extracted` | `get` | `read-only` | Read-only active page state exposed by the component. |
| `ActiveSectionId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active section id state exposed by the component. |
| `Articles` | `IReadOnlyList<HelpCenterArticle>` | `not extracted` | `get` | `read-only` | Read-only articles state exposed by the component. |
| `Categories` | `IReadOnlyList<HelpCenterCategory>` | `not extracted` | `get` | `read-only` | Read-only categories state exposed by the component. |
| `DraftCount` | `int` | `not extracted` | `get` | `read-only` | Read-only draft count state exposed by the component. |
| `FeedbackFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only feedback filter state exposed by the component. |
| `FeedbackItems` | `IReadOnlyList<HelpCenterFeedbackItem>` | `not extracted` | `get` | `read-only` | Read-only feedback items state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | `get` | `read-only` | Read-only has undo toast state exposed by the component. |
| `InReviewCount` | `int` | `not extracted` | `get` | `read-only` | Read-only in review count state exposed by the component. |
| `InsightsRange` | `string` | `not extracted` | `get` | `read-only` | Read-only insights range state exposed by the component. |
| `IsInsightsPanelOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is insights panel open state exposed by the component. |
| `IsLinkCopied` | `bool` | `not extracted` | `get` | `read-only` | Read-only is link copied state exposed by the component. |
| `IsNarrowInsightsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow insights open state exposed by the component. |
| `IsNarrowListOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow list open state exposed by the component. |
| `IsSupportRequestSent` | `bool` | `not extracted` | `get` | `read-only` | Read-only is support request sent state exposed by the component. |
| `MissedSearches` | `IReadOnlyList<HelpCenterMissedSearch>` | `not extracted` | `get` | `read-only` | Read-only missed searches state exposed by the component. |
| `OnlyMine` | `bool` | `not extracted` | `get` | `read-only` | Read-only only mine state exposed by the component. |
| `OnlyUnreviewed` | `bool` | `not extracted` | `get` | `read-only` | Read-only only unreviewed state exposed by the component. |
| `OpenFeedbackCount` | `int` | `not extracted` | `get` | `read-only` | Read-only open feedback count state exposed by the component. |
| `PublishedCount` | `int` | `not extracted` | `get` | `read-only` | Read-only published count state exposed by the component. |
| `ReviewedThisQuarterCount` | `int` | `not extracted` | `get` | `read-only` | Read-only reviewed this quarter count state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `Searches` | `IReadOnlyList<HelpCenterSearchQuery>` | `not extracted` | `get` | `read-only` | Read-only searches state exposed by the component. |
| `SelectedArticle` | `HelpCenterArticle` | `not extracted` | `get` | `read-only` | Read-only selected article state exposed by the component. |
| `SelectedArticleId` | `string` | `not extracted` | `get` | `read-only` | Read-only selected article id state exposed by the component. |
| `SiteSearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only site search query state exposed by the component. |
| `SiteViewKind` | `string` | `not extracted` | `get` | `read-only` | Read-only site view kind state exposed by the component. |
| `SiteViewTargetId` | `string?` | `not extracted` | `get` | `read-only` | Read-only site view target id state exposed by the component. |
| `SortBy` | `string` | `not extracted` | `get` | `read-only` | Read-only sort by state exposed by the component. |
| `StatusFilter` | `string` | `not extracted` | `get` | `read-only` | Read-only status filter state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only toast message state exposed by the component. |
| `UnreviewedLiveCount` | `int` | `not extracted` | `get` | `read-only` | Read-only unreviewed live count state exposed by the component. |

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

### `HelpCenterArticle` (record)

Full knowledge base article matching official `uiarc.dev/components/screens/help-center`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `CategoryId` | `string` | `` | Text data supplied by the consuming application. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |
| `Updated` | `string` | `` | Text data supplied by the consuming application. |
| `Minutes` | `int` | `` | Numeric value supplied by the consuming application. |
| `Status` | `HelpCenterArticleStatus` | `` | Structured data supplied by the consuming application. |
| `Views` | `int` | `` | Numeric value supplied by the consuming application. |
| `Votes` | `HelpCenterVotes` | `` | Structured data supplied by the consuming application. |
| `Author` | `HelpCenterAuthor` | `` | Structured data supplied by the consuming application. |
| `Sections` | `IReadOnlyList<HelpCenterArticleSection>` | `` | Collection data supplied by the consuming application. |
| `Popular` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Reviewed` | `string?` | `` | Text data supplied by the consuming application. |
| `Brand` | `string?` | `` | Text data supplied by the consuming application. |
| `Visibility` | `HelpCenterVisibility` | `` | Structured data supplied by the consuming application. |
| `Editable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Body` | `string?` | `` | Text data supplied by the consuming application. |

### `HelpCenterArticleSection` (record)

Structured section with paragraphs and optional numbered steps inside a HelpCenterArticle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Heading` | `string` | `` | Text data supplied by the consuming application. |
| `Paragraphs` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Steps` | `IReadOnlyList<string>?` | `` | Collection data supplied by the consuming application. |

### `HelpCenterArticleStatus` (enum)

Publication status of a HelpCenterArticle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Published` | `` | `0` |  |
| `Draft` | `` | `1` |  |
| `Review` | `` | `2` |  |

### `HelpCenterAuthor` (record)

Author / team member metadata in HelpCenter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Initials` | `string` | `` | Text data supplied by the consuming application. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |
| `Email` | `string?` | `` | Text data supplied by the consuming application. |

### `HelpCenterCategory` (record)

Help Center collection / category with icon and tone token.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Icon` | `string` | `` | Text data supplied by the consuming application. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |

### `HelpCenterFeedbackItem` (record)

Reader feedback comment item in the Feedback inbox and Article insights panel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ArticleId` | `string` | `` | Text data supplied by the consuming application. |
| `Helpful` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Comment` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Company` | `string` | `` | Text data supplied by the consuming application. |
| `Initials` | `string` | `` | Text data supplied by the consuming application. |
| `Tone` | `string` | `` | Text data supplied by the consuming application. |
| `Date` | `string` | `` | Text data supplied by the consuming application. |
| `Resolved` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `HelpCenterMissedSearch` (record)

Zero-result search query in Search insights.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Query` | `string` | `` | Text data supplied by the consuming application. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |
| `Last` | `string` | `` | Text data supplied by the consuming application. |

### `HelpCenterSearchQuery` (record)

Top search query metrics in Search insights.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Query` | `string` | `` | Text data supplied by the consuming application. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |
| `ClickRate` | `double` | `` | Numeric value supplied by the consuming application. |
| `ArticleId` | `string?` | `` | Text data supplied by the consuming application. |

### `HelpCenterVisibility` (enum)

Reader visibility scope of a HelpCenterArticle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Public` | `` | `0` |  |
| `Customers` | `` | `1` |  |

### `HelpCenterVotes` (record)

Helpfulness vote counts for a HelpCenterArticle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Up` | `int` | `` | Numeric value supplied by the consuming application. |
| `Down` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Full-page Knowledge Base &amp; Help Center screen (1:1 port of official `uiarc.dev/components/screens/help-center`): Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview, Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured sections and numbered steps, Quarterly review tracker, a single retained 60fps DrawingSurface rendering interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions, inline article authoring &amp; publish/unpublish with Undo toast, collection/visibility/review metadata editing, keyboard shortcuts (`/`, `N`, `ArrowUp/Down`, `Alt+ArrowUp/Down` reorder, `Escape`), and isolated leaf components achieving zero root Build rebuilds across all interactions.

## Accessibility and interaction

- Full-page Knowledge Base &amp; Help Center screen (1:1 port of official `uiarc.dev/components/screens/help-center`): Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview, Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured sections and numbered steps, Quarterly review tracker, a single retained 60fps DrawingSurface rendering interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions, inline article authoring &amp; publish/unpublish with Undo toast, collection/visibility/review metadata editing, keyboard shortcuts (`/`, `N`, `ArrowUp/Down`, `Alt+ArrowUp/Down` reorder, `Escape`), and isolated leaf components achieving zero root Build rebuilds across all interactions.

## Motion

- Full-page Knowledge Base &amp; Help Center screen (1:1 port of official `uiarc.dev/components/screens/help-center`): Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview, Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured sections and numbered steps, Quarterly review tracker, a single retained 60fps DrawingSurface rendering interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions, inline article authoring &amp; publish/unpublish with Undo toast, collection/visibility/review metadata editing, keyboard shortcuts (`/`, `N`, `ArrowUp/Down`, `Alt+ArrowUp/Down` reorder, `Escape`), and isolated leaf components achieving zero root Build rebuilds across all interactions.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Full-page Knowledge Base &amp; Help Center screen (1:1 port of official `uiarc.dev/components/screens/help-center`): Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview, Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured sections and numbered steps, Quarterly review tracker, a single retained 60fps DrawingSurface rendering interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions, inline article authoring &amp; publish/unpublish with Undo toast, collection/visibility/review metadata editing, keyboard shortcuts (`/`, `N`, `ArrowUp/Down`, `Alt+ArrowUp/Down` reorder, `Escape`), and isolated leaf components achieving zero root Build rebuilds across all interactions.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Help center

A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new HelpCenter();
var byName = BlockRegistry.Create("HelpCenter");
````

## Related

- [Inbox triage](https://awaui.com/arc/screens/inbox-triage.md): An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.
- [Support conversation](https://awaui.com/arc/screens/support-conversation.md): A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.
- [Docs site](https://awaui.com/arc/screens/docs-site.md): A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/HelpCenter.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
