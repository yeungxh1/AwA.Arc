# Gooey menu

> Liquid-fused floating action menu fanning sub-items.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.GooeyMenu`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/gooey-menu
- Canonical markdown: https://awaui.com/arc/components/gooey-menu.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need liquid-fused floating action menu fanning sub-items.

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

new GooeyMenu();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseOnInvoke` | `bool` | `true` | `set` | `configuration` | Whether invoking an action closes the menu automatically (default true). |
| `CloseOnOutsideClick` | `bool` | `true` | `set` | `configuration` | Whether clicking outside an open menu closes it automatically (default true). |
| `DangerColor` | `Color?` | `null` | `set` | `configuration` | Optional fill override for danger-marked action bubbles (defaults to theme Danger). |
| `DangerForeground` | `Color?` | `null` | `set` | `configuration` | Optional stroke override for glyphs inside danger bubbles (defaults to theme Background). |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state when IsOpen is uncontrolled. |
| `Direction` | `GooeyMenuDirection` | `GooeyMenuDirection.Right` | `set` | `configuration` | Direction in which action bubbles bud out from the trigger. |
| `Gap` | `float` | `14` | `set` | `configuration` | Edge-to-edge gap between resting bubbles in px (default 14). |
| `IsDisabled` | `bool` | `false` | `set` | `configuration` | Disables the trigger and all action bubbles. |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Controlled open state. Leave null for uncontrolled open/close state. |
| `IsRtl` | `bool` | `false` | `set` | `configuration` | Right-to-left reading direction override (flips LabelSide Start / End). |
| `Label` | `string` | `"Quick actions"` | `set` | `configuration` | Accessible name of the trigger button and menu. |
| `LabelSide` | `GooeyMenuLabelSide` | `GooeyMenuLabelSide.End` | `set` | `configuration` | Side on which floating labels appear for vertical menus (Up or Down). |
| `LiquidColor` | `Color?` | `null` | `set` | `configuration` | Optional fill override for the liquid trigger, action bubbles, and metaball bridges (defaults to theme Accent). |
| `LiquidForeground` | `Color?` | `null` | `set` | `configuration` | Optional stroke override for glyphs inside normal liquid bubbles (defaults to theme AccentForeground). |
| `LiquidHoverColor` | `Color?` | `null` | `set` | `configuration` | Optional fill override for the closed trigger on pointer hover (defaults to theme AccentStrong). |
| `Size` | `float?` | `null` | `set` | `configuration` | Optional alias for TriggerSize matching official Arc's `Size` property. |
| `TriggerGlyph` | `SvgDocument?` | `null` | `set` | `configuration` | Optional 24x24 stroked trigger glyph; defaults to Plus and rotates 45 degrees when open. |
| `TriggerSize` | `float` | `56` | `set` | `configuration` | Diameter of the round trigger button in px (default 56). Action bubbles are 80% of this size. |
| `Items` | `IReadOnlyList<GooeyMenuItem>?` | `null` | `set` | `data` | Actions displayed as budding bubbles (first item sits nearest the trigger). |
| `OnItemInvoked` | `Action<GooeyMenuItem, int>?` | `null` | `set` | `callback` | Invoked when an action bubble is activated by click, tap, label click, keyboard, or shortcut. |
| `OnOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever the menu opens or closes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GooeyMenuDirection` (enum)

Direction in which GooeyMenu action bubbles bud from the trigger.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Up` | `` | `0` | Bubbles bud upward from the trigger (the first sits just above it). |
| `Down` | `` | `1` | Bubbles bud downward from the trigger (the first sits just below it). |
| `Left` | `` | `2` | Bubbles bud to the left of the trigger (the first sits just to its left). |
| `Right` | `` | `3` | Bubbles bud to the right of the trigger (the first sits just to its right). |

### `GooeyMenuItem` (class)

One budding action bubble inside GooeyMenu: a stroked glyph, a label pill (also its accessible name), an optional single-character shortcut key, optional ICommand, danger tone, enabled and visible flags.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible name of the trigger button and menu. |
| `Glyph` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `IsDanger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsVisible` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Command` | `ICommand?` | `` | Structured data supplied by the consuming application. |
| `CommandParameter` | `object?` | `` | Structured data supplied by the consuming application. |
| `Tag` | `object?` | `` | Structured data supplied by the consuming application. |

### `GooeyMenuLabelSide` (enum)

Side where vertical GooeyMenu places its floating label pills.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` | Before the bubbles in reading direction (left in left-to-right layouts). |
| `End` | `` | `1` | After the bubbles in reading direction (right in left-to-right layouts). |

## Implementation notes

A floating action button whose actions bud off it like liquid droplets with analytical tangent-continuous cubic-Bezier metaball bridges, pinch off cleanly as surface tension breaks, and merge back in as one pull on close. Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.

## Accessibility and interaction

- Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.

## Motion

- Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.

## Responsive and platform behavior

- Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### GooeyMenu

Liquid-fused floating action menu fanning sub-items.

````csharp
using AwA.Arc.Special;

new GooeyMenu();
````

## Related

- [Action morph](https://awaui.com/arc/components/action-morph.md): Morphing toolbar pill expanding from icon into contextual actions.
- [Liquid tab bar](https://awaui.com/arc/components/liquid-tab-bar.md): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](https://awaui.com/arc/components/magnify-dock.md): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](https://awaui.com/arc/components/morph-nav.md): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](https://awaui.com/arc/components/orbit-menu.md): Radial orbital command wheel with spring-deployed actions.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/GooeyMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
