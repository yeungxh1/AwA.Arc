# Comment thread

> Nested discussion feed with avatars, timestamps and inline reply composer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Activity`
- Class: `AwA.Arc.CommentThread`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/comment-thread
- Canonical markdown: https://awaui.com/arc/components/comment-thread.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/comment-thread (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need nested discussion feed with avatars, timestamps and inline reply composer.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new CommentThread
{
    Title = "Hero headline & mobile typography",
    CurrentUser = currentUser,
    People = people,
    ThreadComments = comments,
    ShowToolbar = true,
    OnCommentsChanged = (next, change) => Sync(change),
    OnResolvedChanged = resolved => SaveResolved(resolved),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
<CommentThread Title="Hero headline & mobile typography"
               ThreadComments="@_comments"
               CurrentUser="@_me"
               ShowToolbar="true" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentUser` | `CommentAuthor` | `You` | `set` | `configuration` | The signed-in user; their own comments show Edit and Delete actions. |
| `EnableUndoDelete` | `bool` | `true` | `set` | `configuration` | Whether to show a quiet inline Undo banner after deleting a comment (default true). |
| `IsNarrow` | `bool` | `false` | `set` | `configuration` | Optional narrow layout override (&lt;420px: 12px reply indent, compact composer). |
| `IsResolved` | `bool` | `false` | `set` | `configuration` | Folds the thread into a compact 22px-radius Resolved chip with participant stack and Reopen button. |
| `Labels` | `CommentThreadLabels` | `Default` | `set` | `configuration` | Custom localized labels and plural formatters for every visible string and aria-label. |
| `MaxDepth` | `int` | `2` | `set` | `configuration` | Maximum nesting depth; deeper replies attach to the deepest allowed ancestor. |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | `set` | `configuration` | Per-instance motion compliance override (Full, Reduced, or Off). |
| `NowLabel` | `string` | `"Just now"` | `set` | `configuration` | Timestamp label for newly created comments (default "Just now"). |
| `Placeholder` | `string` | `"Reply, or @mention someone"` | `set` | `configuration` | Placeholder text for the bottom composer. |
| `ShowComposer` | `bool` | `true` | `set` | `configuration` | Whether to render the bottom composer (default true). |
| `ShowHeader` | `bool?` | `null` | `set` | `configuration` | Whether to render the thread header (title, count, Resolve). Defaults to true when Title, ThreadComments, or ShowToolbar is set. |
| `ShowResolved` | `bool` | `true` | `set` | `configuration` | Includes or hides individually resolved comments. |
| `ShowToolbar` | `bool` | `false` | `set` | `configuration` | Displays Sort pills and Show Resolved filter toggle in the header. |
| `Sort` | `CommentThreadSort` | `Oldest` | `set` | `configuration` | Top-level sort order: Oldest, Newest, or Top (reactions + replies). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional discussion title displayed in the header and resolved chip. |
| `Comments` | `IReadOnlyList<CommentItem>` | `Empty` | `set` | `data` | Backward-compatible legacy comment items with recursive Replies lists. |
| `InitialCollapsedIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Comment ids whose reply subtrees start lazily collapsed (unmounted until expanded). |
| `People` | `IReadOnlyList<CommentAuthor>?` | `null` | `set` | `data` | Mentionable people for @autocomplete (defaults to thread participants plus CurrentUser). |
| `Reactions` | `IReadOnlyList<string>` | `6 items` | `set` | `data` | Emoji offered by the inline reaction picker. |
| `ThreadComments` | `IReadOnlyList<ThreadComment>?` | `null` | `set` | `data` | Rich immutable comment tree with authors, roles, reactions, edited/deleted/resolved flags, and nested replies. |
| `OnCommentsChanged` | `Action<IReadOnlyList<ThreadComment>, CommentThreadChange>?` | `null` | `set` | `callback` | Raised after every mutation with the new immutable tree and discrete change record. |
| `OnReady` | `Action<CommentThread>?` | `null` | `set` | `callback` | Invoked once on mount with this component instance (for imperative control or testing). |
| `OnReply` | `Action<string, string>?` | `null` | `set` | `callback` | Backward-compatible callback invoked with (parentId, body) on submit. |
| `OnResolvedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when the thread is resolved or reopened. |
| `OnSortChanged` | `Action<CommentThreadSort>?` | `null` | `set` | `callback` | Raised when the active sort order changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSort` | `CommentThreadSort` | `not extracted` | `get` | `read-only` | Read-only active sort state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `EffectiveComments` | `IReadOnlyList<ThreadComment>` | `not extracted` | `get` | `read-only` | Read-only effective comments state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active animation timer state exposed by the component. |
| `IsThreadResolved` | `bool` | `not extracted` | `get` | `read-only` | Read-only is thread resolved state exposed by the component. |
| `ReplyingToId` | `string?` | `not extracted` | `get` | `read-only` | Read-only replying to id state exposed by the component. |
| `SubtreeStats` | `CommentThreadSubtreeStats` | `not extracted` | `get` | `read-only` | Read-only subtree stats state exposed by the component. |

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

### `CommentAuthor` (record)

A person in a CommentThread: an author, the current user, or someone who can be mentioned.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable id. |
| `Name` | `string` | `` | Display name ("Mina Park"). Mentions are written "@Mina Park". |
| `Avatar` | `string?` | `` | Optional square portrait URL; deterministic OKLCH initials are rendered when null. |
| `Role` | `string?` | `` | Optional role badge shown next to the author name. |

### `CommentItem` (record)

Single comment node with optional nested replies for CommentThread. Preserves 100% backward compatibility with the original 5-parameter positional record while optionally carrying rich metadata (role badge, avatar, reactions, edited/deleted/resolved flags).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable id. |
| `Author` | `string` | `` | Who wrote it. |
| `Timestamp` | `string` | `` | Text data supplied by the consuming application. |
| `Body` | `string` | `` | Plain text. "@Full Name" mentions of known people are highlighted. |
| `Replies` | `IReadOnlyList<CommentItem>?` | `` | Replies, oldest first. |
| `AuthorId` | `string?` | `` | Optional stable author id (defaults to Author when omitted). |
| `AuthorRole` | `string?` | `` | Optional role badge displayed next to the author name (e.g. "Author", "Maintainer"). |
| `Avatar` | `string?` | `` | Optional square portrait URL; deterministic OKLCH initials are rendered when null. |
| `CreatedAtUtc` | `DateTimeOffset?` | `` | Optional UTC creation timestamp for relative time formatting and chronological sorting. |
| `IsEdited` | `bool` | `` | Shows "· edited" after the timestamp when true. |
| `IsDeleted` | `bool` | `` | Renders a quiet deleted placeholder while preserving child replies. |
| `IsResolved` | `bool` | `` | Marks this comment/sub-thread as resolved for Show/Hide Resolved filtering. |
| `Reactions` | `IReadOnlyList<CommentReaction>?` | `` | Optional emoji reactions attached to this comment. |

### `CommentReaction` (record)

One emoji reaction under a comment and the people who chose it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `` | The emoji ("👍"). |
| `UserIds` | `IReadOnlyList<string>` | `` | Ids of the people who reacted. |

### `CommentThreadChange` (record)

One discrete change made in a CommentThread, for syncing to a server without diffing trees.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `CommentThreadChangeKind` | `` | Structured data supplied by the consuming application. |
| `Id` | `string` | `` | Stable id. |
| `Comment` | `ThreadComment?` | `` | Structured data supplied by the consuming application. |
| `ParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `Body` | `string?` | `` | Plain text. "@Full Name" mentions of known people are highlighted. |
| `Emoji` | `string?` | `` | The emoji ("👍"). |
| `Added` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsResolved` | `bool` | `` | Marks this comment/sub-thread as resolved for Show/Hide Resolved filtering. |

### `CommentThreadChangeKind` (enum)

What kind of change a CommentThreadChange describes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reply` | `` | `0` | A new comment or reply. |
| `Edit` | `` | `1` | A comment's body was edited. |
| `Delete` | `` | `2` | A comment was deleted. |
| `React` | `` | `3` | A reaction was toggled. |
| `Resolve` | `` | `4` | A comment or thread resolved state changed. |

