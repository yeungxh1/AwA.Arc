# Glass tab bar

> Floating frosted-glass navigation tab bar with spring-sliding glass lens.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Glass`
- Class: `AwA.Arc.Special.GlassTabBar`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/glass-tab-bar
- Canonical markdown: https://awaui.com/arc/components/glass-tab-bar.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need floating frosted-glass navigation tab bar with spring-sliding glass lens.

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

new GlassTabBar();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BlurRadius` | `double` | `22` | `set` | `configuration` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `DefaultSelectedIndex` | `int` | `0` | `set` | `configuration` | Initial selected tab index for uncontrolled usage (default 0). |
| `IsDisabled` | `bool` | `false` | `set` | `configuration` | When true, this tab cannot be selected by pointer, drag scrubbing, or keyboard navigation. |
| `IsRightToLeft` | `bool` | `false` | `set` | `configuration` | When true, right-to-left keyboard navigation flips `ArrowLeft` and `ArrowRight`. |
| `Label` | `string` | `"Floating tab bar"` | `set` | `configuration` | Accessible name of the tab bar (`aria-label`). |
| `LensSwell` | `double` | `3` | `set` | `configuration` | How far the selection lens swells on every side while pressed or dragged, in px (default 3). |
| `NoBackdrop` | `bool` | `false` | `set` | `configuration` | When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so whatever lies behind the bar shows through sharp. |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | When true, renders opaque surfaces with plain 1px borders, no blur, and no sheen (matching the ArcDesign `ReduceTransparency` accessibility token). |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Controlled selected tab index. When null, selection is managed internally starting at DefaultSelectedIndex. |
| `SheenIntensity` | `double` | `1` | `set` | `configuration` | Strength of the pointer sheen and localized rim glow (0..1); 0 leaves the glass still. |
| `ShowLabels` | `bool` | `true` | `set` | `configuration` | Whether each tab shows its label under the icon (true, the default). False shows icons only in a lower compact bar (44px tab height vs 52px); labels remain the tabs' accessible names. |
| `Tabs` | `IReadOnlyList<GlassTab>?` | `null` | `set` | `data` | Tabs rendered inside the floating bar. Defaults to 4 canonical navigation destinations. |
| `OnSelect` | `Action<int, GlassTab>?` | `null` | `set` | `callback` | Invoked when a tab is selected by tap, drag-scrub release, or keyboard navigation. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentLensLift` | `double` | `not extracted` | `get` | `read-only` | Read-only current lens lift state exposed by the component. |
| `CurrentLensOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only current lens opacity state exposed by the component. |
| `CurrentLensRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only current lens rect state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dragging state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | `get` | `read-only` | Read-only is frosted state exposed by the component. |
| `IsLensMoving` | `bool` | `not extracted` | `get` | `read-only` | Read-only is lens moving state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | `get` | `read-only` | Read-only is solid state exposed by the component. |
| `TargetLensRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only target lens rect state exposed by the component. |
| `UnderLensIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only under lens index state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GlassTab` (class)

One floating navigation destination inside GlassTabBar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible name of the tab bar (`aria-label`). |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `IsDisabled` | `bool` | `` | When true, this tab cannot be selected by pointer, drag scrubbing, or keyboard navigation. |

## Implementation notes

A floating bottom tab bar of frosted glass for an app shell: a pill that hovers over scrolling or ambient content, blurring what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer-tracked sheen. The selected tab sits inside a lifted refractive glass lens capsule whose leading and trailing edges spring independently so it stretches toward its destination and draws itself together as it lands; pressing and dragging the selected tab lifts and scrubs the lens across tabs with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Floating frosted-glass navigation tab bar with spring-sliding glass lens.
- A floating bottom tab bar of frosted glass for an app shell: a pill that hovers over scrolling or ambient content, blurring what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer-tracked sheen.
- The selected tab sits inside a lifted refractive glass lens capsule whose leading and trailing edges spring independently so it stretches toward its destination and draws itself together as it lands; pressing and dragging the selected tab lifts and scrubs the lens across tabs with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- A floating bottom tab bar of frosted glass for an app shell: a pill that hovers over scrolling or ambient content, blurring what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer-tracked sheen.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### GlassTabBar

Floating frosted-glass navigation tab bar with spring-sliding glass lens.

````csharp
using AwA.Arc.Special;

new GlassTabBar();
````

## Related

- [Glass card](https://awaui.com/arc/components/glass-card.md): Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- [Glass menu](https://awaui.com/arc/components/glass-menu.md): Translucent floating glass menu with crisp active rows and optical refraction.
- [Glass segmented](https://awaui.com/arc/components/glass-segmented.md): Glassmorphic segmented switcher with frosted refractive sliding thumb.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Glass/GlassTabBar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
