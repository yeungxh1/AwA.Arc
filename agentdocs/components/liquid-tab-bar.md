# Liquid tab bar

> Fluid spring-interpolated tab bar with gliding indicator.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.LiquidTabBar`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/liquid-tab-bar
- Canonical markdown: https://awaui.com/arc/components/liquid-tab-bar.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need fluid spring-interpolated tab bar with gliding indicator.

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

new LiquidTabBar();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `DefaultSelectedIndex` | `int` | `0` | `set` | `configuration` | Controls the default selected index setting. |
| `DefaultSelectedValue` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's default selected value content. |
| `Labels` | `LiquidTabBarLabels` | `LiquidTabBarLabels.ActiveOnly` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `LensBackground` | `Color?` | `null` | `set` | `configuration` | Controls the lens background setting. |
| `LensColor` | `Color?` | `null` | `set` | `configuration` | Controls the lens color setting. |
| `LensForeground` | `Color?` | `null` | `set` | `configuration` | Controls the lens foreground setting. |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Controls the selected index setting. |
| `SelectedValue` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's selected value content. |
| `TrackAnchor` | `double` | `0.5` | `set` | `configuration` | Controls the track anchor setting. |
| `Items` | `IReadOnlyList<LiquidTabBarItem>?` | `null` | `set` | `data` | Items rendered or managed by the component. |
| `OnSelect` | `Action<int, LiquidTabBarItem>?` | `null` | `set` | `callback` | Invoked when the select event occurs; inspect the delegate signature for its event payload. |
| `OnSelectedValueChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked after selected value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `LiquidTabBarItem` (class)

One tab destination inside LiquidTabBar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Value` | `string?` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Glyph` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `ActiveGlyph` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `BadgeCount` | `int?` | `` | Structured data supplied by the consuming application. |
| `BadgeLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `LiquidTabBarLabels` (enum)

Label visibility mode for LiquidTabBar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ActiveOnly` | `` | `0` | Only the selected tab opens to show its label; all others show their glyph alone. |
| `Active` | `` | `0` | Alias for ActiveOnly matching official Arc's `Active` enum member. |
| `Always` | `` | `1` | Every tab shows its label. |
| `Never` | `` | `2` | No tab shows its label (glyphs only); screen readers still hear the labels. |
| `None` | `` | `2` | Alias for Never matching official Arc's `None` enum member. |

## Implementation notes

Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, adapts to each tab's width, redraws covered tabs in inverted colors (filling outline glyphs and swapping badge/label contrast), leans subtly toward a mouse-hovered tab, squeezes on press, and supports pointer drag-scrubbing and velocity flicks with rubber-band edge resistance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Fluid spring-interpolated tab bar with gliding indicator.
- Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, adapts to each tab's width, redraws covered tabs in inverted colors (filling outline glyphs and swapping badge/label contrast), leans subtly toward a mouse-hovered tab, squeezes on press, and supports pointer drag-scrubbing and velocity flicks with rubber-band edge resistance.

## Responsive and platform behavior

- Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, adapts to each tab's width, redraws covered tabs in inverted colors (filling outline glyphs and swapping badge/label contrast), leans subtly toward a mouse-hovered tab, squeezes on press, and supports pointer drag-scrubbing and velocity flicks with rubber-band edge resistance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### LiquidTabBar

Fluid spring-interpolated tab bar with gliding indicator.

````csharp
using AwA.Arc.Special;

new LiquidTabBar();
````

## Related

- [Action morph](https://awaui.com/arc/components/action-morph.md): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](https://awaui.com/arc/components/gooey-menu.md): Liquid-fused floating action menu fanning sub-items.
- [Magnify dock](https://awaui.com/arc/components/magnify-dock.md): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](https://awaui.com/arc/components/morph-nav.md): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](https://awaui.com/arc/components/orbit-menu.md): Radial orbital command wheel with spring-deployed actions.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/LiquidTabBar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