### `CommentThreadLabels` (record)

Every word a CommentThread shows or announces (1:1 with AtomUI.Arc's `CommentThreadLabels`). Override single words with an initializer: `new CommentThreadLabels { Resolve = "Erledigen" }`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Thread` | `string` | `` | Text data supplied by the consuming application. |
| `CommentCount` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PeopleCount` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Resolve` | `string` | `` | A comment or thread resolved state changed. |
| `Resolved` | `string` | `` | Text data supplied by the consuming application. |
| `Reopen` | `string` | `` | Text data supplied by the consuming application. |
| `Empty` | `string` | `` | Text data supplied by the consuming application. |
| `Reply` | `string` | `` | A new comment or reply. |
| `Edit` | `string` | `` | A comment's body was edited. |
| `Delete` | `string` | `` | A comment was deleted. |
| `Cancel` | `string` | `` | Text data supplied by the consuming application. |
| `Send` | `string` | `` | Text data supplied by the consuming application. |
| `Save` | `string` | `` | Text data supplied by the consuming application. |
| `EditComment` | `string` | `` | Text data supplied by the consuming application. |
| `Edited` | `string` | `` | Text data supplied by the consuming application. |
| `DeleteConfirm` | `string` | `` | Text data supplied by the consuming application. |
| `DeletedText` | `string` | `` | Text data supplied by the consuming application. |
| `DeletedComment` | `string` | `` | Text data supplied by the consuming application. |
| `Undo` | `string` | `` | Text data supplied by the consuming application. |
| `DeletedBanner` | `string` | `` | Text data supplied by the consuming application. |
| `ReplyingTo` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CancelReply` | `string` | `` | Text data supplied by the consuming application. |
| `ShowReplies` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HideReplies` | `string` | `` | Text data supplied by the consuming application. |
| `CollapseThread` | `string` | `` | Text data supplied by the consuming application. |
| `ExpandThread` | `string` | `` | Text data supplied by the consuming application. |
| `AddReaction` | `string` | `` | Text data supplied by the consuming application. |
| `CloseReactions` | `string` | `` | Text data supplied by the consuming application. |
| `Reactions` | `string` | `` | Optional emoji reactions attached to this comment. |
| `ReactWith` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ReactionCount` | `Func<string, int, bool, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Mentions` | `string` | `` | Text data supplied by the consuming application. |
| `SortOldest` | `string` | `` | Text data supplied by the consuming application. |
| `SortNewest` | `string` | `` | Text data supplied by the consuming application. |
| `SortTop` | `string` | `` | Text data supplied by the consuming application. |
| `ShowResolvedLabel` | `string` | `` | Text data supplied by the consuming application. |

### `CommentThreadSort` (enum)

Sort order for top-level comments in CommentThread.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Oldest` | `` | `0` | Chronological order (oldest first, default). |
| `Newest` | `` | `1` | Reverse chronological order (newest first). |
| `Top` | `` | `2` | Ranked by engagement (total reactions + reply count, highest first). |

### `CommentThreadSubtreeStats` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `MountedComments` | `int` | `` | Numeric value supplied by the consuming application. |
| `CollapsedSubtrees` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedEditors` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedPickers` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedConfirms` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedReactionBars` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedRails` | `int` | `` | Numeric value supplied by the consuming application. |

### `ThreadComment` (record)

Rich immutable comment node and its replies (1:1 with AtomUI.Arc's `ThreadComment`). Every mutation produces a new tree sharing unchanged subtrees.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable id. |
| `Author` | `CommentAuthor` | `` | Who wrote it. |
| `Body` | `string` | `` | Plain text. "@Full Name" mentions of known people are highlighted. |
| `CreatedAt` | `string` | `` | Display label such as "2h" or "Sep 18". When empty and CreatedAtUtc is set, formatted relatively. |
| `CreatedAtUtc` | `DateTimeOffset?` | `` | Optional UTC creation timestamp for relative time formatting and chronological sorting. |
| `IsEdited` | `bool` | `` | Shows "· edited" after the timestamp when true. |
| `IsDeleted` | `bool` | `` | Renders a quiet deleted placeholder while preserving child replies. |
| `IsResolved` | `bool` | `` | Marks this comment/sub-thread as resolved for Show/Hide Resolved filtering. |
| `Reactions` | `IReadOnlyList<CommentReaction>` | `` | Optional emoji reactions attached to this comment. |
| `Replies` | `IReadOnlyList<ThreadComment>` | `` | Replies, oldest first. |

## Implementation notes

1:1 Arc threaded discussion component with deterministic OKLCH avatars, author role badges, relative timestamps, mention-highlighted bodies, hover-highlighted retained DrawingSurface connector rails, toggleable emoji reactions &amp; inline reaction picker, inline edit &amp; delete-with-confirm/undo, Sort (Oldest / Newest / Top) &amp; Show Resolved filtering, thread Resolve / Reopen chip morph, and `c5af74c8` lazy on-demand subtrees.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- 1:1 Arc threaded discussion component with deterministic OKLCH avatars, author role badges, relative timestamps, mention-highlighted bodies, hover-highlighted retained DrawingSurface connector rails, toggleable emoji reactions &amp; inline reaction picker, inline edit &amp; delete-with-confirm/undo, Sort (Oldest / Newest / Top) &amp; Show Resolved filtering, thread Resolve / Reopen chip morph, and `c5af74c8` lazy on-demand subtrees.

## Responsive and platform behavior

- 1:1 Arc threaded discussion component with deterministic OKLCH avatars, author role badges, relative timestamps, mention-highlighted bodies, hover-highlighted retained DrawingSurface connector rails, toggleable emoji reactions &amp; inline reaction picker, inline edit &amp; delete-with-confirm/undo, Sort (Oldest / Newest / Top) &amp; Show Resolved filtering, thread Resolve / Reopen chip morph, and `c5af74c8` lazy on-demand subtrees.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive review thread

Full 1:1 Arc discussion thread: hover or click the retained DrawingSurface connector rail to collapse sub-threads, toggle emoji reactions, type @ in the composer for mention autocomplete, edit or delete your own comments with Undo, sort by Oldest / Newest / Top, and fold the thread into a compact Resolved chip.

````csharp
new CommentThread
{
    Title = "Hero headline & mobile typography",
    CurrentUser = currentUser,
    People = people,
    ThreadComments = comments,
    ShowToolbar = true,
    OnCommentsChanged = (next, change) => Sync(change),
    OnResolvedChanged = resolved => SaveResolved(resolved),
};
````

`.awaui` form:

````xml
<CommentThread Title="Hero headline & mobile typography"
               ThreadComments="@_comments"
               CurrentUser="@_me"
               ShowToolbar="true" />
````

### Lazy on-demand subtrees & collapsed branches

Collapsed reply branches, unopened inline editors, reaction pickers, and delete confirmations are never mounted until opened — keeping large multi-branch discussions lightweight with zero idle timers.

````csharp
new CommentThread
{
    Title = "RFC-042: Streaming renderer",
    ThreadComments = comments,
    InitialCollapsedIds = ["rfc-1", "rfc-2"],
};
````

### Localization & compact legacy mode

Override CommentThreadLabels to translate every visible word and plural rule, or pass legacy CommentItem records with OnReply for zero-migration compatibility.

````csharp
new CommentThread
{
    Title = "Revue de maquette",
    ThreadComments = comments,
    Labels = new CommentThreadLabels
    {
        Resolve = "Résoudre",
        Resolved = "Résolu",
        Reopen = "Rouvrir",
        Reply = "Répondre",
        Send = "Envoyer",
    },
};
````

## Related

- [Timeline](https://awaui.com/arc/components/timeline.md): Vertical chronological feed with tone-colored milestones, rail lines and timestamps.
- [Notification center](https://awaui.com/arc/components/activity-notification-center.md): Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.

## Source and validation

- `src/AwA.Arc.Extras/Activity/CommentThread.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
