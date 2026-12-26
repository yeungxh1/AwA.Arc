# Tool dock

> Floating studio tool palette with active tool indicator.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.ToolDock`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/tool-dock
- Canonical markdown: https://awaui.com/arc/components/tool-dock.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need floating studio tool palette with active tool indicator.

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

new ToolDock();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CanReorder` | `bool` | `false` | `set` | `configuration` | Whether users can reorder slots by dragging along the dock or pressing Alt + Arrow keys. |
| `CloseOnOutsideClick` | `bool` | `true` | `set` | `configuration` | Whether clicking outside the dock closes an open group tray (default true). |
| `Label` | `string` | `"Tools"` | `set` | `configuration` | Accessible toolbar name for the dock (default "Tools"). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the active ArcThemeManager motion level). |
| `Orientation` | `ToolDockOrientation` | `ToolDockOrientation.Horizontal` | `set` | `configuration` | Bar orientation: Horizontal (official default) or Vertical. |
| `SelectedValue` | `string?` | `null` | `set` | `configuration` | Controlled selected tool or group member value. When null, selection is managed internally. |
| `Items` | `IReadOnlyList<ToolDockItem>?` | `null` | `set` | `data` | Dock entries (single tools and/or expandable groups). Uses the default 6-tool canvas dock when null or empty. |
| `OnReorder` | `Action<int, int>?` | `null` | `set` | `callback` | Raised when a slot moves from `oldIndex` to `newIndex`. |
| `OnReordered` | `Action<ToolDockItem, int, int>?` | `null` | `set` | `callback` | Raised when a slot moves (`item`, `oldIndex`, `newIndex`). |
| `OnSelect` | `Action<ToolDockItem>?` | `null` | `set` | `callback` | Raised when a tool or group member is chosen by pointer or keyboard (even if already selected). |
| `OnSelectionChanged` | `Action<string, string>?` | `null` | `set` | `callback` | Raised when the effective selected value changes (`oldValue`, `newValue`). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root dock element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `OrderedItems` | `IReadOnlyList<ToolDockItem>` | `not extracted` | `get` | `read-only` | Current slot order (reflects any drag or Alt+Arrow reordering). |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `ToolDockItem` (class)

One tool slot or expandable tool group inside ToolDock. With members in Members the entry is a group: its slot shows the selected member, else the one chosen last, else the first, and choosing it opens a filleted tray of members above the dock.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Accessible toolbar name for the dock (default "Tools"). |
| `Glyph` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `Badge` | `int` | `` | Numeric value supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Members` | `IReadOnlyList<ToolDockItem>` | `` | Collection data supplied by the consuming application. |
| `IsGroup` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ToolDockOrientation` (enum)

Orientation of a ToolDock bar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Horizontal` | `` | `0` | Horizontal bar with group trays and floating labels opening above the dock (official default). |
| `Vertical` | `` | `1` | Vertical bar with group trays and floating labels opening to the right of the dock. |

## Implementation notes

Floating canvas tool dock with 1:1 fidelity to `TKCode.Arc.ToolDock`: a single seamless filleted bar-and-tray surface with 0.5px hairline and raised shadow, spring-gliding accent selection tint with velocity handoff, 90ms press dip &amp; 580ms release spring, dual-layer 2px blur-morph group glyph swaps, rolling tabular odometer danger badges with 2px cutout rings, 5×5px L-shaped group corner marks, floating inverted tooltip pill with shortcut keycaps and 800ms warm window, horizontal/vertical orientation, direct drag-to-reorder with neighbor FLIP springs &amp; Alt+Arrow keyboard reorder, and full Reduced/Off motion compliance — all animated with ZERO per-frame DOM rebuilds via DrawingSurface.

## Accessibility and interaction

- Floating canvas tool dock with 1:1 fidelity to `TKCode.Arc.ToolDock`: a single seamless filleted bar-and-tray surface with 0.5px hairline and raised shadow, spring-gliding accent selection tint with velocity handoff, 90ms press dip &amp; 580ms release spring, dual-layer 2px blur-morph group glyph swaps, rolling tabular odometer danger badges with 2px cutout rings, 5×5px L-shaped group corner marks, floating inverted tooltip pill with shortcut keycaps and 800ms warm window, horizontal/vertical orientation, direct drag-to-reorder with neighbor FLIP springs &amp; Alt+Arrow keyboard reorder, and full Reduced/Off motion compliance — all animated with ZERO per-frame DOM rebuilds via DrawingSurface.

## Motion

- Floating canvas tool dock with 1:1 fidelity to `TKCode.Arc.ToolDock`: a single seamless filleted bar-and-tray surface with 0.5px hairline and raised shadow, spring-gliding accent selection tint with velocity handoff, 90ms press dip &amp; 580ms release spring, dual-layer 2px blur-morph group glyph swaps, rolling tabular odometer danger badges with 2px cutout rings, 5×5px L-shaped group corner marks, floating inverted tooltip pill with shortcut keycaps and 800ms warm window, horizontal/vertical orientation, direct drag-to-reorder with neighbor FLIP springs &amp; Alt+Arrow keyboard reorder, and full Reduced/Off motion compliance — all animated with ZERO per-frame DOM rebuilds via DrawingSurface.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ToolDock

Floating studio tool palette with active tool indicator.

````csharp
using AwA.Arc.Special;

new ToolDock();
````

## Related

- [Action morph](https://awaui.com/arc/components/action-morph.md): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](https://awaui.com/arc/components/gooey-menu.md): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](https://awaui.com/arc/components/liquid-tab-bar.md): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](https://awaui.com/arc/components/magnify-dock.md): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](https://awaui.com/arc/components/morph-nav.md): Navigation capsule morphing cleanly between active routes.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ToolDock.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
