# Title bar

> Custom window header bar with icon, subtitle, actions and caption buttons.

## Identity

- Kind: `component`
- Section / category: `Components` / `Content & window`
- Class: `AwA.Arc.TitleBar`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/title-bar
- Canonical markdown: https://awaui.com/arc/components/title-bar.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/title-bar (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need custom window header bar with icon, subtitle, actions and caption buttons.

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
new TitleBar
{
    Title = "AwA.Arc Workbench",
    Subtitle = "main · synced",
    Icon = ArcIcons.Layers,
    CenterContent = commandPill,
    CaptionStyle = WindowCaptionStyle.Windows,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | `set` | `configuration` | Windows or MacOS button styling. |
| `Compact` | `bool` | `false` | `set` | `configuration` | Compact height variant (36px vs 44px). |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional leading icon glyph. |
| `IsMaximized` | `bool` | `false` | `set` | `configuration` | Whether the host window is currently maximized. |
| `ShowCaptionButtons` | `bool` | `true` | `set` | `configuration` | Shows the window caption buttons (default true). |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Optional secondary subtitle or document path. |
| `Title` | `string` | `""` | `set` | `configuration` | Primary window title. |
| `Actions` | `NodeList?` | `null` | `set` | `slot` | Optional trailing action nodes rendered before right-side caption buttons. |
| `CenterContent` | `Node?` | `null` | `set` | `slot` | Optional center slot (e.g. search trigger or tab strip). |
| `Leading` | `Node?` | `null` | `set` | `slot` | Optional custom leading slot rendered before the title. |
| `OnClose` | `Action?` | `null` | `set` | `callback` | Invoked when Close is clicked. |
| `OnMaximizeRestore` | `Action?` | `null` | `set` | `callback` | Invoked when Maximize or Restore is clicked. |
| `OnMinimize` | `Action?` | `null` | `set` | `callback` | Invoked when Minimize is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the title bar. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WindowCaptionStyle` (enum)

Platform chrome style for WindowCaptionButtons.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Windows` | `` | `0` |  |
| `MacOS` | `` | `1` |  |

## Implementation notes

Custom window title bar with leading icon/slot, title &amp; subtitle, optional centered content slot, trailing action controls, and integrated WindowCaptionButtons.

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

### Windows & macOS application title bars

Compose Icon, Title, Subtitle, CenterContent command bar, trailing Actions, and platform caption buttons.

````csharp
new TitleBar
{
    Title = "AwA.Arc Workbench",
    Subtitle = "main · synced",
    Icon = ArcIcons.Layers,
    CenterContent = commandPill,
    CaptionStyle = WindowCaptionStyle.Windows,
};
````

### Maximized & borderless tool headers

Toggle IsMaximized to switch the maximize glyph to restore, or hide caption buttons for embedded panels.

````csharp
new TitleBar { Title = "Maximized Editor", IsMaximized = true };
new TitleBar { Title = "Embedded Inspector", ShowCaptionButtons = false, Compact = true };
````

## Related

- [Arc window](https://awaui.com/arc/components/arc-window.md): Desktop window shell combining TitleBar, sidebar, viewport body and status bar.
- [Window caption buttons](https://awaui.com/arc/components/window-caption-buttons.md): Minimize, maximize/restore and close controls in Windows or macOS style.

## Source and validation

- `src/AwA.Arc.Primitives/Content/TitleBar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
