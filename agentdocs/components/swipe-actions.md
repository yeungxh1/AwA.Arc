# Swipe actions

> Coordinated swipeable rows revealing leading and trailing contextual action trays.

## Identity

- Kind: `component`
- Section / category: `Components` / `Gestures`
- Class: `AwA.Arc.SwipeActions`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/swipe-actions
- Canonical markdown: https://awaui.com/arc/components/swipe-actions.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/swipe-actions (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need coordinated swipeable rows revealing leading and trailing contextual action trays.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new SwipeActions
{
    Label = "Inbox",
    MoreButtonOpensMenu = true,
    DeferInvokeUntilCollapsed = true,
    HideWhenEmpty = true,
    LeadingActions =
    [
        new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true },
    ],
    TrailingActions =
    [
        new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
        new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
    ],
    Items = inboxItems,
    OnActionInvoked = (id, action) => HandleMessageAction(id, action),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DeferInvokeUntilCollapsed` | `bool` | `false / null` | `set` | `configuration` | When true, removing actions wait for the slide-away + 120 ms height collapse + 340 ms fade before invoking callbacks. |
| `Group` | `SwipeActionsGroup?` | `null` | `set` | `configuration` | Optional external coordinator synchronizing single-open behavior across rows or lists. |
| `HideWhenEmpty` | `bool` | `false` | `set` | `configuration` | Hides the outer surface frame when all rows have been removed. |
| `IsFullSwipeEnabled` | `bool` | `true / null` | `set` | `configuration` | Allows a long swipe past max(openWidth + 48 px, 56% width) to commit the outermost action. |
| `Label` | `string` | `"Swipe actions list"` | `set` | `configuration` | Accessible name of the list (e.g. "Inbox", "Tasks", "Notifications"). |
| `MoreActionsFormat` | `string` | `"More actions for {0}"` | `set` | `configuration` | Format string for the More actions button accessible name; `{0}` is Label. |
| `MoreButtonOpensMenu` | `bool` | `false / null` | `set` | `configuration` | When true, clicking the 32 px ellipsis button opens the Arc floating More actions menu (176 px min-width, 6 px gap). |
| `Items` | `IReadOnlyList<SwipeActionsItem>` | `[]` | `set` | `data` | Data-driven rows coordinated so at most one row stays open at a time. |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `[]` | `set` | `data` | Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `[]` | `set` | `data` | Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe. |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `null` | `set` | `callback` | Rich event callback raised with action, side, row, and row id. |
| `OnActionInvoked` | `Action<string, SwipeAction>?` | `null` | `set` | `callback` | Invoked when any leading or trailing action is triggered. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Inline SwipeActionsRow children inheriting the list's SwipeActionsGroup and default actions. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the row container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGroup` | `SwipeActionsGroup` | `not extracted` | `get` | `read-only` | Read-only active group state exposed by the component. |
| `OpenRow` | `SwipeActionsRow?` | `not extracted` | `get` | `read-only` | Read-only open row state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `SwipeActionsRow`

Full type: `AwA.Arc.SwipeActionsRow`

