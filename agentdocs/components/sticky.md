# Sticky

> Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Layout`
- Class: `AwA.Arc.Sticky`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/sticky
- Canonical markdown: https://awaui.com/arc/components/sticky.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/sticky (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.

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
new Sticky
{
    Edge = StickyEdge.Top,
    ScrollController = scroller,
    ElevateWhenStuck = true,
    Children = [headerBar],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoObserveScroll` | `bool` | `true` | `set` | `configuration` | Automatically observes the nearest scrollable ancestor when ScrollController is null (default true). |
| `Edge` | `StickyEdge` | `Top` | `set` | `configuration` | Edge to stick against: Top or Bottom. |
| `ElevateWhenStuck` | `bool` | `true` | `set` | `configuration` | Adds subtle frosted surface backdrop and shadow when stuck (default true). |
| `Enabled` | `bool` | `true` | `set` | `configuration` | Temporarily disables sticky behavior when false. |
| `IsStuck` | `bool` | `false` | `set` | `configuration` | External stuck override controlling elevated styling (OR'd with automatic scroll detection). |
| `Offset` | `float` | `0` | `set` | `configuration` | Pin offset in logical pixels. |
| `ScrollController` | `ScrollController?` | `null` | `set` | `configuration` | Optional scroll container controller to observe directly for automatic stuck detection. |
| `ZIndex` | `int` | `20` | `set` | `configuration` | Stacking z-index applied while sticky (default 20). |
| `StuckChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when automatic stuck state flips. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Content rendered inside the sticky wrapper. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `StickyEdge` (enum)

Scroll edge to which Sticky pins its content.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Top` | `` | `0` |  |
| `Bottom` | `` | `1` |  |

## Implementation notes

Sticky positioning container that pins its content to the top or bottom edge of its scrolling ancestor at a configurable Offset and ZIndex, with automatic scroll-driven stuck detection (zero rebuilds between threshold crossings) and smooth Arc surface elevation.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live scrollable pinned section headers

Scroll the release feed to watch Sticky headers pin automatically with frosted backdrop blur, elevation shadow, and zero rebuilds between crossings.

````csharp
new Sticky
{
    Edge = StickyEdge.Top,
    ScrollController = scroller,
    ElevateWhenStuck = true,
    Children = [headerBar],
};
````

### Bottom sticky save bar

Pin form save/discard actions to the bottom edge using StickyEdge.Bottom.

````csharp
new Sticky { Edge = StickyEdge.Bottom, IsStuck = true, Children = [saveActionBar] };
````

## Related

- [Back to top](https://awaui.com/arc/components/back-to-top.md): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](https://awaui.com/arc/components/cyclic-panel.md): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](https://awaui.com/arc/components/full-screen-panel.md): Container that expands into a full-viewport portal overlay with Escape exit.
- [Tile panel](https://awaui.com/arc/components/tile-panel.md): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](https://awaui.com/arc/components/waterfall-panel.md): Multi-column masonry layout placing variable-height items into the shortest column.

## Source and validation

- `src/AwA.Arc.Primitives/Layout/Sticky.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
