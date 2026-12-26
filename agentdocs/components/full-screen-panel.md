# Full screen panel

> Container that expands into a full-viewport portal overlay with Escape exit.

## Identity

- Kind: `component`
- Section / category: `Components` / `Layout`
- Class: `AwA.Arc.FullScreenPanel`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/full-screen-panel
- Canonical markdown: https://awaui.com/arc/components/full-screen-panel.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/full-screen-panel (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need container that expands into a full-viewport portal overlay with Escape exit.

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
new FullScreenPanel
{
    Title = "Cluster Telemetry Canvas",
    Mode = FullScreenMode.Overlay,
    IsFullScreen = expanded,
    FullScreenChanged = v => expanded = v,
    ExitOnEscape = true,
    Children = [canvasContent],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultFullScreen` | `bool` | `false` | `set` | `configuration` | Initial uncontrolled full-screen state. |
| `ExitOnEscape` | `bool` | `true` | `set` | `configuration` | Restores inline layout when pressing Escape. |
| `FullScreenClass` | `string?` | `null` | `set` | `configuration` | Optional Tailwind classes merged onto the expanded full-screen surface. |
| `IsFullScreen` | `bool?` | `null` | `set` | `configuration` | Controlled full-screen state. |
| `Mode` | `FullScreenMode` | `Overlay` | `set` | `configuration` | Overlay or Viewport presentation mode. |
| `ShowEscapeHint` | `bool` | `true` | `set` | `configuration` | Shows an `Esc` shortcut hint beside the exit button while expanded (default true). |
| `ShowToggleButton` | `bool` | `true` | `set` | `configuration` | Shows the built-in Enter/Exit full-screen toggle button (default true). |
| `Title` | `string?` | `null` | `set` | `configuration` | Header label shown beside the full-screen toggle. |
| `HeaderActions` | `NodeList?` | `null` | `set` | `slot` | Optional extra action nodes rendered beside the toggle button in the header bar. |
| `FullScreenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when full-screen mode changes. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Content rendered inside the panel. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the inline panel container (and its placeholder when expanded). |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `FullScreenMode` (enum)

Presentation mode when FullScreenPanel enters full screen.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Overlay` | `` | `0` |  |
| `Viewport` | `` | `1` |  |

## Implementation notes

Container panel that expands its content seamlessly into a full-viewport overlay portal with a built-in toggle button, footprint-preserving placeholder, smooth zero-rebuild FLIP spring expansion from the inline card geometry, and global Escape key exit.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Container panel that expands its content seamlessly into a full-viewport overlay portal with a built-in toggle button, footprint-preserving placeholder, smooth zero-rebuild FLIP spring expansion from the inline card geometry, and global Escape key exit.

## Responsive and platform behavior

- Container that expands into a full-viewport portal overlay with Escape exit.
- Container panel that expands its content seamlessly into a full-viewport overlay portal with a built-in toggle button, footprint-preserving placeholder, smooth zero-rebuild FLIP spring expansion from the inline card geometry, and global Escape key exit.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### FLIP morph expandable analytics stage

Click Full screen to morph smoothly from the inline card into the viewport overlay or blurred backdrop stage; press Escape to restore.

````csharp
new FullScreenPanel
{
    Title = "Cluster Telemetry Canvas",
    Mode = FullScreenMode.Overlay,
    IsFullScreen = expanded,
    FullScreenChanged = v => expanded = v,
    ExitOnEscape = true,
    Children = [canvasContent],
};
````

### Viewport mode container

Use FullScreenMode.Viewport to expand inside a framed viewport overlay with blurred backdrop scrim.

````csharp
new FullScreenPanel { Title = "SQL Query Inspector", Mode = FullScreenMode.Viewport, Children = [queryNode] };
````

## Related

- [Back to top](https://awaui.com/arc/components/back-to-top.md): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](https://awaui.com/arc/components/cyclic-panel.md): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Sticky](https://awaui.com/arc/components/sticky.md): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](https://awaui.com/arc/components/tile-panel.md): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](https://awaui.com/arc/components/waterfall-panel.md): Multi-column masonry layout placing variable-height items into the shortest column.

## Source and validation

- `src/AwA.Arc.Primitives/Layout/FullScreenPanel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