iOS-Mail / Arc swipeable row with exact 1:1 `TKCode.Arc` physics: directional horizontal drag locking (8 px slop with vertical scroll pass-through), proportional action layer expansion and icon/label reveal on DrawingSurface, 0.55 rubber-band stretch, full-swipe commit threshold with 20 px hysteresis and cover-stretch animation, velocity-preserving spring settle (Smooth / Snappy / Morph), slide-away + height collapse + fade + 1400 ms auto-restore, coordinated SwipeActionsGroup single-open sibling closure, and a keyboard-accessible More actions menu — all animated imperatively with zero per-frame DOM rebuilds.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActionExtent` | `double` | `76` | `set` | `configuration` | Width of one revealed action at rest (Arc default: 76 px). |
| `DefaultOpenSide` | `SwipeActionSide` | `SwipeActionSide.None` | `set` | `configuration` | Initial uncontrolled open side. |
| `DeferInvokeUntilCollapsed` | `bool?` | `null` | `set` | `configuration` | When true, removing actions (KeepsRow == false) defer invoking OnActionInvoked until the slide-away + collapse + fade animation completes (1:1 TKCode.Arc). Null inherits from parent SwipeActions. |
| `Group` | `SwipeActionsGroup?` | `null` | `set` | `configuration` | Optional external group coordinator; automatically inherited when placed inside SwipeActions. |
| `IsFullSwipeEnabled` | `bool?` | `null` | `set` | `configuration` | Per-row full-swipe override; null inherits from the parent SwipeActions. |
| `Label` | `string` | `"Row"` | `set` | `configuration` | Accessible row label (used in the More actions button's accessible name). |
| `MoreActionsFormat` | `string?` | `null` | `set` | `configuration` | Format string for the More actions button accessible name; `{0}` is Label. |
| `MoreButtonOpensMenu` | `bool?` | `null` | `set` | `configuration` | When true, clicking the More actions button opens the floating Arc More actions dropdown menu (1:1 TKCode.Arc); when false (default for backwards compatibility), clicking it toggles the swipe tray open and ArrowDown/ArrowUp opens the menu. Null inherits from parent SwipeActions. |
| `OpenSide` | `SwipeActionSide?` | `null` | `set` | `configuration` | Controlled currently revealed side. |
| `RowId` | `string?` | `null` | `set` | `configuration` | Optional row identifier used by SwipeActionsGroup and SwipeActions. |
| `SeparatorInset` | `double` | `16` | `set` | `configuration` | Optional left inset (px) for the row's bottom hairline separator. |
| `ShowMoreButton` | `bool` | `true` | `set` | `configuration` | Shows a 32x32 More actions button on the row for keyboard &amp; mouse users (default true). |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `[]` | `set` | `data` | Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `[]` | `set` | `data` | Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe. |
| `Content` | `Node?` | `null` | `set` | `slot` | Primary row content. |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `null` | `set` | `callback` | Rich event callback raised with action, side, row, and row id. |
| `OnActionInvoked` | `Action<SwipeAction>?` | `null` | `set` | `callback` | Invoked when any leading or trailing action is triggered. |
| `OpenSideChanged` | `Action<SwipeActionSide>?` | `null` | `set` | `callback` | Invoked when the revealed side changes. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Alternative child nodes when Content is null. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the row container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CoverProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only cover progress state exposed by the component. |
| `CurrentOffset` | `double` | `not extracted` | `get` | `read-only` | Read-only current offset state exposed by the component. |
| `CurrentOpenSide` | `SwipeActionSide` | `not extracted` | `get` | `read-only` | Read-only current open side state exposed by the component. |
| `FadeOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only fade opacity state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dragging state exposed by the component. |
| `IsFullSwipeArmed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is full swipe armed state exposed by the component. |
| `IsLeaving` | `bool` | `not extracted` | `get` | `read-only` | Read-only is leaving state exposed by the component. |
| `IsMoreMenuOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is more menu open state exposed by the component. |
| `Presence` | `double` | `not extracted` | `get` | `read-only` | Read-only presence state exposed by the component. |

#### `SwipeAction` (record)

