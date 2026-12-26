# Glass menu

> Translucent floating glass menu with crisp active rows and optical refraction.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Glass`
- Class: `AwA.Arc.Special.GlassMenu`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/glass-menu
- Canonical markdown: https://awaui.com/arc/components/glass-menu.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need translucent floating glass menu with crisp active rows and optical refraction.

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

new GlassMenu();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnchorGap` | `double` | `8` | `set` | `configuration` | Gap in px between trigger button and floating popup menu (default 8). |
| `BlurRadius` | `double` | `22` | `set` | `configuration` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `CornerRadius` | `double?` | `null` | `set` | `configuration` | Optional outer corner radius override in px; defaults to 20px (`RadiusStep20`) scaled by theme. |
| `DefaultHighlightedIndex` | `int?` | `null` | `set` | `configuration` | Optional initial highlighted row index (null by default, matching Arc inline menus). |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial uncontrolled open state when IsInline is false (default false). |
| `IsInline` | `bool` | `true` | `set` | `configuration` | True to render inline on the page; false to render an anchor trigger button with a floating popup menu. |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Controlled open state when IsInline is false. |
| `LightDismiss` | `bool` | `true` | `set` | `configuration` | Enables clicking outside an open popup menu to dismiss it (default true). |
| `MinWidth` | `float` | `220` | `set` | `configuration` | Minimum width of the menu surface in px (default 220). |
| `NoBackdrop` | `bool` | `false` | `set` | `configuration` | Disables compositor backdrop blur and paints the higher-opacity translucent fallback tint. |
| `Placement` | `GlassMenuPlacement` | `GlassMenuPlacement.BottomStart` | `set` | `configuration` | Where the popup opens relative to its trigger anchor. |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | Renders an opaque raised surface with a plain 1px border, solid highlight, no blur, and no glow/sheen. |
| `SheenIntensity` | `double` | `1` | `set` | `configuration` | Strength of the pointer sheen and localized edge glow (0..1; 0 turns both off). |
| `ShowShortcutKeycaps` | `bool` | `true` | `set` | `configuration` | Renders subtle translucent keycap badges for shortcut hints (default true). |
| `TriggerLabel` | `string` | `"Actions"` | `set` | `configuration` | Label shown on the trigger button when IsInline is false. |
| `TriggerVariant` | `ButtonVariant` | `ButtonVariant.Secondary` | `set` | `configuration` | Visual variant of the popup trigger button (default Secondary). |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed width of the menu surface in px. |
| `Items` | `IReadOnlyList<GlassMenuItem>?` | `null` | `set` | `data` | Command rows, section headers, and separators rendered by the menu. |
| `ItemsSource` | `IEnumerable<string>?` | `null` | `set` | `data` | Optional string data items (converted to command rows when Items is not supplied). |
| `OnItemInvoked` | `Action<GlassMenuItem>?` | `null` | `set` | `callback` | Raised when a command row is invoked via click, tap, Enter, or Space. |
| `OnOpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when the popup menu opens or closes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `HighlightedIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only highlighted index state exposed by the component. |
| `HighlightedItem` | `GlassMenuItem?` | `not extracted` | `get` | `read-only` | Read-only highlighted item state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | `get` | `read-only` | Read-only is frosted state exposed by the component. |
| `IsMenuOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is menu open state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | `get` | `read-only` | Read-only is solid state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ButtonVariant` (enum)

Visual hierarchy of an Arc Button.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Primary` | `` | `0` |  |
| `Secondary` | `` | `1` |  |
| `Ghost` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Text` | `` | `4` |  |

### `GlassMenuItem` (class)

One command row, section header, or separator inside GlassMenu.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `IsDestructive` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsHeader` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Data` | `object?` | `` | Structured data supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |

### `GlassMenuPlacement` (enum)

Where a popup GlassMenu opens relative to its trigger anchor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `BottomStart` | `` | `0` |  |
| `BottomCenter` | `` | `1` |  |
| `BottomEnd` | `` | `2` |  |
| `TopStart` | `` | `3` |  |
| `TopCenter` | `` | `4` |  |
| `TopEnd` | `` | `5` |  |

## Implementation notes

A command menu on frosted glass: commands sit on a translucent surface that blurs and tints what lies behind it (DrawBackdrop), framed by a directional 1px specular edge light and pointer-tracked surface sheen. One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row. Supports inline and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), NoBackdrop, and ReduceTransparency — with zero DOM rebuilds during hover, spring glide, or sheen motion.

## Accessibility and interaction

- One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row.
- Supports inline and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), NoBackdrop, and ReduceTransparency — with zero DOM rebuilds during hover, spring glide, or sheen motion.

## Motion

- A command menu on frosted glass: commands sit on a translucent surface that blurs and tints what lies behind it (DrawBackdrop), framed by a directional 1px specular edge light and pointer-tracked surface sheen.
- One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row.
- Supports inline and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), NoBackdrop, and ReduceTransparency — with zero DOM rebuilds during hover, spring glide, or sheen motion.

## Responsive and platform behavior

- A command menu on frosted glass: commands sit on a translucent surface that blurs and tints what lies behind it (DrawBackdrop), framed by a directional 1px specular edge light and pointer-tracked surface sheen.
- One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row.
- Supports inline and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), NoBackdrop, and ReduceTransparency — with zero DOM rebuilds during hover, spring glide, or sheen motion.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### GlassMenu

Translucent floating glass menu with crisp active rows and optical refraction.

````csharp
using AwA.Arc.Special;

new GlassMenu();
````

## Related

- [Glass card](https://awaui.com/arc/components/glass-card.md): Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- [Glass segmented](https://awaui.com/arc/components/glass-segmented.md): Glassmorphic segmented switcher with frosted refractive sliding thumb.
- [Glass tab bar](https://awaui.com/arc/components/glass-tab-bar.md): Floating frosted-glass navigation tab bar with spring-sliding glass lens.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Glass/GlassMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
