# Magnify dock

> macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.MagnifyDock`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/magnify-dock
- Canonical markdown: https://awaui.com/arc/components/magnify-dock.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new MagnifyDock();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Gap` | `float` | `8` | `set` | `configuration` | Horizontal space between icons, in px (default 8). |
| `ItemSize` | `float` | `48` | `set` | `configuration` | Side length of an icon at rest, in px (default 48). |
| `Label` | `string` | `"Dock"` | `set` | `configuration` | Accessible toolbar name for the dock (default "Dock"). |
| `Magnification` | `double` | `1.8` | `set` | `configuration` | Peak scale directly under the lens (default 1.8; 1 disables magnification). |
| `MarksLaunched` | `bool` | `true` | `set` | `configuration` | Whether launching an icon marks it running with a dot beneath it (default true). |
| `NoBackdrop` | `bool` | `false` | `set` | `configuration` | When true, disables compositor backdrop blur and paints a translucent fallback shelf. |
| `Reach` | `double` | `150` | `set` | `configuration` | Distance from the lens centre over which icons grow, in px (default 150). |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | When true, renders an opaque raised shelf with a plain border and no glass sheen. |
| `ShelfPadding` | `float` | `8` | `set` | `configuration` | Padding between the frosted shelf edge and the icons, in px (default 8). |
| `Items` | `IReadOnlyList<MagnifyDockItem>?` | `null` | `set` | `data` | Dock entries (icons and optional divider separators). Uses the 8-app default dock when null or empty. |
| `OnItemLaunched` | `Action<MagnifyDockItem, int>?` | `null` | `set` | `callback` | Raised when an icon is launched by click, tap, Enter, Space, or Launch. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root dock element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `MagnifyDockItem` (class)

One app launcher entry (or divider separator when IsSeparator is true) inside MagnifyDock.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible toolbar name for the dock (default "Dock"). |
| `Glyph` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `AccentColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `ForegroundColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `IsRunning` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Content` | `Node?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave under the pointer or keyboard focus (matching `TKCode.Arc.MagnifyDock` and `MagnifyDockModel`), with a dynamically expanding frosted-glass shelf (DrawBackdrop + 1px specular rim), bottom-anchored icon scaling &amp; reflow, spring-animated 3-hop launch bounce, floating tooltip pill, running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated with ZERO per-frame DOM rebuilds via DrawingSurface and imperative SetVisualOverride (no per-frame style strings, cascade or layout).

## Accessibility and interaction

- A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave under the pointer or keyboard focus (matching `TKCode.Arc.MagnifyDock` and `MagnifyDockModel`), with a dynamically expanding frosted-glass shelf (DrawBackdrop + 1px specular rim), bottom-anchored icon scaling &amp; reflow, spring-animated 3-hop launch bounce, floating tooltip pill, running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated with ZERO per-frame DOM rebuilds via DrawingSurface and imperative SetVisualOverride (no per-frame style strings, cascade or layout).

## Motion

- A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave under the pointer or keyboard focus (matching `TKCode.Arc.MagnifyDock` and `MagnifyDockModel`), with a dynamically expanding frosted-glass shelf (DrawBackdrop + 1px specular rim), bottom-anchored icon scaling &amp; reflow, spring-animated 3-hop launch bounce, floating tooltip pill, running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated with ZERO per-frame DOM rebuilds via DrawingSurface and imperative SetVisualOverride (no per-frame style strings, cascade or layout).

## Responsive and platform behavior

- A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave under the pointer or keyboard focus (matching `TKCode.Arc.MagnifyDock` and `MagnifyDockModel`), with a dynamically expanding frosted-glass shelf (DrawBackdrop + 1px specular rim), bottom-anchored icon scaling &amp; reflow, spring-animated 3-hop launch bounce, floating tooltip pill, running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated with ZERO per-frame DOM rebuilds via DrawingSurface and imperative SetVisualOverride (no per-frame style strings, cascade or layout).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### MagnifyDock

macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.

````csharp
using AwA.Arc.Special;

new MagnifyDock();
````

## Related

- [Action morph](https://awaui.com/arc/components/action-morph.md): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](https://awaui.com/arc/components/gooey-menu.md): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](https://awaui.com/arc/components/liquid-tab-bar.md): Fluid spring-interpolated tab bar with gliding indicator.
- [Morph nav](https://awaui.com/arc/components/morph-nav.md): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](https://awaui.com/arc/components/orbit-menu.md): Radial orbital command wheel with spring-deployed actions.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MagnifyDock.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