Single contextual action revealed by swiping or opening a SwipeActionsRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible row label (used in the More actions button's accessible name). |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Tone` | `SwipeActionTone` | `` | Structured data supplied by the consuming application. |
| `KeepsRowOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnInvoke` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `KeepsRow` | `bool` | `` | When true, the action runs immediately and the row springs back to rest instead of sliding away and collapsing (matches `TKCode.Arc.SwipeAction.KeepsRow`). |

#### `SwipeActionInvokedEventArgs` (record)

Event data raised when a SwipeAction is committed on a SwipeActionsRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Action` | `SwipeAction` | `` | Structured data supplied by the consuming application. |
| `Side` | `SwipeActionSide` | `` | Structured data supplied by the consuming application. |
| `Row` | `SwipeActionsRow` | `` | Structured data supplied by the consuming application. |
| `RowId` | `string?` | `` | Optional row identifier used by SwipeActionsGroup and SwipeActions. |

#### `SwipeActionSide` (enum)

Revealed side of a SwipeActionsRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Leading` | `` | `1` |  |
| `Trailing` | `` | `2` |  |

#### `SwipeActionTone` (enum)

Semantic tone of an action revealed by SwipeActionsRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` |  |
| `Accent` | `` | `1` |  |
| `Success` | `` | `2` |  |
| `Warning` | `` | `3` |  |
| `Danger` | `` | `4` |  |

#### `SwipeActionsGroup` (class)

Coordinated group managing a set of SwipeActionsRow instances so at most one row stays open at a time. Starting a swipe, opening a row, or opening its More actions menu automatically closes any sibling open row.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OpenRow` | `SwipeActionsRow?` | `` | Structured data supplied by the consuming application. |
| `OpenRowId` | `string?` | `` | Text data supplied by the consuming application. |
| `AreAllRowsLeaving` | `bool` | `` | True when at least one row is registered and every registered row is currently leaving. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SwipeAction` (record)

Single contextual action revealed by swiping or opening a SwipeActionsRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible row label (used in the More actions button's accessible name). |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Tone` | `SwipeActionTone` | `` | Structured data supplied by the consuming application. |
| `KeepsRowOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnInvoke` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `KeepsRow` | `bool` | `` | When true, the action runs immediately and the row springs back to rest instead of sliding away and collapsing (matches `TKCode.Arc.SwipeAction.KeepsRow`). |

### `SwipeActionInvokedEventArgs` (record)

Event data raised when a SwipeAction is committed on a SwipeActionsRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Action` | `SwipeAction` | `` | Structured data supplied by the consuming application. |
| `Side` | `SwipeActionSide` | `` | Structured data supplied by the consuming application. |
| `Row` | `SwipeActionsRow` | `` | Structured data supplied by the consuming application. |
| `RowId` | `string?` | `` | Optional row identifier used by SwipeActionsGroup and SwipeActions. |

### `SwipeActionSide` (enum)

Revealed side of a SwipeActionsRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Leading` | `` | `1` |  |
| `Trailing` | `` | `2` |  |

### `SwipeActionsGroup` (class)

Coordinated group managing a set of SwipeActionsRow instances so at most one row stays open at a time. Starting a swipe, opening a row, or opening its More actions menu automatically closes any sibling open row.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OpenRow` | `SwipeActionsRow?` | `` | Structured data supplied by the consuming application. |
| `OpenRowId` | `string?` | `` | Text data supplied by the consuming application. |
| `AreAllRowsLeaving` | `bool` | `` | True when at least one row is registered and every registered row is currently leaving. |

### `SwipeActionsItem` (record)

Row entry for SwipeActions list container.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible row label (used in the More actions button's accessible name). |
| `Content` | `Node` | `` | Primary row content. |
| `LeadingActions` | `IReadOnlyList<SwipeAction>?` | `` | Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>?` | `` | Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe. |
| `IsFullSwipeEnabled` | `bool?` | `` | Per-row full-swipe override; null inherits from the parent SwipeActions. |
| `SeparatorInset` | `double?` | `` | Optional left inset (px) for the row's bottom hairline separator. |

### `SwipeActionsRow` (class)

iOS-Mail / Arc swipeable row with exact 1:1 `TKCode.Arc` physics: directional horizontal drag locking (8 px slop with vertical scroll pass-through), proportional action layer expansion and icon/label reveal on DrawingSurface, 0.55 rubber-band stretch, full-swipe commit threshold with 20 px hysteresis and cover-stretch animation, velocity-preserving spring settle (Smooth / Snappy / Morph), slide-away + height collapse + fade + 1400 ms auto-restore, coordinated SwipeActionsGroup single-open sibling closure, and a keyboard-accessible More actions menu — all animated imperatively with zero per-frame DOM rebuilds.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowId` | `string?` | `` | Optional row identifier used by SwipeActionsGroup and SwipeActions. |
| `Label` | `string` | `` | Accessible row label (used in the More actions button's accessible name). |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `` | Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `` | Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe. |
| `OpenSide` | `SwipeActionSide?` | `` | Controlled currently revealed side. |
| `DefaultOpenSide` | `SwipeActionSide` | `` | Initial uncontrolled open side. |
| `OpenSideChanged` | `Action<SwipeActionSide>?` | `` | Invoked when the revealed side changes. |
| `OnActionInvoked` | `Action<SwipeAction>?` | `` | Invoked when any leading or trailing action is triggered. |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `` | Rich event callback raised with action, side, row, and row id. |
| `IsFullSwipeEnabled` | `bool?` | `` | Per-row full-swipe override; null inherits from the parent SwipeActions. |
| `SeparatorInset` | `double` | `` | Optional left inset (px) for the row's bottom hairline separator. |
| `ActionExtent` | `double` | `` | Width of one revealed action at rest (Arc default: 76 px). |
| `ShowMoreButton` | `bool` | `` | Shows a 32x32 More actions button on the row for keyboard &amp; mouse users (default true). |
| `MoreButtonOpensMenu` | `bool?` | `` | When true, clicking the More actions button opens the floating Arc More actions dropdown menu (1:1 TKCode.Arc); when false (default for backwards compatibility), clicking it toggles the swipe tray open and ArrowDown/ArrowUp opens the menu. Null inherits from parent SwipeActions. |
| `DeferInvokeUntilCollapsed` | `bool?` | `` | When true, removing actions (KeepsRow == false) defer invoking OnActionInvoked until the slide-away + collapse + fade animation completes (1:1 TKCode.Arc). Null inherits from parent SwipeActions. |
| `MoreActionsFormat` | `string?` | `` | Format string for the More actions button accessible name; `{0}` is Label. |
| `Group` | `SwipeActionsGroup?` | `` | Optional external group coordinator; automatically inherited when placed inside SwipeActions. |
| `Content` | `Node?` | `` | Primary row content. |
| `Children` | `NodeList?` | `` | Alternative child nodes when Content is null. |
| `Class` | `string?` | `` | Additional Tailwind classes merged onto the row container. |
| `Rest` | `AttributeDictionary?` | `` | Collection data supplied by the consuming application. |
| `CurrentOffset` | `double` | `` | Numeric value supplied by the consuming application. |
| `CurrentOpenSide` | `SwipeActionSide` | `` | Structured data supplied by the consuming application. |
| `CoverProgress` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsFullSwipeArmed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsDragging` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsLeaving` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Presence` | `double` | `` | Numeric value supplied by the consuming application. |
| `FadeOpacity` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsAnimating` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsMoreMenuOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Coordinated list of SwipeActionsRow items ensuring at most one row stays open at a time, sharing default LeadingActions / TrailingActions and fading its frame when all rows leave. Supports both data-driven Items and inline SwipeActionsRow Children.

Use SwipeActions for short, touch-first triage lists such as mail, notifications, or tasks. Place destructive actions outermost with Tone = Danger, keep at most two actions per side, mark state toggles with KeepsRow = true, and offer an Undo path for removing actions.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Use SwipeActions for short, touch-first triage lists such as mail, notifications, or tasks.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Inbox

Touch-first mail triage: swipe right to toggle Unread (keeps the row), swipe left to Archive or Delete (full swipe commits the outermost action, collapses the row, and offers Undo), or open any row's More actions menu.

````csharp
new SwipeActions
{
    Label = "Inbox",
    MoreButtonOpensMenu = true,
    DeferInvokeUntilCollapsed = true,
    HideWhenEmpty = true,
    LeadingActions =
    [
        new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true },
    ],
    TrailingActions =
    [
        new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
        new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
    ],
    Items = inboxItems,
    OnActionInvoked = (id, action) => HandleMessageAction(id, action),
};
````

### Rows with their own actions

Individual SwipeActionsRow elements can declare their own leading and trailing actions and override IsFullSwipeEnabled (for example disabling full swipe on a review row so destructive actions require a deliberate tap).

````csharp
new SwipeActions
{
    Label = "Tasks",
    MoreButtonOpensMenu = true,
    DeferInvokeUntilCollapsed = true,
    Children =
    [
        new SwipeActionsRow
        {
            Label = "Review pull request #418",
            IsFullSwipeEnabled = false,
            LeadingActions = [new("done", "Done", ArcIcons.Check, SwipeActionTone.Accent)],
            TrailingActions =
            [
                new("flag", "Flag", ArcIcons.Flag) { KeepsRow = true },
                new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
            ],
            Content = taskContent,
        },
    ],
};
````

### Resting open

Set DefaultOpenSide = SwipeActionSide.Trailing (or call row.Open(SwipeActionSide.Trailing)) to reveal a row's actions immediately at 76 px per action. Tapping outside, pressing Escape, or swiping a sibling row smoothly puts it away.

````csharp
new SwipeActions
{
    Label = "Notifications",
    MoreButtonOpensMenu = true,
    DeferInvokeUntilCollapsed = true,
    Children =
    [
        new SwipeActionsRow
        {
            Label = "Your export is ready",
            DefaultOpenSide = SwipeActionSide.Trailing,
            TrailingActions =
            [
                new("mute", "Mute", ArcIcons.BellOff) { KeepsRow = true },
                new("dismiss", "Dismiss", ArcIcons.X, SwipeActionTone.Danger),
            ],
            Content = exportNotification,
        },
    ],
};
````

## Related

- [Hold to confirm](https://awaui.com/arc/components/hold-to-confirm.md): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Reactions](https://awaui.com/arc/components/reactions.md): Pill reaction counters that toggle active accent state and update counts interactively.
- [Card stack](https://awaui.com/arc/components/card-stack.md): Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

## Source and validation

- `src/AwA.Arc.Primitives/Gestures/SwipeActions.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
