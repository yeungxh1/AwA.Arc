# Mobile pull to refresh

> 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.PullToRefresh`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-lists
- Canonical markdown: https://awaui.com/arc/components/mobile-pull-to-refresh.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

```csharp
var control = new AwA.Arc.Mobile.PullToRefresh();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultIsRefreshing` | `bool` | `false` | `set` | `configuration` | Controls the default is refreshing behavior or state. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `IsRefreshing` | `bool?` | `null` | `set` | `configuration` | Controls the is refreshing setting. |
| `PullThreshold` | `double` | `64` | `set` | `configuration` | Controls the pull threshold setting. |
| `PullingText` | `string` | `"Pull to refresh"` | `set` | `configuration` | Text value controlling the component's pulling text content. |
| `ReadyText` | `string` | `"Release to refresh"` | `set` | `configuration` | Text value controlling the component's ready text content. |
| `RefreshingText` | `string` | `"Refreshing…"` | `set` | `configuration` | Text value controlling the component's refreshing text content. |
| `IsRefreshingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is refreshing changes; inspect the delegate signature for the updated value or event payload. |
| `OnRefresh` | `Action?` | `null` | `set` | `callback` | Invoked when the refresh event occurs; inspect the delegate signature for its event payload. |
| `OnRefreshAsync` | `Func<Task>?` | `null` | `set` | `callback` | Invoked when the refresh async event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `PullDistance` | `double` | `not extracted` | `get` | `read-only` | Read-only pull distance state exposed by the component. |
| `State` | `PullToRefreshState` | `not extracted` | `get` | `read-only` | Current refresh lifecycle state. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `PullToRefreshState` (enum)

Lifecycle state of a PullToRefresh container.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Pulling` | `` | `1` |  |
| `Ready` | `` | `2` |  |
| `Refreshing` | `` | `3` |  |

## Implementation notes

Mobile pull-to-refresh container with vertical rubber-band pull physics, threshold haptic cue, rotating pull arrow / loading spinner header, and programmatic TriggerRefresh.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- Mobile pull-to-refresh container with vertical rubber-band pull physics, threshold haptic cue, rotating pull arrow / loading spinner header, and programmatic TriggerRefresh.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Lists & gestures](https://awaui.com/arc/components/mobile-lists.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list group](https://awaui.com/arc/components/mobile-list-group.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list cell](https://awaui.com/arc/components/mobile-list-cell.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list item](https://awaui.com/arc/components/mobile-list-item.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile swipeable row](https://awaui.com/arc/components/mobile-swipeable-row.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Source and validation

- `src/AwA.Arc.Mobile/Lists/PullToRefresh.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
