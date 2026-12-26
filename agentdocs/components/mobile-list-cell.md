# Mobile list cell

> 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.ListCell`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-lists
- Canonical markdown: https://awaui.com/arc/components/mobile-list-cell.md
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
var control = new AwA.Arc.Mobile.ListCell
{
    Title = "Title",
};
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon rendered by the control. |
| `ShowChevron` | `bool` | `false` | `set` | `configuration` | Controls whether the chevron is visible. |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current value controlled by the component. |
| `Leading` | `Node?` | `null` | `set` | `slot` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | `set` | `slot` | Content slot for trailing. |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Invoked when the user activates the control. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Touch-first 44px+ list cell row with optional leading icon/node, title, subtitle, trailing value/accessory/chevron, and press feedback when interactive.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- Touch-first 44px+ list cell row with optional leading icon/node, title, subtitle, trailing value/accessory/chevron, and press feedback when interactive.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Lists & gestures](https://awaui.com/arc/components/mobile-lists.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list group](https://awaui.com/arc/components/mobile-list-group.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile list item](https://awaui.com/arc/components/mobile-list-item.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile swipeable row](https://awaui.com/arc/components/mobile-swipeable-row.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.
- [Mobile pull to refresh](https://awaui.com/arc/components/mobile-pull-to-refresh.md): 7 mobile list & gesture components: ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager.

## Source and validation

- `src/AwA.Arc.Mobile/Lists/ListCell.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
