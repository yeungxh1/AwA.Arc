# Waterfall panel

> Multi-column masonry layout placing variable-height items into the shortest column.

## Identity

- Kind: `component`
- Section / category: `Components` / `Layout`
- Class: `AwA.Arc.WaterfallPanel`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/waterfall-panel
- Canonical markdown: https://awaui.com/arc/components/waterfall-panel.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/waterfall-panel (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-column masonry layout placing variable-height items into the shortest column.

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
new WaterfallPanel
{
    Columns = 3,
    Gap = 12f,
    AnimateLayout = true,
    Items = masonryCards,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateLayout` | `bool` | `true` | `set` | `configuration` | Smooth 2D FLIP spring reflow with zero per-frame rebuilds. |
| `Columns` | `int` | `3` | `set` | `configuration` | Maximum (or fixed, when MinColumnWidth is null) number of masonry columns (default 3). |
| `Gap` | `float` | `12` | `set` | `configuration` | Spacing between columns and stacked items. |
| `MinColumnWidth` | `float?` | `null` | `set` | `configuration` | Optional minimum column width in logical pixels. When positive, the panel automatically adapts its column count to the available container width up to Columns. |
| `Items` | `IReadOnlyList<WaterfallItem>?` | `null` | `set` | `data` | Items with EstimatedHeight hints for shortest-column balancing. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Fallback plain child nodes distributed round-robin when Items is null. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WaterfallItem` (record)

Item with optional estimated height hint for balanced placement in WaterfallPanel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Content` | `Node` | `` | Structured data supplied by the consuming application. |
| `EstimatedHeight` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Masonry / waterfall layout panel that distributes items greedily into the shortest column to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns (MinColumnWidth) and zero-rebuild 2D FLIP spring reflow on layout changes.

## Accessibility and interaction

- Multi-column masonry layout placing variable-height items into the shortest column.
- Masonry / waterfall layout panel that distributes items greedily into the shortest column to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns (MinColumnWidth) and zero-rebuild 2D FLIP spring reflow on layout changes.

## Motion

- Masonry / waterfall layout panel that distributes items greedily into the shortest column to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns (MinColumnWidth) and zero-rebuild 2D FLIP spring reflow on layout changes.

## Responsive and platform behavior

- Multi-column masonry layout placing variable-height items into the shortest column.
- Masonry / waterfall layout panel that distributes items greedily into the shortest column to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns (MinColumnWidth) and zero-rebuild 2D FLIP spring reflow on layout changes.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Shortest-column masonry with 2D FLIP spring reflow

Variable-height cards balance into the shortest column and glide smoothly on 2D springs when changing columns, shuffling, or inserting cards.

````csharp
new WaterfallPanel
{
    Columns = 3,
    Gap = 12f,
    AnimateLayout = true,
    Items = masonryCards,
};
````

### Compact 2-column editorial notes

Ideal for release notes, testimonials, or design inspiration boards.

````csharp
new WaterfallPanel { Columns = 2, Gap = 10f, Items = noteCards };
````

## Related

- [Back to top](https://awaui.com/arc/components/back-to-top.md): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](https://awaui.com/arc/components/cyclic-panel.md): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](https://awaui.com/arc/components/full-screen-panel.md): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](https://awaui.com/arc/components/sticky.md): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](https://awaui.com/arc/components/tile-panel.md): Bento dashboard grid supporting per-tile column and row spans.

## Source and validation

- `src/AwA.Arc.Primitives/Layout/WaterfallPanel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
