# Orbit menu

> Radial orbital command wheel with spring-deployed actions.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.OrbitMenu`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/orbit-menu
- Canonical markdown: https://awaui.com/arc/components/orbit-menu.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need radial orbital command wheel with spring-deployed actions.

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

new OrbitMenu();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Announces` | `bool` | `true` | `set` | `configuration` | Whether confirmations are announced through a polite live region (default true). |
| `CancelText` | `string` | `"Release to cancel"` | `set` | `configuration` | Pill hint shown while dragging away from all actions. |
| `CloseOnOutsideClick` | `bool` | `true` | `set` | `configuration` | Whether pressing outside an open arc closes it automatically (default true). |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state when IsOpen is uncontrolled. |
| `DirectionDegrees` | `double` | `-90` | `set` | `configuration` | Direction the arc faces in degrees clockwise from right (default -90: straight up). |
| `IsDisabled` | `bool` | `false` | `set` | `configuration` | Disables the trigger and closes any open arc (opacity 0.45). |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Controlled open state. Leave null for uncontrolled open/close state. |
| `Label` | `string` | `"Actions"` | `set` | `configuration` | Accessible name of the trigger and menu; also shown in the pill when open with no target. |
| `Radius` | `float` | `104` | `set` | `configuration` | Distance from trigger center to each action's resting center in px (default 104). |
| `SpreadDegrees` | `double` | `150` | `set` | `configuration` | Angular span of the arc in degrees (default 150; 360 spreads evenly round a full ring). |
| `Actions` | `IReadOnlyList<OrbitMenuAction>?` | `null` | `set` | `data` | Actions arrayed along the orbit arc. |
| `OnActionInvoked` | `Action<OrbitMenuAction, int>?` | `null` | `set` | `callback` | Invoked when an action fires via release, click, or keyboard. |
| `OnOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever the arc opens or closes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `OrbitMenuAction` (class)

One radial quick action inside OrbitMenu.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible name of the trigger and menu; also shown in the pill when open with no target. |
| `DoneText` | `string?` | `` | Text data supplied by the consuming application. |
| `Glyph` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Tone` | `OrbitMenuActionTone` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsVisible` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Command` | `ICommand?` | `` | Structured data supplied by the consuming application. |
| `CommandParameter` | `object?` | `` | Structured data supplied by the consuming application. |
| `Tag` | `object?` | `` | Structured data supplied by the consuming application. |

### `OrbitMenuActionTone` (enum)

Semantic tone for an OrbitMenuAction.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` | Foreground neutral ink and inverted lens. |
| `Danger` | `` | `1` | Danger semantic color and danger-tinted lens for destructive actions. |

## Implementation notes

Quick actions for one object, arrayed on an arc around a round trigger: press and drag in an action's angular sector and release to fire it, or tap to keep the arc open for hover and click. Features staggered swirling deployment with launch blur, quartic magnetic pull and growth, an arc-gliding selection lens, a 3-line morphing trigger glyph (ellipsis ↔ close ↔ check), and a frosted-glass label pill with springing width and BlurSwap text — all rendered on DrawingSurface with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Radial orbital command wheel with spring-deployed actions.
- Features staggered swirling deployment with launch blur, quartic magnetic pull and growth, an arc-gliding selection lens, a 3-line morphing trigger glyph (ellipsis ↔ close ↔ check), and a frosted-glass label pill with springing width and BlurSwap text — all rendered on DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Quick actions for one object, arrayed on an arc around a round trigger: press and drag in an action's angular sector and release to fire it, or tap to keep the arc open for hover and click.

## Performance

- Features staggered swirling deployment with launch blur, quartic magnetic pull and growth, an arc-gliding selection lens, a 3-line morphing trigger glyph (ellipsis ↔ close ↔ check), and a frosted-glass label pill with springing width and BlurSwap text — all rendered on DrawingSurface with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### OrbitMenu

Radial orbital command wheel with spring-deployed actions.

````csharp
using AwA.Arc.Special;

new OrbitMenu();
````

## Related

- [Action morph](https://awaui.com/arc/components/action-morph.md): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](https://awaui.com/arc/components/gooey-menu.md): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](https://awaui.com/arc/components/liquid-tab-bar.md): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](https://awaui.com/arc/components/magnify-dock.md): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](https://awaui.com/arc/components/morph-nav.md): Navigation capsule morphing cleanly between active routes.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/OrbitMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
