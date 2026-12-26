# Morph nav

> Navigation capsule morphing cleanly between active routes.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.MorphNav`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/morph-nav
- Canonical markdown: https://awaui.com/arc/components/morph-nav.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need navigation capsule morphing cleanly between active routes.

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

new MorphNav();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActionIcon` | `SvgDocument?` | `null` | `set` | `configuration` | Controls the action icon setting. |
| `ActionLabel` | `string?` | `"Get started"` | `set` | `configuration` | Text used for the action label. |
| `BrandHref` | `string?` | `"/"` | `set` | `configuration` | Text value controlling the component's brand href content. |
| `BrandName` | `string?` | `"Arc Studio"` | `set` | `configuration` | Product or brand name rendered by the component. |
| `CloseOnOutsideClick` | `bool` | `true` | `set` | `configuration` | Controls the close on outside click behavior or state. |
| `CloseSearchLabel` | `string` | `"Close search"` | `set` | `configuration` | Text used for the close search label. |
| `CollapseBelow` | `double` | `720` | `set` | `configuration` | Controls the collapse below setting. |
| `Current` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's current content. |
| `IsCompact` | `bool` | `false` | `set` | `configuration` | Controls whether the component is in the compact state. |
| `Label` | `string` | `"Primary navigation"` | `set` | `configuration` | Visible label text rendered by the control. |
| `MenuLabel` | `string` | `"Menu"` | `set` | `configuration` | Text used for the menu label. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `NoResultsFormat` | `string` | `"No results for “{0}”"` | `set` | `configuration` | Text value controlling the component's no results format content. |
| `ReduceTransparency` | `bool` | `false` | `set` | `configuration` | Controls the reduce transparency behavior or state. |
| `ResultsFormat` | `string` | `"{0} results"` | `set` | `configuration` | Text value controlling the component's results format content. |
| `SearchLabel` | `string` | `"Search"` | `set` | `configuration` | Text used for the search label. |
| `SearchPlaceholder` | `string` | `"Search components, tokens, guides..."` | `set` | `configuration` | Placeholder text displayed in the search input. |
| `SearchResultsLabel` | `string` | `"Search results"` | `set` | `configuration` | Text used for the search results label. |
| `SingleResultLabel` | `string` | `"1 result"` | `set` | `configuration` | Text used for the single result label. |
| `SuggestedLabel` | `string` | `"Suggested"` | `set` | `configuration` | Text used for the suggested label. |
| `ViewportWidth` | `double?` | `null` | `set` | `configuration` | Controls the viewport width setting. |
| `Items` | `IReadOnlyList<MorphNavItem>?` | `null` | `set` | `data` | Items rendered or managed by the component. |
| `SearchEntries` | `IReadOnlyList<MorphNavSearchEntry>?` | `null` | `set` | `data` | Collection or structured search entries data consumed by the component. |
| `BrandMark` | `Node?` | `null` | `set` | `slot` | Content slot for brand mark. |
| `OnActionInvoked` | `Action?` | `null` | `set` | `callback` | Invoked when the action invoked event occurs; inspect the delegate signature for its event payload. |
| `OnNavigate` | `Action<MorphNavNavigateEvent>?` | `null` | `set` | `callback` | Invoked when the navigate event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<MorphNav>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsCollapsed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is collapsed state exposed by the component. |
| `IsSearchOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is search open state exposed by the component. |
| `OpenValue` | `string?` | `not extracted` | `get` | `read-only` | Read-only open value state exposed by the component. |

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

### `MorphNavItem` (class)

Top-level destination of MorphNav. With Links, Feature, or FeatureNode it opens a panel; without them it is a plain link raising OnNavigate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `Links` | `IReadOnlyList<MorphNavLink>` | `` | Collection data supplied by the consuming application. |
| `Columns` | `int` | `` | Link columns in the panel: 1 or 2. 0 (default) uses 2 columns for more than 3 links and 1 otherwise. |
| `Feature` | `MorphNavStory?` | `` | Structured data supplied by the consuming application. |
| `FeatureNode` | `Node?` | `` | Optional custom feature node beside the links (used when Feature is null). |
| `FooterText` | `string?` | `` | Optional secondary footer text under the links behind a hairline. |
| `FooterLink` | `MorphNavLink?` | `` | Optional footer link with right arrow under the links behind a hairline. |
| `FooterNode` | `Node?` | `` | Optional custom footer node under the links behind a hairline. |
| `HasPanel` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `MorphNavLink` (class)

One destination link inside a MorphNavItem panel, or a panel footer link.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |

### `MorphNavNavigateEvent` (record)

Navigation payload raised when a MorphNav destination is chosen.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `Section` | `string?` | `` | Text data supplied by the consuming application. |
| `Destination` | `object?` | `` | The chosen object (MorphNavItem, MorphNavLink, MorphNavStory, or MorphNavSearchEntry), or null for the brand. |

### `MorphNavSearchEntry` (class)

Searchable entry surfaced inside the MorphNav inline search face.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Group` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `` | Text data supplied by the consuming application. |

