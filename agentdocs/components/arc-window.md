# Arc window

> Desktop window shell combining TitleBar, sidebar, viewport body and status bar.

## Identity

- Kind: `component`
- Section / category: `Components` / `Content & window`
- Class: `AwA.Arc.ArcWindow`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/arc-window
- Canonical markdown: https://awaui.com/arc/components/arc-window.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/arc-window (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need desktop window shell combining TitleBar, sidebar, viewport body and status bar.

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
new ArcWindow
{
    Title = "AwA.Arc Studio",
    Subtitle = "MainWorkspace.slnx",
    Icon = ArcIcons.Layers,
    CaptionStyle = WindowCaptionStyle.MacOS,
    Sidebar = sidebarNode,
    StatusBar = statusNode,
    Children = [workspaceView],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | `set` | `configuration` | Windows icons or macOS traffic lights. |
| `DefaultWindowState` | `ArcWindowState` | `ArcWindowState.Normal` | `set` | `configuration` | Initial uncontrolled window state (default Normal). |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon displayed in the title bar. |
| `ShowTitleBar` | `bool` | `true` | `set` | `configuration` | Shows the built-in TitleBar (default true). |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Optional subtitle shown beside the title. |
| `Title` | `string` | `"Arc Window"` | `set` | `configuration` | Window title displayed in the title bar. |
| `WindowState` | `ArcWindowState?` | `Normal` | `set` | `configuration` | Normal, Maximized, Minimized, or Closed. |
| `Sidebar` | `Node?` | `null` | `set` | `slot` | Optional left navigation sidebar slot. |
| `StatusBar` | `Node?` | `null` | `set` | `slot` | Optional bottom status bar slot. |
| `TitleBarActions` | `NodeList?` | `null` | `set` | `slot` | Optional custom title bar actions rendered in the header. |
| `TitleBarCenter` | `Node?` | `null` | `set` | `slot` | Optional title bar center content. |
| `WindowStateChanged` | `Action<ArcWindowState>?` | `null` | `set` | `callback` | Invoked when the window state changes (minimize, maximize/restore, close). |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Main window content nodes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer window frame. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcWindowState` (enum)

Chrome display state for ArcWindow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Normal` | `` | `0` |  |
| `Maximized` | `` | `1` |  |
| `Minimized` | `` | `2` |  |
| `Closed` | `` | `3` |  |

### `WindowCaptionStyle` (enum)

Platform chrome style for WindowCaptionButtons.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Windows` | `` | `0` |  |
| `MacOS` | `` | `1` |  |

## Implementation notes

Framed Arc desktop application window shell combining TitleBar, optional sidebar, scrollable content body, and optional status bar footer with minimize/maximize/close state transitions.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Framed Arc desktop application window shell combining TitleBar, optional sidebar, scrollable content body, and optional status bar footer with minimize/maximize/close state transitions.

## Responsive and platform behavior

- Desktop window shell combining TitleBar, sidebar, viewport body and status bar.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Complete desktop application window chrome

Switch between Windows and macOS caption styles and test Minimize / Maximize / Restore state transitions live.

````csharp
new ArcWindow
{
    Title = "AwA.Arc Studio",
    Subtitle = "MainWorkspace.slnx",
    Icon = ArcIcons.Layers,
    CaptionStyle = WindowCaptionStyle.MacOS,
    Sidebar = sidebarNode,
    StatusBar = statusNode,
    Children = [workspaceView],
};
````

### Minimal macOS document window

Omit Sidebar for clean single-document editors or preview windows.

````csharp
new ArcWindow
{
    Title = "DesignTokens.md",
    CaptionStyle = WindowCaptionStyle.MacOS,
    Children = [documentBody],
};
````

## Related

- [Title bar](https://awaui.com/arc/components/title-bar.md): Custom window header bar with icon, subtitle, actions and caption buttons.
- [Window caption buttons](https://awaui.com/arc/components/window-caption-buttons.md): Minimize, maximize/restore and close controls in Windows or macOS style.

## Source and validation

- `src/AwA.Arc.Primitives/Content/ArcWindow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
