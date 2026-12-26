# Mobile infinite scroll

> 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.InfiniteScroll`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-lists
- Canonical markdown: https://awaui.com/arc/components/mobile-infinite-scroll.md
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
var control = new AwA.Arc.Mobile.InfiniteScroll();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultIsLoading` | `bool` | `false` | `set` | `configuration` | Controls the default is loading behavior or state. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `EndText` | `string` | `"No more items"` | `set` | `configuration` | Text value controlling the component's end text content. |
| `ErrorText` | `string` | `"Failed to load. Tap to retry."` | `set` | `configuration` | Text value controlling the component's error text content. |
| `HasError` | `bool` | `false` | `set` | `configuration` | Controls the has error behavior or state. |
| `HasMore` | `bool` | `true` | `set` | `configuration` | Controls the has more behavior or state. |
| `IsLoading` | `bool?` | `null` | `set` | `configuration` | Shows the component's loading state and suppresses normal activation while loading. |
| `LoadMoreText` | `string` | `"Load more"` | `set` | `configuration` | Text value controlling the component's load more text content. |
| `LoadingText` | `string` | `"Loading more…"` | `set` | `configuration` | Text value controlling the component's loading text content. |
| `IsLoadingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is loading changes; inspect the delegate signature for the updated value or event payload. |
| `OnLoadMore` | `Action?` | `null` | `set` | `callback` | Invoked when the load more event occurs; inspect the delegate signature for its event payload. |
| `OnLoadMoreAsync` | `Func<Task>?` | `null` | `set` | `callback` | Invoked when the load more async event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Mobile infinite-scroll list container with loading indicator, sentinel/load-more touch button, retry-on-error footer, and end-of-list state.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- Mobile infinite-scroll list container with loading indicator, sentinel/load-more touch button, retry-on-error footer, and end-of-list state.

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

- `src/AwA.Arc.Mobile/Lists/InfiniteScroll.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