### `MorphNavStory` (class)

Featured story card displayed alongside links in a MorphNavItem panel: a 16:10 picture, a title, and a description line under it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `AccentColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Image` | `Bitmap?` | `` | Optional bitmap cropped to 16:10 (`UniformToFill`) at the top of the card. |
| `SceneIndex` | `int?` | `` | Optional procedural `PhotosDemoArt` landscape scene index (0..11) when Image is null. |

## Implementation notes

Single-surface morphing site navigation bar matching official Arc `MorphNav` 1:1: a centered pill bar (56 px, or 46 px in IsCompact mode with the brand name smoothly folding away) featuring a spring-gliding item highlight, hover-intent (60 ms open / immediate neighbour switch / 180 ms close), a single rounded surface springing between panels (grow 0.44/0.06, shrink 0.35/0) with overlapping directional slide + blur crossfades, responsive folding into a grouped menu below CollapseBelow (720 px), and an inline 4-tier ranked search view inside the same surface. All continuous motion runs via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Navigation capsule morphing cleanly between active routes.
- Single-surface morphing site navigation bar matching official Arc `MorphNav` 1:1: a centered pill bar (56 px, or 46 px in IsCompact mode with the brand name smoothly folding away) featuring a spring-gliding item highlight, hover-intent (60 ms open / immediate neighbour switch / 180 ms close), a single rounded surface springing between panels (grow 0.44/0.06, shrink 0.35/0) with overlapping directional slide + blur crossfades, responsive folding into a grouped menu below CollapseBelow (720 px), and an inline 4-tier ranked search view inside the same surface.
- All continuous motion runs via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Single-surface morphing site navigation bar matching official Arc `MorphNav` 1:1: a centered pill bar (56 px, or 46 px in IsCompact mode with the brand name smoothly folding away) featuring a spring-gliding item highlight, hover-intent (60 ms open / immediate neighbour switch / 180 ms close), a single rounded surface springing between panels (grow 0.44/0.06, shrink 0.35/0) with overlapping directional slide + blur crossfades, responsive folding into a grouped menu below CollapseBelow (720 px), and an inline 4-tier ranked search view inside the same surface.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### MorphNav

Navigation capsule morphing cleanly between active routes.

````csharp
using AwA.Arc.Special;

new MorphNav();
````

## Related

- [Action morph](https://awaui.com/arc/components/action-morph.md): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](https://awaui.com/arc/components/gooey-menu.md): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](https://awaui.com/arc/components/liquid-tab-bar.md): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](https://awaui.com/arc/components/magnify-dock.md): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Orbit menu](https://awaui.com/arc/components/orbit-menu.md): Radial orbital command wheel with spring-deployed actions.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MorphNav.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
