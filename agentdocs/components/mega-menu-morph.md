# Mega menu morph

> Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Identity

- Kind: `component`
- Section / category: `Components` / `Navigation`
- Class: `AwA.Arc.Pro.MegaMenuMorph`
- Install package: `AwAUI.Arc.Pro`
- Gallery: https://awaui.com/arc/core/mega-menu-morph
- Canonical markdown: https://awaui.com/arc/components/mega-menu-morph.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/mega-menu-morph (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Pro;

new MegaMenuMorph
{
    BrandName = "Tally",
    CurrentSectionId = "products",
    Sections = tallySections,
    PlainLinks = ["Pricing"],
    Actions = [new("Sign in"), new("Start now", Primary: true)],
    OnLinkSelect = link => Navigate(link.Title),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.Pro

<MegaMenuMorph BrandName="Tally"
               CurrentSectionId="products"
               Sections="@_sections"
               PlainLinks="@_plainLinks"
               OnLinkSelect="link => Navigate(link.Title)" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BrandName` | `string?` | `null` | `set` | `configuration` | Optional brand mark and wordmark rendered at the leading edge of the bar. |
| `CloseDelay` | `TimeSpan` | `220 ms` | `set` | `configuration` | Grace delay before closing after the pointer leaves both bar and panel. |
| `CurrentSectionId` | `string?` | `null` | `set` | `configuration` | Marks the active section with full foreground text and a bottom accent indicator. |
| `DefaultOpenIndex` | `int?` | `null` | `set` | `configuration` | Optional section index to open immediately on initial mount. |
| `Label` | `string` | `"Main"` | `set` | `configuration` | Accessible aria-label for the navigation landmark. |
| `MaxPanelWidth` | `double` | `760` | `set` | `configuration` | Upper clamp for floating panel width in pixels. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-control motion override (Full, Reduced, or Off). |
| `OpenDelay` | `TimeSpan` | `80 ms` | `set` | `configuration` | Hover-intent delay before opening from closed; switches between open panels are instant. |
| `OpensOnHover` | `bool` | `true` | `set` | `configuration` | When false, hover only glides the highlight pill and panels open on click or keyboard. |
| `ShowSafeArea` | `bool` | `false` | `set` | `configuration` | Displays a badge when hover-intent protection is active. |
| `Actions` | `IReadOnlyList<MegaMenuAction>?` | `null` | `set` | `data` | Trailing header action buttons (e.g. Sign in, Start now). |
| `PlainLinks` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Top-level plain link labels without a dropdown panel (e.g. Pricing). |
| `Sections` | `IReadOnlyList<MegaMenuSection>` | `[]` | `set` | `data` | Top-level sections with column count, target panel width, optional featured card, group heading, and footer band. |
| `OnLinkSelect` | `Action<MegaMenuLink>?` | `null` | `set` | `callback` | Invoked when a link inside an open panel is clicked or activated. |
| `OnNavigate` | `Action<string>?` | `null` | `set` | `callback` | Invoked with the destination label for links, featured cards, plain links, brand, or actions. |
| `OnReady` | `Action<MegaMenuMorph>?` | `null` | `set` | `callback` | Optional callback invoked after mount with this component instance. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes applied to the root navigation container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaretX` | `double` | `not extracted` | `get` | `read-only` | Read-only current caret x state exposed by the component. |
| `CurrentHighlightOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only current highlight opacity state exposed by the component. |
| `CurrentHighlightRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only current highlight rect state exposed by the component. |
| `CurrentIncomingOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only current incoming opacity state exposed by the component. |
| `CurrentIncomingShiftX` | `double` | `not extracted` | `get` | `read-only` | Read-only current incoming shift x state exposed by the component. |
| `CurrentOutgoingOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only current outgoing opacity state exposed by the component. |
| `CurrentOutgoingShiftX` | `double` | `not extracted` | `get` | `read-only` | Read-only current outgoing shift x state exposed by the component. |
| `CurrentPanelRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only current panel rect state exposed by the component. |
| `CurrentPresence` | `double` | `not extracted` | `get` | `read-only` | Read-only current presence state exposed by the component. |
| `HasActiveTimers` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active timers state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsClosePending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is close pending state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open state exposed by the component. |
| `IsOpenPending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open pending state exposed by the component. |
| `LeavingSectionIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only leaving section index state exposed by the component. |
| `OpenIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only open index state exposed by the component. |
| `TargetPanelRect` | `Rect` | `not extracted` | `get` | `read-only` | Read-only target panel rect state exposed by the component. |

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

### `MegaMenuAction` (record)

Action button rendered at the trailing end of the MegaMenuMorph header bar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Accessible name for the navigation landmark (`aria-label`). |
| `Primary` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |

### `MegaMenuLink` (record)

Single navigation link card inside a MegaMenuMorph section.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |

### `MegaMenuSection` (record)

Top-level navigation section in MegaMenuMorph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible name for the navigation landmark (`aria-label`). |
| `Links` | `IReadOnlyList<MegaMenuLink>` | `` | Collection data supplied by the consuming application. |
| `Columns` | `int` | `` | Numeric value supplied by the consuming application. |
| `PanelWidth` | `double` | `` | Numeric value supplied by the consuming application. |
| `FeaturedTitle` | `string?` | `` | Text data supplied by the consuming application. |
| `FeaturedDescription` | `string?` | `` | Text data supplied by the consuming application. |
| `GroupHeading` | `string?` | `` | Text data supplied by the consuming application. |
| `FeaturedCta` | `string?` | `` | Text data supplied by the consuming application. |
| `FooterText` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Arc Pro site navigation bar whose dropdowns share one floating morphing surface (1:1 with official `TKCode.Arc.MegaMenuMorph`): hovering a trigger glides a pill highlight on Snappy, opens after a hover-intent delay (OpenDelay = 80 ms), morphs `(X, Width, Height)` and the caret on `SpringSpec.FromVisual(0.38, 0)` when moving between neighbours, crossfade-slides leaving and entering pages 36 px from the travel direction, and fades/lifts cleanly on open and close. All 60 fps continuous motion runs via direct SetStyleOverrides mutations on retained handles with zero per-frame component rebuilds.

Use MegaMenuMorph for top-level site navigation with 2–5 rich sections of varying column counts. Keep links scannable with short 1-line descriptions, reserve featured cards for key announcements, and leave OpenDelay (80 ms) and CloseDelay (220 ms) at their defaults so diagonal pointer movement never feels jittery.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.
- Arc Pro site navigation bar whose dropdowns share one floating morphing surface (1:1 with official `TKCode.Arc.MegaMenuMorph`): hovering a trigger glides a pill highlight on Snappy, opens after a hover-intent delay (OpenDelay = 80 ms), morphs `(X, Width, Height)` and the caret on `SpringSpec.FromVisual(0.38, 0)` when moving between neighbours, crossfade-slides leaving and entering pages 36 px from the travel direction, and fades/lifts cleanly on open and close.
- All 60 fps continuous motion runs via direct SetStyleOverrides mutations on retained handles with zero per-frame component rebuilds.
- Use MegaMenuMorph for top-level site navigation with 2–5 rich sections of varying column counts.

## Responsive and platform behavior

- Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.
- Arc Pro site navigation bar whose dropdowns share one floating morphing surface (1:1 with official `TKCode.Arc.MegaMenuMorph`): hovering a trigger glides a pill highlight on Snappy, opens after a hover-intent delay (OpenDelay = 80 ms), morphs `(X, Width, Height)` and the caret on `SpringSpec.FromVisual(0.38, 0)` when moving between neighbours, crossfade-slides leaving and entering pages 36 px from the travel direction, and fades/lifts cleanly on open and close.
- Keep links scannable with short 1-line descriptions, reserve featured cards for key announcements, and leave OpenDelay (80 ms) and CloseDelay (220 ms) at their defaults so diagonal pointer movement never feels jittery.

## Performance

- All 60 fps continuous motion runs via direct SetStyleOverrides mutations on retained handles with zero per-frame component rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

Tally site header whose menus share one floating morphing surface. Hovering a trigger glides the highlight pill on ArcMotionPresets.Snappy, opens after 80 ms hover intent, morphs (X, Width, Height) and caret on SpringSpec.FromVisual(0.38, 0), and crossfade-slides leaving and entering pages 36 px from the direction of travel.

````csharp
using AwA.Arc.Pro;

new MegaMenuMorph
{
    BrandName = "Tally",
    CurrentSectionId = "products",
    Sections = tallySections,
    PlainLinks = ["Pricing"],
    Actions = [new("Sign in"), new("Start now", Primary: true)],
    OnLinkSelect = link => Navigate(link.Title),
};
````

`.awaui` form:

````xml
@using AwA.Arc.Pro

<MegaMenuMorph BrandName="Tally"
               CurrentSectionId="products"
               Sections="@_sections"
               PlainLinks="@_plainLinks"
               OnLinkSelect="link => Navigate(link.Title)" />
````

### Standalone pill bar

Without BrandName or Actions, MegaMenuMorph renders a compact pill trigger bar matching TKCode.Arc directly. Sweep across Product (300 px), Teams (620 px with featured card), and Resources (460 px with status footer) to inspect asymmetric spring morphing and viewport edge clamping.

````csharp
new MegaMenuMorph
{
    Label = "Workspace",
    Sections = standaloneSections,
    PlainLinks = ["Pricing"],
    OnLinkSelect = link => Navigate(link.Title),
};
````

### Click-only & keyboard navigation

Set OpensOnHover = false for explicit click/tap or keyboard operation. Use ArrowLeft / ArrowRight / Home / End to move across triggers (carrying an open panel along), ArrowDown to enter the panel, Up / Down / Tab to walk links, and Escape to close and return focus.

````csharp
new MegaMenuMorph
{
    BrandName = "Tally",
    OpensOnHover = false,
    Sections = tallySections,
    PlainLinks = ["Pricing"],
    OnLinkSelect = link => Navigate(link.Title),
};
````

## Related

- [Tabs](https://awaui.com/arc/components/tabs.md): Pill and Line tab strips coordinating active triggers and tab panels.
- [Fluid tab control](https://awaui.com/arc/components/fluid-tab-control.md): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Breadcrumb](https://awaui.com/arc/components/breadcrumb.md): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](https://awaui.com/arc/components/pagination.md): Smart page selector with ellipsis collapsing and prev/next navigation.

## Source and validation

- `src/AwA.Arc.Pro/Navigation/MegaMenuMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
