# Notification center

> Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.

## Identity

- Kind: `component`
- Section / category: `Components` / `Activity`
- Class: `AwA.Arc.NotificationCenter`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/activity-notification-center
- Canonical markdown: https://awaui.com/arc/components/activity-notification-center.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.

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
new NotificationCenter
{
    Items = notifications,
    Categories = [new("ci", "CI"), new("review", "Reviews"), new("system", "System")],
    PageSize = 3,
    OnItemClick = item => Open(item),
    OnMarkAllRead = () => MarkAll(),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowBatchSelection` | `bool` | `true` | `set` | `configuration` | Enables multi-select checkboxes for batch mark-read actions (default true). |
| `AutoMarkReadOnClick` | `bool` | `true` | `set` | `configuration` | Automatically marks an item as read when clicked (default true). |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial uncontrolled popover open state. |
| `EmptyText` | `string` | `"You're all caught up."` | `set` | `configuration` | Empty state message when no notifications match. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Optional error message shown as an error state with retry hook. |
| `HasMore` | `bool` | `false` | `set` | `configuration` | Controlled flag indicating more server-side notifications are available. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Displays the initial loading state. |
| `LoadingMore` | `bool` | `false` | `set` | `configuration` | True while loading additional pages via OnLoadMore. |
| `MaxBadgeCount` | `int` | `99` | `set` | `configuration` | Maximum unread badge count before capping to `"N+"` (default 99). |
| `Mode` | `NotificationCenterMode` | `Panel` | `set` | `configuration` | Inline Panel or bell Popover shell. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state when Mode is Popover. |
| `PageSize` | `int` | `0` | `set` | `configuration` | Items shown per page before Load more (0 shows all). |
| `PopoverAlign` | `PopperAlign` | `PopperAlign.End` | `set` | `configuration` | Popover alignment when Mode is Popover. |
| `PopoverSide` | `Side` | `Side.Bottom` | `set` | `configuration` | Popover placement side when Mode is Popover. |
| `Title` | `string` | `"Notifications"` | `set` | `configuration` | Panel heading text (default `"Notifications"`). |
| `Categories` | `IReadOnlyList<NotificationCategory>?` | `Auto` | `set` | `data` | Optional category filter tabs. |
| `Items` | `IReadOnlyList<NotificationItem>` | `[]` | `set` | `data` | Notification records displayed newest first. |
| `ReadIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Controlled set of read notification IDs. Leave null to manage read state internally. |
| `OnClearRead` | `Action?` | `null` | `set` | `callback` | Invoked when "Clear read" is clicked. |
| `OnItemClick` | `Action<NotificationItem>?` | `null` | `set` | `callback` | Invoked when a notification item is clicked (navigate / open detail). |
| `OnLoadMore` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks "Load more". |
| `OnMarkAllRead` | `Action?` | `null` | `set` | `callback` | Invoked when "Mark all read" is clicked. |
| `OnMarkBatchRead` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked when a batch of selected notifications is marked read. |
| `OnMarkRead` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a single notification is marked read. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Invoked when clicking Retry in the error state. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the popover open state changes. |
| `ReadIdsChanged` | `Action<IReadOnlySet<string>>?` | `null` | `set` | `callback` | Invoked with the next read ID set whenever read state changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `NotificationCategory` (record)

Customizable category tab definition for NotificationCenter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |

### `NotificationCenterMode` (enum)

Display shell mode for NotificationCenter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Panel` | `` | `0` | Renders the inbox panel inline. |
| `Popover` | `` | `1` | Renders a bell trigger button with unread badge that opens the inbox in a floating Popover. |

### `NotificationItem` (record)

Immutable notification record rendered by NotificationCenter (distinct from transient Toasts).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Body` | `string?` | `` | Text data supplied by the consuming application. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Timestamp` | `string?` | `` | Text data supplied by the consuming application. |
| `IsRead` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Severity` | `NotificationSeverity` | `` | Structured data supplied by the consuming application. |
| `TargetUrl` | `string?` | `` | Text data supplied by the consuming application. |
| `ActionLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Actor` | `string?` | `` | Text data supplied by the consuming application. |

### `NotificationSeverity` (enum)

Semantic severity tint for a NotificationItem.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Info` | `` | `0` |  |
| `Success` | `` | `1` |  |
| `Warning` | `` | `2` |  |
| `Danger` | `` | `3` |  |

## Implementation notes

Persistent, inbox-style notification center completely separate from transient ToastStore toasts. Features customizable category tabs, unread badge count, optional bell popover trigger shell, pagination / load-more, controlled read IDs, batch mark-read, clear-read, navigation callbacks, and empty/loading/error states. 100% NativeAOT-safe.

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

## Examples

### Inline inbox panel

Filter persistent notifications by category, batch-select rows to mark read, paginate via Load more, and clear read items.

````csharp
new NotificationCenter
{
    Items = notifications,
    Categories = [new("ci", "CI"), new("review", "Reviews"), new("system", "System")],
    PageSize = 3,
    OnItemClick = item => Open(item),
    OnMarkAllRead = () => MarkAll(),
};
````

### Bell popover trigger

Collapse the notification center behind a compact bell button with an unread counter badge.

````csharp
new NotificationCenter
{
    Mode = NotificationCenterMode.Popover,
    DefaultOpen = false,
    Items = notifications,
    MaxBadgeCount = 9,
};
````

## Related

- [Timeline](https://awaui.com/arc/components/timeline.md): Vertical chronological feed with tone-colored milestones, rail lines and timestamps.
- [Comment thread](https://awaui.com/arc/components/comment-thread.md): Nested discussion feed with avatars, timestamps and inline reply composer.

## Source and validation

- `src/AwA.Arc.Extras/Activity/NotificationCenter.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
