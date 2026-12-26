# Mobile swipeable row

> 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.SwipeableRow`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-lists
- Canonical markdown: https://awaui.com/arc/components/mobile-swipeable-row.md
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
var control = new AwA.Arc.Mobile.SwipeableRow();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActionWidth` | `double` | `76` | `set` | `configuration` | Controls the action width setting. |
| `AllowFullSwipe` | `bool` | `true` | `set` | `configuration` | Controls the allow full swipe behavior or state. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `LeadingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | `set` | `data` | Collection or structured leading actions data consumed by the component. |
| `TrailingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | `set` | `data` | Collection or structured trailing actions data consumed by the component. |
| `OnActionInvoked` | `Action<SwipeRowAction, SwipeRowSide>?` | `null` | `set` | `callback` | Invoked when the action invoked event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `RevealedSide` | `SwipeRowSide` | `not extracted` | `get` | `read-only` | Read-only revealed side state exposed by the component. |
| `SwipeOffset` | `double` | `not extracted` | `get` | `read-only` | Read-only swipe offset state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SwipeRowAction` (record)

An action revealed behind a SwipeableRow when swiped horizontally.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Destructive` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnInvoke` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Primary` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ClosesOnInvoke` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SwipeRowSide` (enum)

Which side of a SwipeableRow is currently revealed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Leading` | `` | `1` |  |
| `Trailing` | `` | `2` |  |

## Implementation notes

Mobile list row that slides horizontally to reveal LeadingActions (swipe right) and TrailingActions (swipe left), with rubber-band stretch, threshold reveal, full-swipe primary action invoke, and haptic feedback.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- Mobile list row that slides horizontally to reveal LeadingActions (swipe right) and TrailingActions (swipe left), with rubber-band stretch, threshold reveal, full-swipe primary action invoke, and haptic feedback.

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
- [Mobile pull to refresh](https://awaui.com/arc/components/mobile-pull-to-refresh.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Source and validation

- `src/AwA.Arc.Mobile/Lists/SwipeableRow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
