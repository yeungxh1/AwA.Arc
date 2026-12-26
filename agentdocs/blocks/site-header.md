# Site header

> A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Headers and footers`
- Class: `AwA.Arc.Blocks.SiteHeader`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/site-header
- Canonical markdown: https://awaui.com/arc/blocks/site-header.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

new SiteHeader
{
    Variant = SiteHeaderVariant.Mega,
    BrandName = "Arc",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BrandHref` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's brand href content. |
| `BrandName` | `string` | `"Arc"` | `set` | `configuration` | Brand name beside the Arc arch mark. |
| `CollapseBelow` | `double` | `760` | `set` | `configuration` | Width below which navigation automatically folds into the menu sheet (0 disables). |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Forces the mobile Menu/X accordion sheet regardless of container width. |
| `InitialCurrent` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's initial current content. |
| `IsPrimaryActionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the primary action visible state. |
| `IsSecondaryActionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the secondary action visible state. |
| `IsSticky` | `bool` | `true` | `set` | `configuration` | Sticks to the top of the nearest scroll container and turns solid once that container scrolls past ScrollThreshold. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `PrimaryActionHref` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's primary action href content. |
| `PrimaryActionLabel` | `string` | `"Get Arc"` | `set` | `configuration` | Primary action label on the right. |
| `PrimaryCta` | `string?` | `null` | `set` | `configuration` | Legacy alias for PrimaryActionLabel. |
| `ScrollThreshold` | `double` | `8` | `set` | `configuration` | Controls the scroll threshold setting. |
| `Scroller` | `ScrollController?` | `null` | `set` | `configuration` | Optional external scroll container to follow for the solid-on-scroll transition. |
| `SecondaryActionHref` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's secondary action href content. |
| `SecondaryActionLabel` | `string` | `"Sign in"` | `set` | `configuration` | Secondary action label (wide layout). |
| `ShowShadowWhenSolid` | `bool` | `true` | `set` | `configuration` | Controls whether the shadow when solid is visible. |
| `Variant` | `SiteHeaderVariant` | `Mega` | `set` | `configuration` | Mega (spring panels), Simple (flat links), or Centered (pill nav). |
| `Items` | `IReadOnlyList<SiteHeaderItem>?` | `DefaultItems (4)` | `set` | `data` | Top-level items with optional mega-panel links and 16:10 feature card. |
| `OnCurrentChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked after current changes; inspect the delegate signature for the updated value or event payload. |
| `OnNavigate` | `Action<SiteHeaderNavigateEventArgs>?` | `null` | `set` | `callback` | Raised on brand, nav item, panel link, feature card, or action click. |
| `OnReady` | `Action<SiteHeader>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Current` | `string?` | `not extracted` | `get` | `read-only` | Read-only current state exposed by the component. |
| `IsMenuOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is menu open state exposed by the component. |
| `IsScrolled` | `bool` | `not extracted` | `get` | `read-only` | Read-only is scrolled state exposed by the component. |
| `OpenItemValue` | `string?` | `not extracted` | `get` | `read-only` | Read-only open item value state exposed by the component. |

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

### `SiteHeaderFeature` (record)

Featured highlight card inside a SiteHeader mega panel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `ShowFacadeArtwork` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SiteHeaderItem` (record)

A top-level navigation item of SiteHeader.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `Links` | `IReadOnlyList<SiteHeaderLink>?` | `` | Collection data supplied by the consuming application. |
| `Feature` | `SiteHeaderFeature?` | `` | Structured data supplied by the consuming application. |

### `SiteHeaderLink` (record)

A destination link inside a SiteHeader mega panel or mobile sheet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |

### `SiteHeaderNavigateEventArgs` (record)

Navigation event payload emitted by SiteHeader.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `Section` | `string?` | `` | Text data supplied by the consuming application. |
| `Kind` | `SiteHeaderNavigationKind` | `` | Structured data supplied by the consuming application. |

### `SiteHeaderNavigationKind` (enum)

Origin of a navigation activation inside SiteHeader.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Item` | `` | `0` |  |
| `PanelLink` | `` | `1` |  |
| `Feature` | `` | `2` |  |
| `Brand` | `` | `3` |  |
| `PrimaryAction` | `` | `4` |  |
| `SecondaryAction` | `` | `5` |  |

### `SiteHeaderVariant` (enum)

Presentation variant of SiteHeader.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Mega` | `` | `0` | Left brand, nav items with spring-height mega panels and gliding hover/active indicators, right actions. |
| `Simple` | `` | `1` | Left brand, flat navigation links with gliding hover pill and active underline, right actions. |
| `Centered` | `` | `2` | Three-column grid with centered pill navigation container and morphing active pill. |

## Implementation notes

Marketing site header ported from Arc's site-header block: Mega, Simple and Centered layouts, a background that turns solid with scroll hysteresis, a gliding hover pill, a morphing current indicator, a mega panel that floats over the page while its sections cross-fade in the direction you moved, and a menu sheet for narrow containers.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- Marketing site header ported from Arc's site-header block: Mega, Simple and Centered layouts, a background that turns solid with scroll hysteresis, a gliding hover pill, a morphing current indicator, a mega panel that floats over the page while its sections cross-fade in the direction you moved, and a menu sheet for narrow containers.

## Responsive and platform behavior

- A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- Marketing site header ported from Arc's site-header block: Mega, Simple and Centered layouts, a background that turns solid with scroll hysteresis, a gliding hover pill, a morphing current indicator, a mega panel that floats over the page while its sections cross-fade in the direction you moved, and a menu sheet for narrow containers.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Site header

Switch between Mega menu, Simple, and Centered layouts. Hover Product or Resources to open the spring-height mega panel, scroll the sample page below to trigger the solid header transition, and click destinations to move the morphing active indicator.

````csharp
using AwA.Arc.Blocks;

new SiteHeader
{
    Variant = SiteHeaderVariant.Mega,
    BrandName = "Arc",
};
````

### Simple · Custom brand & links

Minimal top bar with custom brand name, three flat links, and primary CTA.

````csharp
new SiteHeader
{
    Variant = SiteHeaderVariant.Simple,
    BrandName = "Northwind Docs",
    Items = docsItems,
};
````

### Events

Subscribe to OnNavigate to handle brand clicks, panel destinations, featured cards, and actions.

````csharp
new SiteHeader
{
    OnNavigate = e => Log($"Opened {e.Label} ({e.Kind})"),
};
````

### Narrow container

Below 760px the navigation collapses into a 40×40 menu toggle that reveals the accordion sheet.

````csharp
new SiteHeader
{
    CompactLayout = true,
};
````

## Related

- [Site footer](https://awaui.com/arc/blocks/site-footer.md): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](https://awaui.com/arc/blocks/cta-section.md): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](https://awaui.com/arc/blocks/newsletter-signup.md): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](https://awaui.com/arc/blocks/footer-marquee.md): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteHeader.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
