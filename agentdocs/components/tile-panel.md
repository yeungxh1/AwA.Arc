# Tile panel

> Bento dashboard grid supporting per-tile column and row spans.

## Identity

- Kind: `component`
- Section / category: `Components` / `Layout`
- Class: `AwA.Arc.TilePanel`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/tile-panel
- Canonical markdown: https://awaui.com/arc/components/tile-panel.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/tile-panel (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need bento dashboard grid supporting per-tile column and row spans.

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
new TilePanel
{
    Columns = 4,
    RowHeight = 76f,
    Dense = true,
    AnimateLayout = true,
    Tiles =
    [
        new("hero", heroTile, ColumnSpan: 2, RowSpan: 2),
        new("cpu", cpuTile),
        new("mem", memTile),
        new("net", netTile, ColumnSpan: 2),
    ],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateLayout` | `bool` | `true` | `set` | `configuration` | Enables smooth 2D FLIP spring animation when columns, spans, or tiles change (default true). |
| `Columns` | `int` | `4` | `set` | `configuration` | Total grid columns. |
| `Dense` | `bool` | `true` | `set` | `configuration` | Enables dense CSS grid packing (`grid-auto-flow: dense`) to fill gaps left by multi-span tiles (default true). |
| `Gap` | `float` | `12` | `set` | `configuration` | Gap in logical pixels between tiles (default 12). |
| `RowHeight` | `float` | `104` | `set` | `configuration` | Base row height in logical pixels (default 104). |
| `Tiles` | `IReadOnlyList<TileItem>?` | `null` | `set` | `data` | Tiles with ColumnSpan and RowSpan. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Fallback plain child nodes (each treated as a 1×1 tile when Tiles is null). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the grid container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TileItem` (record)

Grid tile descriptor with explicit column and row spans for TilePanel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Content` | `Node` | `` | Structured data supplied by the consuming application. |
| `ColumnSpan` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowSpan` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Bento / dashboard tile grid panel arranging children or TileItem cards across a configurable column grid with dense packing (`grid-auto-flow: dense`), per-tile column/row spans, and zero-rebuild 2D FLIP spring reflow on layout changes.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Bento / dashboard tile grid panel arranging children or TileItem cards across a configurable column grid with dense packing (`grid-auto-flow: dense`), per-tile column/row spans, and zero-rebuild 2D FLIP spring reflow on layout changes.

## Responsive and platform behavior

- Bento / dashboard tile grid panel arranging children or TileItem cards across a configurable column grid with dense packing (`grid-auto-flow: dense`), per-tile column/row spans, and zero-rebuild 2D FLIP spring reflow on layout changes.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Dense bento dashboard with 2D FLIP spring reflow

Switch column counts, toggle dense packing, or shuffle tiles to watch multi-span bento cards glide smoothly into place without gaps.

````csharp
new TilePanel
{
    Columns = 4,
    RowHeight = 76f,
    Dense = true,
    AnimateLayout = true,
    Tiles =
    [
        new("hero", heroTile, ColumnSpan: 2, RowSpan: 2),
        new("cpu", cpuTile),
        new("mem", memTile),
        new("net", netTile, ColumnSpan: 2),
    ],
};
````

### Compact 3-column command tiles

Pair smaller RowHeight and Gap for start-screen shortcut launchers.

````csharp
new TilePanel { Columns = 3, RowHeight = 68f, Gap = 10f, Tiles = shortcutTiles };
````

## Related

- [Back to top](https://awaui.com/arc/components/back-to-top.md): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](https://awaui.com/arc/components/cyclic-panel.md): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](https://awaui.com/arc/components/full-screen-panel.md): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](https://awaui.com/arc/components/sticky.md): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Waterfall panel](https://awaui.com/arc/components/waterfall-panel.md): Multi-column masonry layout placing variable-height items into the shortest column.

## Source and validation

- `src/AwA.Arc.Primitives/Layout/TilePanel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
