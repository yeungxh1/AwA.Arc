# Back to top

> Floating return-to-top trigger that appears once scroll offset passes a threshold.

## Identity

- Kind: `component`
- Section / category: `Components` / `Layout`
- Class: `AwA.Arc.BackToTop`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/back-to-top
- Canonical markdown: https://awaui.com/arc/components/back-to-top.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/back-to-top (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need floating return-to-top trigger that appears once scroll offset passes a threshold.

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
new BackToTop
{
    ScrollController = scroller,
    Threshold = 140,
    ShowProgress = true,
    SmoothScroll = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Fixed` | `bool` | `false` | `set` | `configuration` | Uses viewport-fixed positioning when true; container-absolute positioning when false (default false). |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional short label rendered next to the upward arrow (turns the circle into a pill). |
| `Placement` | `BackToTopPlacement` | `BottomRight` | `set` | `configuration` | Corner anchor: BottomRight, BottomLeft, TopRight, TopLeft. |
| `ScrollController` | `ScrollController?` | `null` | `set` | `configuration` | Direct scroll controller observed with zero parent rebuilds and spring return. |
| `ScrollOffset` | `double` | `0` | `set` | `configuration` | Manual vertical scroll position when ScrollController is null. |
| `ShowProgress` | `bool` | `false` | `set` | `configuration` | Displays a subtle circular accent scroll-progress ring around icon-only buttons when bound to ScrollController (default false). |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Control size scale (default Medium). |
| `SmoothScroll` | `bool` | `true` | `set` | `configuration` | Uses smooth spring physics when scrolling ScrollController back to top (default true). |
| `Threshold` | `double` | `200` | `set` | `configuration` | Offset above which the trigger appears. |
| `Visible` | `bool?` | `null` | `set` | `configuration` | Optional explicit visibility override. When null, computed from scroll offset vs Threshold. |
| `OnScrollToTop` | `Action?` | `null` | `set` | `callback` | Callback invoked when activated. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the button. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BackToTopPlacement` (enum)

Corner of a scroll container or viewport where BackToTop sits.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `BottomRight` | `` | `0` |  |
| `BottomLeft` | `` | `1` |  |
| `TopRight` | `` | `2` |  |
| `TopLeft` | `` | `3` |  |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

Floating action button that appears once scroll offset passes Threshold and smoothly springs back to top when clicked. Supports direct ScrollController attachment (zero parent rebuilds while scrolling), optional circular scroll-progress ring, and smooth interruptible spring return.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Floating action button that appears once scroll offset passes Threshold and smoothly springs back to top when clicked.
- Supports direct ScrollController attachment (zero parent rebuilds while scrolling), optional circular scroll-progress ring, and smooth interruptible spring return.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live scroll feed, progress ring & spring return

Bind directly to a ScrollController for zero-rebuild scroll tracking, a live circular accent progress ring, and interruptible spring smooth scroll back to top.

````csharp
new BackToTop
{
    ScrollController = scroller,
    Threshold = 140,
    ShowProgress = true,
    SmoothScroll = true,
};
````

### Corner placements & sizes

Anchor to BottomRight, BottomLeft, or TopRight and choose icon-only or labeled pills.

````csharp
new BackToTop { Visible = true, Placement = BackToTopPlacement.BottomLeft, Size = ControlSize.Small };
new BackToTop { Visible = true, Placement = BackToTopPlacement.BottomRight, Label = "Back to top" };
````

## Related

- [Cyclic panel](https://awaui.com/arc/components/cyclic-panel.md): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](https://awaui.com/arc/components/full-screen-panel.md): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](https://awaui.com/arc/components/sticky.md): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](https://awaui.com/arc/components/tile-panel.md): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](https://awaui.com/arc/components/waterfall-panel.md): Multi-column masonry layout placing variable-height items into the shortest column.

## Source and validation

- `src/AwA.Arc.Primitives/Layout/BackToTop.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
