# Docs site

> A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Inbox and support`
- Class: `AwA.Arc.Blocks.DocsSite`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Support`
- Gallery: https://awaui.com/arc/blocks/docs-site
- Canonical markdown: https://awaui.com/arc/screens/docs-site.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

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
var block = new DocsSite();
var byName = BlockRegistry.Create("DocsSite");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultLanguage` | `string` | `"curl"` | `set` | `configuration` | Text value controlling the component's default language content. |
| `DefaultPage` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's default page content. |
| `DefaultVersion` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's default version content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Product` | `DocsProduct?` | `null` | `set` | `configuration` | Controls the product setting. |
| `Sections` | `IReadOnlyList<DocsSection>?` | `null` | `set` | `data` | Collection or structured sections data consumed by the component. |
| `Versions` | `IReadOnlyList<DocsVersion>?` | `null` | `set` | `data` | Collection or structured versions data consumed by the component. |
| `OnCopy` | `Action<string, string>?` | `null` | `set` | `callback` | Invoked when the copy event occurs; inspect the delegate signature for its event payload. |
| `OnFeedback` | `Action<DocsFeedback>?` | `null` | `set` | `callback` | Invoked when the feedback event occurs; inspect the delegate signature for its event payload. |
| `OnLanguageChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked after language changes; inspect the delegate signature for the updated value or event payload. |
| `OnPageChange` | `Action<string, DocsPage>?` | `null` | `set` | `callback` | Invoked after page changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<DocsSite>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSearch` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the search event occurs; inspect the delegate signature for its event payload. |
| `OnVersionChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked after version changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveArea` | `string` | `not extracted` | `get` | `read-only` | Read-only active area state exposed by the component. |
| `ActiveLanguage` | `string` | `not extracted` | `get` | `read-only` | Read-only active language state exposed by the component. |
| `ActiveOutlineHeadingId` | `string?` | `not extracted` | `get` | `read-only` | Read-only active outline heading id state exposed by the component. |
| `ActivePage` | `DocsPage?` | `not extracted` | `get` | `read-only` | Read-only active page state exposed by the component. |
| `ActivePageId` | `string` | `not extracted` | `get` | `read-only` | Read-only active page id state exposed by the component. |
| `ActiveVersionId` | `string` | `not extracted` | `get` | `read-only` | Read-only active version id state exposed by the component. |
| `ActiveVersionIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active version index state exposed by the component. |
| `EffectiveProduct` | `DocsProduct` | `not extracted` | `get` | `read-only` | Read-only effective product state exposed by the component. |
| `EffectiveSourceSections` | `IReadOnlyList<DocsSection>` | `not extracted` | `get` | `read-only` | Read-only effective source sections state exposed by the component. |
| `EffectiveVersions` | `IReadOnlyList<DocsVersion>` | `not extracted` | `get` | `read-only` | Read-only effective versions state exposed by the component. |
| `HasApiReferenceArea` | `bool` | `not extracted` | `get` | `read-only` | Read-only has api reference area state exposed by the component. |
| `HasDocsArea` | `bool` | `not extracted` | `get` | `read-only` | Read-only has docs area state exposed by the component. |
| `IsLatestVersion` | `bool` | `not extracted` | `get` | `read-only` | Read-only is latest version state exposed by the component. |
| `IsMobileNavOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is mobile nav open state exposed by the component. |
| `IsOutlineSheetOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is outline sheet open state exposed by the component. |
| `IsPageCopied` | `bool` | `not extracted` | `get` | `read-only` | Read-only is page copied state exposed by the component. |
| `IsSearchOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is search open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | `get` | `read-only` | Read-only search query state exposed by the component. |
| `VisibleSections` | `IReadOnlyList<DocsSection>` | `not extracted` | `get` | `read-only` | Read-only visible sections state exposed by the component. |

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

### `DocsFeedback` (record)

Reader helpfulness feedback payload emitted by OnFeedback.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PageId` | `string` | `` | Text data supplied by the consuming application. |
| `Helpful` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Comment` | `string?` | `` | Text data supplied by the consuming application. |

### `DocsPage` (record)

Documentation or API reference page with optional nested children and endpoint metadata.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Updated` | `string` | `` | Text data supplied by the consuming application. |
| `Blocks` | `IReadOnlyList<DocsBlock>` | `` | Collection data supplied by the consuming application. |
| `NavLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `UpdatedBy` | `string?` | `` | Text data supplied by the consuming application. |
| `Endpoint` | `DocsEndpoint?` | `` | Structured data supplied by the consuming application. |
| `AddedIn` | `string?` | `` | Text data supplied by the consuming application. |
| `Source` | `string?` | `` | Text data supplied by the consuming application. |
| `Children` | `IReadOnlyList<DocsPage>?` | `` | Collection data supplied by the consuming application. |

### `DocsProduct` (record)

Developer product metadata displayed across the DocsSite chrome, endpoint bar, and footer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `BaseUrl` | `string` | `` | Text data supplied by the consuming application. |
| `Repo` | `string?` | `` | Text data supplied by the consuming application. |
| `StatusText` | `string?` | `` | Text data supplied by the consuming application. |

### `DocsSection` (record)

Top-level navigation section in DocsSite.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Pages` | `IReadOnlyList<DocsPage>` | `` | Collection data supplied by the consuming application. |

### `DocsVersion` (record)

API version option rendered in the DocsSite top-bar version switcher pill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Full-page developer API documentation screen matching official `uiarc.dev/components/screens/docs-site`: Features a quiet navigation tree with nested folding groups under a fine guide line and monospace HTTP method tags, a top bar with Docs / API reference tabs and version switcher pill, `⌘K` / `/` search modal over all pages and section headings, a centered `720px` reading column with breadcrumbs, endpoint bar, language-synced tabbed code samples with `{{version}}` substitution, syntax highlighting, line highlights and copy, stacked parameter lists, semantic callouts, "Was this page helpful?" feedback with No-comment composer, depth-first previous/next navigation, and a scroll-synced right "On this page" outline with "Copy page as Markdown" and "Edit on GitHub".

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

### Docs site

A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new DocsSite();
var byName = BlockRegistry.Create("DocsSite");
````

## Related

- [Inbox triage](https://awaui.com/arc/screens/inbox-triage.md): An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.
- [Support conversation](https://awaui.com/arc/screens/support-conversation.md): A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.
- [Help center](https://awaui.com/arc/screens/help-center.md): A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/DocsSite.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
