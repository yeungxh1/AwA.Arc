# Cyclic panel

> Seamless looping panel cycling items end-to-end across fixed viewport slots.

## Identity

- Kind: `component`
- Section / category: `Components` / `Layout`
- Class: `AwA.Arc.CyclicPanel`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/cyclic-panel
- Canonical markdown: https://awaui.com/arc/components/cyclic-panel.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/cyclic-panel (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need seamless looping panel cycling items end-to-end across fixed viewport slots.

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
new CyclicPanel
{
    VisibleItemCount = 3,
    EnableSwipe = true,
    AnimateTransitions = true,
    Offset = offset,
    OffsetChanged = i => offset = i,
    Items = featureTiles,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnimateTransitions` | `bool` | `true` | `set` | `configuration` | Enables smooth spring slide animation on transitions (default true). |
| `DefaultOffset` | `int` | `0` | `set` | `configuration` | Initial uncontrolled offset (default 0). |
| `EnableSwipe` | `bool` | `true` | `set` | `configuration` | Allows pointer drag/swipe gestures across the track (default true). |
| `EnableWheel` | `bool` | `false` | `set` | `configuration` | Allows mouse wheel stepping over the track (default false). |
| `Offset` | `int?` | `null` | `set` | `configuration` | Controlled leading item index (automatically wrapped into `[0, Items.Count)`). |
| `Orientation` | `CyclicOrientation` | `Horizontal` | `set` | `configuration` | Horizontal or Vertical layout direction. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Shows previous/next wrap controls. |
| `Spacing` | `float` | `8` | `set` | `configuration` | Gap in logical pixels between adjacent slots (default 8). |
| `VisibleItemCount` | `int` | `3` | `set` | `configuration` | Number of simultaneously visible slots. |
| `Items` | `IReadOnlyList<Node>` | `[]` | `set` | `slot` | Nodes looped seamlessly without a seam. |
| `OffsetChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked when the leading item index changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CyclicOrientation` (enum)

Scroll axis for CyclicPanel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Horizontal` | `` | `0` |  |
| `Vertical` | `` | `1` |  |

## Implementation notes

Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again, displaying VisibleItemCount equal slots with zero-rebuild spring sliding physics, pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.

## Accessibility and interaction

- Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again, displaying VisibleItemCount equal slots with zero-rebuild spring sliding physics, pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.

## Motion

- Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again, displaying VisibleItemCount equal slots with zero-rebuild spring sliding physics, pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.

## Responsive and platform behavior

- Seamless looping panel cycling items end-to-end across fixed viewport slots.
- Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again, displaying VisibleItemCount equal slots with zero-rebuild spring sliding physics, pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Seamless wrap-around spring carousel with swipe

Drag horizontally or click arrows to slide endlessly past the last item into the first with zero-rebuild spring physics and off-edge wrap buffers.

````csharp
new CyclicPanel
{
    VisibleItemCount = 3,
    EnableSwipe = true,
    AnimateTransitions = true,
    Offset = offset,
    OffsetChanged = i => offset = i,
    Items = featureTiles,
};
````

### Vertical cyclic slot strip

Switch Orientation = Vertical for endless schedule or notification rollers.

````csharp
new CyclicPanel
{
    Orientation = CyclicOrientation.Vertical,
    VisibleItemCount = 3,
    Items = scheduleCards,
};
````

## Related

- [Back to top](https://awaui.com/arc/components/back-to-top.md): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Full screen panel](https://awaui.com/arc/components/full-screen-panel.md): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](https://awaui.com/arc/components/sticky.md): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](https://awaui.com/arc/components/tile-panel.md): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](https://awaui.com/arc/components/waterfall-panel.md): Multi-column masonry layout placing variable-height items into the shortest column.

## Source and validation

- `src/AwA.Arc.Primitives/Layout/CyclicPanel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
