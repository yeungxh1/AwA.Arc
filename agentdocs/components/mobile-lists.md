# Lists & gestures

> 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-lists
- Canonical markdown: https://awaui.com/arc/components/mobile-lists.md
- Generated from AwA.Arc `0.3.10`
- Important: this is a family overview, not a concrete component class.

## Agent selection contract

### Use this when
- Use this family overview to choose among the individual Lists & gestures controls listed in Children items.

### Do not use this when
- Do not instantiate this family overview as a component; choose one of its child mobile controls.

### Child components

- [Mobile list group](https://awaui.com/arc/components/mobile-list-group.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list cell](https://awaui.com/arc/components/mobile-list-cell.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list item](https://awaui.com/arc/components/mobile-list-item.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile swipeable row](https://awaui.com/arc/components/mobile-swipeable-row.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile pull to refresh](https://awaui.com/arc/components/mobile-pull-to-refresh.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile infinite scroll](https://awaui.com/arc/components/mobile-infinite-scroll.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile carousel pager](https://awaui.com/arc/components/mobile-carousel-pager.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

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

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Mobile;

new ListGroup
{
    Header = "Settings",
    Children =
    [
        new ListCell { Title = "Wi-Fi", Value = "ArcNet", ShowChevron = true },
        new ListItem { Title = "Notifications", Description = "Alerts and sounds", ShowChevron = true },
    ],
};
````

## API reference

This family overview has no single public component type. Open the child component documents for exact APIs.

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This is a family overview, not a concrete control; follow the child item links before writing code.

## Examples

### Lists, Swipe & Paging (7 controls)

ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager inside a 390px phone viewport.

````csharp
using AwA.Arc.Mobile;

new ListGroup
{
    Header = "Settings",
    Children =
    [
        new ListCell { Title = "Wi-Fi", Value = "ArcNet", ShowChevron = true },
        new ListItem { Title = "Notifications", Description = "Alerts and sounds", ShowChevron = true },
    ],
};
````

## Related

- [Mobile list group](https://awaui.com/arc/components/mobile-list-group.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list cell](https://awaui.com/arc/components/mobile-list-cell.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list item](https://awaui.com/arc/components/mobile-list-item.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile swipeable row](https://awaui.com/arc/components/mobile-swipeable-row.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile pull to refresh](https://awaui.com/arc/components/mobile-pull-to-refresh.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile infinite scroll](https://awaui.com/arc/components/mobile-infinite-scroll.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
